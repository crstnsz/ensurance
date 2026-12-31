namespace Ensurance;

/// <summary>
/// Erro cru: o que a regra sabe ao falhar. O caminho é relativo ao ramo, e cada pai acrescenta o seu trecho quando o erro
/// sobe.
/// </summary>
internal sealed record RawError(string Code, bool IsCritical, string Path = "")
{
    /// <summary>O mesmo erro visto do ramo pai, com o trecho do filho no começo do caminho.</summary>
    internal RawError Rise(string segment) => this with { Path = segment + Path };

    internal EnsureError Complete(string root)
    {
        var path = root + Path;
        return new(name: path, path: path, code: Code, isCritical: IsCritical);
    }
}
