namespace Ensurance.Tests;

/// <summary>ensure-pipeline, Requirement: Modificadores só depois de regras.</summary>
public sealed class ModifierPlacementTests
{
    private const string SkipReason = "Sem cenário na spec até a task 3.2, que retira este Skip.";

    [Fact(Skip = SkipReason)]
    public void Critical_depois_de_uma_regra_compila()
        => SnippetCompiler.AssertCompiles(
            parameters: "string? entrada",
            statements: "string nome = entrada.Ensure().That(n => n.NotNull().MinLength(1).Critical()).GetOrThrow();");

    [Fact(Skip = SkipReason)]
    public void Critical_antes_de_qualquer_regra_nao_compila()
        => SnippetCompiler.AssertDiagnostic(
            expectedId: "CS1929",
            parameters: "string? entrada",
            statements: "entrada.Ensure().That(n => n.Critical().MinLength(1));");
}
