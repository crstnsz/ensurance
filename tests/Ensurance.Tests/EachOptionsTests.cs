namespace Ensurance.Tests;

/// <summary>ensure-pipeline, Requirement: Each sem opções.</summary>
public sealed class EachOptionsTests
{
    [Fact]
    public void Each_sem_opcoes()
    {
        // O mesmo trecho compila sem o lambda de opções: só ele causa o erro.
        SnippetCompiler.AssertCompiles(
            parameters: "int[]? itens",
            statements: "_ = itens.Ensure().That(l => l.Each(x => x, i => i.Positive()));");

        SnippetCompiler.AssertDiagnostic(
            expectedId: "CS1660",
            parameters: "int[]? itens",
            statements: "_ = itens.Ensure().That(l => l.Each(x => x, i => i.Positive(), o => o.Critical()));");
    }
}
