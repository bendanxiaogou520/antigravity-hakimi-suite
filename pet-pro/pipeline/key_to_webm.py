"""HakimiPet v4.0 green-screen to transparent VP9 WebM pipeline with green despill."""

from __future__ import annotations

import argparse
import os
import subprocess
import sys
import tempfile
from pathlib import Path

import cv2
import numpy as np
from PIL import Image
from scipy.ndimage import binary_erosion

DEFAULT_FFMPEG = "ffmpeg"
DEFAULT_FFPROBE = "ffprobe"

FFMPEG = os.environ.get("HAKIMI_FFMPEG") or DEFAULT_FFMPEG
FFPROBE = os.environ.get("HAKIMI_FFPROBE") or DEFAULT_FFPROBE


def probe_video(src: Path) -> tuple[int, int, float]:
    cmd = [
        FFPROBE, "-v", "error", "-select_streams", "v:0",
        "-show_entries", "stream=width,height,r_frame_rate",
        "-of", "csv=p=0", str(src),
    ]
    out = subprocess.check_output(cmd, text=True).strip().splitlines()[0]
    w_s, h_s, fps_s = out.split(",")
    num, den = fps_s.split("/") if "/" in fps_s else (fps_s, "1")
    return int(w_s), int(h_s), float(num) / float(den)


def rgb_to_hsv_np(frame: np.ndarray) -> tuple[np.ndarray, np.ndarray, np.ndarray]:
    r = frame[..., 0].astype(np.float32) / 255.0
    g = frame[..., 1].astype(np.float32) / 255.0
    b = frame[..., 2].astype(np.float32) / 255.0
    mx = np.maximum(np.maximum(r, g), b)
    mn = np.minimum(np.minimum(r, g), b)
    delta = mx - mn
    nz = delta > 1e-6
    safe_d = np.where(nz, delta, 1.0)
    hr = 60.0 * (((g - b) / safe_d) % 6.0)
    hg = 60.0 * (((b - r) / safe_d) + 2.0)
    hb = 60.0 * (((r - g) / safe_d) + 4.0)
    hue = np.where((mx == r) & nz, hr, np.where((mx == g) & nz, hg, np.where((mx == b) & nz, hb, 0.0)))
    sat = np.where(mx > 1e-6, delta / np.maximum(mx, 1e-6), 0.0)
    return hue, sat, mx


def key_and_despill(frame: np.ndarray) -> np.ndarray:
    """Return RGBA uint8 with crisp HSV chroma key + green edge despill."""
    hue, sat, val = rgb_to_hsv_np(frame)

    # Pure green chroma range (68..165 deg) - safe for Hakimi's blue/purple/gold/white palette
    lo, hi = 68.0, 165.0
    feather = 12.0
    in_hue = np.clip((hue - (lo - feather)) / feather, 0.0, 1.0) * np.clip(((hi + feather) - hue) / feather, 0.0, 1.0)
    in_sat = np.clip((sat - 0.14) / 0.14, 0.0, 1.0)
    in_val = np.clip((val - 0.14) / 0.12, 0.0, 1.0)

    # Also catch bright green-dominant spill pixels near silhouette
    r = frame[..., 0].astype(np.float32)
    g = frame[..., 1].astype(np.float32)
    b = frame[..., 2].astype(np.float32)
    g_excess = g - np.maximum(r, b)
    green_prob = np.maximum(in_hue * in_sat * in_val, np.clip((g_excess - 26.0) / 36.0, 0.0, 1.0) * in_hue)

    alpha = np.clip(1.0 - green_prob, 0.0, 1.0)
    # Remove tiny 1px dark/green halo via subtle erosion on soft edge only
    solid = alpha > 0.85
    eroded = binary_erosion(solid, iterations=1)
    edge_band = solid & (~eroded)
    alpha = np.where(edge_band & (g_excess > 8.0), alpha * 0.45, alpha)
    alpha = np.where(alpha < 0.05, 0.0, alpha)

    # Despill: clamp green channel on foreground & fringe pixels so zero green rim survives
    rb_max = np.maximum(r, b)
    rb_avg = 0.5 * (r + b)
    spill = np.maximum(0.0, g - rb_max)
    # Suppress green excess wherever pixel is near green hue or edge
    despill_strength = np.where((hue >= 60.0) & (hue <= 175.0), 1.0, 0.5)
    g_clean = np.where(spill > 0.0, np.minimum(g, rb_max + (1.0 - despill_strength) * spill), g)
    # On semi-transparent fringe, pull green slightly toward avg(r,b)
    fringe = (alpha > 0.0) & (alpha < 0.98)
    g_clean = np.where(fringe & (g_clean > rb_avg), rb_avg + 0.2 * (g_clean - rb_avg), g_clean)

    rgba = np.empty((frame.shape[0], frame.shape[1], 4), dtype=np.uint8)
    rgba[..., 0] = np.clip(r, 0, 255).astype(np.uint8)
    rgba[..., 1] = np.clip(g_clean, 0, 255).astype(np.uint8)
    rgba[..., 2] = np.clip(b, 0, 255).astype(np.uint8)
    rgba[..., 3] = np.clip(alpha * 255.0, 0, 255).astype(np.uint8)
    # Zero RGB on fully transparent pixels for better VP9 compression
    zero_mask = rgba[..., 3] == 0
    rgba[zero_mask, :3] = 0
    return rgba


def convert_mp4_to_webm(src: Path, dst: Path, out_w: int = 640, out_h: int = 360, crf: int = 32, preview_sheet: Path | None = None) -> dict:
    cap = cv2.VideoCapture(str(src))
    if not cap.isOpened():
        raise RuntimeError(f"Failed to open video: {src}")
    fps = cap.get(cv2.CAP_PROP_FPS) or 24.0
    dst.parent.mkdir(parents=True, exist_ok=True)

    captured: list[Image.Image] = []
    alpha_ratios: list[float] = []
    idx = 0

    with tempfile.TemporaryDirectory(prefix="hakimi_key_") as tmp_dir:
        tmp_path = Path(tmp_dir)
        while True:
            ok, bgr = cap.read()
            if not ok:
                break
            rgb = cv2.cvtColor(bgr, cv2.COLOR_BGR2RGB)
            rgba = key_and_despill(rgb)
            alpha_ratios.append(float((rgba[..., 3] > 20).mean()))
            im = Image.fromarray(rgba, "RGBA").resize((out_w, out_h), Image.Resampling.LANCZOS)
            im.save(tmp_path / f"f_{idx:05d}.png", "PNG", compress_level=1)
            if preview_sheet is not None and idx in (0, 24, 48, 72, 96, 120, 143):
                captured.append(im.copy())
            idx += 1
        cap.release()

        if idx == 0:
            raise RuntimeError(f"No frames decoded from {src}")

        cmd = [
            FFMPEG, "-y", "-hide_banner", "-loglevel", "error",
            "-framerate", f"{fps:.3f}",
            "-i", str(tmp_path / "f_%05d.png"),
            "-c:v", "libvpx-vp9", "-pix_fmt", "yuva420p",
            "-crf", str(crf), "-b:v", "0", "-auto-alt-ref", "0",
            "-row-mt", "1", "-deadline", "good", "-cpu-used", "3",
            str(dst),
        ]
        r = subprocess.run(cmd, stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True)
        if r.returncode != 0:
            raise RuntimeError(f"ffmpeg failed rc={r.returncode}: {r.stderr.strip()}")

    if preview_sheet is not None and captured:
        cols = min(4, len(captured))
        rows = (len(captured) + cols - 1) // cols
        tw, th = 360, 260
        sheet = Image.new("RGB", (cols * tw, rows * th), (242, 242, 247))
        for i, im in enumerate(captured):
            r_idx, c_idx = divmod(i, cols)
            # Crop center 400x360 around character for crisp inspection
            cx0 = max(0, (out_w - 400) // 2)
            cropped = im.crop((cx0, 0, cx0 + 400, out_h)).resize((tw, th), Image.Resampling.LANCZOS)
            bg_col = (242, 242, 247) if (i % 2 == 0) else (28, 28, 30)
            tile = Image.new("RGBA", (tw, th), (*bg_col, 255))
            tile.alpha_composite(cropped)
            sheet.paste(tile.convert("RGB"), (c_idx * tw, r_idx * th))
        preview_sheet.parent.mkdir(parents=True, exist_ok=True)
        sheet.save(preview_sheet, "PNG")

    return {
        "frames": idx,
        "size_kb": round(dst.stat().st_size / 1024, 1),
        "fg_pct": round(100.0 * (sum(alpha_ratios) / max(1, len(alpha_ratios))), 2),
    }


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("src", type=Path)
    ap.add_argument("dst", type=Path)
    ap.add_argument("--sheet", type=Path, default=None)
    ap.add_argument("--crf", type=int, default=32)
    args = ap.parse_args()
    info = convert_mp4_to_webm(args.src, args.dst, crf=args.crf, preview_sheet=args.sheet)
    print(f"OK {args.src.name} -> {args.dst.name}: {info}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
