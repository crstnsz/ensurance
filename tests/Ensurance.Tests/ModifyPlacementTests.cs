namespace Ensurance.Tests;

/// <summary>ensure-pipeline, Requirement: Modify só fora do That.</summary>
public sealed class ModifyPlacementTests
{
    [Fact]
    public void Modify_dentro_do_Member()
    {
        // O mesmo trecho compila sem o `Modify`: só ele causa o erro.
        SnippetCompiler.AssertCompiles(
            parameters: "Exception? entrada",
            statements: "entrada.Ensure().That(p => p.Member(x => x.Message, c => c.NotNull()));");

        // `CS0411`: o `Modify` só existe para a cadeia, e o compilador não consegue ligá-lo às regras.
        SnippetCompiler.AssertDiagnostic(
            expectedId: "CS0411",
            parameters: "Exception? entrada",
            statements: """entrada.Ensure().That(p => p.Member(x => x.Message, c => c.NotNull().Modify(v => v.Replace("-", ""))));""");
    }
}
