"""Chạy lại các trận MongoDB bằng SyncReplay và chỉ giữ phần khớp với log thật.

    python Headless/tools/sync_replay.py --in <thư mục json> --out <thư mục csv> [--assist 0|1]

Cổng chất lượng: xét từng pha bóng, gặp pha đầu tiên lệch (hành động ghi trong log không xảy ra được trong
mô phỏng, hoặc quá 5% frame lệch) thì cắt trận tại hết pha trước đó. Json là định dạng của replay_from_csv.py.
"""
import argparse, csv, json, re, subprocess, sys, tempfile, time
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

sys.stdout.reconfigure(encoding="utf-8")
ap = argparse.ArgumentParser()
ap.add_argument("--in", dest="src", required=True)
ap.add_argument("--out", default="")
ap.add_argument("--assist", default="1")
ap.add_argument("--beam", default="24")
ap.add_argument("--workers", type=int, default=4)
ap.add_argument("--guard", default="0", help="0 dò vỡ thể lực, 1 có rút thăm là vỡ luôn, 2 không bao giờ vỡ")
ap.add_argument("--wait", default="", help="cố định số frame chờ sau mỗi điểm (30..60), bỏ trống = dò")
ap.add_argument("--time", default="45", help="số giây dò tối đa cho mỗi trận")
args = ap.parse_args()
P = sorted(Path(args.src).glob("*.json"))
exe = str(Path(__file__).resolve().parents[2] / "build" / "SyncReplay.exe")
assist, beam, out = args.assist, args.beam, args.out
base = ["--reality", "2", "--assist", assist, "--guard", args.guard]
if args.wait:
    base += ["--wlo", args.wait, "--whi", args.wait]
TMP = tempfile.mkdtemp()


def one(n):
    f=P[n]; d=json.load(open(f,encoding='utf8')); dp=str(Path(TMP)/f'{n}.csv')
    o=subprocess.run([exe,'--in',str(f),*base,'--beam',beam,'--time',args.time,'--dump',dp],capture_output=True,text=True).stdout
    M=[(int(a),float(c)) for a,c in re.findall(r'^  F(\d+) c(\S+)',o,re.M)]; ch=re.search(r'^ch=(.*)$',o,re.M)[1].strip(',')
    R=[list(map(float,x)) for x in csv.reader(open(dp)) if len(x)==12]; ends=[int(b[0]) for a,b in zip(R,R[1:]) if b[7]+b[8]>a[7]+a[8]]; last=len(R)
    cut=0;prev=0;pts=0
    for e in ends+([last] if not ends or last>ends[-1] else []):
        q=[c for t,c in M if prev<t<=e]
        if any(c>=6 for c in q) or len(q)>max(8,.05*(e-prev)): break
        cut=e;prev=e;pts+= e in ends
    k=int(R[cut-1][7]),int(R[cut-1][8]) if cut else 0
    full=cut==last; fin=(int(R[-1][7]),int(R[-1][8]))
    if out and cut:
        w=Path(out); w.mkdir(parents=True,exist_ok=True)
        g=subprocess.run([exe,'--in',str(f),*base,'--force',ch,'--cut',str(cut),'--log',str(w)],capture_output=True,text=True).stdout
    return dict(n=n,id=f.stem,that=d['recorded_score'],mo_phong=fin,tong=last,giu=cut,pha=pts,het=full,lech=len(M),lech_giu=sum(t<=cut for t,_ in M))


if __name__=='__main__':
    t=time.time()
    with ThreadPoolExecutor(args.workers) as ex: R=list(ex.map(one,range(len(P))))
    for r in R: print(r['n'],'that',r['that'],'mo phong',r['mo_phong'],f"giu {r['giu']}/{r['tong']} pha {r['pha']} lech {r['lech_giu']}",'HET' if r['het'] else 'cat')
    print('tong giu',sum(r['giu'] for r in R),'/',sum(r['tong'] for r in R),'pha',sum(r['pha'] for r in R),round(time.time()-t),'s')
