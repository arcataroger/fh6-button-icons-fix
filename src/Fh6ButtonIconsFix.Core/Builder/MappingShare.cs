namespace Fh6ButtonIconsFix.Core.Builder;

/// <summary>What "Send to the developer" and "Copy mapping" hand out.</summary>
/// <param name="Json">The profile JSON, exactly what is sent.</param>
/// <param name="IssueUrl">The pre-filled GitHub issue; without the mapping field when it did not fit.</param>
/// <param name="MappingInUrl">False when the JSON was too long for the URL and must be pasted from the clipboard.</param>
/// <param name="ClipboardText">The text for "Copy mapping".</param>
public sealed record SharePayload(string Json, string IssueUrl, bool MappingInUrl, string ClipboardText);

public static class MappingShare
{
    public const int MaxUrlLength = 8000;

    public static SharePayload Build(string profileJson, string displayName, string credit)
    {
        var baseUrl = $"{CoreInfo.RepositoryUrl}/issues/new?template=new-mapping.yml"
            + $"&title={Uri.EscapeDataString("Mapping: " + displayName)}"
            + $"&model={Uri.EscapeDataString(displayName)}"
            + $"&credit={Uri.EscapeDataString(credit)}";
        var full = baseUrl + $"&mapping={Uri.EscapeDataString(profileJson)}";

        return full.Length <= MaxUrlLength
            ? new SharePayload(profileJson, full, true, profileJson)
            : new SharePayload(profileJson, baseUrl, false, profileJson);
    }
}
