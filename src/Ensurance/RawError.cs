namespace Ensurance;

/// <summary>Erro cru: o que a regra sabe ao falhar, sem o nome nem o caminho do valor.</summary>
internal sealed record RawError(string Code, bool IsCritical)
{
    internal EnsureError Complete(string path)
        => new(name: path, path: path, code: Code, isCritical: IsCritical);
}
