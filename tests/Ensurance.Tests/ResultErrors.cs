namespace Ensurance.Tests;

internal static class ResultErrors
{
    /// <summary>Exige que o resultado seja inválido e devolve os erros.</summary>
    internal static IReadOnlyList<EnsureError> Errors<T>(this EnsureResult<T> result)
        => Assert.IsType<Invalid<T>>(result).Errors;
}
