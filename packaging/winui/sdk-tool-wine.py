#!/usr/bin/env python3
"""Runs a Windows SDK build tool (mt.exe, makepri.exe) under Wine for non-Windows builds.

The Windows App SDK build merges manifests with mt.exe and indexes resources with
makepri.exe. Running the real tools keeps the output identical to a Windows build. The
Wine environment is artifacts/r8/wine.sh (prefix "tools"). Linux paths in the arguments,
including after "-out:" and inside a makepri -ConfigXml file, become Wine Z: paths.
Every call is logged to $DIS_SDK_TOOL_LOG when set.
Usage: sdk-tool-wine.py <tool.exe> <arguments...>
"""
import os
import re
import subprocess
import sys
import tempfile

HERE = os.path.dirname(os.path.abspath(__file__))
WINE_SH = os.path.join(HERE, "../../artifacts/r8/wine.sh")


def win(path):
    return "Z:" + os.path.abspath(path).replace("/", "\\")


def convert(arg):
    if arg.startswith("-out:"):
        return "-out:" + win(arg[5:])
    if arg.startswith("@") and os.path.exists(arg[1:]):
        return "@" + win(rewrite_file(arg[1:]))
    if not arg.startswith("-") and ("/" in arg or os.path.exists(arg)):
        return win(arg)
    return arg


def rewrite_file(path):
    """A copy of a text input (config XML, response file) with absolute Linux paths converted."""
    with open(path, encoding="utf-8-sig") as source:
        text = source.read()
    text = re.sub(r'(?<![\w:])(/(?:home|tmp|usr|opt)/[^"<>\s]*)', lambda m: win(m[1]), text)
    folder = tempfile.mkdtemp(dir=os.path.dirname(os.path.abspath(path)))
    copy = os.path.join(folder, os.path.basename(path))
    with open(copy, "w", encoding="utf-8") as target:
        target.write(text)
    return copy


tool, *rest = sys.argv[1:]
args = []
i = 0
while i < len(rest):
    arg = rest[i]
    if arg.lower() == "-configxml" and i + 1 < len(rest):
        args += [arg, win(rewrite_file(rest[i + 1]))]
        i += 2
        continue
    args.append(convert(arg))
    i += 1
env = dict(os.environ, RAW="1", TMO=os.environ.get("TMO") or "600")
result = subprocess.run(["bash", WINE_SH, "tools", win(tool)] + args, env=env, capture_output=True, text=True,
                        errors="replace")
sys.stdout.write(result.stdout)
sys.stderr.write(result.stderr)
code = result.returncode
out = next((a[5:] for a in rest if a.startswith("-out:")), None)
if code == 0 and out and not os.path.exists(out):
    print("sdk-tool-wine: the tool reported success but wrote no output", file=sys.stderr)
    code = 1
if os.environ.get("DIS_SDK_TOOL_LOG"):
    with open(os.environ["DIS_SDK_TOOL_LOG"], "a", encoding="utf-8") as log:
        log.write(f"{os.getcwd()} {os.path.basename(tool)} {args} -> {code}\n{result.stdout[-2000:]}\n")
sys.exit(code)
