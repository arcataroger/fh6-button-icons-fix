using Fh6ButtonIconsFix.Core.Builder;

namespace Fh6ButtonIconsFix.Core.Tests.Builder;

public class MappingShareTests
{
    [Fact]
    public void Url_ContainsTheEscapedFields()
    {
        const string json = "{\n  \"id\": \"a & b\"\n}";
        var payload = MappingShare.Build(json, "Wheel X (PC, PS4)", "Ana & Bo");

        Assert.True(payload.MappingInUrl);
        Assert.Equal(json, payload.Json);
        Assert.Equal(json, payload.ClipboardText);
        Assert.StartsWith(CoreInfo.RepositoryUrl + "/issues/new?template=new-mapping.yml&", payload.IssueUrl);
        Assert.Contains("&title=" + Uri.EscapeDataString("Mapping: Wheel X (PC, PS4)"), payload.IssueUrl);
        Assert.Contains("&model=" + Uri.EscapeDataString("Wheel X (PC, PS4)"), payload.IssueUrl);
        Assert.Contains("&credit=Ana%20%26%20Bo", payload.IssueUrl);
        Assert.EndsWith("&mapping=" + Uri.EscapeDataString(json), payload.IssueUrl);
    }

    [Fact]
    public void LongMapping_IsLeftOutOfTheUrl_ButKeptInTheClipboardText()
    {
        var json = new string('x', MappingShare.MaxUrlLength);
        var payload = MappingShare.Build(json, "Wheel X", "");

        Assert.False(payload.MappingInUrl);
        Assert.DoesNotContain("mapping=", payload.IssueUrl);
        Assert.True(payload.IssueUrl.Length <= MappingShare.MaxUrlLength);
        Assert.Equal(json, payload.ClipboardText);
    }

    [Fact]
    public void UrlExactlyAtTheLimit_KeepsTheMapping()
    {
        var empty = MappingShare.Build("", "W", "").IssueUrl.Length;
        var payload = MappingShare.Build(new string('x', MappingShare.MaxUrlLength - empty), "W", "");
        Assert.Equal(MappingShare.MaxUrlLength, payload.IssueUrl.Length);
        Assert.True(payload.MappingInUrl);
    }
}
