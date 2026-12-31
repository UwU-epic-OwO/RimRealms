"""Audit opening movement and action timing in the four-fighter dragon smoke runs."""
import csv
from pathlib import Path
import re
from statistics import median
root=Path(__file__).parent / "Profile"
out=root/"CombatAudit"
out.mkdir(exist_ok=True)
all_rows=[]
for mode,profiles in [('Defend',['Auto','AutoB']),('Pursuit',['Pursue']),('Order',['Order','OrderB']),('Live',['Real'])]:
    fights=[]
    for profile in profiles:
        path=root/'Frontier'/('V3'+profile)
        log=(path/'frontier.txt').read_text()
        assert log.strip().endswith('PASS'), profile
        motion=re.findall(r'Motion overlap=(\d+) turned=(\d+) primary=(\d+) lunge=(\d+)',log)
        opening=re.findall(r'Opening (.+?) move=([0-9/]+) contact=([0-9/]+)',log)
        with (path/'duels.csv').open() as f:
            data=list(csv.DictReader(f))
        plan=(path/'trial.txt').read_text(encoding='utf-8-sig').splitlines()
        assert len(plan)==len(opening)==len(motion)==len(data)
        for row,(name,moves,contacts),(overlap,turned,primary,lunge),r in zip(plan,opening,motion,data):
            assert row==name==' '.join(r[k] for k in ['species','seed','level','size','variant'])
            assert len(set(r['party'].split('|')))==1 and r['size']=='4'
            fights.append(dict(mode=mode,moves=moves,contacts=contacts,overlap=overlap,turned=turned,
                               primary=primary,lunge=lunge,**r))
    assert len(fights)==(12 if mode=='Live' else 96)
    all_rows.extend(fights)
    steps=[int(t) for r in fights for t in r['moves'].split('/')]
    assert min(steps)>0 and max(steps)<=30, (mode, min(steps), max(steps))
    assert all(int(r['lunge'])==int(r['primary'])+int(r['followups']) for r in fights)
    assert len({(r['species'], r['seed'], r['level']) for r in fights})==len(fights)
    print(mode,'first move ticks min median max, missing',min(steps),median(steps),max(steps),steps.count(0))
    for level in ('10','15','20'):
        group=[r for r in fights if r['level']==level]
        print(level,len(group),sum(r['result']=='monster' for r in group),sum(r['result']=='timeout' for r in group),
              round(median(int(r['ticks']) for r in group)/60,2))
with (out/'trials.csv').open('w',encoding='utf-8-sig',newline='') as f:
    writer=csv.DictWriter(f,list(all_rows[0]))
    writer.writeheader()
    writer.writerows(all_rows)
print({k:sum(int(r[k]) for r in all_rows) for k in ('primary','followups','lunge','overlap','turned','breaths','wings','tails','flights')})
assert not any(int(r[k]) for r in all_rows for k in ('overlap','turned'))
