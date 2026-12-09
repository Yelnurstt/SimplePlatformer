"""Rebuilds Level1 and BossLevel as side-scrolling runs, like Level2.

Level2 was made by hand in Unity. This script copies its pieces (ground with
grass, small platform, spike, coin, heart) into the other two scenes at new
positions, so all three levels use the same objects and settings.
It also gives both scenes the CameraFollow camera of Level2 (camera size 5,
background as a child of the camera so it moves with it).

Run once from the project folder, with Unity CLOSED (Unity would overwrite
the scene files when it saves):

    python3 Tools/make_levels.py

The layouts below are the level design: x = left/right, y = height (m).
Ground top is at y = -2.5. The player jumps about 3.2 m high and 5 m far.
"""
import random
import re

SCENES = "Assets/Scenes/"
HDR = re.compile(r"(?m)^--- !u!(\d+) &(-?\d+)( stripped)?\n")
REF = re.compile(r"\{fileID: (-?\d+)\}")

# ---------------------------------------------------------------- layouts
# ground: (center x, width)   platform: (x, y)   spike/coin/heart: (x, y)
LEVEL1 = dict(
    ground=[(0, 12), (12.5, 8), (24.75, 10.5), (38, 10)],
    platforms=[(2.5, -0.9), (15, -0.6), (18, -1.6), (28, -0.7), (31.5, 0.5)],
    spikes=[(13.5, -2.2), (35, -2.2)],
    coins=[(2.5, -0.1), (15, 0.2), (31.5, 1.3)],
    hearts=[(21, -2.0)],
    exit=(41.5, -1.73),
    camera_max_x=34,
)
BOSS = dict(
    ground=[(0, 12), (13, 9), (23.5, 7)],          # the arena (ArenaGround) is moved, not made
    platforms=[(7.25, -1.6), (16, -0.4), (27.75, -1.3)],
    spikes=[(15.5, -2.2), (22, -2.2)],
    coins=[],
    hearts=[(20.8, -2.0)],
    arena=(37, 16),
    boss=(41, -1.5),
    camera_max_x=36,
)

# Decorations (no collider, behind the player): (sprite, x) on the ground top
DECOR_SPRITES = {   # name: (guid, scale)
    "Bush": ("6c578cb412a2436eb895e5c915ad4761", 0.9),
    "Flowers": ("313fe132215045efab3d664e1b20ab45", 0.7),
    "Rock": ("d04eeb7d89d84e989a2f1277125e5d28", 0.6),
}
DECOR_FILE_ID = "4606908045521496030"   # the sprite inside each png (same table as Heart.png)
DECOR = {
    "Level1": [("Bush", -2.5), ("Flowers", 4.5), ("Flowers", 11), ("Bush", 15.8), ("Rock", 20.2),
               ("Bush", 22.5), ("Flowers", 27), ("Rock", 34), ("Flowers", 38.5)],
    "Level2": [("Bush", -5.5), ("Flowers", 2), ("Rock", 9), ("Bush", 17), ("Flowers", 22.5),
               ("Bush", 29.5), ("Rock", 34.5), ("Flowers", 42.5), ("Bush", 46.5)],
    "BossLevel": [("Bush", -3), ("Flowers", 3), ("Rock", 10), ("Flowers", 17), ("Bush", 26),
                  ("Rock", 30.5), ("Bush", 36), ("Flowers", 44)],
}


# ---------------------------------------------------------------- YAML tools
class Scene:
    def __init__(self, path):
        self.path = path
        text = open(path).read()
        marks = list(HDR.finditer(text))
        self.header = text[:marks[0].start()]
        self.docs = []   # [cls, id, stripped, body]
        for i, m in enumerate(marks):
            end = marks[i + 1].start() if i + 1 < len(marks) else len(text)
            self.docs.append([m.group(1), m.group(2), m.group(3) or "", text[m.end():end]])
        USED_IDS.update(d[1] for d in self.docs)

    def save(self):
        out = self.header + "".join("--- !u!%s &%s%s\n%s" % tuple(d) for d in self.docs)
        open(self.path, "w").write(out)

    def doc(self, fid):
        for d in self.docs:
            if d[1] == fid:
                return d
        raise KeyError(fid)

    def find(self, name):
        for d in self.docs:
            if d[0] == "1" and re.search(r"(?m)^  m_Name: %s$" % re.escape(name), d[3]):
                return d[1]
        raise KeyError(name)

    def comps(self, go):
        return re.findall(r"component: \{fileID: (-?\d+)\}", self.doc(go)[3])

    def comp(self, go, cls):
        for c in self.comps(go):
            if self.doc(c)[0] == cls:
                return c
        return None

    def transform(self, go):
        return self.comp(go, "4")

    def tree(self, go):
        """The GameObject, its components and all children (recursively)."""
        ids = [go] + self.comps(go)
        for child_tr in re.findall(r"- \{fileID: (-?\d+)\}", self.children_block(self.transform(go))):
            child_go = REF.search(re.search(r"m_GameObject: \{fileID: -?\d+\}", self.doc(child_tr)[3]).group(0)).group(1)
            ids += self.tree(child_go)
        return ids

    def children_block(self, tr):
        m = re.search(r"(?m)^  m_Children:(.*?)(?=^  m_Father)", self.doc(tr)[3], re.S)
        return m.group(1) if m else ""

    def roots(self):
        return [d for d in self.docs if d[3].startswith("SceneRoots:")][0]

    def remove(self, name):
        go = self.find(name)
        ids = set(self.tree(go))
        tr = self.transform(go)
        self.docs = [d for d in self.docs if d[1] not in ids]
        r = self.roots()
        r[3] = r[3].replace("  - {fileID: %s}\n" % tr, "")

    def add_root(self, tr):
        r = self.roots()
        r[3] = r[3].rstrip("\n") + "\n  - {fileID: %s}\n" % tr

    def set_pos(self, go, x, y, z=None):
        d = self.doc(self.transform(go))
        def rep(m):
            zz = m.group(3) if z is None else str(z)
            return "m_LocalPosition: {x: %s, y: %s, z: %s}" % (x, y, zz)
        d[3] = re.sub(r"m_LocalPosition: \{x: ([-\d.e]+), y: ([-\d.e]+), z: ([-\d.e]+)\}", rep, d[3], 1)

    def set_name(self, go, name):
        d = self.doc(go)
        d[3] = re.sub(r"(?m)^  m_Name: .*$", "  m_Name: " + name, d[3], 1)


USED_IDS = set()   # ids of every scene opened: a new id never repeats an old one


def new_id():
    while True:
        i = str(random.randint(1000000000, 2000000000))
        if i not in USED_IDS:
            USED_IDS.add(i)
            return i


def clone(dst, src, name, new_name, x, y):
    """Copy object `name` (with children) from scene src into dst at (x, y)."""
    go = src.find(name)
    ids = src.tree(go)
    mapping = {i: new_id() for i in ids}
    for i in ids:
        cls, _, stripped, body = src.doc(i)
        body = REF.sub(lambda m: "{fileID: %s}" % mapping.get(m.group(1), m.group(1)), body)
        dst.docs.append([cls, mapping[i], stripped, body])
    new_go = mapping[go]
    tr = dst.transform(new_go)
    d = dst.doc(tr)
    d[3] = re.sub(r"m_Father: \{fileID: -?\d+\}", "m_Father: {fileID: 0}", d[3], 1)
    dst.add_root(tr)
    dst.set_name(new_go, new_name)
    dst.set_pos(new_go, x, y)
    return new_go


def set_width(scene, go, width):
    """Ground: sprite, collider and the grass child all get the new width."""
    for c in scene.comps(go):
        d = scene.doc(c)
        if d[0] in ("212", "61"):   # SpriteRenderer, BoxCollider2D
            d[3] = re.sub(r"m_Size: \{x: [-\d.e]+, y: ([-\d.e]+)\}", r"m_Size: {x: %s, y: \1}" % width, d[3], 1)
    for child_tr in re.findall(r"- \{fileID: (-?\d+)\}", scene.children_block(scene.transform(go))):
        cgo = REF.search(re.search(r"m_GameObject: \{fileID: -?\d+\}", scene.doc(child_tr)[3]).group(0)).group(1)
        sr = scene.comp(cgo, "212")
        d = scene.doc(sr)
        d[3] = re.sub(r"m_Size: \{x: [-\d.e]+, y: ([-\d.e]+)\}", r"m_Size: {x: %s, y: \1}" % width, d[3], 1)
        scene.set_pos(cgo, 0, 0.44)


def follow_camera(dst, src, max_x):
    """Level2's CameraFollow on this scene's camera; background moves with it."""
    cam_go = dst.find("Main Camera")
    cam_tr = dst.transform(cam_go)
    player_tr = dst.transform(dst.find("Player"))

    # camera size 5, height 0.5 like Level2
    cam = dst.doc(dst.comp(cam_go, "20"))
    cam[3] = re.sub(r"orthographic size: [\d.]+", "orthographic size: 5", cam[3], 1)
    dst.set_pos(cam_go, 0, 0.5)

    if not any("CameraFollow" in d[3] and d[0] == "114" for d in dst.docs):
        src_follow = [d for d in src.docs if d[0] == "114" and "Assembly-CSharp::CameraFollow" in d[3]][0]
        fid = new_id()
        body = src_follow[3]
        body = re.sub(r"m_GameObject: \{fileID: -?\d+\}", "m_GameObject: {fileID: %s}" % cam_go, body, 1)
        body = re.sub(r"target: \{fileID: -?\d+\}", "target: {fileID: %s}" % player_tr, body, 1)
        dst.docs.append(["114", fid, "", body])
        g = dst.doc(cam_go)
        g[3] = re.sub(r"(  m_Component:\n(?:  - component: \{fileID: -?\d+\}\n)+)",
                      lambda m: m.group(1) + "  - component: {fileID: %s}\n" % fid, g[3], 1)
    for d in dst.docs:
        if d[0] == "114" and "Assembly-CSharp::CameraFollow" in d[3]:
            d[3] = re.sub(r"maxX: [-\d.e]+", "maxX: %s" % max_x, d[3], 1)

    # background: child of the camera (as in Level2), so it never ends
    src_bg_tr = src.transform(src.find("background_color_hills_0"))
    local = re.search(r"m_LocalPosition: \{[^}]*\}", src.doc(src_bg_tr)[3]).group(0)
    for d in dst.docs:
        if d[0] == "1" and re.search(r"(?m)^  m_Name: background_", d[3]):
            bg_tr = dst.transform(d[1])
            b = dst.doc(bg_tr)
            if "m_Father: {fileID: %s}" % cam_tr in b[3]:
                break
            b[3] = re.sub(r"m_LocalPosition: \{[^}]*\}", local, b[3], 1)
            b[3] = re.sub(r"m_Father: \{fileID: -?\d+\}", "m_Father: {fileID: %s}" % cam_tr, b[3], 1)
            r = dst.roots()
            r[3] = r[3].replace("  - {fileID: %s}\n" % bg_tr, "")
            c = dst.doc(cam_tr)
            if "m_Children: []" in c[3]:
                c[3] = c[3].replace("m_Children: []", "m_Children:\n  - {fileID: %s}" % bg_tr, 1)
            else:
                c[3] = c[3].replace("  m_Children:\n", "  m_Children:\n  - {fileID: %s}\n" % bg_tr, 1)
            break


def remove_generated(scene, pattern):
    names = [re.search(r"(?m)^  m_Name: (.*)$", d[3]).group(1) for d in scene.docs if d[0] == "1"]
    for n in names:
        if re.fullmatch(pattern, n):
            try:
                scene.remove(n)
            except KeyError:
                pass


def add_decor(dst, src, items):
    """Copies of the Heart without collider and script: just a picture."""
    remove_generated(dst, r"Decor_\d+")
    for i, (sprite, x) in enumerate(items):
        guid, scale = DECOR_SPRITES[sprite]
        y = round(-2.5 + 0.64 * scale - 0.05, 3)   # bottom of the picture on the ground top
        go = clone(dst, src, "Heart", "Decor_%d" % (i + 1), x, y)
        keep = []
        for c in dst.comps(go):
            cls = dst.doc(c)[0]
            if cls in ("4", "212"):
                keep.append(c)
            else:
                dst.docs = [d for d in dst.docs if d[1] != c]
        g = dst.doc(go)
        g[3] = re.sub(r"(  m_Component:\n)(?:  - component: \{fileID: -?\d+\}\n)+",
                      lambda m: m.group(1) + "".join("  - component: {fileID: %s}\n" % c for c in keep), g[3], 1)
        tr = dst.doc(dst.transform(go))
        tr[3] = re.sub(r"m_LocalScale: \{[^}]*\}", "m_LocalScale: {x: %s, y: %s, z: 1}" % (scale, scale), tr[3], 1)
        sr = dst.doc(dst.comp(go, "212"))
        sr[3] = re.sub(r"m_Sprite: \{[^}]*\}", "m_Sprite: {fileID: %s, guid: %s, type: 3}" % (DECOR_FILE_ID, guid), sr[3], 1)
        sr[3] = re.sub(r"m_SortingOrder: -?\d+", "m_SortingOrder: -1", sr[3], 1)
        sr[3] = re.sub(r"m_Color: \{[^}]*\}", "m_Color: {r: 1, g: 1, b: 1, a: 1}", sr[3], 1)   # the Heart is tinted
        g[3] = re.sub(r"(?m)^  m_Layer: \d+", "  m_Layer: 0", g[3], 1)
        g[3] = re.sub(r"(?m)^  m_TagString: .*", "  m_TagString: Untagged", g[3], 1)


def ensure_shooter(dst, src):
    """Level1's player gets the same PlayerShooter as in Level2 (it had a FIRE button but no shooting)."""
    if any(d[0] == "114" and "Assembly-CSharp::PlayerShooter" in d[3] for d in dst.docs):
        return
    shooter = [d for d in src.docs if d[0] == "114" and "Assembly-CSharp::PlayerShooter" in d[3]][0]
    pg = dst.find("Player")
    fid = new_id()
    dst.docs.append(["114", fid, "", re.sub(r"m_GameObject: \{fileID: -?\d+\}", "m_GameObject: {fileID: %s}" % pg, shooter[3], 1)])
    g = dst.doc(pg)
    g[3] = re.sub(r"(  m_Component:\n(?:  - component: \{fileID: -?\d+\}\n)+)",
                  lambda m: m.group(1) + "  - component: {fileID: %s}\n" % fid, g[3], 1)


def build(dst, src, layout, remove):
    remove_generated(dst, r"(Ground|Platform|Spike|Coin|Heart)_\d+")   # running again rebuilds, never doubles
    for name in remove:
        try:
            dst.remove(name)
        except KeyError:
            pass
    for i, (x, w) in enumerate(layout["ground"]):
        go = clone(dst, src, "Ground_3", "Ground_%d" % (i + 1), x, -3)
        set_width(dst, go, w)
    for i, (x, y) in enumerate(layout["platforms"]):
        clone(dst, src, "Platform_3", "Platform_%d" % (i + 1), x, y)
    for i, (x, y) in enumerate(layout["spikes"]):
        clone(dst, src, "Spike", "Spike_%d" % (i + 1), x, y)
    for i, (x, y) in enumerate(layout["coins"]):
        clone(dst, src, "Coin_2", "Coin_%d" % (i + 1), x, y)
    for i, (x, y) in enumerate(layout["hearts"]):
        clone(dst, src, "Heart", "Heart_%d" % (i + 1), x, y)


if __name__ == "__main__":
    random.seed(14)
    level2 = Scene(SCENES + "Level2.unity")
    add_decor(level2, level2, DECOR["Level2"])
    level2.save()
    print("Level2 decorations done")

    s = Scene(SCENES + "Level1.unity")
    build(s, level2, LEVEL1, ["Ground_Left", "Ground_Right", "Platform_1", "Platform_2",
                               "Spike", "Coin", "Coin_2", "Coin_3", "Heart"])
    s.set_pos(s.find("ExitGate"), *LEVEL1["exit"])
    follow_camera(s, level2, LEVEL1["camera_max_x"])
    ensure_shooter(s, level2)
    add_decor(s, level2, DECOR["Level1"])
    s.save()
    print("Level1 done")

    s = Scene(SCENES + "BossLevel.unity")
    build(s, level2, BOSS, [])
    arena = s.find("ArenaGround")
    s.set_pos(arena, BOSS["arena"][0], -3)
    set_width(s, arena, BOSS["arena"][1])
    s.set_pos(s.find("Boss"), *BOSS["boss"])
    follow_camera(s, level2, BOSS["camera_max_x"])
    add_decor(s, level2, DECOR["BossLevel"])
    s.save()
    print("BossLevel done")
