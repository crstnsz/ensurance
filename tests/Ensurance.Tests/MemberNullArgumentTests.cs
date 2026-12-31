namespace Ensurance.Tests;

/// <summary>
/// ensure-pipeline, Requirement: Argumentos null no Member. Com valor null, cada cenário confere as três sobrecargas:
/// membro de referência, tipo-valor e tipo-valor anulável.
/// </summary>
public sealed class MemberNullArgumentTests
{
    [Fact]
    public void Seletor_null_com_valor_null()
    {
        Pedido? pedido = null;
        Func<Pedido, string?>? referencia = null;
        Func<Pedido, int>? valor = null;
        Func<Pedido, int?>? anulavel = null;

        var actReferencia = () => pedido.Ensure().That(p => p.Member(referencia!, n => n.Filled())).ToResult();
        var actValor = () => pedido.Ensure().That(p => p.Member(valor!, t => t.Positive())).ToResult();
        var actAnulavel = () => pedido.Ensure().That(p => p.Member(anulavel!, t => t.InRange(1, 10))).ToResult();

        Assert.Throws<ArgumentNullException>("selector", actReferencia);
        Assert.Throws<ArgumentNullException>("selector", actValor);
        Assert.Throws<ArgumentNullException>("selector", actAnulavel);
    }

    [Fact]
    public void Regras_null_com_valor_null()
    {
        Pedido? pedido = null;
        Func<Rules<string, MaybeNull, Step.None>, Rules<string, MaybeNull, Step.Rule>>? referencia = null;
        Func<Rules<int, NotNull, Step.None>, Rules<int, NotNull, Step.Rule>>? valor = null;
        Func<Rules<int, MaybeNull, Step.None>, Rules<int, MaybeNull, Step.Rule>>? anulavel = null;

        var actReferencia = () => pedido.Ensure().That(p => p.Member(x => x.Nome, referencia!)).ToResult();
        var actValor = () => pedido.Ensure().That(p => p.Member(x => x.Total, valor!)).ToResult();
        var actAnulavel = () => pedido.Ensure().That(p => p.Member(x => (int?)x.Total, anulavel!)).ToResult();

        Assert.Throws<ArgumentNullException>("member", actReferencia);
        Assert.Throws<ArgumentNullException>("member", actValor);
        Assert.Throws<ArgumentNullException>("member", actAnulavel);
    }

    [Fact]
    public void Seletor_ou_regras_null_depois_de_um_critico()
    {
        var nome = "";
        Func<string, int>? seletor = null;
        Func<Rules<int, NotNull, Step.None>, Rules<int, NotNull, Step.Rule>>? regras = null;

        var actSeletor = () => nome.Ensure().That(n => n.Filled().Member(seletor!, t => t.Positive())).ToResult();
        var actRegras = () => nome.Ensure().That(n => n.Filled().Member(x => x.Length, regras!)).ToResult();

        Assert.Throws<ArgumentNullException>(actSeletor);
        Assert.Throws<ArgumentNullException>(actRegras);
    }
}
