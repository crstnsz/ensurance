namespace Ensurance.Tests;

/// <summary>ensure-pipeline, Requirement: Modify que devolve null.</summary>
public sealed class ModifyReturnsNullTests
{
    [Fact]
    public void Null_devolvido_pelo_Modify_e_testado_com_NotNull()
    {
        var entrada = "Ana";
        string? outro = null;

        // Se o segundo `Modify` rodasse, haveria uma `NullReferenceException`.
        var result = entrada.Ensure()
            .That(v => v.NotNull())
            .Modify(v => outro!)
            .That(v => v.NotNull())
            .Modify(v => v.Trim())
            .ToResult();

        var invalid = Assert.IsType<Invalid<string>>(result);
        var error = Assert.Single(invalid.Errors);
        Assert.Equal("Ensure.NotNull", error.Code);
        Assert.True(error.IsCritical);
    }
}
