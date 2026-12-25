import json
import os
import random
import re
import sys
import time
import urllib.request
from pathlib import Path

STATE_PATH = Path(os.environ.get("HAKIMI_STATE_PATH") or (Path(os.environ.get("LOCALAPPDATA", ".")) / "HakimiPet" / "state.json"))
TMP_PATH = STATE_PATH.with_suffix(".json.tmp")
PRO_URL = "http://127.0.0.1:17340/work-status"
PHASE_SWITCH_GAP_SECONDS = 5.0
SAME_PHASE_GAP_SECONDS = 16.0
STOP_MIN_GAP_SECONDS = 3.0


def load_prev_state() -> dict:
    try:
        if STATE_PATH.exists():
            data = json.loads(STATE_PATH.read_text(encoding="utf-8"))
            if isinstance(data, dict):
                return data
    except Exception:
        pass
    return {}


def extract_target_name(data: dict) -> str:
    """Pull a crisp short filename, query, or command name from hook payload."""
    args = data.get("tool_input") or data.get("arguments") or data.get("input") or data.get("args") or {}
    if isinstance(args, str):
        try:
            args = json.loads(args)
        except Exception:
            args = {}
    if not isinstance(args, dict):
        return ""

    for k in ("Path", "path", "file", "file_path", "ScriptPath"):
        val = args.get(k)
        if isinstance(val, str) and val.strip():
            name = Path(val.strip().strip('"')).name
            if name:
                return name[:28]

    for k in ("CommandLine", "command", "cmd"):
        val = args.get(k)
        if isinstance(val, str) and val.strip():
            first = val.strip().splitlines()[0].strip()
            # Grab concise command token(s)
            m = re.search(r"\b(git\s+\w+|npm\s+\w+|pnpm\s+\w+|python\s+\S+|csc\.exe|gradle\S*|adb\s+\w+|electron\S*)", first, re.I)
            if m:
                return m.group(1)[:28]
            tok = first.split()[0].strip('"&')
            return Path(tok).name[:24]

    for k in ("query", "pattern"):
        val = args.get(k)
        if isinstance(val, str) and val.strip():
            return val.strip()[:20]

    return ""


def classify_tool(tool_name: str, target: str):
    t = (tool_name or "").lower()
    if any(k in t for k in ("read_file", "read_slices", "quick_outline", "list_")):
        if target:
            return "read", [f"翻翻 {target} 看看嘛", f"正在读 {target}…", f"瞄一眼 {target}"]
        return "read", ["看文件中…", "翻翻代码…", "读一下…"]
    if any(k in t for k in ("search_web", "browser")):
        if target:
            return "web", [f"上网查查 {target}…", f"去搜搜 {target}"]
        return "web", ["上网查查…", "翻资料中…"]
    if any(k in t for k in ("batch_search", "ctx_search", "grep", "find")):
        if target:
            return "search", [f"{target} 藏哪儿了呢…", f"搜一下 {target}"]
        return "search", ["找找看…", "搜一下…"]
    if any(k in t for k in ("edit_file", "write_file", "apply_edits")):
        if target:
            return "edit", [f"{target} 得改改啦", f"正在写 {target}…", f"调一下 {target}"]
        return "edit", ["改代码中…", "写点东西…", "调一下…"]
    if any(k in t for k in ("run_command", "run_checks", "ctx_execute")):
        if target:
            return "exec", [f"跑一下 {target} 咯", f"执行 {target} 中…"]
        return "exec", ["跑命令中…", "验证一下…"]
    if "ask_question" in t:
        return "ask", ["等你选一下哦", "快来看看这里～"]
    if any(k in t for k in ("invoke_subagent", "run_workflow")):
        return "agent", ["叫帮手一起干活中…", "分头忙着呢 ♪"]
    if "gflow" in t:
        return "work", ["正在画画/出动画中…", "灵感蓄力中 ♪"]
    return "work", ["处理中…", "认真忙着呢…"]


def pick_stop_text(is_error: bool) -> str:
    if is_error:
        return random.choice(["哎呀好像出错了…", "这里卡壳啦，看看日志"])
    return random.choice(["搞定收工 ✓", "好啦 ✓", "弄完咯 ♪", "大功告成！"])


def push_to_pro(payload: dict) -> None:
    """Best-effort fast local push to HakimiPet Pro v4.0 (200ms timeout, never blocks)."""
    try:
        body = json.dumps(payload, ensure_ascii=False).encode("utf-8")
        req = urllib.request.Request(
            PRO_URL,
            data=body,
            headers={"Content-Type": "application/json"},
            method="POST",
        )
        with urllib.request.urlopen(req, timeout=0.2):
            pass
    except Exception:
        pass


def main():
    event = "pre_tool"
    args = sys.argv[1:]
    for i, a in enumerate(args):
        if a == "--event" and i + 1 < len(args):
            event = args[i + 1]

    data = {}
    tool_name = ""
    try:
        if not sys.stdin.isatty():
            raw = sys.stdin.read().strip()
            if raw:
                parsed = json.loads(raw)
                if isinstance(parsed, dict):
                    data = parsed
                    tool_name = str(
                        data.get("tool_name")
                        or data.get("toolName")
                        or data.get("tool")
                        or ""
                    )
    except Exception:
        pass

    now = time.time()
    prev = load_prev_state()
    last_bubble_ts = float(prev.get("last_bubble_ts", 0.0) or 0.0)
    prev_phase = str(prev.get("phase", "") or "")

    if event == "stop":
        busy = False
        is_error = bool(data.get("error") or data.get("is_error"))
        phase = "error" if is_error else "success"
        if now - last_bubble_ts >= STOP_MIN_GAP_SECONDS:
            text = pick_stop_text(is_error)
            last_bubble_ts = now
            silent = False
        else:
            text = ""
            silent = True
    else:
        busy = True
        target = extract_target_name(data)
        phase, phrases = classify_tool(tool_name, target)
        candidate = random.choice(phrases)
        min_gap = PHASE_SWITCH_GAP_SECONDS if (phase != prev_phase or phase == "ask" or target) else SAME_PHASE_GAP_SECONDS
        if now - last_bubble_ts >= min_gap:
            text = candidate
            last_bubble_ts = now
            silent = False
        else:
            text = ""
            silent = True

    payload = {
        "ts": now,
        "event": event,
        "phase": phase,
        "busy": busy,
        "silent": silent,
        "last_bubble_ts": last_bubble_ts,
        "text": text,
    }
    try:
        STATE_PATH.parent.mkdir(parents=True, exist_ok=True)
        TMP_PATH.write_text(json.dumps(payload, ensure_ascii=False), encoding="utf-8")
        os.replace(TMP_PATH, STATE_PATH)
    except Exception:
        pass

    # Push live event to HakimiPet Pro v4.0 if running
    push_to_pro(payload)


if __name__ == "__main__":
    try:
        main()
    except Exception:
        pass
    sys.exit(0)
