namespace Ensurance.Tests;

/// <summary>ensure-pipeline, Requirement: Caminho dos membros.</summary>
public sealed class MemberPathTests
{
    [Fact]
    public void Membro_simples()
    {
        var input = new { id = -1 };

        var result = input.Ensure().That(x => x.Member(i => i.id, id => id.Positive())).ToResult();

        var error = Assert.Single(result.Errors());
        Assert.Equal("input.id", error.Path);
    }

    [Fact]
    public void Membro_aninhado()
    {
        var input = new Pedido { Entrega = new() { Cep = "" } };

        var result = input.Ensure()
            .That(p => p.Member(x => x.Entrega, e => e.Member(y => y.Cep, c => c.Filled())))
            .ToResult();

        var error = Assert.Single(result.Errors());
        Assert.Equal("input.Entrega.Cep", error.Path);
    }
}
