namespace Ensurance.Tests;

/// <summary>ensure-pipeline, Requirement: When.</summary>
public sealed class WhenTests
{
    [Fact]
    public void Regra_condicional()
    {
        var input = new { Tipo = TipoPessoa.Juridica, Cnpj = "" };

        var result = input.Ensure()
            .That(p => p.When(x => x.Tipo == TipoPessoa.Juridica, pj => pj.Member(x => x.Cnpj, c => c.Filled())))
            .ToResult();

        var error = Assert.Single(result.Errors());
        Assert.Equal(("input.Cnpj", "Ensure.Filled"), (error.Path, error.Code));
    }

    [Fact]
    public void Predicado_falso()
    {
        var input = new { Tipo = TipoPessoa.Fisica, Cnpj = "" };
        var evaluated = new List<string>();

        var output = input.Ensure()
            .That(p => p.When(x => x.Tipo == TipoPessoa.Juridica, pj =>
            {
                evaluated.Add("When");
                return pj.Member(x => x.Cnpj, c => c.Filled());
            }))
            .GetOrThrow();

        Assert.Empty(evaluated);
        Assert.Same(input, output);
    }
}
