namespace Ensurance.Tests;

/// <summary>Regra composta do dev, que valida um tipo inteiro.</summary>
internal static class EnderecoRules
{
    internal static Rules<Endereco, N, Step.None> Endereco<N, L>(this Rules<Endereco, N, L> rules)
        => rules
            .Member(x => x.Cep, c => c.Matches(@"\A[0-9]{8}\z"))
            .Member(x => x.Cidade, c => c.Filled());
}
