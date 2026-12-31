namespace Ensurance.Tests;

/// <summary>
/// ensure-pipeline, Requirement: Argumentos null no Each. Cada cenário confere as três sobrecargas: item de referência,
/// tipo-valor e tipo-valor anulável.
/// </summary>
public sealed class EachNullArgumentTests
{
    private static readonly Func<string, IEnumerable<string?>?>? NoTexts = null;
    private static readonly Func<string, IEnumerable<int>?>? NoNumbers = null;
    private static readonly Func<string, IEnumerable<int?>?>? NoOptionals = null;

    private static readonly Func<Rules<string, MaybeNull, Step.None>, Rules<string, MaybeNull, Step.Rule>>? NoTextRules = null;
    private static readonly Func<Rules<int, NotNull, Step.None>, Rules<int, NotNull, Step.Rule>>? NoNumberRules = null;
    private static readonly Func<Rules<int, MaybeNull, Step.None>, Rules<int, MaybeNull, Step.Rule>>? NoOptionalRules = null;

    [Fact]
    public void Seletor_null_no_Each_com_valor_null()
    {
        string? nome = null;

        var actReferencia = () => nome.Ensure().That(n => n.Each(NoTexts!, i => i.Filled())).ToResult();
        var actValor = () => nome.Ensure().That(n => n.Each(NoNumbers!, i => i.Positive())).ToResult();
        var actAnulavel = () => nome.Ensure().That(n => n.Each(NoOptionals!, i => i.Positive())).ToResult();

        Assert.Throws<ArgumentNullException>("selector", actReferencia);
        Assert.Throws<ArgumentNullException>("selector", actValor);
        Assert.Throws<ArgumentNullException>("selector", actAnulavel);
    }

    [Fact]
    public void Regras_null_no_Each_com_colecao_vazia()
    {
        var input = new { Textos = Array.Empty<string>(), Numeros = Array.Empty<int>(), Opcionais = Array.Empty<int?>() };

        var actReferencia = () => input.Ensure().That(p => p.Each(x => x.Textos, NoTextRules!)).ToResult();
        var actValor = () => input.Ensure().That(p => p.Each(x => x.Numeros, NoNumberRules!)).ToResult();
        var actAnulavel = () => input.Ensure().That(p => p.Each(x => x.Opcionais, NoOptionalRules!)).ToResult();

        Assert.Throws<ArgumentNullException>("item", actReferencia);
        Assert.Throws<ArgumentNullException>("item", actValor);
        Assert.Throws<ArgumentNullException>("item", actAnulavel);
    }

    [Fact]
    public void Seletor_ou_regras_null_no_Each_depois_de_um_critico()
    {
        var nome = "";

        Action[] acts =
        [
            () => nome.Ensure().That(n => n.Filled().Each(NoTexts!, i => i.Filled())).ToResult(),
            () => nome.Ensure().That(n => n.Filled().Each(NoNumbers!, i => i.Positive())).ToResult(),
            () => nome.Ensure().That(n => n.Filled().Each(NoOptionals!, i => i.Positive())).ToResult(),
            () => nome.Ensure().That(n => n.Filled().Each(x => new[] { x }, NoTextRules!)).ToResult(),
            () => nome.Ensure().That(n => n.Filled().Each(x => new[] { x.Length }, NoNumberRules!)).ToResult(),
            () => nome.Ensure().That(n => n.Filled().Each(x => new int?[] { x.Length }, NoOptionalRules!)).ToResult(),
        ];

        Assert.All(acts, static act => Assert.Throws<ArgumentNullException>(act));
    }
}
