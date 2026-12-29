namespace Ensurance;

/// <summary>Situação de um ramo depois do último passo.</summary>
internal enum BranchState
{
    /// <summary>O último passo não falhou, ou nenhum passo rodou ainda.</summary>
    Running,

    /// <summary>A última regra falhou com um erro normal: só neste estado o <c>Critical</c> tem efeito.</summary>
    LastRuleFailed,

    /// <summary>Houve um erro crítico: os passos seguintes são pulados.</summary>
    Stopped,
}
