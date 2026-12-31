namespace Ensurance.Tests;

/// <summary>ensure-pipeline, Requirement: Each.</summary>
public sealed class EachTests
{
    [Fact]
    public void Varios_itens_invalidos()
    {
        var input = new
        {
            Itens = new[]
            {
                new { Quantidade = 0 },
                new { Quantidade = 1 },
                new { Quantidade = 2 },
                new { Quantidade = 0 },
            },
        };

        var result = input.Ensure()
            .That(p => p.Each(x => x.Itens, i => i.Member(x => x.Quantidade, q => q.Positive())))
            .ToResult();

        Assert.Equal(
            [("input.Itens[0].Quantidade", "Ensure.Positive"), ("input.Itens[3].Quantidade", "Ensure.Positive")],
            result.Errors().Select(e => (e.Path, e.Code)));
    }

    [Fact]
    public void Critico_num_item_nao_para_os_outros()
    {
        var input = new Pedido { Itens = [null, "", "ab"] };

        var result = input.Ensure()
            .That(p => p.Each(x => x.Itens, i => i.NotNull().MinLength(3)))
            .ToResult();

        Assert.Equal(
            [
                ("input.Itens[0]", "Ensure.NotNull", true),
                ("input.Itens[1]", "Ensure.MinLength", false),
                ("input.Itens[2]", "Ensure.MinLength", false),
            ],
            result.Errors().Select(e => (e.Path, e.Code, e.IsCritical)));
    }

    [Fact]
    public void Colecao_null()
    {
        var input = new { Itens = (List<string>?)null, Numeros = (List<int>?)null, Opcionais = (List<int?>?)null };

        var output = input.Ensure()
            .That(p => p
                .Each(x => x.Itens, i => i.NotNull())
                .Each(x => x.Numeros, i => i.Positive())
                .Each(x => x.Opcionais, i => i.NotNull()))
            .GetOrThrow();

        Assert.Same(input, output);
    }
}
