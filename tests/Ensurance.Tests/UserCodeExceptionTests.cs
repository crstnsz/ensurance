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
}
