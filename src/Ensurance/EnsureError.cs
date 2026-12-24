namespace Ensurance;

/// <summary>Um erro de validação.</summary>
/// <example>
/// <code>
/// var erro = new EnsureError(name: "nome", path: "nome", code: "Ensure.NotNull", isCritical: true);
/// </code>
/// </example>
public sealed record EnsureError
{
    /// <summary>Cria um erro à mão, para testes e adaptadores.</summary>
    /// <example>
    /// <code>
    /// var erro = new EnsureError(name: "nome", path: "nome", code: "Ensure.NotNull", isCritical: true);
    /// </code>
    /// </example>
    public EnsureError(string name, string path, string code, bool isCritical)
        => (Name, Path, Code, IsCritical) = (name, path, code, isCritical);

    /// <summary>Nome do valor.</summary>
    /// <example><code>erro.Name // "nome"</code></example>
    public string Name { get; }

    /// <summary>Caminho do valor a partir da raiz da validação.</summary>
    /// <example><code>erro.Path // "nome"</code></example>
    public string Path { get; }

    /// <summary>Código estável da regra que falhou, independente da mensagem e da cultura.</summary>
    /// <example><code>erro.Code // "Ensure.NotNull"</code></example>
    public string Code { get; }

    /// <summary>Indica se o erro é crítico.</summary>
    /// <example><code>erro.IsCritical // true para NotNull</code></example>
    public bool IsCritical { get; }
}
