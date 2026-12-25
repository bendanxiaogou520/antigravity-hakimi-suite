"""Zero-token Antigravity lifecycle hook bridge for Hakimi Desktop Pet."""

import json
import os
import random
import sys
import time
from pathlib import Path

BASE_DIR = Path(__file__).resolve().parent
STATE_PATH = BASE_DIR / "state.json"
TMP_PATH = BASE_DIR / "state.json.tmp"
PHASE_SWITCH_GAP_SECONDS = 8.0
SAME_PHASE_GAP_SECONDS = 22.0
STOP_MIN_GAP_SECONDS = 4.0


def load_prev_state() -> dict:
    try:
        if STATE_PATH.exists():
            data = json.loads(STATE_PATH.read_text(encoding="utf-8"))
            if isinstance(data, dict):
                return data
    except Exception:
        pass
    return {}


def classify_tool(tool_name: str):
    t = (tool_name or "").lower()
    if any(k in t for k in ("read_file", "read_slices", "quick_outline", "list_")):
        return "read", ["看文件中…", "翻翻代码…", "读一下…"]
    if any(k in t for k in ("search_web", "browser")):
        return "web", ["上网查查…", "翻资料中…"]
    if any(k in t for k in ("batch_search", "ctx_search", "grep", "find")):
        return "search", ["找找看…", "搜一下…"]
    if any(k in t for k in ("edit_file", "write_file", "apply_edits")):
        return "edit", ["改代码中…", "写点东西…", "调一下…"]
    if any(k in t for k in ("run_command", "run_checks", "ctx_execute")):
        return "exec", ["跑命令中…", "验证一下…"]
    if "ask_question" in t:
        return "ask", ["等你选哦", "看下这里"]
    if any(k in t for k in ("invoke_subagent", "run_workflow")):
        return "agent", ["叫帮手中…", "分头忙着…"]
    return "work", ["处理中…", "忙着呢…"]


def pick_pre_tool(tool_name: str):
    phase, phrases = classify_tool(tool_name)
    if phase != "ask" and random.random() < 0.20:
        cue_map = {
            "read": "…",
            "search": "· · ·",
            "edit": "♪",
            "exec": "!",
            "web": "…",
            "agent": "♪",
            "work": "…",
        }
        return phase, cue_map.get(phase, "…")
    return phase, random.choice(phrases)


def pick_stop_text() -> str:
    return random.choice(["搞定 ✓", "好啦 ✓", "弄完了", "收工 ♪"])


def main():
    event = "pre_tool"
    args = sys.argv[1:]
    for i, a in enumerate(args):
        if a == "--event" and i + 1 < len(args):
            event = args[i + 1]

    tool_name = ""
    try:
        if not sys.stdin.isatty():
            raw = sys.stdin.read().strip()
            if raw:
                data = json.loads(raw)
                if isinstance(data, dict):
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
        phase = "idle"
        if now - last_bubble_ts >= STOP_MIN_GAP_SECONDS:
            text = pick_stop_text()
            last_bubble_ts = now
            silent = False
        else:
            text = ""
            silent = True
    else:
        busy = True
        phase, candidate = pick_pre_tool(tool_name)
        min_gap = PHASE_SWITCH_GAP_SECONDS if (phase != prev_phase or phase == "ask") else SAME_PHASE_GAP_SECONDS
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
        BASE_DIR.mkdir(parents=True, exist_ok=True)
        TMP_PATH.write_text(json.dumps(payload, ensure_ascii=False), encoding="utf-8")
        os.replace(TMP_PATH, STATE_PATH)
    except Exception:
        pass


if __name__ == "__main__":
    try:
        main()
    except Exception:
        pass
    sys.exit(0)
