using Fh6ButtonIconsFix.Core.Xaml;

namespace Fh6ButtonIconsFix.Core.Tests.Xaml;

public class AsciiFoldTests
{
    [Fact]
    public void Fold_StripsAccents()
    {
        Assert.Equal("Botao", AsciiFold.Fold("Botão"));
        Assert.Equal("Cedilha C", AsciiFold.Fold("Cedilha Ç"));
        Assert.Equal("plain 1: text", AsciiFold.Fold("plain 1: text"));
    }

    [Fact]
    public void Fold_NonLetterDecompositionUsesCodePointEscape()
    {
        Assert.Equal("_x30DC_", AsciiFold.Fold("ボ"));
        Assert.Equal("_xDF_", AsciiFold.Fold("ß"));
    }

    [Fact]
    public void Substitutions_ForOneRune_AreLatin1FormThenSingleForm()
    {
        var result = AsciiFold.Substitutions(["Botão"]);

        Assert.Equal(
        [
            new AsciiFold.Substitution("&#xC3;&#xA3;", "a"),
            new AsciiFold.Substitution("&#xE3;", "a"),
        ], result);
    }

    [Fact]
    public void Substitutions_PutAllLatin1FormsBeforeSingleForms_OrderedByCodePoint()
    {
        var result = AsciiFold.Substitutions(["ã Ã", "ã", "ボ"]);

        Assert.Equal(
        [
            new AsciiFold.Substitution("&#xC3;&#x83;", "A"),
            new AsciiFold.Substitution("&#xC3;&#xA3;", "a"),
            new AsciiFold.Substitution("&#xE3;&#x83;&#x9C;", "_x30DC_"),
            new AsciiFold.Substitution("&#xC3;", "A"),
            new AsciiFold.Substitution("&#xE3;", "a"),
            new AsciiFold.Substitution("&#x30DC;", "_x30DC_"),
        ], result);
    }

    [Fact]
    public void Substitutions_AsciiOnly_IsEmpty()
    {
        Assert.Empty(AsciiFold.Substitutions(["Device 1: Button 3"]));
    }
}
