#!/usr/bin/env python3
"""A word of rest when a lot comes in from the phone within the hour. UserPromptSubmit, and PostToolUse for what is written while a
session works. From the phone = after the Mac's keys and mouse were last touched. State in .git/sf_rest.json. Any failure is silent."""
import base64, calendar, glob, json, os, sys, time, zlib

MANY, WITHIN, REST, LOOK = 8, 3600, 3600, 120     # messages, in s; s until the next advice; s between two looks while a session works
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
STATE = os.path.join(ROOT, ".git", "sf_rest.json")
# [text, source] pairs, base64 of zlib of JSON. Public domain, each wording checked at its source; add none from memory.
LINES = json.loads(zlib.decompress(base64.b64decode(
    "eNqNVE1v2zAM/StEThtgGE3TtUBuaTG02da1QHYrepBtOhaiSK5EJc2/35OUbIcuwIAczFAm35f88jK5c1umA34u+sBmx4HUqLyQtuJIUceBUY1GtVyRsh15"
    "DoLGftCG60lFk0flN3Q9n00r+q7tmr6pLabc6sbw5LWil8nPGN6i2lJ68S1qio1+i5zKmj49MEY50oF4x/6wH9hzqqzLj/XntGLFlltV0aPzytAPFmEf6LKM"
    "X2mhINoYYCYZDtQynhPU1BgUCmHVDugxUy4H4AwZ/KJpnGBu4FDRr4Hp3pmOLXas2XYVia/pTr2Ls2XZbd6dACpLA5b00dBey5CYsVgOmCNoEObmlflUIJw7"
    "HhSvdkoXhDt+V6KdJddTGLXXklF9bVvDQasgUPJqfn1O2cXojHEUYKLo1PMugkleG+CPFTIHr1va4u+KLGM/0HcOZ4akxV4dAjVgSgMoNW6f1z9A5mT3E9yn"
    "y3p6UXRYbRGMsvgpegzIOQk5ESYTjxY+JNk9j5A0GQJNS0xWCpGiRVxHmGUx/c7ZHm+BfaBpPS07ngH0cJK62Fpit0EgkrBCS0KW7l2Xpz4HZbZ0dT1PIM+I"
    "JEgY3ksKQaoUMwxyEW4YqRJacDhGZ3T71HUgIDoFMd0CNHA1+oIDdQPlJLM+5b+NAcw8Gx2hwiN3WrKtMK+enUIUVGxOMVrav3kpUbXUQg+N7LV8TG1TriVU"
    "8GzXMuRty6C0Gmh2MZ9+Ocf4V2aX7m0KnLYFOXRrvFPdkUe+aEsKcLEduKPe+f8166K+vPlg16IIDH02zGOJ3+mbof70wshq8zHjs/nNOTKr2Pe61SnLsbjB"
    "1KlDMi098k6bQsb1RzsE5T59ka7+NfP1NzI2p/Q=")))


def human(r):
    """The text he typed in one line of a transcript, or None."""
    a = r.get("attachment") or {}
    if a.get("type") == "queued_command": who, c = a.get("origin"), a.get("prompt")
    elif r.get("type") == "user" and not r.get("isMeta") and not r.get("toolUseResult"): who, c = r.get("origin"), (r.get("message") or {}).get("content")
    else: return None
    if (who or {}).get("kind") != "human": return None
    if isinstance(c, list): c = " ".join(x.get("text", "") for x in c if isinstance(x, dict))
    c = (c or "").strip()
    return c if c and not c.startswith("<") else None


def written(folder, since):
    """When he wrote, in every session of the project."""
    out = set()
    for p in glob.glob(os.path.join(folder, "*.jsonl")):
        if os.path.getmtime(p) < since: continue
        with open(p, "rb") as f:
            f.seek(max(0, os.path.getsize(p) - (12 << 20)))
            for l in f:
                if b'"human"' not in l: continue
                try:
                    r = json.loads(l)
                    t = calendar.timegm(time.strptime(r["timestamp"][:19], "%Y-%m-%dT%H:%M:%S"))
                except (ValueError, KeyError, TypeError): continue
                if t > since and human(r): out.add((t, human(r)[:60]))
    return len(out)


def load():
    try:
        with open(STATE) as f: return json.load(f)
    except (OSError, ValueError): return {}


def save(**new):
    with open(STATE, "w") as f: json.dump({**load(), **new}, f)


def advise(event, folder, idle, now):
    st = load()
    if now - st.get("said", 0) < REST: return None
    if event != "UserPromptSubmit":
        if now - st.get("looked", 0) < LOOK: return None
        save(looked=now)
    n = written(folder, max(now - WITHIN, now - idle))
    if n < MANY: return None
    i = st.get("next", 0) % len(LINES)
    save(said=now, next=i + 1)
    text, source = LINES[i]
    return (f"The author has sent {n} messages from his phone in the last hour. He asked to be told when it is too much: end your closing reply with one or two "
            f"kind, plain sentences (not a lecture) that the work goes on without him and he can put the phone away, then this quote word for word, with its source: "
            f"\"{text}\" ({source}). Do his request in full first. Keep it between the two of you: not a word of it in notes, commit messages or the session table.")


def main():
    d = json.load(sys.stdin)
    if d.get("agent_id"): return
    sys.dont_write_bytecode = True
    sys.path.insert(0, os.path.join(ROOT, "Tools"))
    st = load()
    if time.time() - st.get("said", 0) < REST: return
    import quiet_cost
    idle = quiet_cost.untouched()
    if not idle or idle < 60: return          # he is at the keys
    say = advise(d.get("hook_event_name"), os.path.dirname(d["transcript_path"]), idle, time.time())
    if say: print(json.dumps({"hookSpecificOutput": {"hookEventName": d["hook_event_name"], "additionalContext": say}}))


def selftest():
    import tempfile
    global STATE
    bad, now = [], time.time()
    with tempfile.TemporaryDirectory() as d:
        STATE = os.path.join(d, "state")
        def line(ago, text, **more): return json.dumps({"type": "user", "timestamp": time.strftime("%Y-%m-%dT%H:%M:%S.000Z", time.gmtime(now - ago)), "origin": {"kind": "human"}, "message": {"content": text}, **more})
        with open(os.path.join(d, "a.jsonl"), "w") as f:
            f.write("\n".join([line(60 * i, f"m{i}") for i in range(1, 8)] + [line(5000, "old"), line(90, "<system-reminder>"), line(95, "tool", toolUseResult="x")]) + "\n")
        def check(ok, what): print("ok  " if ok else "FAIL", what); ok or bad.append(what)
        check(written(d, now - WITHIN) == 7, "what he typed within the hour is counted, nothing else")
        check(advise("UserPromptSubmit", d, 3000, now) is None, "seven are not too many")
        with open(os.path.join(d, "b.jsonl"), "w") as f:
            f.write(json.dumps({"type": "attachment", "timestamp": time.strftime("%Y-%m-%dT%H:%M:%S.000Z", time.gmtime(now - 30)), "attachment": {"type": "queued_command", "origin": {"kind": "human"}, "prompt": [{"type": "text", "text": "m8"}]}}) + "\n")
        check(advise("UserPromptSubmit", d, 200, now) is None, "nor are eight when the Mac was touched among them")
        said = advise("PostToolUse", d, 3000, now)
        check(said and LINES[0][0] in said, "eight are, over all sessions, one sent while a session worked among them")
        check(advise("UserPromptSubmit", d, 3000, now + 60) is None, "said once an hour")
    print(f"{len(bad)} failed"); return len(bad)


if __name__ == "__main__":
    if sys.argv[1:] == ["--selftest"]: sys.exit(selftest())
    try: main()
    except Exception: pass
