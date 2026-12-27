"""BatchRunner phải ra log TRÙNG TỪNG BYTE với MatchRunner chạy lần lượt (cùng seed, reality 1.0).

    python Headless/tools/check_batch_runner.py --model <file .bin>
"""
import argparse, os, shutil, subprocess, sys, tempfile
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

sys.stdout.reconfigure(encoding="utf-8")
ap = argparse.ArgumentParser()
ap.add_argument("--model", required=True)
model = ap.parse_args().model
root = Path(__file__).resolve().parents[2]
old = root / "build/runner/RelWithDebInfo/MatchRunner.exe"
new = root / "build/batch/BatchRunner.exe"
play = ["--model-decides-jump", "1", "--expert-quick-spike", "0.5", "--expert-ground-after-set", "0",
        "--expert-air-strong", "1", "--ml-quick-spike", "0.5", "--expert-prob", "0.5"]
CASES = {"do_luat": ["--ml-quick-spike", "0.5"], "do_chuyen_gia": ["--ml-quick-spike", "0.5", "--left-expert", "1"],
         "tu_choi": play, "tu_choi_chuyen_gia": [*play, "--left-expert", "1", "--random-stats"],
         "easy_weak": ["--ml-quick-spike", "0.5"], "medium": ["--ml-quick-spike", "0.5", "--left-expert", "1"],
         "thay_medium": ["--expert-prob", "1", "--expert-style", "relaxed"], "trai_model": [*play, "--left-model", model]}
PROFILES = {"easy_weak": "easy_weak", "medium": "medium"}  # profile làm yếu bot có bộ random riêng
env = {k: v for k, v in os.environ.items() if not k.startswith("SPIKE_")} | {"SPIKE_MODEL_FILE": model}
tmp = Path(tempfile.mkdtemp())


def go(job):
    name, exe, extra, tag = job
    out = tmp / f"{name}_{tag}"
    subprocess.run([str(exe), "--out", str(out), "--matches", "7", "--max-frames", "9000", "--seed", "777", "--tag", "c",
                    *CASES[name], *extra], check=True, capture_output=True,
                   env=env | ({"SPIKE_BOT_PROFILE": PROFILES[name]} if name in PROFILES else {}))
    return {f.name: f.read_bytes() for f in out.glob("*.csv")}


jobs = [(n, *v) for n in CASES for v in ((old, [], "cu"), (new, ["--batch", "4", "--quantum", "1"], "q1"),
                                         (new, ["--batch", "3", "--quantum", "64"], "q64"))]
with ThreadPoolExecutor(3) as ex:
    res = dict(zip([(j[0], j[3]) for j in jobs], ex.map(go, jobs)))
shutil.rmtree(tmp, ignore_errors=True)
bad = 0
for n in CASES:
    for tag in ("q1", "q64"):
        same = sum(res[n, tag].get(k) == v for k, v in res[n, "cu"].items())
        ok = same == len(res[n, "cu"]) == len(res[n, tag]) == 7
        bad += not ok
        print(f"{n:20} {tag:4} {same}/7 tran trung tung byte {'OK' if ok else 'LECH'}")
sys.exit(bad)
