namespace Fh6ButtonIconsFix.Core.Install;

/// <summary>The outcome of a successful Apply. Languages whose Settings list could not be patched are listed.</summary>
public sealed record ApplyResult(IReadOnlyList<string> SkippedLanguages);
