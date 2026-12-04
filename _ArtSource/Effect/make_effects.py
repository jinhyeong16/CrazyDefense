# Blender 안에서 실행한다. 이펙트마다 씬을 하나 만들고 프레임을 렌더한다.
# 출력: OUT_DIR/<이름>/<이름>_0001.png ... 그리고 effects.blend
import bpy, math, os, random

OUT_DIR = os.environ.get("FX_OUT_DIR", r"C:\Project\CrazyDefense\_ArtSource\Effect\frames")
BLEND_PATH = os.path.join(os.path.dirname(OUT_DIR), "effects.blend")
ONLY = os.environ.get("FX_ONLY", "")
FRAME_SCALE = 1.5


def lin(c):
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def rgb(hex_color):
    h = hex_color.lstrip("#")
    return tuple(lin(int(h[i:i + 2], 16) / 255.0) for i in (0, 2, 4))


def lerp(a, b, t):
    return a + (b - a) * t


def clamp01(t):
    return max(0.0, min(1.0, t))


def seg(t, a, b):
    return clamp01((t - a) / (b - a))


def mix(c1, c2, t):
    return tuple(lerp(c1[i], c2[i], t) for i in range(3))


def out_cubic(t):
    return 1 - (1 - t) ** 3


def material(name, soft):
    mat = bpy.data.materials.get(name)
    if mat:
        return mat
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    mat.surface_render_method = 'BLENDED'
    mat.use_backface_culling = False
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    mixer = nt.nodes.new("ShaderNodeMixShader")
    transparent = nt.nodes.new("ShaderNodeBsdfTransparent")
    emission = nt.nodes.new("ShaderNodeEmission")
    info = nt.nodes.new("ShaderNodeObjectInfo")
    nt.links.new(info.outputs["Color"], emission.inputs["Color"])
    nt.links.new(transparent.outputs[0], mixer.inputs[1])
    nt.links.new(emission.outputs[0], mixer.inputs[2])
    nt.links.new(mixer.outputs[0], out.inputs["Surface"])
    if soft:
        coord = nt.nodes.new("ShaderNodeTexCoord")
        gradient = nt.nodes.new("ShaderNodeTexGradient")
        gradient.gradient_type = 'SPHERICAL'
        power = nt.nodes.new("ShaderNodeMath")
        power.operation = 'POWER'
        power.inputs[1].default_value = 1.6
        mul = nt.nodes.new("ShaderNodeMath")
        mul.operation = 'MULTIPLY'
        nt.links.new(coord.outputs["Object"], gradient.inputs["Vector"])
        nt.links.new(gradient.outputs["Fac"], power.inputs[0])
        nt.links.new(power.outputs[0], mul.inputs[0])
        nt.links.new(info.outputs["Alpha"], mul.inputs[1])
        nt.links.new(mul.outputs[0], mixer.inputs["Fac"])
    else:
        nt.links.new(info.outputs["Alpha"], mixer.inputs["Fac"])
    return mat


def mesh(name, verts, faces):
    data = bpy.data.meshes.get(name)
    if data:
        return data
    data = bpy.data.meshes.new(name)
    data.from_pydata([(x, y, 0.0) for x, y in verts], [], faces)
    data.update()
    return data


def disc_mesh(n=40):
    verts = [(0.0, 0.0)] + [(math.cos(i / n * math.tau), math.sin(i / n * math.tau)) for i in range(n)]
    return mesh("fx_disc", verts, [(0, 1 + i, 1 + (i + 1) % n) for i in range(n)])


def ring_mesh(inner, n=48):
    verts = []
    for i in range(n):
        a = i / n * math.tau
        verts.append((math.cos(a), math.sin(a)))
        verts.append((math.cos(a) * inner, math.sin(a) * inner))
    faces = [(2 * i, 2 * ((i + 1) % n), 2 * ((i + 1) % n) + 1, 2 * i + 1) for i in range(n)]
    return mesh("fx_ring_%d" % int(inner * 100), verts, faces)


def spike_mesh():
    return mesh("fx_spike", [(0.0, 0.0), (0.35, 0.5), (1.0, 0.0), (0.35, -0.5)], [(0, 1, 2, 3)])


def star_mesh(points=4, inner=0.28):
    verts = [(0.0, 0.0)]
    for i in range(points * 2):
        r = 1.0 if i % 2 == 0 else inner
        a = i / (points * 2) * math.tau + math.pi / 2
        verts.append((math.cos(a) * r, math.sin(a) * r))
    n = points * 2
    return mesh("fx_star_%d" % points, verts, [(0, 1 + i, 1 + (i + 1) % n) for i in range(n)])


def crescent_mesh(span=2.4, thickness=0.34, n=24):
    verts = []
    for i in range(n + 1):
        a = -span / 2 + span * i / n
        inner = 1.0 - thickness * math.sin(math.pi * i / n)
        verts.append((math.cos(a), math.sin(a)))
        verts.append((math.cos(a) * inner, math.sin(a) * inner))
    return mesh("fx_crescent", verts, [(2 * i, 2 * i + 2, 2 * i + 3, 2 * i + 1) for i in range(n)])


def quad_mesh():
    return mesh("fx_quad", [(-1, -1), (1, -1), (1, 1), (-1, 1)], [(0, 1, 2, 3)])


class Effect:
    def __init__(self, name, frames, size):
        self.name = name
        self.frames = frames if frames == 1 else int(round(frames * FRAME_SCALE))
        frames = self.frames
        self.size = size
        self.tracks = []
        old = bpy.data.scenes.get(name)
        if old:
            for o in list(old.objects):
                bpy.data.objects.remove(o, do_unlink=True)
            bpy.data.scenes.remove(old)
        self.scene = bpy.data.scenes.new(name)
        cam_data = bpy.data.cameras.new(name + "_cam")
        cam_data.type = 'ORTHO'
        cam_data.ortho_scale = 2.0
        cam = bpy.data.objects.new(name + "_cam", cam_data)
        cam.location = (0, 0, 10)
        self.scene.collection.objects.link(cam)
        self.scene.camera = cam
        r = self.scene.render
        r.engine = 'BLENDER_EEVEE'
        r.film_transparent = True
        r.resolution_x = size
        r.resolution_y = size
        r.resolution_percentage = 100
        r.image_settings.file_format = 'PNG'
        r.image_settings.color_mode = 'RGBA'
        self.scene.view_settings.view_transform = 'Standard'
        self.scene.frame_start = 1
        self.scene.frame_end = frames
        self.depth = 0.0

    def add(self, mesh_data, soft, fn, outline=0.0):
        """fn(t) -> dict(x, y, sx, sy, rot, color, alpha). t 는 0..1. outline 은 캐릭터 그림처럼 두르는 어두운 테두리 두께"""
        if outline > 0.0:
            spike = mesh_data.name == "fx_spike"

            def rim(t):
                v = dict(fn(t))
                sx = v.get("sx", v.get("s", 1.0))
                sy = v.get("sy", v.get("s", 1.0))
                if abs(sx) < 0.001 or abs(sy) < 0.001:
                    return v
                grow = outline * 2 if spike else outline
                v.pop("s", None)
                v["sx"] = sx + math.copysign(grow, sx)
                v["sy"] = sy + math.copysign(grow, sy)
                if spike:
                    rot = v.get("rot", 0.0)
                    v["x"] = v.get("x", 0.0) - math.cos(rot) * outline
                    v["y"] = v.get("y", 0.0) - math.sin(rot) * outline
                v["color"] = OUTLINE
                return v
            self.add(mesh_data, False, rim)
        self.depth += 0.01
        o = bpy.data.objects.new("%s_%02d" % (self.name, len(self.tracks)), mesh_data)
        if len(mesh_data.materials) == 0:
            mesh_data.materials.append(None)
        o.material_slots[0].link = 'OBJECT'
        o.material_slots[0].material = material("fx_soft" if soft else "fx_flat", soft)
        self.scene.collection.objects.link(o)
        self.tracks.append((o, fn, self.depth))

    def bake(self):
        for o, fn, depth in self.tracks:
            for f in range(1, self.frames + 1):
                t = (f - 1) / max(1, self.frames - 1)
                v = fn(t)
                sx = v.get("sx", v.get("s", 1.0))
                sy = v.get("sy", v.get("s", 1.0))
                alpha = clamp01(v.get("alpha", 1.0))
                hidden = alpha <= 0.001 or abs(sx) < 0.0001 or abs(sy) < 0.0001
                o.location = (v.get("x", 0.0), v.get("y", 0.0), depth)
                o.scale = (sx if not hidden else 0.0001, sy if not hidden else 0.0001, 1.0)
                o.rotation_euler = (0, 0, v.get("rot", 0.0))
                c = v.get("color", (1, 1, 1))
                o.color = (c[0], c[1], c[2], alpha)
                for path in ("location", "scale", "rotation_euler", "color"):
                    o.keyframe_insert(path, frame=f)

    def render(self):
        folder = os.path.join(OUT_DIR, self.name)
        os.makedirs(folder, exist_ok=True)
        bpy.context.window_manager.windows[0].scene = self.scene
        for f in range(1, self.frames + 1):
            self.scene.frame_set(f)
            self.scene.render.filepath = os.path.join(folder, "%s_%04d.png" % (self.name, f))
            bpy.ops.render.render(write_still=True)


WHITE = rgb("#ffffff")
OUTLINE = rgb("#1d1626")
CREAM = rgb("#fff3b0")
GOLD = rgb("#ffd34d")
ORANGE = rgb("#ff8a2a")
RED = rgb("#c8321e")
DARK = rgb("#3a2420")
SMOKE = rgb("#cfc8d8")
SMOKE_DARK = rgb("#6f6880")


def make_hit():
    e = Effect("fx_hit", 8, 128)
    e.add(disc_mesh(), True, lambda t: dict(s=lerp(0.95, 0.3, t), alpha=1 - seg(t, 0.2, 0.8), color=mix(WHITE, GOLD, t)))
    e.add(ring_mesh(0.9), False, lambda t: dict(s=lerp(0.25, 0.95, out_cubic(t)), alpha=1 - seg(t, 0.2, 0.8), color=CREAM))
    rnd = random.Random(1)
    for i in range(9):
        a = i / 9 * math.tau + rnd.uniform(-0.2, 0.2)
        length = rnd.uniform(0.45, 0.75)
        width = rnd.uniform(0.07, 0.12)

        def fn(t, a=a, length=length, width=width):
            d = lerp(0.1, 0.55, out_cubic(t))
            return dict(x=math.cos(a) * d, y=math.sin(a) * d, sx=length * (1 - seg(t, 0.3, 1.0)), sy=width * (1 - t * 0.6), rot=a,
                        color=mix(CREAM, ORANGE, seg(t, 0.2, 1.0)), alpha=1 - seg(t, 0.7, 1.0))
        e.add(spike_mesh(), False, fn)
    e.add(star_mesh(4, 0.2), False, lambda t: dict(s=lerp(0.75, 0.0, seg(t, 0.0, 0.6)), rot=0.4, color=WHITE))
    return e


GREEN = rgb("#4ec96a")
GREEN_PALE = rgb("#d6ffe0")
CYAN = rgb("#5ad0ff")
CYAN_PALE = rgb("#e0f8ff")
PURPLE = rgb("#b06aff")
PURPLE_DEEP = rgb("#4a1f7a")


def make_slash():
    e = Effect("fx_slash", 7, 128)
    e.add(crescent_mesh(), False, lambda t: dict(s=lerp(0.7, 0.95, out_cubic(t)), rot=lerp(1.1, -0.5, out_cubic(t)),
                                                 alpha=1 - seg(t, 0.45, 1.0), color=mix(WHITE, CREAM, t)), outline=0.035)
    e.add(crescent_mesh(), False, lambda t: dict(s=lerp(0.5, 0.78, out_cubic(t)), rot=lerp(1.5, -0.2, out_cubic(t)),
                                                 alpha=0.7 * (1 - seg(t, 0.3, 0.85)), color=CREAM))
    e.add(star_mesh(4, 0.14), False, lambda t: dict(x=0.45, y=0.0, s=lerp(0.5, 0.0, seg(t, 0.1, 0.7)), rot=0.5, color=WHITE))
    return e


def spark(name, pale, color, spikes, seed):
    e = Effect(name, 7, 128)
    e.add(disc_mesh(), True, lambda t: dict(s=lerp(0.6, 0.2, t), alpha=1 - seg(t, 0.1, 0.7), color=mix(WHITE, color, t)))
    rnd = random.Random(seed)
    for i in range(spikes):
        a = i / spikes * math.tau + rnd.uniform(-0.25, 0.25)
        length = rnd.uniform(0.3, 0.5)

        def fn(t, a=a, length=length):
            d = lerp(0.08, 0.5, out_cubic(t))
            return dict(x=math.cos(a) * d, y=math.sin(a) * d, sx=length * (1 - seg(t, 0.3, 1.0)), sy=0.06, rot=a,
                        color=mix(pale, color, seg(t, 0.1, 0.8)), alpha=1 - seg(t, 0.7, 1.0))
        e.add(spike_mesh(), False, fn)
    e.add(star_mesh(4, 0.14), False, lambda t: dict(s=lerp(0.7, 0.0, seg(t, 0.0, 0.7)), color=mix(WHITE, pale, t)))
    return e


def make_hit_arrow():
    return spark("fx_hit_arrow", GREEN_PALE, GREEN, 5, 3)


def make_hit_magic():
    e = Effect("fx_hit_magic", 9, 128)
    e.add(disc_mesh(), True, lambda t: dict(s=lerp(0.5, 0.9, out_cubic(t)), alpha=0.8 * (1 - seg(t, 0.2, 0.9)), color=mix(CYAN_PALE, CYAN, t)))
    e.add(ring_mesh(0.88), False, lambda t: dict(s=lerp(0.2, 0.92, out_cubic(t)), alpha=1 - seg(t, 0.4, 1.0), color=CYAN_PALE))
    e.add(ring_mesh(0.8), False, lambda t: dict(s=lerp(0.1, 0.6, out_cubic(seg(t, 0.2, 1.0))), alpha=seg(t, 0.2, 0.3) * (1 - seg(t, 0.6, 1.0)), color=CYAN))
    rnd = random.Random(5)
    for i in range(6):
        a = i / 6 * math.tau + rnd.uniform(-0.3, 0.3)
        size = rnd.uniform(0.1, 0.17)

        def fn(t, a=a, size=size):
            d = lerp(0.2, 0.72, out_cubic(t))
            return dict(x=math.cos(a) * d, y=math.sin(a) * d, s=size * math.sin(clamp01(t) * math.pi), rot=t * 2.0, color=WHITE)
        e.add(star_mesh(4, 0.22), False, fn)
    return e


def make_hit_dark():
    e = Effect("fx_hit_dark", 8, 128)
    e.add(disc_mesh(), True, lambda t: dict(s=lerp(0.95, 0.35, out_cubic(t)), alpha=0.9 * (1 - seg(t, 0.5, 1.0)), color=mix(PURPLE, PURPLE_DEEP, t)))
    e.add(ring_mesh(0.84), False, lambda t: dict(s=lerp(0.95, 0.3, out_cubic(t)), alpha=1 - seg(t, 0.5, 0.9), color=PURPLE))
    rnd = random.Random(7)
    for i in range(7):
        a = i / 7 * math.tau + rnd.uniform(-0.2, 0.2)
        length = rnd.uniform(0.35, 0.6)

        def fn(t, a=a, length=length):
            u = seg(t, 0.25, 1.0)
            d = lerp(0.1, 0.55, out_cubic(u))
            return dict(x=math.cos(a) * d, y=math.sin(a) * d, sx=length * u * (1 - seg(t, 0.7, 1.0)), sy=0.08, rot=a, color=mix(WHITE, PURPLE, u))
        e.add(spike_mesh(), False, fn)
    e.add(disc_mesh(), False, lambda t: dict(s=lerp(0.28, 0.0, seg(t, 0.2, 0.8)), color=PURPLE_DEEP))
    return e


def poof(name, dark, light):
    e = Effect(name, 10, 128)
    rnd = random.Random(2)
    puffs = [(0.0, 0.0, 0.42)]
    for i in range(6):
        a = i / 6 * math.tau + rnd.uniform(-0.3, 0.3)
        puffs.append((math.cos(a), math.sin(a) * 0.8 + 0.15, rnd.uniform(0.26, 0.36)))
    for layer in range(2):
        for dx, dy, size in puffs:
            def fn(t, dx=dx, dy=dy, size=size, layer=layer):
                d = lerp(0.05, 0.5, out_cubic(t))
                grow = lerp(0.5, 1.0, out_cubic(seg(t, 0.0, 0.35))) * (1 - seg(t, 0.45, 1.0) ** 2)
                s = size * grow
                if layer == 0:
                    return dict(x=dx * d, y=dy * d, s=s + 0.035 * min(1.0, grow * 3), color=dark, alpha=1 - seg(t, 0.8, 1.0))
                return dict(x=dx * d - s * 0.12, y=dy * d + s * 0.14, s=s * 0.86, color=mix(WHITE, light, t), alpha=1 - seg(t, 0.8, 1.0))
            e.add(disc_mesh(), False, fn)
    return e


def make_poof():
    return poof("fx_poof", SMOKE_DARK, SMOKE)


def make_hit_smoke():
    return poof("fx_hit_smoke", rgb("#4f7f45"), rgb("#9bd27a"))


def make_explosion():
    e = Effect("fx_explosion", 12, 128)
    rnd = random.Random(3)
    for i in range(5):
        a = rnd.uniform(0, math.tau)

        def smoke(t, a=a, r=rnd.uniform(0.25, 0.5), size=rnd.uniform(0.22, 0.34)):
            u = seg(t, 0.3, 1.0)
            return dict(x=math.cos(a) * r, y=math.sin(a) * r * 0.7 + u * 0.25, s=size * math.sin(clamp01(u) * math.pi) ** 0.6,
                        color=mix(DARK, SMOKE_DARK, u), alpha=0.9 * (1 - seg(t, 0.85, 1.0)) if u > 0 else 0.0)
        e.add(disc_mesh(), False, smoke)
    e.add(ring_mesh(0.86), False, lambda t: dict(s=lerp(0.2, 0.98, out_cubic(t)), alpha=1 - seg(t, 0.3, 0.9), color=CREAM))
    e.add(disc_mesh(), False, lambda t: dict(s=lerp(0.35, 0.85, out_cubic(seg(t, 0, 0.4))) * (1 - seg(t, 0.3, 0.62) ** 2),
                                               color=mix(ORANGE, RED, seg(t, 0.2, 0.8))), outline=0.035)
    e.add(disc_mesh(), False, lambda t: dict(s=lerp(0.3, 0.66, out_cubic(seg(t, 0, 0.35))) * (1 - seg(t, 0.25, 0.55) ** 2),
                                               x=-0.03, y=0.04, color=mix(GOLD, ORANGE, seg(t, 0.2, 0.7))))
    e.add(disc_mesh(), False, lambda t: dict(s=lerp(0.3, 0.45, seg(t, 0, 0.2)) * (1 - seg(t, 0.2, 0.45)), x=-0.05, y=0.07, color=WHITE))
    for i in range(10):
        a = i / 10 * math.tau + rnd.uniform(-0.15, 0.15)

        def spike(t, a=a, length=rnd.uniform(0.4, 0.7)):
            d = lerp(0.2, 0.75, out_cubic(seg(t, 0, 0.6)))
            return dict(x=math.cos(a) * d, y=math.sin(a) * d, sx=length * (1 - seg(t, 0.15, 0.65)), sy=0.09, rot=a,
                        color=mix(WHITE, GOLD, seg(t, 0, 0.5)))
        e.add(spike_mesh(), False, spike)
    e.add(disc_mesh(), True, lambda t: dict(s=1.0, alpha=1 - seg(t, 0.0, 0.25), color=WHITE))
    return e


def make_summon():
    e = Effect("fx_summon", 12, 128)
    rnd = random.Random(4)
    e.add(disc_mesh(), True, lambda t: dict(sx=lerp(0.4, 0.95, out_cubic(t)), sy=lerp(0.16, 0.36, out_cubic(t)), y=-0.55,
                                              alpha=0.9 * (1 - seg(t, 0.4, 1.0)), color=GOLD))
    e.add(ring_mesh(0.8), False, lambda t: dict(sx=lerp(0.2, 0.95, out_cubic(t)), sy=lerp(0.07, 0.34, out_cubic(t)), y=-0.55,
                                                  alpha=1 - seg(t, 0.5, 1.0), color=CREAM))
    e.add(disc_mesh(), True, lambda t: dict(sx=lerp(0.5, 0.08, out_cubic(t)), sy=1.5, y=0.2, alpha=1 - seg(t, 0.25, 0.9), color=CREAM))
    e.add(disc_mesh(), True, lambda t: dict(sx=lerp(0.22, 0.03, out_cubic(t)), sy=1.4, y=0.2, alpha=1 - seg(t, 0.35, 1.0), color=WHITE))
    for i in range(9):
        x = rnd.uniform(-0.6, 0.6)

        def sparkle(t, x=x, y0=rnd.uniform(-0.6, -0.2), rise=rnd.uniform(0.6, 1.2), size=rnd.uniform(0.08, 0.16), start=rnd.uniform(0.0, 0.35)):
            u = seg(t, start, 1.0)
            return dict(x=x * lerp(0.6, 1.0, u), y=y0 + rise * out_cubic(u), s=size * math.sin(u * math.pi) if u > 0 else 0.0,
                        rot=u * 2.0, color=mix(WHITE, GOLD, u))
        e.add(star_mesh(4, 0.25), False, sparkle)
    return e


def make_win():
    e = Effect("fx_win", 10, 128)
    rnd = random.Random(5)
    e.add(disc_mesh(), True, lambda t: dict(s=lerp(0.5, 1.0, out_cubic(t)), alpha=0.85 * (1 - seg(t, 0.3, 1.0)), color=GOLD))
    e.add(ring_mesh(0.84), False, lambda t: dict(s=lerp(0.2, 0.97, out_cubic(t)), alpha=1 - seg(t, 0.4, 1.0), color=CREAM))
    for i in range(12):
        a = i / 12 * math.tau + rnd.uniform(-0.2, 0.2)

        def star(t, a=a, far=rnd.uniform(0.55, 0.85), size=rnd.uniform(0.09, 0.17)):
            d = lerp(0.15, far, out_cubic(t))
            return dict(x=math.cos(a) * d, y=math.sin(a) * d, s=size * math.sin(clamp01(t * 0.9 + 0.1) * math.pi), rot=t * 3 + a,
                        color=mix(WHITE, GOLD, t))
        e.add(star_mesh(4, 0.3), False, star)
    e.add(star_mesh(4, 0.16), False, lambda t: dict(s=0.95 * math.sin(clamp01(seg(t, 0, 0.75)) * math.pi), rot=t * 1.2, color=mix(WHITE, CREAM, t)))
    return e


def make_trail():
    e = Effect("fx_trail", 6, 64)
    e.add(disc_mesh(), True, lambda t: dict(s=lerp(0.95, 0.3, t), alpha=0.9 * (1 - t), color=mix(CREAM, GOLD, t)))
    e.add(star_mesh(4, 0.25), False, lambda t: dict(s=lerp(0.5, 0.0, t), rot=t * 2, color=WHITE))
    return e


def make_confetti():
    e = Effect("fx_confetti", 20, 256)
    rnd = random.Random(6)
    colors = [rgb(c) for c in ("#ff6a4d", "#ffe04d", "#6bd66b", "#5db8ff", "#c58aff", "#ffffff")]
    duration = 1.0
    for i in range(80):
        def piece(t, x0=rnd.uniform(-0.75, 0.75), y0=rnd.uniform(-0.75, -0.55), vx=rnd.uniform(-0.45, 0.45), vy=rnd.uniform(1.6, 3.3),
                  spin=rnd.uniform(-9, 9), flip=rnd.uniform(6, 14), phase=rnd.uniform(0, 6.28), size=rnd.uniform(0.022, 0.04),
                  color=colors[i % 6]):
            s = t * duration
            return dict(x=x0 + vx * s, y=y0 + vy * s - 0.5 * 3.4 * s * s, sx=size * 1.5, sy=size * math.cos(phase + flip * s),
                        rot=spin * s, color=color, alpha=1 - seg(t, 0.75, 1.0))
        e.add(quad_mesh(), False, piece)
    return e


def make_glow():
    e = Effect("fx_glow", 1, 64)
    e.add(disc_mesh(), True, lambda t: dict(s=0.98, color=CREAM))
    e.add(disc_mesh(), True, lambda t: dict(s=0.5, color=WHITE))
    return e


ICE = rgb("#8fdcff")
ICE_PALE = rgb("#f0fbff")
BLUE = rgb("#3a8dde")
MINT = rgb("#bff5e0")
LEAF = rgb("#2f8f4a")
VOLT = rgb("#fff06a")
BRONZE = rgb("#c98a1a")
BLOOD = rgb("#ff4a3a")
PINK = rgb("#ff6ad5")
STEEL = rgb("#dfe6ee")
WOOD = rgb("#7a4a2a")
GEMS = [PINK, CYAN, GOLD, GREEN, PURPLE, WHITE]


def bolt_mesh():
    pts = [(0.0, 0.0), (0.22, 0.13), (0.42, -0.1), (0.63, 0.1), (0.82, -0.06), (1.0, 0.0)]
    verts = []
    for i, (x, y) in enumerate(pts):
        w = 0.055 * (1 - i / (len(pts) - 1)) + 0.012
        verts.append((x, y + w))
        verts.append((x, y - w))
    return mesh("fx_bolt", verts, [(2 * i, 2 * i + 2, 2 * i + 3, 2 * i + 1) for i in range(len(pts) - 1)])


def plus_mesh():
    a, b = 0.32, 1.0
    verts = [(-a, -b), (a, -b), (a, -a), (b, -a), (b, a), (a, a), (a, b), (-a, b), (-a, a), (-b, a), (-b, -a), (-a, -a)]
    return mesh("fx_plus", verts, [(0, 1, 6, 7), (10, 3, 4, 9)])


def burst(e, mesh_data, count, seed, colors, size, far, spin=0.0, gravity=0.0, squash=False, thin=1.0, outline=0.0):
    rnd = random.Random(seed)
    for i in range(count):
        a = i / count * math.tau + rnd.uniform(-0.3, 0.3)

        def fn(t, a=a, far=far * rnd.uniform(0.7, 1.0), size=size * rnd.uniform(0.75, 1.15), turn=rnd.uniform(-1, 1) * spin, color=colors[i % len(colors)]):
            d = lerp(0.1, far, out_cubic(t))
            s = size * math.sin(clamp01(t * 0.85 + 0.15) * math.pi) ** 0.5
            return dict(x=math.cos(a) * d, y=math.sin(a) * d - gravity * t * t, sx=s * (abs(math.cos(t * 9 + a)) * 0.8 + 0.2 if squash else 1.0), sy=s * thin,
                        rot=(a if spin == 0.0 else turn * t * 6), color=color, alpha=1 - seg(t, 0.8, 1.0))
        e.add(mesh_data, False, fn, outline=outline)


def make_hit_punch():
    e = Effect("fx_hit_punch", 7, 128)
    e.add(star_mesh(6, 0.55), False, lambda t: dict(s=lerp(0.45, 0.95, out_cubic(seg(t, 0, 0.5))) * (1 - seg(t, 0.5, 1.0) ** 2), rot=0.3, color=mix(GOLD, ORANGE, t)), outline=0.04)
    e.add(star_mesh(6, 0.55), False, lambda t: dict(s=lerp(0.3, 0.7, out_cubic(seg(t, 0, 0.5))) * (1 - seg(t, 0.4, 0.9) ** 2), rot=0.3, color=mix(WHITE, CREAM, t)))
    e.add(ring_mesh(0.8), False, lambda t: dict(s=lerp(0.3, 0.98, out_cubic(t)), alpha=1 - seg(t, 0.3, 0.9), color=WHITE))
    return e


def make_hit_claw():
    e = Effect("fx_hit_claw", 7, 128)
    a = -2.25
    dx, dy = math.cos(a), math.sin(a)
    for color, width in ((BLOOD, 0.2), (WHITE, 0.09)):
        for k in (-1, 0, 1):
            def fn(t, k=k, color=color, width=width):
                u = seg(t, 0.08 * (k + 1), 0.45 + 0.08 * (k + 1))
                return dict(x=-dx * 0.8 - dy * k * 0.3, y=-dy * 0.8 + dx * k * 0.3, sx=1.6 * out_cubic(u), sy=width * (1 - seg(t, 0.5, 1.0)), rot=a,
                            color=color, alpha=1 - seg(t, 0.7, 1.0))
            e.add(spike_mesh(), False, fn, outline=0.03 if color is BLOOD else 0.0)
    return e


def make_hit_shock():
    e = Effect("fx_hit_shock", 8, 128)
    e.add(disc_mesh(), True, lambda t: dict(s=lerp(0.9, 0.4, t), alpha=0.9 * (1 - seg(t, 0.3, 1.0)), color=mix(WHITE, VOLT, t)))
    rnd = random.Random(11)
    for i in range(6):
        def fn(t, a=i / 6 * math.tau, jitter=[rnd.uniform(-0.5, 0.5) for _ in range(8)], length=rnd.uniform(0.7, 0.95), phase=i % 2):
            f = int(round(t * 7))
            on = (f + phase) % 2 == 0 or f < 2
            return dict(sx=length * lerp(0.6, 1.0, out_cubic(t)), sy=1.0 if f % 2 == 0 else -1.0, rot=a + jitter[f], color=mix(WHITE, VOLT, t),
                        alpha=(1 - seg(t, 0.75, 1.0)) if on else 0.0)
        e.add(bolt_mesh(), False, fn)
    e.add(star_mesh(4, 0.2), False, lambda t: dict(s=lerp(0.6, 0.0, seg(t, 0.0, 0.6)), rot=0.3, color=WHITE))
    return e


def make_hit_coin():
    e = Effect("fx_hit_coin", 9, 128)
    e.add(star_mesh(4, 0.2), False, lambda t: dict(s=lerp(0.7, 0.0, seg(t, 0.0, 0.5)), color=WHITE))
    burst(e, disc_mesh(), 7, 13, [BRONZE], 0.2, 0.75, spin=1.0, gravity=0.5, squash=True, outline=0.03)
    burst(e, disc_mesh(), 7, 13, [GOLD], 0.15, 0.75, spin=1.0, gravity=0.5, squash=True)
    return e


def make_hit_ice():
    e = Effect("fx_hit_ice", 8, 128)
    e.add(disc_mesh(), True, lambda t: dict(s=lerp(0.5, 0.95, out_cubic(t)), alpha=0.8 * (1 - seg(t, 0.2, 0.9)), color=mix(ICE_PALE, ICE, t)))
    burst(e, spike_mesh(), 7, 17, [ICE, ICE_PALE, BLUE], 0.6, 0.4, thin=0.3, outline=0.025)
    e.add(star_mesh(6, 0.22), False, lambda t: dict(s=lerp(0.75, 0.0, seg(t, 0.1, 0.8)), rot=t, color=WHITE))
    return e


def make_hit_fire():
    e = Effect("fx_hit_fire", 9, 128)
    rnd = random.Random(19)
    for color_a, color_b, scale in ((ORANGE, RED, 1.0), (GOLD, ORANGE, 0.68), (WHITE, GOLD, 0.36)):
        for i in range(5):
            def fn(t, x0=(i - 2) * 0.13, rise=rnd.uniform(0.5, 0.95), size=rnd.uniform(0.3, 0.42), sway=rnd.uniform(-0.15, 0.15), color_a=color_a, color_b=color_b, scale=scale):
                return dict(x=x0 * lerp(1.0, 0.6, t) + sway * t, y=-0.35 + rise * out_cubic(t), sx=size * scale * 0.8 * (1 - seg(t, 0.3, 1.0)),
                            sy=size * scale * lerp(1.5, 2.0, t) * (1 - seg(t, 0.5, 1.0)), color=mix(color_a, color_b, t))
            e.add(disc_mesh(), False, fn, outline=0.035 if scale == 1.0 else 0.0)
    return e


def make_hit_wind():
    e = Effect("fx_hit_wind", 7, 128)
    for k in range(3):
        def fn(t, k=k):
            return dict(s=lerp(0.45, 0.9 - k * 0.12, out_cubic(t)), rot=k * 2.1 - t * 3.2, alpha=(1 - seg(t, 0.5, 1.0)) * (1.0 if k == 0 else 0.75), color=mix(WHITE, MINT, t))
        e.add(crescent_mesh(), False, fn)
    return e


def make_hit_leaf():
    e = Effect("fx_hit_leaf", 9, 128)
    e.add(disc_mesh(), True, lambda t: dict(s=lerp(0.4, 0.8, out_cubic(t)), alpha=0.7 * (1 - seg(t, 0.2, 0.8)), color=GREEN_PALE))
    burst(e, spike_mesh(), 8, 23, [GREEN, LEAF, GREEN_PALE], 0.4, 0.7, spin=1.0, gravity=0.3, thin=0.5, outline=0.025)
    return e


def make_hit_gem():
    e = Effect("fx_hit_gem", 8, 128)
    burst(e, star_mesh(2, 0.6), 7, 29, GEMS, 0.2, 0.75, spin=0.6, outline=0.03)
    e.add(star_mesh(4, 0.16), False, lambda t: dict(s=lerp(0.85, 0.0, seg(t, 0.0, 0.7)), rot=t, color=WHITE))
    return e


def make_heal():
    e = Effect("fx_heal", 18, 128)
    rnd = random.Random(31)
    for i in range(7):
        def fn(t, x=(i - 3) * 0.24 + rnd.uniform(-0.06, 0.06), y0=rnd.uniform(-0.55, -0.15), rise=rnd.uniform(0.6, 1.0), size=rnd.uniform(0.11, 0.17), start=i * 0.09):
            u = seg(t, start, min(1.0, start + 0.5))
            return dict(x=x + math.sin(u * 5 + i) * 0.03, y=y0 + rise * out_cubic(u), s=size * math.sin(u * math.pi) ** 0.5 if u > 0 else 0.0, color=mix(WHITE, GREEN, seg(u, 0.1, 0.7)))
        e.add(plus_mesh(), False, fn, outline=0.03)
    return e


def make_heal_ground():
    e = Effect("fx_heal_ground", 18, 128)
    flat = 0.42
    e.add(disc_mesh(), True, lambda t: dict(sx=lerp(0.5, 0.95, out_cubic(seg(t, 0, 0.3))), sy=lerp(0.5, 0.95, out_cubic(seg(t, 0, 0.3))) * flat, y=-0.3,
                                              alpha=0.75 * (1 - seg(t, 0.6, 1.0)), color=GREEN))
    for delay in (0.0, 0.35):
        def fn(t, delay=delay):
            u = seg(t, delay, delay + 0.6)
            return dict(sx=lerp(0.35, 0.97, out_cubic(u)), sy=lerp(0.35, 0.97, out_cubic(u)) * flat, y=-0.3, alpha=(1 - seg(u, 0.5, 1.0)) if u > 0 else 0.0, color=GREEN_PALE)
        e.add(ring_mesh(0.86), False, fn)
    return e


def make_heal_cast():
    e = Effect("fx_heal_cast", 9, 128)
    e.add(disc_mesh(), True, lambda t: dict(s=lerp(0.4, 0.95, out_cubic(t)), alpha=0.7 * (1 - seg(t, 0.2, 0.9)), color=mix(GREEN_PALE, GREEN, t)))
    e.add(ring_mesh(0.86), False, lambda t: dict(s=lerp(0.2, 0.95, out_cubic(t)), alpha=1 - seg(t, 0.4, 1.0), color=GREEN_PALE))
    e.add(ring_mesh(0.8), False, lambda t: dict(s=lerp(0.1, 0.65, out_cubic(seg(t, 0.25, 1.0))), alpha=seg(t, 0.25, 0.35) * (1 - seg(t, 0.6, 1.0)), color=GREEN))
    e.add(plus_mesh(), False, lambda t: dict(s=0.3 * math.sin(clamp01(seg(t, 0.0, 0.8)) * math.pi) ** 0.5, y=lerp(0.0, 0.25, t), color=WHITE), outline=0.035)
    burst(e, plus_mesh(), 6, 37, [GREEN_PALE, GREEN], 0.11, 0.75)
    return e


def still(name, parts):
    e = Effect(name, 1, 128)
    for mesh_data, soft, values in parts:
        e.add(mesh_data, soft, lambda t, values=values: values)
    return e


def make_projectile_ice():
    return still("projectile_ice", [(spike_mesh(), False, dict(x=-0.9, sx=1.8, sy=0.8, color=BLUE)), (spike_mesh(), False, dict(x=-0.7, sx=1.5, sy=0.55, color=ICE)),
                                    (spike_mesh(), False, dict(x=-0.2, y=0.05, sx=0.8, sy=0.18, color=ICE_PALE))])


def make_projectile_fire():
    return still("projectile_fire", [(spike_mesh(), False, dict(x=0.4, sx=1.3, sy=1.0, rot=math.pi, color=RED)), (spike_mesh(), False, dict(x=0.45, sx=0.95, sy=0.7, rot=math.pi, color=ORANGE)),
                                     (disc_mesh(), False, dict(x=0.4, s=0.52, color=ORANGE)), (disc_mesh(), False, dict(x=0.44, s=0.36, color=GOLD)), (disc_mesh(), False, dict(x=0.48, s=0.18, color=WHITE))])


def make_projectile_wind():
    return still("projectile_wind", [(crescent_mesh(), False, dict(x=-0.1, s=0.95, color=MINT)), (crescent_mesh(), False, dict(x=-0.25, s=0.7, color=WHITE, alpha=0.8))])


def make_projectile_laser():
    return still("projectile_laser", [(disc_mesh(), True, dict(sx=0.98, sy=0.3, color=CYAN)), (quad_mesh(), False, dict(sx=0.85, sy=0.1, color=CYAN)),
                                      (quad_mesh(), False, dict(sx=0.8, sy=0.04, color=WHITE)), (disc_mesh(), True, dict(x=0.75, s=0.25, color=WHITE))])


def make_projectile_smoke():
    dark, light = rgb("#4f7f45"), rgb("#9bd27a")
    puffs = [(0.25, 0.0, 0.55), (-0.3, 0.2, 0.4), (-0.35, -0.25, 0.34), (-0.7, 0.0, 0.22)]
    return still("projectile_smoke", [(disc_mesh(), False, dict(x=x, y=y, s=s + 0.05, color=dark)) for x, y, s in puffs]
                 + [(disc_mesh(), False, dict(x=x - s * 0.1, y=y + s * 0.12, s=s * 0.85, color=light)) for x, y, s in puffs])


def make_projectile_leaf():
    return still("projectile_leaf", [(spike_mesh(), False, dict(x=-0.9, sx=1.8, sy=0.95, color=LEAF)), (spike_mesh(), False, dict(x=-0.75, sx=1.55, sy=0.72, color=GREEN)),
                                     (quad_mesh(), False, dict(sx=0.6, sy=0.03, color=LEAF))])


def make_projectile_dagger():
    return still("projectile_dagger", [(quad_mesh(), False, dict(x=-0.6, sx=0.28, sy=0.09, color=WOOD)), (quad_mesh(), False, dict(x=-0.28, sx=0.06, sy=0.3, color=GOLD)),
                                       (spike_mesh(), False, dict(x=-0.5, sx=1.45, sy=0.42, color=STEEL)), (spike_mesh(), False, dict(x=-0.2, y=0.04, sx=1.0, sy=0.1, color=WHITE))])


def make_projectile_gem():
    return still("projectile_gem", [(star_mesh(2, 0.6), False, dict(s=0.92, rot=math.pi / 2, color=rgb("#b03a9a"))), (star_mesh(2, 0.6), False, dict(s=0.74, rot=math.pi / 2, color=PINK)),
                                    (star_mesh(2, 0.6), False, dict(x=0.1, y=0.12, s=0.3, rot=math.pi / 2, color=WHITE, alpha=0.8)), (star_mesh(4, 0.2), False, dict(x=-0.35, y=0.3, s=0.25, color=WHITE))])


def main():
    makers = [make_hit, make_slash, make_hit_arrow, make_hit_magic, make_hit_dark, make_poof, make_explosion, make_summon, make_win, make_trail, make_confetti, make_glow,
              make_hit_punch, make_hit_claw, make_hit_shock, make_hit_coin, make_hit_ice, make_hit_fire, make_hit_wind, make_hit_smoke, make_hit_leaf, make_hit_gem, make_heal, make_heal_ground, make_heal_cast,
              make_projectile_ice, make_projectile_fire, make_projectile_wind, make_projectile_laser, make_projectile_smoke, make_projectile_leaf, make_projectile_dagger, make_projectile_gem]
    done = []
    for maker in makers:
        name = maker.__name__.replace("make_", "")
        name = name if name.startswith("projectile_") else "fx_" + name
        if ONLY and name not in ONLY.split(","):
            continue
        effect = maker()
        if name.startswith("fx_hit") or name == "fx_slash":
            effect.add(disc_mesh(), True, lambda t: dict(s=lerp(0.45, 0.65, t), alpha=0.6 * (1 - seg(t, 0.0, 0.15)), color=WHITE))
        effect.bake()
        effect.render()
        done.append("%s:%d" % (effect.name, effect.frames))
    os.makedirs(os.path.dirname(BLEND_PATH), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print("rendered", " ".join(done))


main()
