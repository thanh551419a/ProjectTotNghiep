#!/usr/bin/env python3
"""Validate draft/release contracts. Requires jsonschema; no network or game edits."""
import argparse, json, hashlib, re, sys
from pathlib import Path
from jsonschema import Draft202012Validator
SCHEMAS=Path(__file__).resolve().parents[1]/'assets'/'schemas'
def load(p): return json.loads(p.read_text(encoding='utf-8'))
def checked(p, name):
    data=load(p); Draft202012Validator(load(SCHEMAS/(name+'.schema.json'))).validate(data); return data
def require(ok,msg):
    if not ok: raise ValueError(msg)
def aliases(x):
    if isinstance(x,str):
        m=re.fullmatch(r'\{([a-z][a-z0-9._-]*)\}',x)
        if m: yield m.group(1)
    elif isinstance(x,list):
        for v in x: yield from aliases(v)
    elif isinstance(x,dict):
        for v in x.values(): yield from aliases(v)
def check_tokens(t):
    nodes=t['tokens']; done=set()
    def visit(k,trail):
        require(k in nodes,f'Unknown token {k}'); require(k not in trail,f'Token cycle: {trail+[k]}')
        if k in done:return
        for v in aliases(nodes[k]['value']):visit(v,trail+[k])
        done.add(k)
    for k in nodes:visit(k,[])
def unique(ids,label):
    require(len(ids)==len(set(ids)),f'Duplicate {label}')
def check_state(p):
    s=checked(p,'design-state'); unique([d['question_id'] for d in s['decisions']],'decision question ID'); unique([g['gate'] for g in s['gates']],'gate ID')
    require({g['gate'] for g in s['gates']}=={f'G{i}' for i in range(6)},'Missing gate')
    if s['pending_question']:require(s['pending_question']['id'] not in {d['question_id'] for d in s['decisions']},'Already answered question pending')
    for g in s['gates']:
        if g['status']=='approved':
            require(g['version']==s['version'] and bool(g['evidence']),f'Invalid gate evidence/version {g["gate"]}')
            if g['gate'] in ('G1','G2','G5'):require(bool(g['statement'] and g['timestamp']),f'Missing user approval {g["gate"]}')
    return s
def evidence(root,paths):
    for x in paths:
        p=(root/x).resolve(); require(p.is_relative_to(root.resolve()) and p.is_file(),f'Missing or unsafe evidence {x}')
def manifest(root):
    files=sorted(p for p in root.rglob('*') if p.is_file() and p.relative_to(root).as_posix()!='manifest.sha256')
    require(not any(p.is_symlink() for p in root.rglob('*')),'Symlinks not allowed in release')
    return ''.join(f'{hashlib.sha256(p.read_bytes()).hexdigest()}  {p.relative_to(root).as_posix()}\n' for p in files)
def check_release(root, draft=False, freeze=False):
    require(root.is_dir(),'Release directory missing')
    for p in ['README.md','art-direction.md','web/README.md']:
        require((root/p).is_file(),f'Missing {p}')
    require((root/'assets').is_dir(),'Missing assets directory'); require(any(p.is_file() for p in (root/'web').rglob('*') if p.name!='README.md'),'No web source')
    t=checked(root/'design-tokens.json','design-tokens'); check_tokens(t); v=t['version']
    c=checked(root/'component-map.json','component-map'); s=checked(root/'screen-map.json','screen-map'); f=checked(root/'figma.json','figma')
    require(all(x['version']==v for x in (c,s,f)),'Version mismatch'); require(f['status']=='verified' and bool(f['readback_evidence']) and f['url'].startswith('https://') and 'figma.com/' in f['url'],'Figma not verified'); evidence(root,f['readback_evidence'])
    cs=c['components']; ss=s['screens']; require(cs and ss,'Empty components or screens'); unique([x['id'] for x in cs],'component ID'); unique([x['id'] for x in ss],'screen ID'); ids={x['id'] for x in cs}
    for x in cs:
        require(x['figma_node_id'] and x['web_component'],f'Missing native/web refs: {x["id"]}'); require('normal' in x['states'],f'Missing normal state: {x["id"]}')
        require(set(x['token_ids']+[k for ks in x['states'].values() for k in ks])<=t['tokens'].keys(),f'Unknown token: {x["id"]}'); evidence(root,x['assets'])
    instances=[]
    for x in ss:
        require(x['figma_node_id'] and x['target_viewports'],f'Missing Figma screen or targets: {x["id"]}'); evidence(root,x['background_assets'])
        for i in x['instances']:
            instances.append(i['id']); require(i['component_id'] in ids,f'Unknown component: {i["id"]}')
            require(i['mapping_status']!='verified' or (i['game_object_path'] and i['callbacks'] is not None and i['bindings'] is not None),f'Unsubstantiated verified mapping: {i["id"]}')
            require(all(0<=n<=1 for k in ['anchor_min','anchor_max','pivot'] for n in i['layout'][k]),f'Invalid normalized anchor/pivot: {i["id"]}')
    unique(instances,'instance ID'); require(instances,'No mapped instances')
    approvals=checked(root/'approval.json','approval'); unique([g['gate'] for g in approvals],'approval gate')
    for key in (['G1','G2','G4'] if draft else ['G1','G2','G4','G5']):
        g=next((x for x in approvals if x['gate']==key),None); require(g and g['status']=='approved' and g['version']==v and g['evidence'],f'Missing current {key} approval/evidence'); evidence(root,g['evidence'])
        if key!='G4':require(g['statement'] and g['timestamp'],f'Missing explicit statement {key}')
    if freeze:
        p=root/'manifest.sha256'; require(not p.exists(),'Manifest already exists; never overwrite frozen release'); p.write_text(manifest(root),encoding='utf-8')
    elif not draft:
        p=root/'manifest.sha256'; require(p.is_file() and p.read_text(encoding='utf-8')==manifest(root),'Missing or invalid manifest')
def main():
    p=argparse.ArgumentParser(); g=p.add_mutually_exclusive_group(required=True);g.add_argument('--state',type=Path);g.add_argument('--tokens',type=Path);g.add_argument('--release',type=Path);p.add_argument('--candidate',action='store_true');p.add_argument('--freeze',action='store_true');a=p.parse_args()
    try:
        require(not(a.candidate and a.freeze),'Cannot freeze an unapproved candidate')
        if a.state:check_state(a.state)
        elif a.tokens:check_tokens(checked(a.tokens,'design-tokens'))
        else:check_release(a.release,a.candidate,a.freeze)
        print('PASS: structural checks only; external and semantic evidence requires review.')
    except Exception as e:print(f'FAIL: {e}',file=sys.stderr);return 1
    return 0
if __name__=='__main__':sys.exit(main())
