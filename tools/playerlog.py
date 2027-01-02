"""What ATH complains about in the log of the last time Zeepkist ran: errors with where they come from, then warnings.

  python tools/playerlog.py              the newest run
  python tools/playerlog.py --prev       the one before it
"""
import collections
import datetime
import pathlib
import re
import sys

FOLDER = pathlib.Path.home() / "AppData/LocalLow/Steelpan Interactive/Zeepkist"
STACK_LINES = 4
OURS = re.compile(r"\[(Error|Fatal|Warning)\s*:\s*Author Time Hunting\] (.*)")

log = FOLDER / ("Player-prev.log" if "--prev" in sys.argv else "Player.log")
lines = log.read_text(encoding="utf-8", errors="replace").splitlines()
found = {"Error": collections.Counter(), "Warning": collections.Counter()}

for number, line in enumerate(lines):
    match = OURS.match(line)
    if match:
        stack = [below.strip()[:200] for below in lines[number + 1:number + 1 + STACK_LINES] if below.lstrip().startswith("at ")]
        found["Warning" if match[1] == "Warning" else "Error"]["\n    ".join([match[2][:200], *stack])] += 1
    elif "Exception" in line and not line.startswith("["):
        near = "\n    ".join(below.strip()[:200] for below in lines[number:number + 1 + STACK_LINES])
        if "AuthorTimeHunting" in near:
            found["Error"][near] += 1

written = datetime.datetime.fromtimestamp(log.stat().st_mtime, datetime.timezone.utc)
print(f"{log.name}, {written:%Y-%m-%d %H:%M} UTC, {len(lines)} lines")
for kind, entries in found.items():
    print(f"{kind}s: {sum(entries.values())}")
    for text, count in entries.most_common():
        print(f"  {count}x {text}")
sys.exit(bool(found["Error"]))
