"""Compare the same monster manifests before AP, with AP, and with melee detours."""
import csv
import re
import sys
from pathlib import Path
from statistics import median

root = Path(__file__).parent / "Profile"
out = root / "CombatAudit"
out.mkdir(exist_ok=True)
profiles = sys.argv[1:] or ["PenBefore", "PenAfter", "PenWrap"]
all_rows = []
roster = None
for profile in profiles:
    path = root / "Frontier" / profile
    log = (path / "frontier.txt").read_text(encoding="utf-8-sig")
    assert log.strip().endswith("PASS"), profile
    with (path / "duels.csv").open() as f:
        rows = list(csv.DictReader(f))
    opening = re.findall(r"Opening (.+?) move=([\d/]+) contact=([\d/]+)", log)
    motion = re.findall(r"Motion overlap=(\d+) turned=(\d+)", log)
    assert len(rows) == len(opening) == len(motion) > 0
    lineups = []
    for row, (name, moves, contact), timing in zip(rows, opening, motion):
        assert name == " ".join(row[k] for k in ("species","seed","level","size","variant"))
        assert timing == ("0","0"), name
        assert min(map(int,moves.split("/"))) > 0
        assert len(contact.split("/")) == int(row["size"])
        lineups.append((name, row["party"], row["base"], row["scores"], row["armor"]))
        row.update(profile=profile, moves=moves, contact=contact)
    assert len(set(lineups)) == len(rows)
    if roster is None:
        roster = lineups
    assert roster == lineups
    all_rows.extend(rows)
    print(profile, len(rows), "timeouts", sum(r["result"]=="timeout" for r in rows))
    groups = [r for r in rows if r["size"]=="4"]
    dragons = [r for r in groups if int(r["level"])>=10]
    print("all four adjacent at least once", sum("0" not in r["contact"].split("/") for r in groups), "/", len(groups))
    if dragons:
        print("dragon median seconds",round(median(int(r["ticks"]) for r in dragons)/60,1))
    for level,size in dict.fromkeys((r["level"], r["size"]) for r in rows):
        group = [r for r in rows if r["level"]==level and r["size"]==size]
        last = [int(r["contact"].split("/")[-1]) for r in group]
        print(level, size, "wins", sum(r["result"]=="monster" for r in group), "/", len(group),
              "out",sum(int(r["out"]) for r in group),
              "seconds",round(median(int(r["ticks"]) for r in group)/60,1),
              "last slot contact by 180 / never",sum(0<t<=180 for t in last),last.count(0))
with (out/("-".join(profiles)+".csv")).open("w",newline="",encoding="utf-8-sig") as f:
    writer = csv.DictWriter(f,list(all_rows[0]))
    writer.writeheader()
    writer.writerows(all_rows)
