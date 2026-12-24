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
THROTTLE_SECONDS = 28.0
STOP_MIN_GAP_SECONDS = 12.0


def load_prev_state() -> dict:
    try:
        if STATE_PATH.exists():
            data = json.loads(STATE_PATH.read_text(encoding="utf-8"))
            if isinstance(data, dict):
                return data
    except Exception:
        pass
    return {}


def pick_pre_tool_text(tool_name: str) -> str:
    # 75% minimal comic symbols, 25% relaxed natural short words (zero AI tsundere tropes)
    if random.random() < 0.75:
        t = (tool_name or "").lower()
        if any(k in t for k in ("read_file", "read_slices", "search", "list_", "outline")):
            return random.choice(["…", "· · ·", "…"])
        if any(k in t for k in ("run_command", "run_checks")):
            return random.choice(["!", "…", "!"])
        if "ask_question" in t:
            return "?"
        if any(k in t for k in ("edit_file", "write_file", "apply_edits")):
            return random.choice(["♪", "…"])
        return random.choice(["…", "· · ·"])

    t = (tool_name or "").lower()
    if any(k in t for k in ("read_file", "read_slices", "search", "list_", "outline")):
        return random.choice(["看下这个", "找找看", "翻一翻"])
    if any(k in t for k in ("edit_file", "write_file", "apply_edits")):
        return random.choice(["改点东西", "写着呢", "调一下"])
    if any(k in t for k in ("run_command", "run_checks")):
        return random.choice(["在跑了", "试一下", "跑个命令"])
    if "ask_question" in t:
        return random.choice(["等你选", "看下这里"])
    return random.choice(["忙着呢", "处理中"])


def pick_stop_text() -> str:
    if random.random() < 0.35:
        return "♪"
    return random.choice(["好啦", "弄完了", "搞定", "收工"])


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

    if event == "stop":
        busy = False
        if now - last_bubble_ts >= STOP_MIN_GAP_SECONDS:
            text = pick_stop_text()
            last_bubble_ts = now
            silent = False
        else:
            text = ""
            silent = True
    else:
        busy = True
        if now - last_bubble_ts >= THROTTLE_SECONDS:
            text = pick_pre_tool_text(tool_name)
            last_bubble_ts = now
            silent = False
        else:
            text = ""
            silent = True

    payload = {
        "ts": now,
        "event": event,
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
