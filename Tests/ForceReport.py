"""Summarize paired -rrforces -rrtrace logs. Pass the parent of the trial directories."""
import csv
import sys
from collections import Counter, defaultdict
from pathlib import Path
from statistics import mean


def read_trial(path):
    lines = path.read_text(encoding="utf-8-sig").splitlines()
    if not lines or lines[-1] != "PASS":
        raise ValueError(f"Incomplete test {path}")
    rows = [line.split() for line in lines if line.strip()]

    def single(key):
        [row] = [r for r in rows if r[0] == key]
        return row[1:]

    group, seed, _, _, issued, ranks = single("ROSTER")
    _, _, ticks, heroes, enemies, dead, killed = single("RESULT")
    trial_seed, *banned = single("TRIAL")
    if trial_seed != seed or not path.parent.name.endswith(seed):
        raise ValueError(f"Unpaired trial {path}")
    tag = path.parent.name[2:-len(seed)]
    roster = [r for r in rows if r[0] in ("UNIT", "ROSTER")]
    damage, early, casts, hits = Counter(), Counter(), Counter(), Counter()
    sources = defaultdict(set)
    by_role, opening = Counter(), Counter()
    mark = first = ""
    at20 = heroes, enemies
    for row in rows:
        if row[0] == "MARK":
            mark = row[1]
        if row[0] == "DOWN" and first == "":
            first = round(int(row[1]) / 60, 2)
        if row[:2] == ["AT", "1200"]:
            at20 = row[2:]
        if row[0] not in ("CAST", "HIT") or not row[2].startswith("E"):
            continue
        if row[0] == "CAST":
            if row[3] in banned:
                raise ValueError(f"Banned cast {row} in {path}")
            casts[row[3]] += 1
        elif row[3].startswith("H"):
            spell, value = row[4], float(row[5])
            hits[spell] += 1
            sources[spell].add(row[2])
            unit = roster[int(row[2][1:])]
            key = (int(unit[3]), unit[4] if int(unit[3]) else "unclassed", spell)
            by_role[key] += value
            damage[spell] += value
            if int(row[1]) <= 600:
                early[spell] += value
                opening[key] += value
    result = "win" if enemies == "0" else "loss" if heroes == "0" else "timeout"
    silence = [r for r in rows if r[0] == "CAST" and r[2].startswith("H") and r[3] == "silence"]
    quiet = [r for r in rows if r[0] == "QUIET" and r[2].startswith("E")]
    affected = {r[2] for r in quiet if int(roster[int(r[2][1:])][3]) > 0}
    wizards = {name for name in affected if roster[int(name[1:])][4] == "Wizard"}
    summary = [tag, seed, group, len(ranks.split(",")), float(issued), round(int(ticks)/60, 2),
               int(heroes), int(enemies), dead, killed, first, *map(int, at20), round(sum(early.values()), 1),
               round(sum(damage.values()), 1), sum(casts.values()), result, mark, len(silence),
               round(int(silence[0][1])/60, 2) if silence else "", len(affected), len(wizards),
               sum(r[3] != "-" for r in quiet)]
    effects = [[tag, seed, key, casts[key], hits[key], round(damage[key], 2), round(early[key], 2),
                len(sources[key])] for key in sorted(casts.keys() | damage.keys())]
    roles = [[tag, seed, *key, round(by_role[key], 2), round(opening[key], 2)] for key in sorted(by_role)]
    return summary, effects, roster, banned, roles


def report(folder):
    trials, effects, roles = [], [], []
    for path in sorted(folder.glob("D4*7??/frontier.txt")):
        summary, detail, roster, banned, per_role = read_trial(path)
        roles.extend(per_role)
        if banned or summary[0] in ("auto", "opening", "both", "repeat", "sphere", "delegate", "double"):
            control = folder / ("D4base" + summary[1]) / "frontier.txt"
            if read_trial(control)[2] != roster:
                raise ValueError(f"Roster changed in {path}")
        trials.append(summary)
        effects.extend(detail)
    if not trials:
        raise ValueError("No trial logs")
    for name, columns, rows in [
        ("Trials", "trial seed company size issued seconds heroes enemies heroDeaths enemyDeaths "
         "firstDownSec heroes20 enemies20 incoming10 incoming casts outcome targetSec silence firstSilenceSec silencedClassed silencedWizards interrupted", trials),
        ("Roles", "trial seed level role effect damage damage10", roles),
        ("Effects", "trial seed effect releases hits damage damage10 attackers", effects),
    ]:
        with (folder / f"F4D{name}.csv").open("w", newline="") as stream:
            writer = csv.writer(stream)
            writer.writerow(columns.split())
            writer.writerows(rows)
    print("Trial | party results | size, issued, seconds, heroes up, enemies up, heroes at 20s, incoming at 10s")
    for tag in sorted({r[0] for r in trials}):
        group = [r for r in trials if r[0] == tag]
        print(tag, dict(Counter(r[16] for r in group)),
              *[round(mean(r[i] for r in group), 1) for i in (3, 4, 5, 6, 7, 11, 13)])


if __name__ == "__main__":
    report(Path(sys.argv[1]))
