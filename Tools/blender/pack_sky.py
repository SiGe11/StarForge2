"""pack_sky.py -- packs a Poly Haven pure-sky HDRI into the game's day sky.

  Blender --background --factory-startup --python-exit-code 1 --python Tools/blender/pack_sky.py -- \
      <src.hdr> <out.exr> <out.json> [--fill F|photo] [--balance photo|sun] [--plant-roll DEG]

The scene's reflections and its ambient light are baked from this picture (MapBuilder: Skybox/Panoramic,
AmbientMode.Skybox); the RTS camera looks down and hardly ever shows the sky itself, so the picture is
made for those two uses:

  - rolled so its sun stands at the azimuth of the game's sun (MapBuilder's light; Unity's panoramic
    mapping, u = 0.5 - atan2(z, x) / 2 pi);
  - its sun disc clamped to the brightest sky: the directional light is the sun, and a disc left in
    would light everything twice and put a second highlight in the steel;
  - its colours kept as photographed (--balance photo, the default): the shade then has the sky's own
    blue, which for this sky is the old ambient's within 2% (blue over red 1.72 on a face looking up,
    1.70 before), the cool fill against the warm sun the look was tuned on. `--balance sun` tints the
    whole picture so the photographed sun has the game sun's amber: the first pack did, and the shade
    lost most of its blue (1.20);
  - scaled so a surface facing up gets, from the baked probe, F times the light the old three-colour
    ambient gave it (--fill, default 1: the fill as it was tuned). `--fill photo` scales it instead so
    the photograph's own sun would be exactly the game's: the sky then stands to the sun in brightness
    too as it did in the photograph (for this sky about 1.6 times the old fill);
  - below the horizon a flat ground, blended in over a few degrees, bright and coloured so a surface
    facing down gets what the old ambient gave it (times the ground's own gain in light under a
    brighter sky).

The old ambient's numbers are the engine's, not its three colours read as light: Unity turns the
colours to linear light and fits a probe that lights a face looking up with 0.543 of the sky colour
and 0.458 of the equator's (Editor/SkyTrials.TrilightBasis prints the fit). The first version of this
script took the sky colour's sRGB numbers as the light on such a face and came out 1.75 times too bright.

The json holds what it did and what the result should light, in Unity's axes: E / pi on the six axes,
exact (`ambient_e_over_pi`) and as an order-2 spherical-harmonics probe gives it (`probe_*`, which is
what Unity bakes and Editor/SkyTrials.Check reads back from the scene), and the photographed sun's own
light after the same scale and balance beside the game sun's (`sun_*`). --plant-roll turns the result DEG further round:
the trial's control (it must then read the sun DEG off).
"""
import bpy, sys, os, json, math, hashlib
import numpy as np

W_OUT, H_OUT = 1024, 512
SUN_GAME = (0.70, 0.78, -0.30)        # towards the sun, Unity axes (MapBuilder: the light looks along -this)
SUN_COLOUR = (1.0, 0.92, 0.82)        # MapBuilder: sun.color, as written there (sRGB)
SUN_INTENSITY = 2.95                  # MapBuilder: sun.intensity
# The three-colour ambient the scene had until 2026-12-15 (MapBuilder, sRGB as written there), and the
# engine's weights of sky, equator and ground on a face looking up (down is the mirror): SkyTrials.TrilightBasis.
OLD_SKY, OLD_EQUATOR, OLD_GROUND = (0.72, 0.82, 1.0), (0.60, 0.58, 0.60), (0.27, 0.24, 0.21)
TRI_UP = (0.5430, 0.4583, -0.0013)
CLAMP_PCT = 99.5                      # sky radiance percentile the sun is clamped to
BLEND_DEG = 6.0                       # horizon to ground
LUMA = np.array([0.2126, 0.7152, 0.0722], dtype=np.float64)


def fail(msg):
    print('pack_sky: FAIL ' + msg)
    sys.exit(1)


def load(path):
    img = bpy.data.images.load(path)
    w, h = img.size
    if w != 2 * h or w % W_OUT:
        fail('%s is %d x %d: want a 2:1 picture a whole multiple of %d wide' % (path, w, h, W_OUT))
    buf = np.empty(w * h * 4, dtype=np.float32)
    img.pixels.foreach_get(buf)
    cs = img.colorspace_settings.name
    bpy.data.images.remove(img)
    return buf.reshape(h, w, 4)[:, :, :3].astype(np.float64), cs       # row 0 = nadir


def grid(h, w):
    """Elevation per row, solid angle per texel, Unity direction per texel (panoramic mapping)."""
    v = (np.arange(h) + 0.5) / h
    u = (np.arange(w) + 0.5) / w
    el = (v - 0.5) * math.pi
    lon = (0.5 - u) * 2.0 * math.pi
    d_omega = np.cos(el) * (math.pi / h) * (2.0 * math.pi / w)
    x = np.cos(el)[:, None] * np.cos(lon)[None, :]
    z = np.cos(el)[:, None] * np.sin(lon)[None, :]
    y = np.repeat(np.sin(el)[:, None], w, axis=1)
    return el, d_omega, np.stack([x, y, z], axis=2)


def to_linear(c):
    c = np.asarray(c, dtype=np.float64)
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def sh_basis(d):
    x, y, z = d[..., 0], d[..., 1], d[..., 2]
    return np.stack([0.282095 * np.ones_like(x),
                     0.488603 * y, 0.488603 * z, 0.488603 * x,
                     1.092548 * x * y, 1.092548 * y * z, 0.315392 * (3.0 * z * z - 1.0),
                     1.092548 * x * z, 0.546274 * (x * x - y * y)], axis=-1)


SH_COS = np.array([math.pi] + [2.0 * math.pi / 3.0] * 3 + [math.pi / 4.0] * 5)


def probe(img, dirs, d_omega):
    """The picture's radiance as 9 coefficients a channel, already convolved with the cosine lobe."""
    b = sh_basis(dirs) * d_omega[:, None, None]
    return np.einsum('hwc,hwk->kc', img, b) * SH_COS[:, None]


def probe_at(coef, n):
    """E / pi the probe gives a surface with normal n."""
    return sh_basis(np.asarray(n, dtype=np.float64)) @ coef / math.pi


def irradiance(img, dirs, d_omega, n):
    """E / pi on a surface with normal n."""
    c = np.clip(dirs @ np.asarray(n, dtype=np.float64), 0.0, None) * d_omega[:, None]
    return (img * c[:, :, None]).sum(axis=(0, 1)) / math.pi


def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    plant, fill, balance = 0.0, '1', 'photo'
    if '--plant-roll' in argv:
        i = argv.index('--plant-roll')
        plant = float(argv[i + 1])
        del argv[i:i + 2]
    if '--fill' in argv:
        i = argv.index('--fill')
        fill = argv[i + 1]
        del argv[i:i + 2]
    if '--balance' in argv:
        i = argv.index('--balance')
        balance = argv[i + 1]
        del argv[i:i + 2]
    if len(argv) != 3 or balance not in ('photo', 'sun') or (fill != 'photo' and not 0.2 <= float(fill) <= 4.0):
        fail('usage: pack_sky.py -- <src.hdr> <out.exr> <out.json> [--fill F|photo] [--balance photo|sun] [--plant-roll DEG]')
    src, out_exr, out_json = argv
    img, cs = load(src)
    h, w, _ = img.shape
    el, d_omega, dirs = grid(h, w)
    lum = img @ LUMA

    # The sun: the disc's texels (over a quarter of the peak), weighted by what they send.
    peak = lum.max()
    disc = lum > 0.25 * peak
    wgt = (lum * d_omega[:, None])[disc]
    sun_dir = (dirs[disc] * wgt[:, None]).sum(axis=0)
    sun_dir /= np.linalg.norm(sun_dir)
    sun_el = math.degrees(math.asin(sun_dir[1]))
    if sun_el < 20.0 or disc.sum() > 0.001 * h * w:
        fail('no clear sun found (elevation %.1f, %d texels over a quarter of the peak)' % (sun_el, disc.sum()))

    # Clamp the sun to the bright sky, hue kept; what is cut off is the sun's own light and colour.
    up = el > 0.0
    order = np.argsort(lum[up], axis=None)
    cum = np.cumsum(np.repeat(d_omega[up], w)[order])
    clamp = float(lum[up].ravel()[order][np.searchsorted(cum, CLAMP_PCT / 100.0 * cum[-1])])
    over = lum > clamp
    over[~up] = False
    cut = img[over] * (1.0 - clamp / lum[over])[:, None]
    row = np.nonzero(over)[0]
    sun_rgb = (cut * d_omega[row][:, None]).sum(axis=0)             # the sun's light on a plane facing it, / pi below
    sun_e = sun_rgb / math.pi
    sun_hue = sun_rgb / sun_rgb.max()
    if sun_hue.min() < 0.5:
        fail('the sun measures an odd colour %s' % np.round(sun_hue, 3))
    img[over] *= (clamp / lum[over])[:, None]

    # White balance: none (the sky's own colours), or the photograph's sun made the game's sun.
    wb = to_linear(SUN_COLOUR) / sun_hue if balance == 'sun' else np.ones(3)
    img *= wb

    # Roll the sun to the game's azimuth (and the planted control further).
    u_now = 0.5 - math.atan2(sun_dir[2], sun_dir[0]) / (2.0 * math.pi)
    u_want = 0.5 - math.atan2(SUN_GAME[2], SUN_GAME[0]) / (2.0 * math.pi) - plant / 360.0
    shift = int(round((u_want - u_now) * w))
    img = np.roll(img, shift, axis=1)

    # Down to the game's size (box filter, linear light).
    f = w // W_OUT
    img = img.reshape(H_OUT, f, W_OUT, f, 3).mean(axis=(1, 3))
    el, d_omega, dirs = grid(H_OUT, W_OUT)

    # The picture is the sky above a flat ground, the two blended over a few degrees below the horizon:
    # s x sky + ground colour x ground. Both are scaled against what the baked probe will light, since
    # that is what the game uses.
    t = np.clip(-np.degrees(el) / BLEND_DEG, 0.0, 1.0)
    t = (t * t * (3.0 - 2.0 * t))[:, None, None]
    sky = img * (1.0 - t)
    flat = np.repeat(t, W_OUT, axis=1)                               # the ground at unit radiance
    up_n, down_n = (0, 1, 0), (0, -1, 0)
    c_sky, c_flat = probe(sky, dirs, d_omega), probe(np.repeat(flat, 3, axis=2), dirs, d_omega)
    u_sky, d_sky = probe_at(c_sky, up_n), probe_at(c_sky, down_n)    # per channel
    u_flat, d_flat = float(probe_at(c_flat, up_n)[0]), float(probe_at(c_flat, down_n)[0])
    old = [to_linear(c) for c in (OLD_SKY, OLD_EQUATOR, OLD_GROUND)]
    old_up = TRI_UP[0] * old[0] + TRI_UP[1] * old[1] + TRI_UP[2] * old[2]
    old_down = TRI_UP[2] * old[0] + TRI_UP[1] * old[1] + TRI_UP[0] * old[2]
    game_sun = to_linear(SUN_COLOUR)
    sun_flat = float(game_sun @ LUMA) * SUN_INTENSITY * (SUN_GAME[1] / np.linalg.norm(SUN_GAME))   # the sun on level ground, / pi

    def solve(up_lum, down_rgb):
        # s x u_sky + g x u_flat = up (luminance); s x d_sky + g x d_flat = down (a channel at a time).
        s = (up_lum - u_flat * float(down_rgb @ LUMA) / d_flat) / float(u_sky @ LUMA - u_flat * (d_sky @ LUMA) / d_flat)
        return s, (down_rgb - s * d_sky) / d_flat

    if fill == 'photo':
        scale = float(1.0 / ((sun_e * wb) @ LUMA / (game_sun @ LUMA * SUN_INTENSITY)))
        up_lum = scale * float(u_sky @ LUMA)                          # the ground's small share comes in below
        for _ in range(4):
            gain = (sun_flat + up_lum) / (sun_flat + float(old_up @ LUMA))
            ground = (old_down * gain - scale * d_sky) / d_flat
            up_lum = scale * float(u_sky @ LUMA) + float(ground @ LUMA) * u_flat
    else:
        up_lum = float(fill) * float(old_up @ LUMA)
        gain = (sun_flat + up_lum) / (sun_flat + float(old_up @ LUMA))
        scale, ground = solve(up_lum, old_down * gain)
    if scale <= 0.0 or ground.min() <= 0.0:
        fail('no sky scale and ground colour give these targets (scale %.3f, ground %s)' % (scale, np.round(ground, 4)))
    img = sky * scale + flat * ground[None, None, :]

    # What it should light, and where its brightest part now stands.
    axes = {'+x': (1, 0, 0), '-x': (-1, 0, 0), '+y': (0, 1, 0), '-y': (0, -1, 0), '+z': (0, 0, 1), '-z': (0, 0, -1)}
    ambient = {k: [round(float(c), 5) for c in irradiance(img, dirs, d_omega, n)] for k, n in axes.items()}
    coef = probe(img, dirs, d_omega)
    sh = {k: [round(float(c), 5) for c in probe_at(coef, n)] for k, n in axes.items()}
    # The probe's lean: E(n) - E(-n) holds only its first-order part, which points at the brighter sky.
    lean = np.array([np.asarray(sh['+' + a]) @ LUMA - np.asarray(sh['-' + a]) @ LUMA for a in 'xyz'])
    sun_after = sun_e * wb * scale
    game_e = game_sun * SUN_INTENSITY
    old_side = 0.1146 * old[0] + 0.7708 * old[1] + 0.1146 * old[2]
    lum = img @ LUMA
    top = lum >= np.quantile(lum[el > 0.0], 0.999)
    top[el <= 0.0] = False
    wgt = (lum * d_omega[:, None])[top]
    bright = (dirs[top] * wgt[:, None]).sum(axis=0)
    bright /= np.linalg.norm(bright)
    game = np.asarray(SUN_GAME) / np.linalg.norm(SUN_GAME)
    az = lambda d: math.degrees(math.atan2(d[2], d[0]))
    az_off = (az(bright) - az(game) + 180.0) % 360.0 - 180.0

    # Write, and read it back: the file must hold these numbers (a view transform would not).
    out = bpy.data.images.new('sky_day', W_OUT, H_OUT, alpha=False, float_buffer=True)
    rgba = np.concatenate([img, np.ones((H_OUT, W_OUT, 1))], axis=2).astype(np.float32)
    out.pixels.foreach_set(rgba.ravel())
    st = bpy.context.scene.render.image_settings
    st.media_type = 'IMAGE'
    st.file_format = 'OPEN_EXR'
    st.color_mode = 'RGB'
    st.color_depth = '16'
    st.exr_codec = 'ZIP'
    os.makedirs(os.path.dirname(os.path.abspath(out_exr)), exist_ok=True)
    out.save_render(out_exr, scene=bpy.context.scene)
    back, _ = load_any(out_exr)
    err = float(np.abs(back - img).max() / max(1e-6, np.abs(img).max()))
    rel = float((np.abs(back - img) / np.maximum(np.abs(img), 0.05)).max())
    if back.shape != img.shape or rel > 0.004:
        fail('the written file reads back differently (worst relative difference %.4f)' % rel)

    rec = {
        'source': os.path.basename(src),
        'source_md5': hashlib.md5(open(src, 'rb').read()).hexdigest(),
        'source_colourspace': cs,
        'size': [W_OUT, H_OUT],
        'sun_elevation_deg': round(sun_el, 2),
        'sun_game_elevation_deg': round(math.degrees(math.asin(game[1])), 2),
        'sun_hue': [round(float(c), 4) for c in sun_hue],
        'sun_e_over_pi_before': [round(float(c), 4) for c in sun_e],
        'clamp_before_scale': round(clamp, 4),
        'white_balance': [round(float(c), 4) for c in wb],
        'balance': balance,
        'roll_texels_at_source': shift,
        'scale': round(scale, 4),
        'fill': fill,
        'fill_over_old': round(float(probe_at(probe(img, dirs, d_omega), up_n) @ LUMA / (old_up @ LUMA)), 4),
        'ground': [round(float(c), 5) for c in ground],
        'old_ambient_up': [round(float(c), 5) for c in old_up],
        'old_ambient_down': [round(float(c), 5) for c in old_down],
        'sun_on_level_ground_e_over_pi': round(sun_flat, 4),
        'planted_roll_deg': plant,
        'brightest_azimuth_off_deg': round(az_off, 2),
        'brightest_elevation_deg': round(math.degrees(math.asin(bright[1])), 2),
        'ambient_e_over_pi': ambient,
        'probe_px': sh['+x'], 'probe_nx': sh['-x'], 'probe_py': sh['+y'], 'probe_ny': sh['-y'],
        'probe_pz': sh['+z'], 'probe_nz': sh['-z'],
        'probe_lean_azimuth_deg': round(math.degrees(math.atan2(lean[2], lean[0])), 2),
        'probe_lean_elevation_deg': round(math.degrees(math.atan2(lean[1], math.hypot(lean[0], lean[2]))), 2),
        'sun_game_azimuth_deg': round(az(game), 2),
        'sun_photo_e_over_pi': [round(float(c), 4) for c in sun_after],
        'sun_game_e_over_pi': [round(float(c), 4) for c in game_e],
        'sun_photo_over_game': round(float(sun_after @ LUMA / (game_e @ LUMA)), 3),
        'sky_mean_radiance': [round(float(c), 4) for c in (img[el > 0.0] * d_omega[el > 0.0][:, None, None]).sum(axis=(0, 1)) / (d_omega[el > 0.0].sum() * W_OUT)],
        'peak_radiance': round(float(lum.max()), 3),
        'readback_worst_relative': round(rel, 5),
        'exr_md5': hashlib.md5(open(out_exr, 'rb').read()).hexdigest(),
    }
    with open(out_json, 'w') as fh:
        json.dump(rec, fh, indent=1, sort_keys=True)
        fh.write('\n')
    print('pack_sky: sun at %.1f deg (game %.1f), clamp %.2f, wb %s, scale %.3f, roll %d, peak %.2f'
          % (sun_el, rec['sun_game_elevation_deg'], clamp, rec['white_balance'], scale, shift, rec['peak_radiance']))
    print('pack_sky: brightest sky %.2f deg of azimuth off the game sun, at %.1f deg up; read back within %.5f'
          % (az_off, rec['brightest_elevation_deg'], rel))
    print('pack_sky: ambient E/pi  up %s  down %s  +x %s  -x %s  +z %s  -z %s'
          % tuple(ambient[k] for k in ('+y', '-y', '+x', '-x', '+z', '-z')))
    print('pack_sky: as a probe    up %s  down %s  +x %s  -x %s  +z %s  -z %s'
          % tuple(sh[k] for k in ('+y', '-y', '+x', '-x', '+z', '-z')))
    print('pack_sky: fill %s: up-facing light %.2f of the old ambient\'s (old up %s, sideways %s, down %s), ground %s'
          % (fill, rec['fill_over_old'], np.round(old_up, 3), np.round(old_side, 3), np.round(old_down, 3), np.round(ground, 3)))
    print('pack_sky: the probe leans to azimuth %.1f (game sun %.1f), %.1f deg up; photographed sun %.2f of the game sun\'s light'
          % (rec['probe_lean_azimuth_deg'], rec['sun_game_azimuth_deg'], rec['probe_lean_elevation_deg'], rec['sun_photo_over_game']))
    print('pack_sky: wrote %s (%d bytes) and %s' % (out_exr, os.path.getsize(out_exr), out_json))


def load_any(path):
    img = bpy.data.images.load(path)
    w, h = img.size
    buf = np.empty(w * h * 4, dtype=np.float32)
    img.pixels.foreach_get(buf)
    cs = img.colorspace_settings.name
    bpy.data.images.remove(img)
    return buf.reshape(h, w, 4)[:, :, :3].astype(np.float64), cs


main()
