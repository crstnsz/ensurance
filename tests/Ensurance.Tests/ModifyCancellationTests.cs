namespace Ensurance.Tests;

/// <summary>ensure-pipeline, Requirement: Modify cancelado encerra a cadeia.</summary>
public sealed class ModifyCancellationTests
{
    [Fact]
    public void Modify_cancelado_encerra_a_cadeia()
    {
        var t = "abc";

        // Se o `Modify` rodasse, haveria uma `FormatException`; se o `Positive` rodasse, reprovaria o 0 de `default(int)`.
        var result = t.Ensure()
            .That(x => x.NotNull().Matches(@"\A\d+\z").Critical())
            .Modify(x => int.Parse(x))
            .That(x => x.Positive())
            .ToResult();

        var invalid = Assert.IsType<Invalid<int>>(result);
        var error = Assert.Single(invalid.Errors);
        Assert.Equal("Ensure.Matches", error.Code);
    }
}
