namespace Ensurance.Tests;

/// <summary>ensure-pipeline, Requirement: Referência entra como anulável.</summary>
public sealed class ReferenceEntryTests
{
    [Fact]
    public void Referencia_sem_NotNull_sai_anulavel()
        => SnippetCompiler.AssertDiagnostic(
            expectedId: "CS8600",
            parameters: "string codigo",
            statements: "string r = codigo.Ensure().That(x => x.MaxLength(3)).GetOrThrow();");
}
