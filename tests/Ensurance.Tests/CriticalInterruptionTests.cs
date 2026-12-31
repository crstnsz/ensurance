namespace Ensurance.Tests;

/// <summary>ensure-pipeline, Requirement: Gravidade e interrupção.</summary>
public sealed class CriticalInterruptionTests
{
    [Fact]
    public void Critical_na_regra()
    {
        var codigo = "abcde";

        var result = codigo.Ensure().That(x => x.Matches(@"\A\d+\z").Critical().MaxLength(3)).ToResult();

        var invalid = Assert.IsType<Invalid<string>>(result);
        var error = Assert.Single(invalid.Errors);
        Assert.Equal("Ensure.Matches", error.Code);
        Assert.True(error.IsCritical);
    }

    [Fact]
    public void Critico_para_o_ramo_irmao_continua()
    {
        var input = new Pedido { Entrega = null, Nome = "" };

        var result = input.Ensure()
            .That(p => p
                .Member(x => x.Entrega, e => e.NotNull().Member(x => x.Cep, c => c.Filled()))
                .Member(x => x.Nome, n => n.Filled()))
            .ToResult();

        Assert.Equal(
            [("input.Entrega", "Ensure.NotNull"), ("input.Nome", "Ensure.Filled")],
            result.Errors().Select(e => (e.Path, e.Code)));
    }
}
