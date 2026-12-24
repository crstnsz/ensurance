namespace Ensurance.Tests;

/// <summary>ensure-pipeline, Requirement: Inferência de nullability.</summary>
public sealed class NullabilityInferenceTests
{
    [Fact]
    public void Tipo_inferido_no_That()
        => SnippetCompiler.AssertCompiles(
            parameters: "string? entrada",
            statements: "string nome = entrada.Ensure().That(n => n.NotNull().MinLength(1)).GetOrThrow();");

    [Fact]
    public void Tipo_valor_anulavel_sem_Modify()
    {
        int? idadeOpcional = 30;

        // O projeto trata warnings como erros: compilar esta linha já prova a parte "sem warning" do cenário.
        int idade = idadeOpcional.Ensure().That(x => x.NotNull().InRange(0, 150)).GetOrThrow();

        Assert.Equal(30, idade);
    }
}
