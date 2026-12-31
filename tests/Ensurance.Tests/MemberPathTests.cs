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

    [Fact]
    public void Item_de_colecao()
    {
        var input = new
        {
            Itens = new[] { new { Preco = 1 }, new { Preco = 1 }, new { Preco = 1 }, new { Preco = 0 } },
        };

        var result = input.Ensure()
            .That(p => p.Each(x => x.Itens, i => i.Member(x => x.Preco, v => v.Positive())))
            .ToResult();

        var error = Assert.Single(result.Errors());
        Assert.Equal("input.Itens[3].Preco", error.Path);
    }

    [Fact]
    public void Item_do_proprio_valor()
    {
        int[] itens = [1, -1];
        var input = new { Itens = itens };

        var root = itens.Ensure().That(l => l.Each(x => x, i => i.Positive())).ToResult();
        var member = input.Ensure()
            .That(p => p.Member(x => x.Itens, l => l.Each(x => x, i => i.Positive())))
            .ToResult();

        Assert.Equal("itens[1]", Assert.Single(root.Errors()).Path);
        Assert.Equal("input.Itens[1]", Assert.Single(member.Errors()).Path);
    }
}
