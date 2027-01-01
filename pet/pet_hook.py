import json
import os
import random
import re
import socket
import sys
import time
from pathlib import Path

STATE_PATH = Path(__file__).resolve().parent / "state.json"
LOCK_PATH = STATE_PATH.parent / "state.lock"
PRO_COOLDOWN_PATH = STATE_PATH.parent / ".pro_offline_ts"
PRO_HOST = "127.0.0.1"
PRO_PORT = 17340
PRO_OFFLINE_COOLDOWN_SEC = 30.0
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
    """Ultra-fast raw socket HTTP POST to HakimiPet Pro v4.0 with offline cooldown."""
    now = time.time()
    try:
        if PRO_COOLDOWN_PATH.exists():
            ts = float(PRO_COOLDOWN_PATH.read_text(encoding="utf-8").strip() or "0")
            if now - ts < PRO_OFFLINE_COOLDOWN_SEC:
                return
    except Exception:
        pass

    try:
        body = json.dumps(payload, ensure_ascii=False).encode("utf-8")
        req = (
            b"POST /work-status HTTP/1.1\r\n"
            b"Host: 127.0.0.1:17340\r\n"
            b"Content-Type: application/json\r\n"
            + f"Content-Length: {len(body)}\r\n".encode("ascii")
            + b"Connection: close\r\n\r\n"
            + body
        )
        with socket.create_connection((PRO_HOST, PRO_PORT), timeout=0.04) as sock:
            sock.settimeout(0.04)
            sock.sendall(req)
            try:
                sock.shutdown(socket.SHUT_WR)
                sock.recv(128)
            except Exception:
                pass
        try:
            PRO_COOLDOWN_PATH.unlink(missing_ok=True)
        except OSError:
            pass
    except Exception:
        tmp_cd = PRO_COOLDOWN_PATH.parent / f".pro_offline_ts.{os.getpid()}.{random.randint(1000, 9999)}.tmp"
        try:
            tmp_cd.write_text(str(now), encoding="utf-8")
            os.replace(tmp_cd, PRO_COOLDOWN_PATH)
        except Exception:
            try:
                tmp_cd.unlink(missing_ok=True)
            except OSError:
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
            raw = sys.stdin.read(65536).strip()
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
    STATE_PATH.parent.mkdir(parents=True, exist_ok=True)

    # Short file lock around read-modify-write so parallel hooks never race
    lock_fh = None
    locked = False
    try:
        import msvcrt
        lock_fh = open(LOCK_PATH, "a+b")
        for _ in range(6):
            try:
                lock_fh.seek(0)
                msvcrt.locking(lock_fh.fileno(), msvcrt.LK_NBLCK, 1)
                locked = True
                break
            except OSError:
                time.sleep(0.01)
    except Exception:
        pass

    prev = {}
    silent = True
    payload = None
    try:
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
        tmp_path = STATE_PATH.parent / f"state.json.{os.getpid()}.{random.randint(100000, 999999)}.tmp"
        try:
            tmp_path.write_text(json.dumps(payload, ensure_ascii=False), encoding="utf-8")
            for attempt in range(4):
                try:
                    os.replace(tmp_path, STATE_PATH)
                    break
                except OSError:
                    if attempt == 3:
                        raise
                    time.sleep(0.015 * (attempt + 1))
        except Exception:
            pass
        finally:
            try:
                tmp_path.unlink(missing_ok=True)
            except OSError:
                pass
    finally:
        if lock_fh is not None:
            if locked:
                try:
                    import msvcrt
                    lock_fh.seek(0)
                    msvcrt.locking(lock_fh.fileno(), msvcrt.LK_UNLCK, 1)
                except Exception:
                    pass
            try:
                lock_fh.close()
            except Exception:
                pass

    # Push live event to HakimiPet Pro v4.0 (skip redundant silent ticks within 2s)
    if payload is not None:
        prev_ts = float(prev.get("ts", 0.0) or 0.0)
        if (not silent) or (event == "stop") or (now - prev_ts >= 2.0):
            push_to_pro(payload)


if __name__ == "__main__":
    try:
        main()
    except Exception:
        pass
    sys.exit(0)
