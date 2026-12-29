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
}
