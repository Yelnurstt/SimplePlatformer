"""Makes the 7 hit/pickup/death effects from the HitFx template prefab.

The template (Assets/Effects/HitFx.prefab) was made by hand in Unity with the
lecture settings. This script copies it and only changes colors, counts,
speeds and sizes, so every effect keeps: Looping off, Stop Action Destroy,
Max Particles 50, fade-out and shrink over lifetime. Run from the project:

    python3 Tools/make_effects.py
"""
import random
import re

FX = "Assets/Effects/"
MATERIAL = "{fileID: 2100000, guid: 08288fcd6ca304f09b7687e9200914f2, type: 2}"  # FxAdditive

# name: duration, colors (min, max), lifetime, speed, size, gravity, count, shape (type, radius)
# shape type: 10 = Circle (flat ring in the 2D plane), 0 = Sphere
EFFECTS = {
    "HitFx":         (0.5, ((1, 0.85, 0.3), (1, 0.45, 0.1)), (0.2, 0.4), (4, 8), (0.08, 0.18), 0,    20, (10, 0.1)),
    "EnemyDeathFx":  (0.6, ((1, 0.35, 0.2), (1, 0.85, 0.4)), (0.3, 0.5), (3, 9), (0.1, 0.25), 0.5,  30, (10, 0.3)),
    "PlayerDeathFx": (0.6, ((0.4, 0.8, 1), (1, 1, 1)),       (0.3, 0.5), (3, 8), (0.1, 0.22), 0.5,  30, (10, 0.3)),
    "CoinFx":        (0.4, ((1, 0.9, 0.2), (1, 1, 0.7)),     (0.2, 0.35), (1.5, 3), (0.05, 0.12), -0.2, 12, (10, 0.2)),
    "HeartFx":       (0.4, ((1, 0.25, 0.35), (1, 0.6, 0.7)), (0.2, 0.4), (1.5, 3), (0.06, 0.14), -0.3, 14, (10, 0.2)),
    "LandDustFx":    (0.4, ((0.75, 0.7, 0.6), (0.9, 0.88, 0.8)), (0.2, 0.35), (1, 2.5), (0.08, 0.16), 0.3, 12, (10, 0.25)),
    "WinFx":         (1.0, ((0.3, 1, 0.4), (1, 0.4, 0.9)),   (0.6, 0.9), (4, 8), (0.08, 0.16), 1.0,  30, (10, 0.3)),
    "CastFx":        (0.3, ((0.4, 0.9, 1), (0.8, 0.5, 1)),   (0.12, 0.25), (1, 3), (0.06, 0.14), 0,  10, (10, 0.08)),
}


def set_minmax(t, key, lo, hi):
    """'    startSpeed:' block -> random between lo and hi."""
    i = t.index("    " + key + ":\n")
    j = t.index("maxCurve:", i)
    block = t[i:j]
    block = re.sub(r"minMaxState: \d", "minMaxState: 3", block, 1)
    block = re.sub(r"(\n\s+)scalar: [-\d.e]+", r"\g<1>scalar: %s" % hi, block, 1)
    block = re.sub(r"(\n\s+)minScalar: [-\d.e]+", r"\g<1>minScalar: %s" % lo, block, 1)
    return t[:i] + block + t[j:]


def set_value(t, key, value):
    i = t.index("    " + key + ":\n")
    j = t.index("maxCurve:", i)
    block = re.sub(r"(\n\s+)scalar: [-\d.e]+", r"\g<1>scalar: %s" % value, t[i:j], 1)
    return t[:i] + block + t[j:]


def color(c):
    return "{r: %s, g: %s, b: %s, a: 1}" % c


def make(name, template, spec):
    dur, (c1, c2), life, speed, size, gravity, count, (shape, radius) = spec
    t = template

    # new local file IDs, so Unity sees a different prefab
    for old in set(re.findall(r"&(-?\d+)\n", t)):
        t = t.replace(old, str(random.randint(10**17, 9 * 10**17)))

    t = re.sub(r"(?m)^  m_Name: .*$", "  m_Name: " + name, t, 1)
    t = re.sub(r"(?m)^  lengthInSec: .*$", "  lengthInSec: %s" % dur, t, 1)

    # start color: random between two colors
    i = t.index("    startColor:\n")
    j = t.index("maxGradient:", i)
    block = t[i:j]
    block = re.sub(r"minMaxState: \d", "minMaxState: 2", block, 1)
    block = re.sub(r"minColor: \{[^}]*\}", "minColor: " + color(c1), block, 1)
    block = re.sub(r"maxColor: \{[^}]*\}", "maxColor: " + color(c2), block, 1)
    t = t[:i] + block + t[j:]

    t = set_minmax(t, "startLifetime", *life)
    t = set_minmax(t, "startSpeed", *speed)
    t = set_minmax(t, "startSize", *size)
    t = set_value(t, "gravityModifier", gravity)

    # one burst at time 0
    i = t.index("countCurve:")
    t = t[:i] + re.sub(r"scalar: [\d.]+", "scalar: %d" % count, t[i:i + 200], 1) + t[i + 200:]

    i = t.index("  ShapeModule:")
    t = t[:i] + re.sub(r"\n    type: \d+", "\n    type: %d" % shape, t[i:i + 300], 1) + t[i + 300:]
    i = t.index("    radius:\n", t.index("  ShapeModule:"))
    t = t[:i] + re.sub(r"value: [\d.]+", "value: %s" % radius, t[i:i + 60], 1) + t[i + 60:]

    # renderer: additive material, drawn above the characters
    t = re.sub(r"(  m_Materials:\n  - ).*", r"\g<1>" + MATERIAL, t, 1)
    t = re.sub(r"(?m)^  m_SortingOrder: .*$", "  m_SortingOrder: 10", t, 1)
    return t


def guid_of(path):
    for line in open(path):
        if line.startswith("guid:"):
            return line.split()[1]
    return None


if __name__ == "__main__":
    random.seed(13)
    template = open(FX + "HitFx.prefab").read()
    meta_template = open(FX + "HitFx.prefab.meta").read()
    import os
    for name, spec in EFFECTS.items():
        # Never rewrite an effect that exists: new file IDs would break the
        # links to it in Juice.prefab (found this when adding CastFx)
        if os.path.exists(FX + name + ".prefab"):
            print("skip", name, "(exists)")
            continue
        open(FX + name + ".prefab", "w").write(make(name, template, spec))
        meta = FX + name + ".prefab.meta"
        try:
            open(meta).close()
        except FileNotFoundError:
            g = "%032x" % random.getrandbits(128)
            open(meta, "w").write(re.sub(r"guid: \w+", "guid: " + g, meta_template))
        print("made", name, guid_of(meta))
