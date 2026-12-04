# Blender 안에서 실행한다. 이펙트마다 씬을 하나 만들고 프레임을 렌더한다.
# 출력: OUT_DIR/<이름>/<이름>_0001.png ... 그리고 effects.blend
import bpy, math, os, random

OUT_DIR = os.environ.get("FX_OUT_DIR", r"C:\Project\CrazyDefense\_ArtSource\Effect\frames")
BLEND_PATH = os.path.join(os.path.dirname(OUT_DIR), "effects.blend")
ONLY = os.environ.get("FX_ONLY", "")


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
        self.frames = frames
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

    def add(self, mesh_data, soft, fn):
        """fn(t) -> dict(x, y, sx, sy, rot, color, alpha). t 는 0..1"""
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
                                                 alpha=1 - seg(t, 0.45, 1.0), color=mix(WHITE, CREAM, t)))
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


def make_poof():
    e = Effect("fx_poof", 10, 128)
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
                    return dict(x=dx * d, y=dy * d, s=s + 0.035 * min(1.0, grow * 3), color=SMOKE_DARK, alpha=1 - seg(t, 0.8, 1.0))
                return dict(x=dx * d - s * 0.12, y=dy * d + s * 0.14, s=s * 0.86, color=mix(WHITE, SMOKE, t), alpha=1 - seg(t, 0.8, 1.0))
            e.add(disc_mesh(), False, fn)
    return e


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
    e.add(disc_mesh(), False, lambda t: dict(s=lerp(0.35, 0.85, out_cubic(seg(t, 0, 0.4))) * (1 - seg(t, 0.5, 0.85) ** 2),
                                               color=mix(ORANGE, RED, seg(t, 0.2, 0.8))))
    e.add(disc_mesh(), False, lambda t: dict(s=lerp(0.3, 0.66, out_cubic(seg(t, 0, 0.35))) * (1 - seg(t, 0.35, 0.7) ** 2),
                                               x=-0.03, y=0.04, color=mix(GOLD, ORANGE, seg(t, 0.2, 0.7))))
    e.add(disc_mesh(), False, lambda t: dict(s=lerp(0.3, 0.45, seg(t, 0, 0.2)) * (1 - seg(t, 0.2, 0.5)), x=-0.05, y=0.07, color=WHITE))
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


def main():
    makers = [make_hit, make_slash, make_hit_arrow, make_hit_magic, make_hit_dark, make_poof, make_explosion, make_summon, make_win, make_trail, make_confetti, make_glow]
    done = []
    for maker in makers:
        name = maker.__name__.replace("make_", "fx_")
        if ONLY and name not in ONLY.split(","):
            continue
        effect = maker()
        effect.bake()
        effect.render()
        done.append("%s:%d" % (effect.name, effect.frames))
    os.makedirs(os.path.dirname(BLEND_PATH), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print("rendered", " ".join(done))


main()
