#!/usr/bin/env python3
"""Controle do ciclo TDD por tarefa do OpenSpec.

Fases:  livre -> (iniciar) -> vermelho -> (congelar) -> verde -> (refatorar) -> refatorar -> (verificar) -> livre

  vermelho   só arquivos de teste podem ser editados; congelar exige que os testes FALHEM.
  verde      testes congelados (hash SHA-256); só código de produção pode ser editado.
             refatorar confere os hashes e exige que os testes PASSEM.
  refatorar  testes continuam congelados; o código de produção é revisado contra as regras de código.
             verificar confere os hashes, roda os testes e, se passarem, marca a tarefa no tasks.md.

Arquivos do ciclo (.claude/ciclo, skills/ciclo, agents, settings*.json): só o usuário altera. O iniciar exige que
estejam sem mudanças no git e guarda os hashes; congelar, refatorar e verificar recusam se eles mudaram.

Comandos do agente:   status | iniciar <change> <tarefa> | congelar | refatorar | verificar | abortar
Comandos do usuário:  descongelar | concluir-sem-teste <motivo>   (bloqueados para o Claude pelo hook)
Hooks:                guarda (PreToolUse) | parada (Stop)
"""
from __future__ import annotations

import datetime as dt
import hashlib
import json
import os
import re
import subprocess
import sys
from pathlib import Path

DIR = Path(__file__).resolve().parent
RAIZ = DIR.parents[1]
CONFIG = DIR / "ciclo.json"
ESTADO = DIR / "estado.json"
HISTORICO = DIR / "historico.jsonl"
COMANDOS_DO_USUARIO = ("descongelar", "concluir-sem-teste")
# Fases em que os testes estão congelados.
FASES_CONGELADAS = ("verde", "refatorar")
# Regras e estado do ciclo: só o usuário altera (fora do Claude).
PROTEGIDOS_RE = r"\.claude/(ciclo/|settings(\.local)?\.json|skills/ciclo/|agents/)"
PROTEGIDO_MSG = ("as regras do ciclo (.claude/ciclo/, .claude/settings*.json, .claude/skills/ciclo/, .claude/agents/) "
                 "só podem ser alteradas pelo usuário; explique a mudança e peça para ele fazer.")
# Caminhos protegidos, conferidos pelo estado (git e hash), não pelo texto dos comandos.
CAMINHOS_PROTEGIDOS = (".claude/ciclo", ".claude/skills/ciclo", ".claude/agents",
                       ".claude/settings.json", ".claude/settings.local.json")
# Escritos pelo próprio ciclo.py: ficam fora da conferência.
ARQUIVOS_DO_CICLO = (".claude/ciclo/estado.json", ".claude/ciclo/historico.jsonl")
ESCRITA_RE = r">|\b(rm|mv|cp|tee|truncate|dd|install|ln|chmod)\b|sed\s+-i|open\(|write_text"
TAREFA_RE =r"^(\s*-\s*\[)( |x|X)(\]\s*{id}(?:[\s.:)]|$))"


# ---------------------------------------------------------------- utilidades
def carregar_config() -> dict:
    return json.loads(CONFIG.read_text(encoding="utf-8"))


def carregar_estado() -> dict:
    if ESTADO.exists():
        return json.loads(ESTADO.read_text(encoding="utf-8"))
    return {"fase": "livre"}


def salvar_estado(estado: dict) -> None:
    if estado.get("fase") == "livre":
        ESTADO.unlink(missing_ok=True)
    else:
        ESTADO.write_text(json.dumps(estado, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")


def registrar(evento: str, **dados) -> None:
    linha = {"quando": dt.datetime.now().isoformat(timespec="seconds"), "evento": evento, **dados}
    with HISTORICO.open("a", encoding="utf-8") as f:
        f.write(json.dumps(linha, ensure_ascii=False) + "\n")


def glob_para_regex(padrao: str) -> re.Pattern:
    """Glob estilo gitignore: ** casa qualquer profundidade, * não cruza '/'."""
    i, saida = 0, ""
    while i < len(padrao):
        if padrao.startswith("**/", i):
            saida, i = saida + "(?:.*/)?", i + 3
        elif padrao.startswith("**", i):
            saida, i = saida + ".*", i + 2
        elif padrao[i] == "*":
            saida, i = saida + "[^/]*", i + 1
        elif padrao[i] == "?":
            saida, i = saida + "[^/]", i + 1
        else:
            saida, i = saida + re.escape(padrao[i]), i + 1
    return re.compile(saida + r"\Z")


def casa(rel: str, padroes: list[str]) -> bool:
    return any(glob_para_regex(p).match(rel) for p in padroes)


def relativo(caminho: str) -> str | None:
    p = Path(caminho)
    p = (p if p.is_absolute() else Path.cwd() / p).resolve()
    try:
        return p.relative_to(RAIZ).as_posix()
    except ValueError:
        return None


def classificar(rel: str, cfg: dict) -> str:
    if casa(rel, cfg["ignorar"]):
        return "outro"
    if casa(rel, cfg["testes"]):
        return "teste"
    if casa(rel, cfg["producao"]):
        return "producao"
    return "outro"


def hashes_dos_testes(cfg: dict) -> dict[str, str]:
    resultado = {}
    for arq in sorted(RAIZ.rglob("*")):
        if not arq.is_file():
            continue
        rel = arq.relative_to(RAIZ).as_posix()
        if classificar(rel, cfg) == "teste":
            resultado[rel] = hashlib.sha256(arq.read_bytes()).hexdigest()
    return resultado


def conferivel(rel: str) -> bool:
    return rel not in ARQUIVOS_DO_CICLO and "__pycache__" not in rel


def hashes_protegidos() -> dict[str, str]:
    resultado = {}
    for caminho in CAMINHOS_PROTEGIDOS:
        alvo = RAIZ / caminho
        arquivos = [alvo] if alvo.is_file() else sorted(p for p in alvo.rglob("*") if p.is_file())
        for arq in arquivos:
            rel = arq.relative_to(RAIZ).as_posix()
            if conferivel(rel):
                resultado[rel] = hashlib.sha256(arq.read_bytes()).hexdigest()
    return resultado


def protegidos_sem_commit() -> list[str]:
    proc = subprocess.run(["git", "status", "--porcelain", "--untracked-files=all", "--", *CAMINHOS_PROTEGIDOS],
                          cwd=RAIZ, capture_output=True, text=True)
    if proc.returncode != 0:
        falhar(f"não consegui ler o git status: {proc.stderr.strip()}")
    linhas = [l for l in proc.stdout.splitlines() if l.strip()]
    return [l for l in linhas if conferivel(l[3:].strip().strip('"'))]


def exigir_protegidos_intactos(estado: dict) -> None:
    difs = diferencas(estado.get("protegidos", {}), hashes_protegidos())
    if difs:
        registrar("violacao-protegidos", tarefa=estado["tarefa"], diferencas=difs)
        falhar("arquivos do ciclo mudaram durante a tarefa:\n  " + "\n  ".join(difs) +
               "\nSó o usuário altera esses arquivos: desfaça a mudança ou peça ao usuário para abortar o ciclo, "
               "commitar a mudança dele e recomeçar.")


def rodar_testes(cfg: dict) -> int:
    cmd = cfg["comando_testes"]
    print(f"$ {cmd}", flush=True)
    proc = subprocess.run(cmd, shell=True, cwd=RAIZ)
    print(f"[ciclo] código de saída dos testes: {proc.returncode}", flush=True)
    return proc.returncode


def arquivo_tarefas(change: str) -> Path:
    return RAIZ / "openspec" / "changes" / change / "tasks.md"


def achar_tarefa(change: str, tarefa: str) -> tuple[Path, list[str], int]:
    caminho = arquivo_tarefas(change)
    if not caminho.exists():
        falhar(f"não existe {caminho.relative_to(RAIZ)}")
    linhas = caminho.read_text(encoding="utf-8").splitlines(keepends=True)
    regex = re.compile(TAREFA_RE.format(id=re.escape(tarefa)))
    achadas = [i for i, l in enumerate(linhas) if regex.match(l)]
    if len(achadas) != 1:
        falhar(f"tarefa '{tarefa}' encontrada {len(achadas)} vez(es) em {caminho.relative_to(RAIZ)}")
    return caminho, linhas, achadas[0]


def marcar_tarefa(change: str, tarefa: str) -> str:
    caminho, linhas, i = achar_tarefa(change, tarefa)
    regex = re.compile(TAREFA_RE.format(id=re.escape(tarefa)))
    linhas[i] = regex.sub(r"\1x\3", linhas[i], count=1)
    caminho.write_text("".join(linhas), encoding="utf-8")
    return linhas[i].strip()


def falhar(msg: str, codigo: int = 1) -> None:
    print(f"[ciclo] ERRO: {msg}", file=sys.stderr)
    sys.exit(codigo)


def exigir_fase(estado: dict, *fases: str) -> None:
    if estado["fase"] not in fases:
        falhar(f"fase atual é '{estado['fase']}', esperado: {' ou '.join(fases)}")


# ---------------------------------------------------------------- comandos
def cmd_status(_args: list[str]) -> None:
    estado = carregar_estado()
    print(json.dumps(estado, indent=2, ensure_ascii=False))


def cmd_iniciar(args: list[str]) -> None:
    if len(args) != 2:
        falhar("uso: iniciar <change> <tarefa>   ex.: iniciar add-core-ensure-api 1.2")
    estado = carregar_estado()
    exigir_fase(estado, "livre")
    change, tarefa = args
    _, linhas, i = achar_tarefa(change, tarefa)
    texto = linhas[i].strip()
    if re.match(r"-\s*\[[xX]\]", texto):
        falhar(f"tarefa já concluída: {texto}")
    pendentes = protegidos_sem_commit()
    if pendentes:
        falhar("arquivos do ciclo com mudanças sem commit:\n  " + "\n  ".join(pendentes) +
               "\nSó o usuário altera esses arquivos: peça a ele para commitar (ou desfazer) antes de iniciar.")
    salvar_estado({"fase": "vermelho", "change": change, "tarefa": tarefa, "descricao": texto,
                   "inicio": dt.datetime.now().isoformat(timespec="seconds"),
                   "protegidos": hashes_protegidos()})
    registrar("iniciar", change=change, tarefa=tarefa)
    print(f"[ciclo] VERMELHO: {texto}\nEscreva só os testes. Código de produção está bloqueado.")


def cmd_congelar(_args: list[str]) -> None:
    cfg, estado = carregar_config(), carregar_estado()
    exigir_fase(estado, "vermelho")
    exigir_protegidos_intactos(estado)
    hashes = hashes_dos_testes(cfg)
    if not hashes:
        falhar("nenhum arquivo de teste encontrado (veja 'testes' em ciclo.json)")
    if rodar_testes(cfg) == 0:
        falhar("os testes PASSARAM: no vermelho eles precisam falhar. "
               "Ou o teste não cobre o comportamento novo, ou ele já existe: reavalie com o usuário.")
    estado.update(fase="verde", hashes=hashes, congelado_em=dt.datetime.now().isoformat(timespec="seconds"))
    salvar_estado(estado)
    registrar("congelar", tarefa=estado["tarefa"], arquivos=len(hashes))
    print(f"[ciclo] VERDE: {len(hashes)} arquivo(s) de teste congelado(s). Agora escreva o código de produção.")


def diferencas(congelados: dict, atuais: dict) -> list[str]:
    difs = [f"removido: {a}" for a in congelados if a not in atuais]
    difs += [f"novo: {a}" for a in atuais if a not in congelados]
    difs += [f"alterado: {a}" for a in congelados if a in atuais and congelados[a] != atuais[a]]
    return difs


def exigir_testes_intactos(cfg: dict, estado: dict) -> None:
    difs = diferencas(estado["hashes"], hashes_dos_testes(cfg))
    if difs:
        registrar("violacao", tarefa=estado["tarefa"], diferencas=difs)
        falhar("testes congelados foram modificados:\n  " + "\n  ".join(difs) +
               "\nDesfaça as mudanças nos testes ou peça ao usuário para descongelar.")


def cmd_refatorar(_args: list[str]) -> None:
    cfg, estado = carregar_config(), carregar_estado()
    exigir_fase(estado, "verde")
    exigir_protegidos_intactos(estado)
    exigir_testes_intactos(cfg, estado)
    codigo = rodar_testes(cfg)
    if codigo != 0:
        registrar("refatorar-falhou", tarefa=estado["tarefa"], codigo=codigo)
        falhar("testes falhando: só se refatora com os testes passando. Corrija o código de produção.")
    estado.update(fase="refatorar", refatorar_em=dt.datetime.now().isoformat(timespec="seconds"))
    salvar_estado(estado)
    registrar("refatorar", tarefa=estado["tarefa"])
    print("[ciclo] REFATORAR: testes passando e congelados. Revise o código de produção contra as regras "
          "de código e rode 'ciclo.py verificar' ao terminar.")


def cmd_verificar(_args: list[str]) -> None:
    cfg, estado = carregar_config(), carregar_estado()
    exigir_fase(estado, "refatorar")
    exigir_protegidos_intactos(estado)
    exigir_testes_intactos(cfg, estado)
    codigo = rodar_testes(cfg)
    if codigo != 0:
        registrar("verificar-falhou", tarefa=estado["tarefa"], codigo=codigo)
        falhar("testes falhando: corrija o código de produção (não os testes) e verifique de novo.")
    linha = marcar_tarefa(estado["change"], estado["tarefa"])
    registrar("concluir", change=estado["change"], tarefa=estado["tarefa"])
    salvar_estado({"fase": "livre"})
    print(f"[ciclo] CONCLUÍDA: {linha}")


def cmd_abortar(_args: list[str]) -> None:
    estado = carregar_estado()
    exigir_fase(estado, "vermelho", *FASES_CONGELADAS)
    registrar("abortar", tarefa=estado["tarefa"], fase=estado["fase"])
    salvar_estado({"fase": "livre"})
    print("[ciclo] ciclo abortado; tarefa continua pendente.")


def cmd_descongelar(_args: list[str]) -> None:
    estado = carregar_estado()
    exigir_fase(estado, *FASES_CONGELADAS)
    estado["fase"] = "vermelho"
    estado.pop("hashes", None)
    salvar_estado(estado)
    registrar("descongelar", tarefa=estado["tarefa"])
    print("[ciclo] testes descongelados: de volta ao VERMELHO.")


def cmd_concluir_sem_teste(args: list[str]) -> None:
    if not args:
        falhar("uso: concluir-sem-teste <motivo>")
    estado = carregar_estado()
    exigir_fase(estado, "vermelho", *FASES_CONGELADAS)
    linha = marcar_tarefa(estado["change"], estado["tarefa"])
    registrar("concluir-sem-teste", tarefa=estado["tarefa"], motivo=" ".join(args))
    salvar_estado({"fase": "livre"})
    print(f"[ciclo] CONCLUÍDA SEM TESTE: {linha}")


# ---------------------------------------------------------------- hooks
def negar(motivo: str) -> None:
    print(json.dumps({"hookSpecificOutput": {"hookEventName": "PreToolUse",
                                             "permissionDecision": "deny",
                                             "permissionDecisionReason": f"[ciclo] {motivo}"}},
                     ensure_ascii=False))
    sys.exit(0)


def hook_guarda(_args: list[str]) -> None:
    entrada = json.load(sys.stdin)
    ferramenta = entrada.get("tool_name", "")
    params = entrada.get("tool_input", {}) or {}

    if ferramenta == "Bash":
        comando = params.get("command", "")
        if "ciclo.py" in comando and any(c in comando for c in COMANDOS_DO_USUARIO):
            negar("descongelar e concluir-sem-teste são decisões do usuário; peça a ele para rodar.")
        if re.search(r"estado\.json|historico\.jsonl", comando) and re.search(ESCRITA_RE, comando):
            negar("o estado do ciclo só muda pelo ciclo.py.")
        # Escritas via Bash nos arquivos protegidos são pegas pelo estado: git status no iniciar e hashes no
        # congelar, refatorar e verificar.
        return

    caminho = params.get("file_path") or params.get("notebook_path")
    if not caminho:
        return
    rel = relativo(caminho)
    if rel is None:
        return
    if re.search(PROTEGIDOS_RE, rel):
        negar(PROTEGIDO_MSG)

    cfg, estado = carregar_config(), carregar_estado()
    fase, tipo = estado["fase"], classificar(rel, cfg)

    if fase != "livre" and re.fullmatch(r"openspec/changes/[^/]+/tasks\.md", rel):
        negar("durante um ciclo a tarefa é marcada só pelo 'ciclo.py verificar'.")
    if fase == "vermelho" and tipo == "producao":
        negar(f"fase VERMELHO: escreva primeiro os testes. '{rel}' é código de produção. "
              "Quando os testes estiverem prontos e falhando, rode 'ciclo.py congelar'.")
    if fase in FASES_CONGELADAS and tipo == "teste":
        negar(f"fase {fase.upper()}: '{rel}' está congelado. Ajuste o código de produção. "
              "Se o teste estiver errado, explique ao usuário e peça para ele rodar 'ciclo.py descongelar'.")
    if fase == "livre" and tipo == "producao" and cfg.get("exigir_ciclo", True):
        negar(f"'{rel}' é código de produção e não há ciclo ativo. "
              "Comece com 'ciclo.py iniciar <change> <tarefa>' (skill /ciclo).")


def hook_parada(_args: list[str]) -> None:
    entrada = json.load(sys.stdin)
    estado = carregar_estado()
    if entrada.get("stop_hook_active"):
        return
    if estado["fase"] == "verde":
        print(f"[ciclo] a tarefa {estado['tarefa']} está na fase VERDE. Rode 'ciclo.py refatorar' "
              "antes de parar, ou explique ao usuário o que impede a conclusão.", file=sys.stderr)
        sys.exit(2)
    if estado["fase"] == "refatorar":
        print(f"[ciclo] a tarefa {estado['tarefa']} está na fase REFATORAR. Rode 'ciclo.py verificar' "
              "antes de parar, ou explique ao usuário o que impede a conclusão.", file=sys.stderr)
        sys.exit(2)


COMANDOS = {
    "status": cmd_status, "iniciar": cmd_iniciar, "congelar": cmd_congelar,
    "refatorar": cmd_refatorar, "verificar": cmd_verificar, "abortar": cmd_abortar,
    "descongelar": cmd_descongelar, "concluir-sem-teste": cmd_concluir_sem_teste,
    "guarda": hook_guarda, "parada": hook_parada,
}

if __name__ == "__main__":
    if len(sys.argv) < 2 or sys.argv[1] not in COMANDOS:
        print(__doc__)
        sys.exit(1)
    COMANDOS[sys.argv[1]](sys.argv[2:])
