namespace Ensurance.Tests;

/// <summary>ensure-pipeline, Requirement: Código do usuário sempre sobe.</summary>
public sealed class UserCodeExceptionTests
{
    [Fact]
    public void Excecao_no_Modify()
    {
        var texto = "abc";

        Action act = () => texto.Ensure().That(t => t.NotNull()).Modify(t => int.Parse(t)).ToResult();

        Assert.Throws<FormatException>(act);
    }

    [Fact]
    public void Excecao_no_Modify_em_cadeia_de_referencia_anulavel()
    {
        string? texto = "abc";

        Action act = () => texto.Ensure().Modify(t => int.Parse(t!)).ToResult();

        Assert.Throws<FormatException>(act);
    }

    [Fact]
    public void Excecao_no_Modify_que_devolve_tipo_valor_anulavel()
    {
        int? divisor = 0;

        Action act = () => divisor.Ensure().Modify(x => 100 / x).ToResult();

        Assert.Throws<DivideByZeroException>(act);
    }

    [Fact]
    public void Excecao_no_predicado_do_When()
    {
        var pedido = new Pedido { Entrega = null };

        // O predicado roda mesmo depois de o `Member` falhar: a biblioteca não protege o que ele lê.
        Action act = () => pedido.Ensure()
            .That(p => p
                .Member(x => x.Entrega, e => e.NotNull())
                .When(x => x.Entrega!.Cidade == "Recife", r => r.Member(x => x.Nome, n => n.Filled())))
            .ToResult();

        Assert.Throws<NullReferenceException>(act);
    }
}
