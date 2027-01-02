namespace Ensurance.Tests;

/// <summary>ensure-pipeline, Requirement: Argumentos null no When.</summary>
public sealed class WhenNullArgumentTests
{
    [Fact]
    public void Predicado_null_com_valor_null()
    {
        string? nome = null;
        Func<string, bool>? predicado = null;

        var act = () => nome.Ensure().That(x => x.When(predicado!, n => n.Filled())).ToResult();

        Assert.Throws<ArgumentNullException>("predicate", act);
    }

    [Fact]
    public void Regras_null_com_predicado_falso()
    {
        var nome = "Ana";
        Func<Rules<string, MaybeNull, Step.None>, Rules<string, NotNull, Step.Rule>>? regras = null;

        var act = () => nome.Ensure().That(x => x.When(_ => false, regras!)).ToResult();

        Assert.Throws<ArgumentNullException>("then", act);
    }

    [Fact]
    public void Predicado_ou_regras_null_depois_de_um_critico()
    {
        var nome = "";
        Func<string, bool>? predicado = null;
        Func<Rules<string, NotNull, Step.None>, Rules<string, NotNull, Step.Rule>>? regras = null;

        var actPredicado = () => nome.Ensure().That(x => x.Filled().When(predicado!, n => n.MinLength(1))).ToResult();
        var actRegras = () => nome.Ensure().That(x => x.Filled().When(_ => true, regras!)).ToResult();

        Assert.Throws<ArgumentNullException>(actPredicado);
        Assert.Throws<ArgumentNullException>(actRegras);
    }
}
