"""Validate and compare F6-B3 isolated dragon trial profiles (including exploratory runs)."""
import csv
from pathlib import Path
from statistics import median

root = Path(__file__).parent / 'Profile'
out = root / 'F6B3'
out.mkdir(exist_ok=True)
stages = [
    ('旧版', ['Before']),
    ('板甲与耐久', ['Plate']),
    ('高耐久与连续短飞', ['Moves']),
    ('短飞冷却 8 秒', ['Cool']),
    ('耐久回调', ['FinalA', 'FinalB']),
    ('定稿', ['PickA', 'PickB']),
    ('新种子复测', ['Extra0','Extra1','Extra2','Extra3']),
]
levels = {'stock': 10, 'elite': 15, 'boss': 20}
names = {'WildSkywyrm':'火', 'FrostSkywyrm':'霜', 'StormSkywyrm':'雷', 'VenomSkywyrm':'毒'}
all_rows, summary = [], []
parties = {}
def summarize(stage,level,group):
    def total(key):
        return sum(int(r.get(key,0)) for r in group)
    row = dict(轮次=stage,战士等级=level,场数=len(group),龙胜=sum(r['result']=='monster' for r in group),
               超时=sum(r['result']=='timeout' for r in group),中位秒=round(median(int(r['ticks']) for r in group)/60,1),
               平均击倒=round(total('out')/len(group),2),吐息=total('breaths'),翼击=total('wings'),
               扫尾=total('tails'),短飞=total('flights') if 'flights' in group[0] else '—',
               击退=total('pushes') if 'pushes' in group[0] else '—')
    for k,name in names.items():
        row[name]=sum(r['species']==k and r['result']=='monster' for r in group)
    summary.append(row)
    print(*row.values())

for stage, profiles in stages:
    rows = []
    for profile in profiles:
        path = root / 'Frontier' / ('B3'+profile)
        log = (path/'frontier.txt').read_text()
        assert log.strip().endswith('PASS') and 'FAIL' not in log
        manifest = (path/'trial.txt').read_text(encoding='utf-8-sig').splitlines()
        with (path/'duels.csv').open() as file:
            data = list(csv.DictReader(file))
        assert [' '.join(r[k] for k in ('species','seed','level','size','variant')) for r in data] == manifest
        for r in data:
            assert r['size']=='4' and int(r['level'])==levels[r['variant']]
            assert len(set(r['party'].split('|')))==1 and len(r['party'].split('|'))==4
            assert parties.setdefault(r['level'], r['party']) == r['party']
            assert r['result'] in ('monster','party','timeout','mutual') and 0<int(r['ticks'])<=5400
            assert r['base']=='10/10/10/10/10/10'
            rows.append(dict(stage=stage,**r))
    all_rows.extend(rows)
    for variant,level in levels.items():
        group = [r for r in rows if r['variant']==variant]
        n = 8 if len(rows)==96 else 4
        seed = 901 if stage=='新种子复测' else 801
        for species in names:
            assert sorted(int(r['seed']) for r in group if r['species']==species)==list(range(seed,seed+n))
        summarize(stage,level,group)
# Replace just the two affected venom brackets. Preserve every original row above.
venom = []
for i in range(4):
    folder = root / 'Frontier' / f'B3Venom{i}'
    assert (folder/'frontier.txt').read_text().strip().endswith('PASS')
    with (folder/'duels.csv').open() as f:
        test = list(csv.DictReader(f))
    assert len(test)==8
    for r in test:
        assert r['species']=='VenomSkywyrm' and r['size']=='4' and r['party']==parties[r['level']]
        venom.append(dict(stage='毒龙冷却复测',**r))
def key(r):
    return r['variant'],r['species'],r['seed']
original = [r for r in all_rows if r['stage'] in ('定稿','新种子复测')]
final = {key(r):r for r in original}
assert len(final)==192 and {key(r) for r in venom}=={key(r) for r in original if r['species']=='VenomSkywyrm' and r['level']!='10'}
all_rows.extend(venom)
final.update({key(r):r for r in venom})
for variant,level in levels.items():
    group = [r for r in final.values() if r['variant']==variant]
    before = [r for r in original if r['variant']==variant]
    for title,data in [('原冷却合计',before),('最终合计',group)]:
        summarize(title,level,data)
for filename,data in [('summary',summary),('duels',all_rows)]:
    with (out/(filename+'.csv')).open('w',encoding='utf-8-sig',newline='') as f:
        writer = csv.DictWriter(f,list(data[-1]))
        writer.writeheader()
        writer.writerows(data)
print('Total',len(all_rows))
