using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using Fh6ButtonIconsFix.Core.Catalog;
using Fh6ButtonIconsFix.Core.Profiles;
using Fh6ButtonIconsFix.Core.Symbols;

namespace Fh6ButtonIconsFix.Core.Builder;

public enum BuilderStep
{
    Wheel,
    Buttons,
    Shifter,
    Extras,
    Save,
}

/// <summary>
/// The profile builder as a state machine, without any UI. The UI calls <see cref="Poll"/> on a timer
/// and renders the properties; every rule (steps, duplicates, skip/redo, extras, naming, saving) lives here.
/// </summary>
public sealed partial class ProfileBuilder
{
    private readonly HashSet<string> _takenIds;
    private readonly string? _gameVersion;
    private readonly InputCapture _capture;
    private readonly Dictionary<string, CaptureResult> _results = [];
    private readonly List<ExtraButton> _extras = [];
    private IButtonSource? _source;

    public ProfileBuilder(WheelCatalog catalog, IEnumerable<string> takenIds, string? gameVersion, TimeSpan? stableTime = null)
    {
        Catalog = catalog;
        _takenIds = new HashSet<string>(takenIds, StringComparer.Ordinal);
        _gameVersion = gameVersion;
        _capture = new InputCapture(stableTime);
        ResetCapture();
    }

    public WheelCatalog Catalog { get; }

    public BuilderStep Step { get; private set; } = BuilderStep.Wheel;

    /// <summary>The catalog model, or null for "My wheel isn't in the list".</summary>
    public CatalogModel? Model { get; private set; }

    public SymbolStyle Style { get; private set; } = SymbolStyle.PlayStation;

    /// <summary>
    /// Whether the profile has a shifter. Entering the Shifter step turns it on (the step captures straight away);
    /// <see cref="NoShifter"/> turns it off.
    /// </summary>
    public bool HasShifter { get; private set; } = true;

    /// <summary>The symbol waiting for a press in the Buttons and Shifter steps; null when all have a result.</summary>
    public string? Current { get; private set; }

    /// <summary>A warning for the player, set by a rejected press. Cleared by the next accepted press or action.</summary>
    public string? Message { get; private set; }

    /// <summary>What the last accepted press was, such as "Button 3". Cleared by the next action.</summary>
    public string? LastCaptured { get; private set; }

    public IReadOnlyDictionary<string, CaptureResult> Results => _results;

    public IReadOnlyList<ExtraButton> Extras => _extras;

    /// <summary>The button number waiting for a symbol in the Extras step.</summary>
    public int? PendingExtra { get; private set; }

    /// <summary>The name typed for a wheel that is not in the catalog.</summary>
    public string ModelName { get; set; } = "";

    public string Credit { get; set; } = "";

    /// <summary>The id of the profile written by <see cref="Save"/>.</summary>
    public string? SavedId { get; private set; }

    /// <summary>The symbols of the current step: Face then Common for Buttons, Shifter for Shifter.</summary>
    public IReadOnlyList<Symbol> StepItems => ItemsOf(Step);

    public string DisplayName => Model?.DisplayName ?? WheelCatalog.NameWithPlatforms(ModelName.Trim(), Style);

    public bool CanContinue => Step switch
    {
        BuilderStep.Wheel => _source is not null,
        BuilderStep.Buttons => ItemsOf(BuilderStep.Buttons).All(s => _results.ContainsKey(s.Id)),
        BuilderStep.Shifter => !HasShifter || ItemsOf(BuilderStep.Shifter).All(s => _results.ContainsKey(s.Id)),
        BuilderStep.Extras => PendingExtra is null,
        // A profile needs at least one button, so a mapping where everything was skipped cannot be saved.
        BuilderStep.Save => (Model is not null || !string.IsNullOrWhiteSpace(ModelName)) && MappedButtons().Count > 0,
        _ => false,
    };

    // ---- Navigation ----

    /// <summary>Moves to the next step when <see cref="CanContinue"/> allows it. Returns whether it moved.</summary>
    public bool Next()
    {
        if (!CanContinue || Step == BuilderStep.Save)
            return false;
        Step++;
        OnStepChanged();
        return true;
    }

    /// <summary>Moves to the previous step. Returns false on the first step.</summary>
    public bool Back()
    {
        if (Step == BuilderStep.Wheel)
            return false;
        Step--;
        OnStepChanged();
        return true;
    }

    private void OnStepChanged()
    {
        Message = null;
        LastCaptured = null;
        PendingExtra = null;
        if (Step == BuilderStep.Shifter)
            HasShifter = true;
        Current = IsCapturing ? FirstWithoutResult() : null;
        ResetCapture();
    }

    // ---- Wheel step ----

    public void SetSource(IButtonSource? source)
    {
        _source = source;
        ResetCapture();
    }

    /// <summary>Picks a catalog model (which locks the style) or null for a wheel that is not in the list.</summary>
    public void SelectModel(CatalogModel? model)
    {
        if (Equals(Model, model))
            return;
        Model = model;
        if (model is not null)
            Style = model.Style;
        ClearMappings();
    }

    /// <summary>Sets the style of a wheel that is not in the catalog.</summary>
    public void SetStyle(SymbolStyle style)
    {
        if (Model is not null)
            throw new InvalidOperationException("The style is fixed by the catalog model.");
        if (style == Style)
            return;
        Style = style;
        ClearMappings();
    }

    private void ClearMappings()
    {
        _results.Clear();
        _extras.Clear();
        PendingExtra = null;
        Current = IsCapturing ? FirstWithoutResult() : null;
        Message = null;
        LastCaptured = null;
        ResetCapture();
    }

    // ---- Buttons and Shifter steps ----

    /// <summary>Says the wheel has no shifter: clears the gear results and lets the Shifter step continue.</summary>
    public void NoShifter()
    {
        if (Step != BuilderStep.Shifter)
            throw new InvalidOperationException("Only the Shifter step can drop the shifter.");
        HasShifter = false;
        foreach (var item in ItemsOf(BuilderStep.Shifter))
            _results.Remove(item.Id);

        Message = null;
        LastCaptured = null;
        Current = null;
        ResetCapture();
    }

    /// <summary>Makes an item the current one again so the player can map it anew.</summary>
    public void Select(string symbolId)
    {
        if (!IsCapturing || StepItems.All(s => s.Id != symbolId))
            throw new ArgumentException($"'{symbolId}' is not an item of the {Step} step.", nameof(symbolId));
        Current = symbolId;
        Message = null;
        LastCaptured = null;
        ResetCapture();
    }

    /// <summary>Marks the current item as "My wheel doesn't have it".</summary>
    public void Skip()
    {
        if (!IsCapturing || Current is null)
            return;
        _results[Current] = SkippedResult.Instance;
        Message = null;
        LastCaptured = null;
        Current = NextWithoutResult(Current);
        ResetCapture();
    }

    private bool IsCapturing => Step == BuilderStep.Buttons || (Step == BuilderStep.Shifter && HasShifter);

    // ---- Polling ----

    /// <summary>Reads the device and applies a completed press to the current step.</summary>
    public void Poll(TimeSpan now)
    {
        if (_source is null || PendingExtra is not null)
            return;
        if (!IsCapturing && Step != BuilderStep.Extras)
            return;

        var captured = _capture.Update(_source.Read(), now);
        if (captured is null)
            return;

        if (Step == BuilderStep.Extras)
            CaptureExtra(captured);
        else
            CaptureItem(captured);
    }

    private void CaptureItem(CapturedInput input)
    {
        if (Current is null)
            return;
        if (input is ButtonInput { Number: > ProfileLoader.MaxButton })
            return;

        if (input is PovInput && !Current.StartsWith("dpad-", StringComparison.Ordinal))
        {
            Message = "The D-pad can only be mapped to the D-pad directions.";
            return;
        }

        var owner = FindOwner(input, except: Current);
        if (owner is not null)
        {
            var label = LabelOf(owner);
            Message = $"That button is already {label}. Press {LabelOf(Current)}, or click {label} below to map it again.";
            return;
        }

        var result = CaptureResult.FromInput(input);
        _results[Current] = result;
        Message = null;
        LastCaptured = result.Describe();
        Current = NextWithoutResult(Current);
    }

    private void CaptureExtra(CapturedInput input)
    {
        if (input is not ButtonInput button || button.Number > ProfileLoader.MaxButton)
            return;
        var owner = FindOwner(button, except: null);
        if (owner is not null)
        {
            Message = $"That button is already {LabelOf(owner)}.";
            return;
        }

        Message = null;
        PendingExtra = button.Number;
    }

    // ---- Extras step ----

    /// <summary>Every symbol not used by a result (skipped ones included, like the prototype) or an extra.</summary>
    public IReadOnlyList<Symbol> AvailableExtraSymbols
    {
        get
        {
            var used = new HashSet<string>(_results.Keys);
            used.UnionWith(_extras.Select(e => e.SymbolId));
            return SymbolSet.All.Where(s => !used.Contains(s.Id)).ToList();
        }
    }

    public void AssignExtra(string symbolId)
    {
        if (PendingExtra is not { } number)
            throw new InvalidOperationException("No extra button is waiting for a symbol.");
        if (AvailableExtraSymbols.All(s => s.Id != symbolId))
            throw new ArgumentException($"'{symbolId}' is not available.", nameof(symbolId));
        _extras.Add(new ExtraButton(number, symbolId));
        PendingExtra = null;
        Message = null;
        ResetCapture();
    }

    public void CancelExtra()
    {
        PendingExtra = null;
        Message = null;
        ResetCapture();
    }

    public void RemoveExtra(int number)
    {
        _extras.RemoveAll(e => e.Number == number);
        Message = null;
    }

    // ---- Lookups ----

    private static IReadOnlyList<Symbol> ItemsOf(BuilderStep step) => step switch
    {
        BuilderStep.Buttons => SymbolSet.All.Where(s => s.Group is SymbolGroup.Face or SymbolGroup.Common).ToList(),
        BuilderStep.Shifter => SymbolSet.All.Where(s => s.Group == SymbolGroup.Shifter).ToList(),
        _ => [],
    };

    private string? FirstWithoutResult() => StepItems.FirstOrDefault(s => !_results.ContainsKey(s.Id))?.Id;

    /// <summary>The next item after <paramref name="after"/> that has no result, wrapping around; null when none is left.</summary>
    private string? NextWithoutResult(string after)
    {
        var items = StepItems;
        var start = items.ToList().FindIndex(s => s.Id == after);
        for (var i = 1; i <= items.Count; i++)
        {
            var item = items[(start + i) % items.Count];
            if (!_results.ContainsKey(item.Id))
                return item.Id;
        }

        return null;
    }

    private string LabelOf(string symbolId) =>
        SymbolSet.TryGet(symbolId, out var symbol) ? symbol.Label(Style) : symbolId;

    /// <summary>The symbol id that already uses this input (a result or an extra), other than <paramref name="except"/>.</summary>
    private string? FindOwner(CapturedInput input, string? except)
    {
        foreach (var (id, result) in _results)
        {
            if (id == except)
                continue;
            if (input is ButtonInput b && result is ButtonResult br && br.Number == b.Number)
                return id;
            if (input is PovInput p && result is PovResult pr && pr.Direction == p.Direction)
                return id;
        }

        return input is ButtonInput button ? _extras.FirstOrDefault(e => e.Number == button.Number)?.SymbolId : null;
    }

    private List<(int Number, string SymbolId)> MappedButtons()
    {
        var list = new List<(int Number, string SymbolId)>();
        foreach (var (id, result) in _results)
        {
            if (result is ButtonResult b)
                list.Add((b.Number, id));
        }

        list.AddRange(_extras.Select(e => (e.Number, e.SymbolId)));
        return list.OrderBy(x => x.Number).ToList();
    }

    // ---- Profile output ----

    /// <summary>The profile as format 2 JSON. After <see cref="Save"/> it carries the saved id.</summary>
    public string BuildProfileJson()
    {
        using var stream = new MemoryStream();
        var options = new JsonWriterOptions
        {
            Indented = true,
            IndentSize = 2,
            NewLine = "\n",
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };

        using (var writer = new Utf8JsonWriter(stream, options))
        {
            var credit = Credit.Trim();
            writer.WriteStartObject();
            writer.WriteNumber("formatVersion", ProfileLoader.FormatVersion);
            writer.WriteString("id", SavedId ?? ProposeId(null));
            writer.WriteString("model", DisplayName);
            writer.WriteString("style", SymbolStyles.ToId(Style));
            writer.WriteStartArray("authors");
            if (credit.Length > 0)
                writer.WriteStringValue(credit);
            writer.WriteEndArray();
            if (_gameVersion is not null)
                writer.WriteString("gameVersion", _gameVersion);
            writer.WriteNumber("confirmations", 0);
            writer.WriteStartObject("buttons");
            foreach (var (number, symbolId) in MappedButtons())
                writer.WriteString(number.ToString(CultureInfo.InvariantCulture), symbolId);
            writer.WriteEndObject();
            writer.WriteString("dpad", _results.Values.Any(r => r is PovResult) ? "game" : "none");
            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    /// <summary>
    /// <c>&lt;model-slug&gt;-&lt;credit-slug or "local"&gt;</c>, with <c>-2</c>, <c>-3</c>, ... when the id is taken
    /// by a loaded profile or, when a root is given, by an existing folder.
    /// </summary>
    public string ProposeId(string? localProfilesRoot)
    {
        var modelSlug = Slug(Model?.Model ?? ModelName);
        if (modelSlug.Length == 0)
            modelSlug = "wheel";
        var creditSlug = Slug(Credit);
        var baseId = modelSlug + "-" + (creditSlug.Length == 0 ? "local" : creditSlug);

        var id = baseId;
        for (var n = 2; IsTaken(id, localProfilesRoot); n++)
            id = baseId + "-" + n;
        return id;
    }

    private bool IsTaken(string id, string? root) =>
        _takenIds.Contains(id) || (root is not null && Directory.Exists(Path.Combine(root, id)));

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonSlugPattern();

    private static string Slug(string text) => NonSlugPattern().Replace(text.ToLowerInvariant(), "-").Trim('-');

    /// <summary>Writes <c>&lt;root&gt;/&lt;id&gt;/profile.json</c> and returns the profile folder.</summary>
    public string Save(string localProfilesRoot)
    {
        if (Step != BuilderStep.Save || !CanContinue)
            throw new InvalidOperationException("The profile can only be saved from a complete Save step.");

        SavedId = null;
        var id = ProposeId(localProfilesRoot);
        var folder = Path.Combine(localProfilesRoot, id);
        Directory.CreateDirectory(folder);
        SavedId = id;
        File.WriteAllText(Path.Combine(folder, ProfileLoader.ProfileFileName), BuildProfileJson() + "\n", new UTF8Encoding(false));
        return folder;
    }

    // Whatever is held at this moment (a gear left engaged) is not taken as the next press.
    private void ResetCapture() => _capture.Reset(_source?.Read() ?? InputState.Idle);
}
