namespace Ensurance.Tests;

/// <summary>ensure-pipeline, Requirement: Modificadores só depois de regras.</summary>
public sealed class ModifierPlacementTests
{
    [Fact]
    public void Critical_depois_de_Member()
    {
        // O mesmo trecho compila com o `Critical` logo depois da regra: só o lugar dele causa o erro.
        SnippetCompiler.AssertCompiles(
            parameters: "Exception? entrada",
            statements: "entrada.Ensure().That(p => p.Member(x => x.Message, n => n.Filled().Critical()));");

        SnippetCompiler.AssertDiagnostic(
            expectedId: "CS1929",
            parameters: "Exception? entrada",
            statements: "entrada.Ensure().That(p => p.Member(x => x.Message, n => n.Filled()).Critical());");
    }
}
