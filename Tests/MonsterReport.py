"""Summarize smoke-only -rrfrontier -rrforces -rrmonsters shards."""
from collections import Counter, defaultdict
from pathlib import Path
import csv
import json
import statistics
import sys

NAMES = dict(zip(
    "Owlbear WinterWolf Basilisk Troll Hydra Mimic GelatinousCube DisplacerBeast WildSkywyrm FrostSkywyrm StormSkywyrm VenomSkywyrm".split(),
    "枭熊 冬狼 蛇蜥 巨魔 多头蛇 拟形怪 凝胶怪 移位兽 天穹龙 寒霜天穹龙 风暴天穹龙 剧毒天穹龙".split()))
CASES = [(n, level) for n, levels in [(1,[1,3,4,5,9,13,20]), (2,[1,3,5,9]), (4,[1,3,5,9])] for level in levels]


def load(paths):
    rows, seen, party, species = [], set(), {}, {}
    for path in paths:
        folder = Path(path)
        log = (folder / "frontier.txt").read_text(encoding="utf-8-sig")
        assert "PASS" in log and "FAIL" not in log and "mode=Living normalized=False" in log, folder
        plan = [line.split() for line in (folder / "trial.txt").read_text(encoding="utf-8-sig").splitlines() if line.strip()]
        with (folder / "duels.csv").open() as f:
            data = list(csv.DictReader(f))
        assert len(plan) == len(data), folder
        for args, r in zip(plan, data):
            r.setdefault("variant", "stock")
            k, seed, level, size, variant = (r[key] for key in ("species","seed","level","size","variant"))
            key = k, seed, level, size, variant
            assert key not in seen and list(key) == args + (["stock"] if len(args)==4 else []), key
            seen.add(key)
            assert k in NAMES and (int(size),int(level)) in CASES
            assert party.setdefault((level,size),r["party"]) == r["party"], key
            assert species.setdefault(k,r["scores"]) == r["scores"], key
            assert r["base"] == ("10/10/10/10/10/10" if variant=="ten" else r["scores"]), key
            if variant != "ten":
                assert int(r["flat"]) == 0
            assert 0 < int(r["ticks"]) <= 1800 and r["result"] in ("monster","party","mutual","timeout")
            assert 0 <= int(r["deaths"]) <= int(r["out"]) <= int(size)
            rows.append(r)
    if not rows:
        raise ValueError("No trials")
    return rows


def report(out, rows):
    out.mkdir(exist_ok=True, parents=True)
    with (out/"duels.csv").open("w",encoding="utf-8-sig",newline="") as f:
        writer=csv.DictWriter(f,fieldnames=list(rows[0]))
        writer.writeheader()
        writer.writerows(rows)
    print(len(rows),Counter((r["variant"],r["result"]) for r in rows))
    groups=defaultdict(list)
    for r in rows:
        groups[r["variant"], r["species"],int(r["size"]),int(r["level"])].append(r)
    cells=[]
    for (variant,k,n,level),g in sorted(groups.items()):
        results=Counter(r["result"] for r in g)
        cells.append(dict(variant=variant,species=k,size=n,level=level,count=len(g),
                          wins=results["monster"],losses=results["party"],timeout=results["timeout"],
                          mutual=results["mutual"],casualties=sum(int(r["out"]) for r in g),
                          deaths=sum(int(r["deaths"]) for r in g),
                          seconds=round(statistics.median(int(r["ticks"]) for r in g)/60,2),
                          damage=round(statistics.mean(float(r["damage"]) for r in g),1),
                          bonus=int(g[0]["flat"])))
    with (out/"summary.csv").open("w",encoding="utf-8-sig",newline="") as f:
        writer=csv.DictWriter(f,fieldnames=list(cells[0]))
        writer.writeheader()
        writer.writerows(cells)
    html = """<!doctype html><html lang="zh-CN"><meta charset=utf-8><meta name="viewport" content="width=device-width,initial-scale=1">
<title>F6-A · 怪物实战</title><style>
body{background:#101a21;color:#edf1ef;font:16px/1.6 system-ui;margin:auto;padding:4vw;max-width:1420px}
h1{font-size:clamp(24px,4vw,44px);margin:10px 0}p,small{color:#bccbd0}b,a{color:#ffda91}
table{width:100%;white-space:nowrap;border-spacing:3px;font-variant-numeric:tabular-nums}th,td{padding:8px;text-align:center;font-size:14px}
td{background:#20303a;border-radius:4px}td:hover,td:focus{outline:2px solid #fff}th:first-child{text-align:left;position:sticky;left:0;background:#101a21}
div{overflow:auto}select{font:inherit;background:#20303a;color:#fff;padding:6px;margin:4px;border:1px solid #546e77;border-radius:5px}
output{display:block;color:#ffda91;padding:12px 0;min-height:50px}section{border-top:1px solid #45616d;padding-top:12px}
</style><b>RIMREALMS　/　F6-A　 /　实机对照</b><h1>一只怪物能打赢几名职业者？</h1>
<p>表头为职业者的个人等级。单人是战士，双人加牧师，四人再加法师和邪术师。12 格开战，30 秒封顶。点击格子查看战况。</p>
<select id="variant" aria-label="实验条件"><option value="stock">现行规则 · 防弹背心</option><option value="cloth">现行规则 · 不穿护甲</option><option value="ten">实验 · 怪物六项基准均为 10</option></select>
<select id="metric" aria-label="指标"><option value="wins">怪物胜场 / 总场次</option><option value="seconds">战斗中位秒数</option><option value="casualties">职业者累计倒地或死亡</option><option value="damage">怪物场均伤害记录</option></select>
<div><table><thead><tr><th>队伍人数</th><th colspan=7>单人</th><th colspan=4>双人</th><th colspan=4>四人</th></tr></thead><tbody></tbody></table></div>
<output>颜色越亮，当前指标越高。横线表示未测，* 表示有超时或同归于尽。</output>
<section><b>读表方法</b><p>所有职业者使用普通钢长剑，格斗与射击均为 10 级。每局恢复装备、职业资源和生命。怪物使用成年物种模板，拟形怪从现身后开始。怪物胜利要求击倒所有队员且自身仍能战斗。超时不计胜，仍计入分母和时长。伤害取自游戏记录，可能遗漏间接效果。相同种子的生成顺序与战斗过程仍会分化，小样本不能直接推算胜率。</p>
<p>实验条件只影响测试。基准 10 会一起改变命中、闪避及属性加伤等路径。三种条件的样本数可能不同，配对比较请按种子筛选。</p>
<a href="duels.csv">逐场记录</a>　<a href="summary.csv">汇总数据</a></section>
<script>
const names=__NAMES__,cases=__CASES__,data=__DATA__,body=document.querySelector('tbody'),info=document.querySelector('output');
const v=document.querySelector('#variant'),m=document.querySelector('#metric');
function render(){
body.replaceChildren();info.textContent='颜色越亮，当前指标越高。横线表示未测，* 表示有超时或同归于尽。';
const header=body.insertRow();header.innerHTML='<th>物种</th>'+cases.map(([n,l])=>'<th>'+l+' 级</th>').join('');
for(const [k,name] of Object.entries(names)){
const row=body.insertRow();row.innerHTML='<th>'+name+'</th>';
for(const [n,l] of cases){
const d=data.find(x=>x.variant==v.value&&x.species==k&&x.size==n&&x.level==l),c=row.insertCell();
if(!d){c.textContent='—';continue}
let x=d[m.value],max={wins:d.count,seconds:30,casualties:d.count*n,damage:180}[m.value];
c.style.background='color-mix(in srgb,#148276 '+Math.min(100,x/max*100)+'%,#20303a)';
c.textContent=x+(m.value=='wins'?'/'+d.count:'')+(d.timeout+d.mutual?'*':'');
c.tabIndex=0;c.onclick=c.onfocus=c.onmouseenter=()=>info.textContent=name+'　对阵 '+n+' 名 '+l+' 级职业者　·　怪物 '+d.wins+' 胜 '+d.losses+' 负　超时 '+d.timeout+'　同归于尽 '+d.mutual+'　·　职业者倒地或死亡 '+d.casualties+' 人，其中死亡 '+d.deaths+' 人　·　中位 '+d.seconds+' 秒　场均伤害 '+d.damage+'　近战属性加伤 +'+d.bonus;
}}}
v.onchange=m.onchange=render;render()
</script></html>"""
    (out/"index.html").write_text(html.replace("__NAMES__",json.dumps(NAMES)).replace("__CASES__",json.dumps(CASES)).replace("__DATA__",json.dumps(cells)),encoding="utf8")


def plan(root):
    """Rebuild all twelve manifests for separate disposable autostart games."""
    subset = [(1,1),(1,3),(1,5),(1,9),(2,1),(2,3),(4,1)]
    common = [case for case in CASES if case != (1,4)]

    def shuffle(seed, cases, suffix=""):
        rows = [f"{species} {seed} {level} {size}{suffix}"
                for size,level in cases for species in NAMES]
        for j in range(len(rows)-1,0,-1):
            seed = (seed*1664525+1013904223) % 2**32
            k = seed*(j+1)//2**32
            rows[k], rows[j] = rows[j], rows[k]
        return rows

    root.mkdir(exist_ok=True,parents=True)
    for seed in range(801,805):
        for label,rows in {
            "m": shuffle(seed,common),
            "b": shuffle(seed,common," ten")+shuffle(seed,subset," cloth")+shuffle(seed+4,subset),
            "c": (shuffle(seed+4,[case for case in common if case not in subset])+
                  shuffle(seed+4,subset," cloth")+shuffle(seed+4,common," ten")+
                  shuffle(seed+4,[(1,4)])+shuffle(seed,[(1,4)]))
        }.items():
            (root/f"F6{label}{seed}.txt").write_text("\n".join(rows)+"\n", encoding="utf8")


if __name__ == "__main__" and sys.argv[1] == "--plan":
    plan(Path(sys.argv[2]))
elif __name__ == "__main__":
    report(Path(sys.argv[1]),load(sys.argv[2:]))
