namespace Ensurance.Tests;

/// <summary>ensure-pipeline, Requirement: Coleções aceitas pelo Each.</summary>
public sealed class EachCollectionTests
{
    [Fact]
    public void Colecao_sem_indice()
    {
        HashSet<int> conjunto = [5, -1];
        var sequencia = Enumerable.Range(0, 2).Select(static n => 5 - (6 * n));

        var semIndice = conjunto.Ensure().That(c => c.Each(x => x, i => i.Positive())).ToResult();
        var preguicosa = sequencia.Ensure().That(s => s.Each(x => x, i => i.Positive())).ToResult();

        Assert.Equal("conjunto[1]", Assert.Single(semIndice.Errors()).Path);
        Assert.Equal("sequencia[1]", Assert.Single(preguicosa.Errors()).Path);
    }
}
