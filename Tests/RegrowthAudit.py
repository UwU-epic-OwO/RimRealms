"""Report knockdown and permanent kills separately. Arguments are completed trial profiles."""
import csv
import re
import sys
from pathlib import Path
from statistics import median

root = Path(__file__).parent / "Profile"
out = root / "CombatAudit"
out.mkdir(exist_ok=True)
records = []
for profile in sys.argv[1:]:
    folder = root / "Frontier" / profile
    log = (folder / "frontier.txt").read_text(encoding="utf-8-sig")
    assert log.strip().endswith("PASS")
    events = re.findall(r"^Troll end (\d+) (.+)$",log,re.M)
    plan = (folder / "trial.txt").read_text(encoding="utf-8-sig").splitlines()
    with (folder / "duels.csv").open() as f:
        rows = list(csv.DictReader(f))
    assert len(rows)==len(events)==len(plan)>0
    for row, (tick,fields),name in zip(rows,events,plan):
        assert row["species"]=="Troll" and row["ticks"]==tick
        assert name==" ".join(row[k] for k in ("species","seed","level","size","variant"))
        event=dict(s.split("=") for s in fields.split())
        assert event["result"]==row["result"]
        assert (event["dead"]=="True")==(row["end"]=="dead")
        if event["result"]=="revived":
            assert int(event["rose"])>int(event["down"])>=0 and row["end"]=="up"
        row.update(event,profile=profile)
    records.extend(rows)
    for size,level in dict.fromkeys((r["size"],r["level"]) for r in rows):
        group=[r for r in rows if r["size"]==size and r["level"]==level]
        print(profile,size,level,len(group),
              "wins",sum(r["result"]=="monster" for r in group),
              "rose",sum(int(r["rose"])>=0 for r in group),
              "dead",sum(r["dead"]=="True" for r in group),
              "median health",round(median(float(r["hp"]) for r in group),3),
              "seconds",round(median(int(r["ticks"]) for r in group)/60,1),
              "fire hits",sum(int(r["fireHits"]) for r in group))
with (out/"Trolls.csv").open("w",newline="",encoding="utf-8-sig") as f:
    writer=csv.DictWriter(f,list(records[0]))
    writer.writeheader()
    writer.writerows(records)
