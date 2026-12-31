namespace Ensurance.Tests;

/// <summary>ensure-pipeline, Requirement: Todo passo ignora null.</summary>
public sealed class StepNullIgnoringTests
{
    [Fact]
    public void Member_sobre_pai_null()
    {
        Pedido? input = null;

        // Se o seletor rodasse, haveria uma `NullReferenceException`.
        var result = input.Ensure().That(p => p.Member(x => x.Nome, n => n.Filled())).ToResult();

        var valid = Assert.IsType<Valid<Pedido>>(result);
        Assert.Null(valid.Value);
    }
}
