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


def pick_pre_tool_text(tool_name: str) -> str:
    t = (tool_name or "").lower()
    if any(k in t for k in ("read_file", "read_slices", "search", "list_", "outline")):
        return random.choice(["翻翻你的文件…", "在帮你查资料呢，别催～", "哼，这点资料小菜一碟"])
    if any(k in t for k in ("edit_file", "write_file", "apply_edits")):
        return random.choice(["在帮你改代码呢，等着！", "哼，看本小姐妙手改代码～", "别吵，正在认真敲字呢"])
    if any(k in t for k in ("run_command", "run_checks")):
        return random.choice(["跑一下命令看看…", "祈祷别报错吧笨蛋～", "启动终端啦，盯紧屏幕"])
    if "ask_question" in t:
        return random.choice(["喂！快选一个呀！", "在等你拍板呢，发什么呆～"])
    if any(k in t for k in ("gflow", "image", "browser")):
        return random.choice(["在帮你折腾素材呢 ✨", "马上好，耐心点嘛～"])
    return random.choice(["在认真干活呢，别打扰！", "交给我吧，哼～"])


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

    if event == "stop":
        text = random.choice(["搞定啦！快夸本小姐 ✨", "忙完咯，还不夸夸我？", "大功告成，哼哼～"])
    else:
        text = pick_pre_tool_text(tool_name)

    payload = {
        "ts": time.time(),
        "event": event,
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
