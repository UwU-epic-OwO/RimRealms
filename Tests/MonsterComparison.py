"""Compare paired F6 fighter runs in the isolated Frontier profiles."""
import csv
import statistics as st
import sys
from pathlib import Path

root = Path(__file__).parent / 'Profile'
out = root / 'F6BReport'
out.mkdir(exist_ok=True)
names = dict(zip('Owlbear WinterWolf Basilisk Troll Hydra Mimic GelatinousCube DisplacerBeast WildSkywyrm FrostSkywyrm StormSkywyrm VenomSkywyrm'.split(),
                 '枭熊 冬狼 蛇蜥 巨魔 多头蛇 拟形怪 凝胶怪 移位兽 火龙 霜龙 雷龙 毒龙'.split()))
conditions = [(s,l) for s in [1,2,4] for l in ([1,3,5,10,15,20] if s == 4 else [1,3,5])]
def manifest(seed, ranked):
    lines = [f'{k} {seed} {l} {s}' for s,l in conditions for k in names]
    state = seed
    for i in range(len(lines)-1,0,-1):
        state = (state*1664525+1013904223) % 2**32
        j = state*(i+1)//2**32
        lines[i],lines[j] = lines[j],lines[i]
    if ranked:
        lines.extend(f'{k} {seed} {l} 4 {v}' for v in ['elite','boss'] for l in [5,10,15,20]
                     for k in names if 'Skywyrm' in k)
    return lines

if sys.argv[1:]==['--plan']:
    for i in range(801,805):
        for prefix,ranked in [('F6oldF',False),('F6newF',True)]:
            lines=manifest(i,ranked)+manifest(i+4,ranked)
            (out/f'{prefix}{i}.txt').write_text('\n'.join(lines)+'\n')
    sys.exit()

rows = []
pairs = {}
for build in sys.argv[1:] or ['F6oldF','F6newF']:
    for i in range(801,805):
        path = root / 'Frontier' / (build+str(i))
        assert (path/'frontier.txt').read_text().strip().endswith('PASS'), path
        with (path/'duels.csv').open() as f:
            data = list(csv.DictReader(f))
        ranked = 'followups' in data[0]
        assert [f"{r['species']} {r['seed']} {r['level']} {r['size']}" +
                (' '+r['variant'] if r['variant']!='stock' else '') for r in data] == manifest(i,ranked)+manifest(i+4,ranked)
        for r in data:
            assert 0 < int(r['ticks']) <= 1800 and r['result'] in ('monster','party','timeout','mutual')
            r['build'] = build
            for k in 'level size out ticks seed deaths'.split():
                r[k] = int(r[k])
            assert len(set(r['party'].split('|'))) == 1 and len(r['party'].split('|')) == r['size']
            key = tuple(r[k] for k in ('species','seed','size','level','variant'))
            if r['variant']=='stock':
                pairs.setdefault(key,[]).append(r['party'])
            if 'followups' in r:
                assert r['base']=='10/10/10/10/10/10'
            rows.append(r)
assert len(pairs)==1152 and all(len(p)==2 and p[0]==p[1] for p in pairs.values())
def save(name,data):
    with (out/name).open('w',encoding='utf-8-sig',newline='') as file:
        w=csv.DictWriter(file,list(data[-1]))
        w.writeheader()
        w.writerows(data)
save('duels.csv',rows)
old,new = list(dict.fromkeys(r['build'] for r in rows))
def group(build,s,l,species=None,v='stock'):
    return [r for r in rows if r['build']==build and r['level']==l and r['size']==s and r['variant']==v
            and (species is None or r['species'] in species)]
def stats(data):
    wins=sum(r['result']=='monster' for r in data)
    return [len(data),wins,sum(r['out']>0 for r in data),sum(r['out'] for r in data),
            round(st.median(r['ticks'] for r in data)/60,2),round(st.mean(float(r['damage']) for r in data),1),
            sum(r['result'] not in ['monster','party'] for r in data),
            *[sum(int(r.get(k,0)) for r in data) for k in ('followups','wings','tails','breaths')],
            sum(int(r.get('breaths',0))>=2 for r in data)]
headers='场次 全灭 至少击倒一人 总倒地 中位秒 均伤 其他 追击 翼击 扫尾 吐息 二次吐息场次'.split()
summary=[]
html=['''<!doctype html><meta charset="UTF-8"><title>F6 · 战士试炼</title>
<style>body{background:#111b24;color:#ede8d9;font:16px system-ui;margin:4% auto;width:92%;max-width:1180px}
table{width:100%;text-align:right;border-collapse:collapse}td,th{padding:8px;border-bottom:1px solid #345}
tr:hover{background:#20354a}th,h2,a{color:#efc180}p{line-height:1.7}td:first-child,th:first-child{text-align:left}</style>
<h1>F6-B · 四战士试炼</h1><p>一般钢长剑与一般防弹背心，格斗 10，起始距离 12 格。每项 8 个种子，每场最多 30 秒。主表每行 12 种怪物各 8 场。全灭指怪物打倒全队。均伤按游戏伤害记录统计，可能漏算间接伤害。其他包括超时及同归于尽。旧版未采集动作次数。</p>
<a href="duels.csv">逐场 CSV</a>　<a href="summary.csv">分组 CSV</a>''']
def table(title,cols,lines):
    html.append('<h2>'+title+'</h2><table><tr>'+''.join('<th>'+c+'</th>' for c in cols)+'</tr>')
    for line in lines:
        html.append('<tr>'+''.join('<td>'+str(c)+'</td>' for c in line)+'</tr>')
        print(*line)
    html.append('</table>')
table('各等级对照',['战士','版本']+headers[:7],
      ([f'{s} × Lv.{l}',label]+stats(group(b,s,l))[:7] for s,l in reversed(conditions) for b,label in [(old,'旧'),(new,'新')]))
for v,rank in zip(['stock','elite','boss'],['普通','精英','首领']):
    for k,name in names.items():
        if v!='stock' and 'Skywyrm' not in k:continue
        for s,l in conditions:
            if v!='stock' and (s!=4 or l<5):continue
            for b in ([old,new] if v=='stock' else [new]):
                data=group(b,s,l,[k],v)
                assert sorted(r['seed'] for r in data)==list(range(801,809))
                values=stats(data)
                if b==old:values[7:]=['']*5
                summary.append(dict(版本=b,怪物=name,品阶=rank,人数=s,等级=l,**dict(zip(headers,values))))
    dragons=[k for k in names if 'Skywyrm' in k]
    table(rank+'天穹龙 · 四种元素合计',['战士等级']+headers,
          ([l]+stats(group(new,4,l,dragons,v)) for l in [5,10,15,20]))
save('summary.csv',summary)
for s in (4,2,1):
    levels=[l for size,l in conditions if size==s]
    table(f'{s} 人 · 普通怪物全灭场次，旧 → 新（各 8 场）',['怪物']+[f'Lv.{l}' for l in levels],
          ([name]+[' → '.join(str(stats(group(b,s,l,[k]))[1]) for b in (old,new)) for l in levels] for k,name in names.items()))
(out/'index.html').write_text(''.join(html),encoding='utf8')
