#!/usr/bin/env python3
"""Download the third-party source art StarForge is built from.

    python3 Tools/fetch_assets.py

    python3 Tools/fetch_assets.py island_tree_01 ...   # just these Poly Haven assets
    python3 Tools/fetch_assets.py --jangafx [name ...] # just the EmberGen simulations
    python3 Tools/fetch_assets.py --mocap              # just the Quaternius packs, the music and 100STYLE's crouch

Textures, rock scans and scanned trees come from Poly Haven (https://polyhaven.com), sound effects from Kenney
(https://kenney.nl), and from OpenGameArt (https://opengameart.org) the music,
the animated animals (by Quaternius) and the recorded gunshots, tree falls and
wood breaks the weapons and felled trees are built from; all CC0: free to use, modify and
redistribute, no attribution required (credited in README anyway). One is not: 100STYLE's
walking (Ian Mason, https://www.ianxmason.com/100style/) is CC BY 4.0 and must be credited.
Files land in Art/Source/polyhaven/<id>/ outside Assets/, so Unity never imports
the raw scans; Tools/blender/pack_textures.py and build_rocks.py turn them
into what the game uses, and those outputs are what the repository keeps.
Art/Source/ itself is ignored by git: this script fetches it again, checking
every file against the md5 Poly Haven publishes, and skips files already there.

Art/Source/polyhaven/manifest.json records, per asset, its authors, licence and
real-world size (texture dimensions in metres), which the packers read.
"""
import hashlib
import json
import os
import sys
import urllib.request

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Art", "Source", "polyhaven")
API = "https://api.polyhaven.com"

# Ground textures: colour, OpenGL normal, displacement (height, for blending
# the layers) and roughness, at 1k. At the closest zoom the camera sees about
# 65 texels per metre of ground, so 1k over a 3-7 m tile is already enough.
TEXTURES = {
    "coast_sand_rocks_02": "meadow: earth, moss and small stones (the layer grass grows on)",
    "forest_ground_04": "main ground: grey-brown stony dirt",
    "aerial_rocks_02": "cliffs: grey rock slabs with moss in the cracks",
    "coast_sand_01": "shores and dry ridges: grey-beige sand",
    "rocky_trail": "gravel (spare)",
    "cliff_side": "stratified cliff (spare)",
}
TEXTURE_MAPS = ["Diffuse", "nor_gl", "Displacement", "Rough"]

# Scanned rocks, as glTF with 1k textures; build_rocks.py decimates them.
MODELS = {
    "rock_moss_set_02": "boulders: grey, mossy",
    "rock_moss_set_01": "boulders: warmer, lichen",
    "boulder_01": "large outcrop",
}


# Scanned trees, shrubs and a fern, as .blend with 1k textures (smaller than the
# glTF for the big ones: the .bin of a fir alone can be 470 MB). Millions of triangles
# each, of individual leaves; Tools/blender/bake_tree_sprays.py (the fern:
# bake_scanned_flora.py) keeps their trunks and branches, decimated, and renders
# their leaves into leaf cards.
FLORA = {
    "island_tree_01": "TREE_BROAD: a gnarled broadleaf with a full crown (its twigs also on BUSH)",
    "fir_sapling_medium": "TREE_PINE: young firs, boughs to the ground",
    "tree_small_02": "TREE_TALL: a slender broadleaf",
    "jacaranda_tree": "TREE_BIRCH: a light, feathery crown (drawn with birch bark)",
    "searsia_burchellii": "BUSH: dense, rounded shrubs",
    "searsia_lucida": "BUSH_FLOWER: leafy shrubs (tinted with blossom in the game)",
    "fern_02": "FERN: three ferns",
}


# Sky photographs (HDRI, CC0). The day sky is packed by blender/pack_sky.py into
# Art/Textures/sky_day.exr: the scene's reflections and ambient light come from it.
HDRIS = {
    "kloofendal_48d_partly_cloudy_puresky": "day sky: reflections and ambient light",
}

# Kenney's CC0 sound packs (https://kenney.nl), unpacked into Art/Source/kenney/;
# Tools/make_audio.py picks the effects it uses from them.
KENNEY = {
    "sci-fi-sounds": "https://kenney.nl/media/pages/assets/sci-fi-sounds/6b296f9ecf-1677589334/kenney_sci-fi-sounds.zip",
    "impact-sounds": "https://kenney.nl/media/pages/assets/impact-sounds/87b4ddecda-1677589768/kenney_impact-sounds.zip",
    "interface-sounds": "https://kenney.nl/media/pages/assets/interface-sounds/fa43c1dd4d-1677589452/kenney_interface-sounds.zip",
}


# Music from OpenGameArt, all CC0: file name: (page, author, title).
# The calm set is deliberately warm and major-key: the minor piano loops that
# used to sit here (Kistol's Snowfall, pauliuw's The Field Of Dreams) sounded
# unsettling under a quiet base.
MUSIC = {
    "cinematic-calm.wav": ("at-home-orchestral", "wolfgang", "At Home (orchestral)"),
    "first_light_particles_0.wav": ("first-light-particles-%E2%80%93-cc0-atmospheric-pianoambient-track",
                                    "yoiyami", "First Light Particles"),
    "Contemplation.mp3": ("contemplation-0", "Joth", "Contemplation"),
    "Insistent.ogg": ("insistent-background-loop", "yd", "Insistent: background loop"),
    "battleThemeA.mp3": ("battle-theme-a", "cynicmusic", "Battle Theme A"),
    # More of each mood (2026-11-20): three calm, two tension, three combat.
    "Peaceful%20Forest.wav": ("peaceful-forest", "Samza", "Peaceful Forest"),
    "001_Synthwave_4k.mp3": ("calm-ambient-1-synthwave-4k", "cynicmusic", "Calm Ambient 1 (Synthwave 4k)"),
    "Calm1%20-%20A%20Place%20I%20Call%20Home.ogg": ("jrpg-pack-4-calm", "Juhani Junkala (SubspaceAudio)",
                                                    "JRPG Pack 4 Calm: A Place I Call Home"),
    "Pressure.ogg": ("pressure", "yd", "Pressure"),
    "Menace.ogg": ("menace", "yd", "Menace"),
    "determined_pursuit_loop.wav": ("determined-pursuit-epic-orchestra-loop", "Emma_MA",
                                    "Determined Pursuit (epic orchestra loop)"),
    "Juhani%20Junkala%20-%20Epic%20Boss%20Battle%20%5BSeamlessly%20Looping%5D.wav": ("boss-battle-music",
        "Juhani Junkala (SubspaceAudio)", "Boss Battle Music"),
    "QaziJamJam.wav": ("qazijamjam-orchestral-battle-theme", "Emma_MA", "QaziJamJam (orchestral battle theme)"),
}



# Recorded sound from OpenGameArt, all CC0: the Free Firearm Sound Library (Ben
# Jaszczak, Brian Nelson, Kevin Heras, Matthew Nanney; every gun recorded from
# beside the shooter and again at a distance), a tree being chopped down
# (kheetor), a tree creaking (AntumDeluge) and rubberduck's wood and breaking
# packs. Tools/make_audio.py builds the game's guns and tree falls from them.
SFX = {
    "Prepared%20SFX%20Library.7z": "firearms.7z",
    "sfx_breaking_and_falling.zip": "sfx_breaking_and_falling.zip",
    "100-CC0-wood-metal-SFX.zip": "100-CC0-wood-metal-SFX.zip",
    "chop-tree-fall.ogg": "chop-tree-fall.ogg",
    "tree_creak.ogg": "tree_creak.ogg",
}

# Animated low-poly animals by Quaternius (CC0), from OpenGameArt.
QUATERNIUS = {
    "Animals_Pack_by_Quaternius": "https://opengameart.org/sites/default/files/Animals%20Pack%20by%20Quaternius.zip",
    "Animal_Pack_Vol.2_by_Quaternius": "https://opengameart.org/sites/default/files/Animal%20Pack%20Vol.2%20by%20%40Quaternius.zip",
    # The cow the Biolab's Gorehorn is made from (Tools/blender/build_creatures.py).
    "Farm_Animals_by_Quaternius": "https://opengameart.org/sites/default/files/Farm%20Animals%20by%20%40Quaternius.zip",
    # Universal Animation Library, his own CC0 upload (never the copy on his site, whose newer licence forbids
    # passing the files on): the soldiers' falls (Tools/blender/build_soldier_rig.py).
    "Universal_Animation_Library": "https://opengameart.org/sites/default/files/universal_animation_librarystandard.zip",
}


# JangaFX's free EmberGen simulations, OpenVDB sequences, CC0
# (https://jangafx.com/software/embergen/download/free-vdb-animations: "licensed as CC0
# (Public Domain)"). Hosted on MediaFire; the page carries the direct link.
# Tools/blender/render_flipbooks.py renders them into the fire and explosion flipbooks.
JANGAFX = {
    "SmallCampfire": "https://www.mediafire.com/file/9xx9icyomy2txv7/SmallCampfireVDB.zip/file",
    "GroundExplosion": "https://www.mediafire.com/file/vm64xg0vta64qgl/GroundExplosionVDB.zip/file",
}


def fetch_jangafx(only=None):
    import re
    import subprocess
    out = os.path.join(ROOT, "Art", "Source", "jangafx")
    os.makedirs(out, exist_ok=True)
    for name, page in JANGAFX.items():
        folder = os.path.join(out, name)
        if (only and name not in only) or os.path.isdir(folder):
            continue
        req = urllib.request.Request(page, headers={"User-Agent": "Mozilla/5.0"})
        with urllib.request.urlopen(req, timeout=60) as r:
            html = r.read().decode("utf-8", "replace")
        m = re.search(r'href="(https://download[^"]+)"', html)
        if not m:
            raise RuntimeError(f"{page}: no download link on the page")
        url = m.group(1)
        archive = os.path.join(out, name + os.path.splitext(url)[1])
        req = urllib.request.Request(url, headers={"User-Agent": "Mozilla/5.0"})
        with urllib.request.urlopen(req, timeout=3600) as r, open(archive + ".part", "wb") as f:
            while True:
                block = r.read(1 << 22)
                if not block:
                    break
                f.write(block)
        os.replace(archive + ".part", archive)
        print(f"  jangafx {name}  {os.path.getsize(archive) / 1e6:.1f} MB")
        verify_archive(archive)   # unpinned (deleted after unpacking): prints its hash
        # zip and rar alike: macOS's tar (libarchive) reads both.
        os.makedirs(folder + ".part", exist_ok=True)
        subprocess.run(["tar", "-xf", archive, "-C", folder + ".part"], check=True)
        os.replace(folder + ".part", folder)
        os.remove(archive)


def fetch_sfx():
    """The recorded sound the weapons and the falling trees are built from."""
    import subprocess
    import zipfile
    out = os.path.join(ROOT, "Art", "Source", "sfx")
    os.makedirs(out, exist_ok=True)
    for src, name in SFX.items():
        path = os.path.join(out, name)
        folder = os.path.join(out, os.path.splitext(name)[0])
        if os.path.exists(path) or os.path.isdir(folder):
            continue
        req = urllib.request.Request("https://opengameart.org/sites/default/files/" + src,
                                     headers={"User-Agent": "StarForge-fetch/1.0"})
        with urllib.request.urlopen(req, timeout=900) as r, open(path, "wb") as f:
            f.write(r.read())
        print(f"  sfx {name}  {os.path.getsize(path) / 1e6:.1f} MB")
        verify_archive(path)
        if name.endswith(".zip"):
            os.makedirs(folder, exist_ok=True)
            with zipfile.ZipFile(path) as z:
                z.extractall(folder)
        elif name.endswith(".7z"):
            # No 7z in the standard library; macOS's tar (libarchive) reads it.
            os.makedirs(folder, exist_ok=True)
            subprocess.run(["tar", "-xf", path, "-C", folder], check=True)


def fetch_plain():
    import urllib.parse
    import zipfile
    music = os.path.join(ROOT, "Art", "Source", "music")
    os.makedirs(music, exist_ok=True)
    for f, (page, author, title) in MUSIC.items():
        path = os.path.join(music, urllib.parse.unquote(f))
        if os.path.exists(path):
            continue
        req = urllib.request.Request("https://opengameart.org/sites/default/files/" + f, headers={"User-Agent": "StarForge-fetch/1.0"})
        with urllib.request.urlopen(req, timeout=300) as r, open(path, "wb") as out:
            out.write(r.read())
        print(f"  music {title} by {author}  {os.path.getsize(path) / 1e6:.1f} MB")
    animals = os.path.join(ROOT, "Art", "Source", "quaternius")
    os.makedirs(animals, exist_ok=True)
    for name, url in QUATERNIUS.items():
        folder = os.path.join(animals, name)
        if os.path.isdir(folder):
            continue
        zpath = folder + ".zip"
        req = urllib.request.Request(url, headers={"User-Agent": "StarForge-fetch/1.0"})
        with urllib.request.urlopen(req, timeout=300) as r, open(zpath, "wb") as out:
            out.write(r.read())
        verify_archive(zpath)
        with zipfile.ZipFile(zpath) as z:
            z.extractall(folder)
        print(f"  quaternius {name}  {os.path.getsize(zpath) / 1e6:.1f} MB")


# Quaternius's "Easy Animated Enemy Pack" (CC0, https://quaternius.itch.io/animated-easy-enemies:
# "FBX, OBJ and Blend formats and CC0 license"): the spider, frog and wasp the Biolab's
# creatures are made from. It is only on itch.io, free as "name your own price": the
# download goes through itch's own no-payment flow (a csrf token from the purchase page,
# a download page, then a short-lived file link), which this follows.
# Kay Lousberg's "KayKit Character Animations" (CC0: its details table and its License.txt) comes
# the same way: the skeleton and the legs' and trunk's motion Tools/blender/build_soldier_rig.py
# puts under the rigged soldier.
ITCH_PACKS = {
    "Easy_Enemy_Pack": ("https://quaternius.itch.io/animated-easy-enemies", 1254673, "quaternius"),
    "KayKit_Character_Animations": ("https://kaylousberg.itch.io/kaykit-character-animations", 15799903, "kaykit"),
}

# Blender Studio's asset bundles, CC0 1.0 (each asset's own licence field in the bundle; the bundle
# page says so too, but answers scripts with a bot check): name: (page, zip on Blender's own server).
# The night's still celebrant (Tools/blender/build_celebrant.py) is its "Body Female - Stylized"; the field
# celebrants' and vigil-sister's faces and hands (Tools/blender/build_celebrant_rig.py) its "Body Female - Realistic".
BLENDER_BUNDLES = {
    "human-base-meshes-bundle-v1.4.1": ("https://www.blender.org/download/demo/asset-bundles/human-base-meshes/",
                                        "https://download.blender.org/demo/asset-bundles/human-base-meshes/human-base-meshes-bundle-v1.4.1.zip"),
}


def fetch_blender_bundles():
    import zipfile
    out = os.path.join(ROOT, "Art", "Source", "blender_studio")
    os.makedirs(out, exist_ok=True)
    for name, (page, url) in BLENDER_BUNDLES.items():
        if os.path.isdir(os.path.join(out, name)):
            continue
        zpath = os.path.join(out, name + ".zip")
        req = urllib.request.Request(url, headers={"User-Agent": "StarForge-fetch/1.0"})
        with urllib.request.urlopen(req, timeout=600) as rsp, open(zpath, "wb") as o:
            o.write(rsp.read())
        verify_archive(zpath)
        with zipfile.ZipFile(zpath) as z:
            z.extractall(out)
        print(f"  blender studio {name}  {os.path.getsize(zpath) / 1e6:.1f} MB")

# Recorded sound from Freesound, CC0 1.0 (each sound page's licence link): the hq previews, which
# need no account; file name: (page, author, title). Tools/make_audio.py --bells builds from them.
FREESOUND = {
    "847110_14079354-hq.mp3": ("https://freesound.org/s/847110/", "TSP-Talk", "Short Church Bell Ring with Rural Ambience & Birds"),
    "685679_13504080-hq.mp3": ("https://freesound.org/s/685679/", "xkeril", "Humming in A Minor"),
}


def fetch_freesound():
    out = os.path.join(ROOT, "Art", "Source", "freesound")
    os.makedirs(out, exist_ok=True)
    for f, (page, author, title) in FREESOUND.items():
        path = os.path.join(out, f)
        if os.path.exists(path):
            continue
        url = f"https://cdn.freesound.org/previews/{f.split('_')[0][:-3]}/{f}"
        req = urllib.request.Request(url, headers={"User-Agent": "StarForge-fetch/1.0"})
        with urllib.request.urlopen(req, timeout=120) as r, open(path, "wb") as o:
            o.write(r.read())
        print(f"  freesound {title} by {author}  {os.path.getsize(path) / 1e6:.1f} MB")


def fetch_itch():
    import http.cookiejar
    import re
    import urllib.parse
    import zipfile
    for name, (page, upload, sub) in ITCH_PACKS.items():
        out = os.path.join(ROOT, "Art", "Source", sub)
        os.makedirs(out, exist_ok=True)
        folder = os.path.join(out, name)
        if os.path.isdir(folder):
            continue
        jar = http.cookiejar.CookieJar()
        web = urllib.request.build_opener(urllib.request.HTTPCookieProcessor(jar))
        web.addheaders = [("User-Agent", "Mozilla/5.0 (StarForge-fetch/1.0)")]

        def token(html):
            return re.search(r'name="csrf_token" value="([^"]+)"', html).group(1)

        html = web.open(page + "/purchase", timeout=60).read().decode("utf-8", "replace")
        body = urllib.parse.urlencode({"csrf_token": token(html)}).encode()
        dl = json.loads(web.open(page + "/download_url", data=body, timeout=60).read())["url"]
        html = web.open(dl, timeout=60).read().decode("utf-8", "replace")
        body = urllib.parse.urlencode({"csrf_token": token(html)}).encode()
        url = json.loads(web.open(f"{page}/file/{upload}?source=game_download", data=body, timeout=60).read())["url"]
        zpath = folder + ".zip"
        with urllib.request.urlopen(url, timeout=300) as r, open(zpath, "wb") as f:
            f.write(r.read())
        verify_archive(zpath)
        with zipfile.ZipFile(zpath) as z:
            z.extractall(folder)
        print(f"  {sub} {name}  {os.path.getsize(zpath) / 1e6:.1f} MB")


# Cinzel (SIL OFL 1.1, the font's own name table and OFL.txt in its repository): the HUD's
# headings since 2026-11-24. The two static TTFs are committed as downloaded
# (Assets/StarForge/UI/Fonts/), their licence text as LICENSES/OFL-1.1-Cinzel.txt. Inter and
# Roboto Mono, committed earlier, were downloaded by hand from the pages THIRD-PARTY.md names.
FONTS = {
    "cinzel": ("https://raw.githubusercontent.com/NDISCOVER/Cinzel/master/",
               ["fonts/ttf/Cinzel-Regular.ttf", "fonts/ttf/Cinzel-Bold.ttf", "OFL.txt"]),
}


# Ian Mason's 100STYLE motion capture, CC BY 4.0 (https://www.ianxmason.com/100style/ and the Zenodo record
# both state it): only its Crouched style is taken, for the soldiers' legs. The dataset is one 1.5 GB zip, so its
# directory and these members alone are read over HTTP ranges; each member's CRC is checked by zipfile, and the
# zip's size stands for the pin (the record is versioned: v1).
STYLE100 = {
    "100STYLE_Crouched": ("https://zenodo.org/records/8127870/files/100STYLE.zip?download=1", 1468515354, "Crouched_"),
}


class RangeFile:
    """A file on a server that answers ranges, as zipfile reads one."""
    def __init__(self, url):
        self.url, self.at = url, 0
        self.size = int(self._get(0, 0).headers["Content-Range"].split("/")[1])

    def _get(self, a, b):
        req = urllib.request.Request(self.url, headers={"User-Agent": "StarForge-fetch/1.0", "Range": f"bytes={a}-{b}"})
        r = urllib.request.urlopen(req, timeout=300)
        if r.status != 206:
            raise RuntimeError(f"{self.url}: no ranges (HTTP {r.status})")
        return r

    def seekable(self):
        return True

    def tell(self):
        return self.at

    def seek(self, to, whence=0):
        self.at = to if whence == 0 else (self.at + to if whence == 1 else self.size + to)
        return self.at

    def read(self, n=-1):
        n = self.size - self.at if n is None or n < 0 else min(n, self.size - self.at)
        if n <= 0:
            return b""
        with self._get(self.at, self.at + n - 1) as r:
            data = r.read()
        self.at += len(data)
        return data


def fetch_100style():
    import io
    import zipfile
    out = os.path.join(ROOT, "Art", "Source", "mocap")
    for name, (url, size, prefix) in STYLE100.items():
        folder = os.path.join(out, name)
        if os.path.isdir(folder):
            continue
        far = RangeFile(url)
        if far.size != size:
            sys.exit(f"{name}: the archive is {far.size} bytes, not {size}: not the version checked")
        os.makedirs(folder + ".part", exist_ok=True)
        # Buffered: zipfile reads the directory and a member in small pieces, each else a request.
        far.readable, far.writable, far.closed = (lambda: True), (lambda: False), False
        far.readinto = lambda b: _into(far, b)
        far.flush = far.close = lambda: None
        with zipfile.ZipFile(io.BufferedReader(far, 1 << 22)) as z:
            for info in z.infolist():
                base = os.path.basename(info.filename)
                if (base.startswith(prefix) and base.endswith(".bvh")) or base in ("Frame_Cuts.csv", "Dataset_List.csv"):
                    with open(os.path.join(folder + ".part", base), "wb") as f:
                        f.write(z.read(info))
                    print(f"  100style {base}  {info.file_size / 1e6:.1f} MB")
        os.replace(folder + ".part", folder)


def _into(far, b):
    data = far.read(len(b))
    b[:len(data)] = data
    return len(data)


def fetch_fonts():
    for name, (base, files) in FONTS.items():
        folder = os.path.join(ROOT, "Art", "Source", "fonts", name)
        os.makedirs(folder, exist_ok=True)
        for f in files:
            path = os.path.join(folder, os.path.basename(f))
            if os.path.exists(path):
                continue
            req = urllib.request.Request(base + f, headers={"User-Agent": "StarForge-fetch/1.0"})
            with urllib.request.urlopen(req, timeout=120) as r, open(path, "wb") as out:
                out.write(r.read())
            print(f"  font {name} {os.path.basename(f)}  {os.path.getsize(path) / 1e3:.0f} KB")


def fetch_kenney():
    import zipfile
    out = os.path.join(ROOT, "Art", "Source", "kenney")
    os.makedirs(out, exist_ok=True)
    for name, url in KENNEY.items():
        folder = os.path.join(out, f"kenney_{name}")
        if os.path.isdir(folder):
            continue
        zpath = folder + ".zip"
        req = urllib.request.Request(url, headers={"User-Agent": "StarForge-fetch/1.0"})
        with urllib.request.urlopen(req, timeout=300) as r, open(zpath, "wb") as f:
            f.write(r.read())
        verify_archive(zpath)
        with zipfile.ZipFile(zpath) as z:
            z.extractall(folder)
        print(f"  kenney {name}  {os.path.getsize(zpath) / 1e6:.1f} MB")


# SHA-256 of the archives whose source URL is stable (versioned or content-addressed), taken from the copies first
# fetched (trust on first use, 2026-12-08): a fetch whose archive differs is refused before it is unpacked, so a
# swapped or tampered download cannot slip into Art/Source. An archive with no pin here is reported, not refused.
PINS = {
    "Universal_Animation_Library.zip": "18ff1a7215f4852b320203e8aaf02a1578b5c8eef9027fbaedfcedc7b85a3ac2",
    "kenney_impact-sounds.zip": "029d734af1582474edf3a694d1b0cebc97c1c152f2f39fa34d4c2bafc5de77f8",
    "kenney_interface-sounds.zip": "f2193d072726d6758a5f7871b2dcc54dcce0d5c35c6f0a62f92549b327c81232",
    "kenney_sci-fi-sounds.zip": "119340f351a5098ad814f78719438c0da355a9ce8a4c8a3af6a8d48aa3d49e04",
    "Animal_Pack_Vol.2_by_Quaternius.zip": "6d8f6789d65dbdb352ebad98a4209f26b41b384e87d81bc05e9ca76139db1248",
    "Animals_Pack_by_Quaternius.zip": "b3268015beed5d1e1d745e004a37ca2ec215e6ac1bf37541f91c1908c58a2e39",
    "Farm_Animals_by_Quaternius.zip": "9ff42b7e2445eaf259e4734c08172637db92e4b59a6145909ac56d946152c39b",
    "human-base-meshes-bundle-v1.4.1.zip": "811f43accbb31a88266d932f8f5563b2d13586fca0ba2693aad1f5fe582b3515",
    "firearms.7z": "cc1ab5a99a0a365105c7c5dd783f4b0b1fe90938114d3ceec53856bfe005f7d6",
    "sfx_breaking_and_falling.zip": "e6ee04d91c5f4d30cfda1260d2c9d1faf96fda36319287215fbd07bcb1a80451",
    "100-CC0-wood-metal-SFX.zip": "be6eba63b03409ac0c77787a956b1503a7c186403d04aef9725c52644a4b7878",
}


def verify_archive(zpath):
    """Checks a downloaded archive against PINS (deleting it and exiting on a mismatch); an unpinned one prints its hash."""
    name = os.path.basename(zpath)
    h = hashlib.sha256()
    with open(zpath, "rb") as f:
        for block in iter(lambda: f.read(1 << 20), b""):
            h.update(block)
    got = h.hexdigest()
    want = PINS.get(name)
    if want is None:
        print(f"  unpinned archive {name}: sha256 {got}")
    elif got != want:
        os.remove(zpath)
        sys.exit(f"{name}: sha256 {got} is not the pinned {want}; archive deleted, nothing unpacked")


def get_json(url):
    req = urllib.request.Request(url, headers={"User-Agent": "StarForge-fetch/1.0"})
    with urllib.request.urlopen(req, timeout=60) as r:
        return json.load(r)


def md5(path):
    h = hashlib.md5()
    with open(path, "rb") as f:
        for block in iter(lambda: f.read(1 << 20), b""):
            h.update(block)
    return h.hexdigest()


def fetch(url, path, want_md5, size):
    if os.path.exists(path) and md5(path) == want_md5:
        return False
    os.makedirs(os.path.dirname(path), exist_ok=True)
    req = urllib.request.Request(url, headers={"User-Agent": "StarForge-fetch/1.0"})
    with urllib.request.urlopen(req, timeout=300) as r, open(path + ".part", "wb") as f:
        f.write(r.read())
    got = md5(path + ".part")
    if got != want_md5:
        os.remove(path + ".part")
        raise RuntimeError(f"{url}: md5 {got}, expected {want_md5}")
    os.replace(path + ".part", path)
    print(f"  {os.path.relpath(path, ROOT)}  {size / 1e6:.1f} MB")
    return True


def main():
    manifest = {}
    total = 0
    only = [a for a in sys.argv[1:] if not a.startswith("-")]
    if "--jangafx" in sys.argv:
        fetch_jangafx(only)
        return
    if "--mocap" in sys.argv:
        fetch_plain()
        fetch_100style()
        return
    for aid, role in {**TEXTURES, **MODELS, **FLORA, **HDRIS}.items():
        if only and aid not in only:
            continue
        info = get_json(f"{API}/info/{aid}")
        files = get_json(f"{API}/files/{aid}")
        entry = {
            "name": info.get("name", aid),
            "role": role,
            "type": "texture" if aid in TEXTURES else ("flora" if aid in FLORA else ("hdri" if aid in HDRIS else "model")),
            "authors": sorted(info.get("authors", {}).keys()),
            "license": "CC0 1.0",
            "source": f"https://polyhaven.com/a/{aid}",
            "files": {},
        }
        if "dimensions" in info:
            entry["dimensions_m"] = [round(d / 1000.0, 3) for d in info["dimensions"]]
        print(aid)
        if aid in TEXTURES:
            for m in TEXTURE_MAPS:
                fmt = "png" if m == "Displacement" else "jpg"   # 8-bit JPEG bands the height
                f = files[m]["1k"][fmt]
                name = os.path.basename(f["url"])
                fetch(f["url"], os.path.join(OUT, aid, name), f["md5"], f["size"])
                entry["files"][m] = name
                total += f["size"]
        elif aid in HDRIS:
            f = files["hdri"]["2k"]["hdr"]      # 2k: packed down to 1024 x 512
            name = os.path.basename(f["url"])
            fetch(f["url"], os.path.join(OUT, aid, name), f["md5"], f["size"])
            entry["files"]["hdri"] = name
            entry["md5"] = f["md5"]
            total += f["size"]
        else:
            fmt = "blend" if aid in FLORA else "gltf"
            g = files[fmt]["1k"][fmt]
            name = os.path.basename(g["url"])
            fetch(g["url"], os.path.join(OUT, aid, name), g["md5"], g["size"])
            entry["files"][fmt] = name
            total += g["size"]
            for rel, f in g["include"].items():
                fetch(f["url"], os.path.join(OUT, aid, rel), f["md5"], f["size"])
                total += f["size"]
        manifest[aid] = entry
    os.makedirs(OUT, exist_ok=True)
    path = os.path.join(OUT, "manifest.json")
    if only and os.path.exists(path):
        # A partial fetch adds to the manifest instead of replacing it.
        with open(path) as f:
            manifest = {**json.load(f), **manifest}
    with open(path, "w") as f:
        json.dump(manifest, f, indent=2)
    print(f"{len(manifest)} assets, {total / 1e6:.1f} MB, in {os.path.relpath(OUT, ROOT)}")
    if only:
        return
    fetch_kenney()
    fetch_sfx()
    fetch_plain()
    fetch_100style()
    fetch_itch()
    fetch_freesound()
    fetch_blender_bundles()
    fetch_jangafx()
    fetch_fonts()


if __name__ == "__main__":
    sys.exit(main())
