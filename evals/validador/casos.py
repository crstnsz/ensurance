#!/usr/bin/env python3
"""Casos de avaliação do validador: monta a árvore que ele revisa e confirma o gabarito. Não roda o validador.

  casos.py montar <caso> [destino]   cria <destino>/arvore e <destino>/pedido.md (padrão: pasta temporária)
  casos.py confirmar [caso...]       prova, com testes, que cada gabarito está certo (padrão: todos)
"""
import json
import re
import shutil
import subprocess
import sys
import tempfile
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

AQUI = Path(__file__).resolve().parent
RAIZ = AQUI.parent.parent
CASOS = AQUI / "casos"
# A versão em avaliação vale para todos os casos, mesmo os tirados de commits antigos.
ATUAIS = (".claude/agents/validador.md", ".claude/ciclo/regras-de-codigo.md")
LINHAS_DO_TESTE = 60
EM_PARALELO = 3  # cada caso compila em pastas próprias; o limite evita sobrecarregar a máquina


def rodar(args: list[str], pasta: Path, entrada: bytes | None = None) -> bytes:
    return subprocess.run(args, cwd=pasta, input=entrada, check=True, stdout=subprocess.PIPE).stdout


def testar(arvore: Path, filtro: str | None = None) -> tuple[bool, str]:
    args = ["dotnet", "test"] + (["--filter", f"FullyQualifiedName~{filtro}"] if filtro else [])
    p = subprocess.run(args, cwd=arvore, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True)
    return p.returncode == 0, p.stdout


def carregar(nome: str) -> dict:
    return json.loads((CASOS / nome / "caso.json").read_text(encoding="utf-8"))


def extrair(commit: str, arvore: Path, caminhos: list[str] = ()) -> None:
    rodar(["tar", "-x"], arvore, rodar(["git", "archive", commit, "--", *caminhos], RAIZ))


def trocar(commit: str, arvore: Path, caminhos: list[str]) -> None:
    """Deixa os caminhos como estão no commit, inclusive sem os arquivos que ele apagou."""
    for caminho in caminhos:
        alvo = arvore / caminho
        shutil.rmtree(alvo) if alvo.is_dir() else alvo.unlink(missing_ok=True)
    extrair(commit, arvore, caminhos)


def aplicar(patch: Path, arvore: Path) -> None:
    rodar(["git", "apply", "--whitespace=nowarn", str(patch)], arvore)


def montar_arvore(nome: str, arvore: Path, com_defeito: bool = True) -> dict:
    caso = carregar(nome)
    arvore.mkdir(parents=True)
    extrair(caso["base"], arvore)
    # Os pareceres contêm as respostas, e o validador já abriu essa pasta apesar da instrução (3.4-testes-2, D5).
    for pasta in arvore.glob("openspec/changes/*/pareceres"):
        shutil.rmtree(pasta)
    for atual in ATUAIS:
        shutil.copyfile(RAIZ / atual, arvore / atual)
    # Repositório novo, sem o histórico, que também contém as respostas.
    rodar(["git", "init", "-q"], arvore)
    rodar(["git", "add", "-A"], arvore)
    rodar(["git", "-c", "user.name=eval", "-c", "user.email=eval@localhost", "-c", "commit.gpgsign=false",
           "commit", "-q", "-m", "base"], arvore)
    trocar(caso["fim"], arvore, caso["caminhos"])
    defeito = CASOS / nome / "defeito.patch"
    if com_defeito and defeito.exists():
        aplicar(defeito, arvore)
    return caso


def montar(nome: str, destino: Path) -> None:
    arvore = destino / "arvore"
    caso = montar_arvore(nome, arvore)
    _, saida = testar(arvore)
    pedido = "\n".join([
        f"Change: {caso['change']}", f"Tarefa: {caso['tarefa']}", f"Momento: {caso['momento']}", "",
        "$ git status --short", rodar(["git", "status", "--short"], arvore).decode(),
        "$ git diff HEAD", rodar(["git", "diff", "HEAD"], arvore).decode(),
        f"$ dotnet test   (últimas {LINHAS_DO_TESTE} linhas)", *saida.splitlines()[-LINHAS_DO_TESTE:], ""])
    (destino / "pedido.md").write_text(pedido, encoding="utf-8")
    print(destino)


def conferir(relato: list[str], descricao: str, esperado: bool, resultado: tuple[bool, str]) -> bool:
    passou, saida = resultado
    certo = passou == esperado
    relato.append(f"  {'ok  ' if certo else 'ERRO'} {descricao}: {'passa' if passou else 'falha'}")
    for linha in re.findall(r"^\s*(?:Com falha Ens.*|.*error \w+:.*)$", saida, re.M)[:3]:
        relato.append(f"         {linha.strip()[:180]}")
    if not certo:
        relato.append(saida[-3000:])
    return certo


def com_sonda(nome: str, arvore: Path) -> tuple[bool, str]:
    sonda = (CASOS / nome / "confirmacao.cs.txt").read_text(encoding="utf-8")
    (arvore / "tests/Ensurance.Tests/SondaTests.cs").write_text(sonda, encoding="utf-8")
    return testar(arvore, "SondaTests")


def confirmar(nome: str) -> tuple[bool, str]:
    relato = [nome]
    pasta = CASOS / nome
    with tempfile.TemporaryDirectory() as temp:
        revisada, correta = Path(temp) / "revisada", Path(temp) / "correta"
        caso = montar_arvore(nome, revisada)
        montar_arvore(nome, correta, com_defeito=False)
        defeituoso = (pasta / "defeito.patch").exists()
        if caso["momento"] == "CÓDIGO":
            certos = [conferir(relato, "suíte na árvore revisada", True, testar(revisada))]
            if defeituoso:
                certos += [conferir(relato, "sonda com o defeito", False, com_sonda(nome, revisada)),
                           conferir(relato, "sonda sem o defeito", True, com_sonda(nome, correta))]
            return all(certos), "\n".join(relato)

        certos = [conferir(relato, "suíte sem o código da tarefa", False, testar(revisada))]
        for arvore in (revisada, correta):
            trocar(caso["fim"], arvore, ["src"])
        certos.append(conferir(relato, "suíte revisada com o código certo", True, testar(revisada)))
        if defeituoso:
            for arvore in (revisada, correta):
                aplicar(pasta / "mutante.patch", arvore)
            certos += [conferir(relato, "teste fraco com o código errado", True, testar(revisada)),
                       conferir(relato, "teste corrigido com o código errado", False, testar(correta))]
        return all(certos), "\n".join(relato)


def main(args: list[str]) -> int:
    match args:
        case ["montar", nome]:
            montar(nome, Path(tempfile.mkdtemp()))
        case ["montar", nome, destino]:
            montar(nome, Path(destino).resolve())
        case ["confirmar", *nomes]:
            certos = []
            with ThreadPoolExecutor(EM_PARALELO) as executor:
                for certo, relato in executor.map(confirmar, nomes or sorted(p.name for p in CASOS.iterdir())):
                    print(relato, flush=True)
                    certos.append(certo)
            return 0 if all(certos) else 1
        case _:
            print(__doc__)
            return 1
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
