namespace Ensurance.Tests;

/// <summary>ensure-pipeline, Requirement: Zero alocação no caminho válido.</summary>
public sealed class AllocationTests
{
    [Fact]
    public void Cadeia_simples_valida_nao_aloca()
    {
        var nome = "Ana";
        Validate(nome);

        var before = GC.GetAllocatedBytesForCurrentThread();
        Validate(nome);
        var after = GC.GetAllocatedBytesForCurrentThread();

        Assert.Equal(0, after - before);
    }

    // A mesma chamada aquece e é medida: o delegate do lambda é criado uma vez por lugar do código.
    private static string Validate(string nome)
        => nome.Ensure().That(n => n.NotNull().MaxLength(100)).GetOrThrow();
}
