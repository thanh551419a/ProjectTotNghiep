"""Đổi một log CSV schema v3 (DatasetLogger: game hoặc MatchRunner) thành file JSON đầu vào của ReplayRunner.

Dùng để kiểm chứng ReplayRunner bằng vòng kín: CSV gốc -> JSON -> ReplayRunner -> CSV mới, rồi so hai
CSV. Cùng seed, cùng chỉ số, cùng cấu hình slow-mo thì hai file phải giống hệt nhau.

    python Headless/tools/replay_from_csv.py <log.csv> <ra.json> --seed 777 [--keep-slowmo 0|1]

Chỉ dùng thư viện chuẩn. Ý định lấy ở các cột p_input_move/p_input_intent (sân trái) và
o_input_move/o_input_intent (sân phải); MoveX ghi nguyên giá trị nên mô phỏng lại chính xác tuyệt đối.
"""

from __future__ import annotations

import argparse
import csv
import json
import sys

# Đúng thứ tự enum FinalIntent (Source/Gameplay/FinalIntent.h).
INTENT_NAMES = [
    "None",
    "Jump",
    "Spike",
    "Feint",
    "Block",
    "Bump",
    "Slide",
    "Set",
    "Serve",
    "SpikeLight",
    "SpikeMedium",
    "SpikeStrong",
    "PrepareAttackServe",
    "LaunchAttackServe",
]


def side(move_text: str, intent_text: str) -> dict:
    move_x = float(move_text)
    intent = int(intent_text)
    if not 0 <= intent < len(INTENT_NAMES):
        raise ValueError(f"intent ngoai enum FinalIntent: {intent}")
    move = "Left" if move_x < 0 else "Right" if move_x > 0 else "None"
    return {"Action": INTENT_NAMES[intent], "Move": move, "MoveX": move_x}


def convert(rows: list[dict], seed: int, keep_slowmo: bool) -> dict:
    if not rows:
        raise ValueError("file CSV khong co dong du lieu")
    first = rows[0]
    stats = {}
    if "p_atk" in first:
        stats = {
            "player": [float(first[k]) for k in ("p_atk", "p_def", "p_spd", "p_jump")],
            "bot": [float(first[k]) for k in ("o_atk", "o_def", "o_spd", "o_jump")],
        }
    frames = []
    for r in rows:
        frame = {"Frame": int(r["frame"])}
        p = side(r["p_input_move"], r["p_input_intent"])
        o = side(r["o_input_move"], r["o_input_intent"])
        # Chỉ ghi bên có bấm gì: file nhỏ hơn, và kiểm luôn quy ước "vắng mặt = None".
        if p["Action"] != "None" or p["MoveX"] != 0.0:
            frame["Player"] = p
        if o["Action"] != "None" or o["MoveX"] != 0.0:
            frame["Bot"] = o
        frames.append(frame)
    out = {
        "version": 1,
        "match_id": first["match_id"],
        "seed": seed,
        "keep_slowmo": keep_slowmo,
        "player_id": first["p_player_id"],
        "opponent_id": first["o_player_id"],
        "frames": frames,
    }
    if stats:
        out["stats"] = stats
    return out


def main(argv: list[str] | None = None) -> int:
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("csv")
    ap.add_argument("out")
    ap.add_argument("--seed", type=int, required=True, help="seed cua tran luc ghi (MatchRunner: seed + chi so tran)")
    ap.add_argument("--keep-slowmo", type=int, default=0, help="1 neu log ghi khi giu slow-mo (game); MatchRunner = 0")
    args = ap.parse_args(argv)
    with open(args.csv, newline="", encoding="utf-8") as f:
        rows = list(csv.DictReader(f))
    data = convert(rows, args.seed, bool(args.keep_slowmo))
    with open(args.out, "w", encoding="utf-8") as f:
        json.dump(data, f, separators=(",", ":"))
    print(f"{len(data['frames'])} frame -> {args.out}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
