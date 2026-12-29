namespace Ensurance;

/// <summary>Situação da cadeia entre dois estágios. Só conta os críticos do próprio valor, não os de um filho.</summary>
internal enum ChainState
{
    /// <summary>Nenhum erro crítico até aqui.</summary>
    Running,

    /// <summary>Houve um erro crítico: um <c>That</c> ainda roda, mas o próximo <c>Modify</c> é cancelado.</summary>
    Critical,

    /// <summary>Um <c>Modify</c> foi cancelado: não existe valor para os estágios seguintes.</summary>
    Cancelled,
}
