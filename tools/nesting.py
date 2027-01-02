"""Finds code that is three blocks deep: a loop, an if or a switch in one in one. Says file and line, ends with how many.

  python tools/nesting.py              the .cs files changed since the last commit
  python tools/nesting.py --all        every .cs file in src
"""
import pathlib
import re
import subprocess
import sys

DEEPEST = 2
BLOCK = re.compile(r"\b(if|for|foreach|while|switch|do)\b")
# Strings and comments hold braces that are none.
NOISE = re.compile(r'//[^\n]*|/\*.*?\*/|\$?@?"(?:\\.|[^"\\\n])*"|\'(?:\\.|[^\'\\])\'', re.S)


def changed():
    listed = ["git", "diff", "HEAD", "--name-only", "--diff-filter=d", "--", "*.cs"], \
             ["git", "ls-files", "--others", "--exclude-standard", "--", "*.cs"]
    return [line for command in listed for line in subprocess.check_output(command, text=True).splitlines()]


def deep_lines(code):
    """The lines a block too deep starts in. Every open brace remembers whether a block of its own opened it."""
    code = NOISE.sub(lambda found: re.sub(r"[^\n]", " ", found.group()), code)
    opened, start, brackets = [], 0, 0
    for place, sign in enumerate(code):
        if sign == "{":
            opened.append(bool(BLOCK.search(code, start, place)))
            if opened[-1] and sum(opened) > DEEPEST:
                yield code.count("\n", 0, place)
        if sign == "}" and opened:
            opened.pop()
        brackets += (sign == "(") - (sign == ")")
        # A for has semicolons between its brackets, which end nothing.
        if sign in "{};" and (brackets == 0 or sign != ";"):
            start = place + 1


files = [str(path) for path in pathlib.Path("src").rglob("*.cs")] if "--all" in sys.argv else changed()
found = [f"{name}:{line}" for name in files
         for line in deep_lines(pathlib.Path(name).read_text(encoding="utf-8-sig"))]
print("\n".join([*found, f"nesting: {len(found)} too deep in {len(files)} files"]))
sys.exit(len(found) > 0)
