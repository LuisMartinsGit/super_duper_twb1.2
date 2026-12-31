"""film.py: moving pictures of him in a second instead of an hour. The kit draws a picture in five to twenty seconds, a film of him has a thousand.

    F = Film(hero)                                      his corners, his skin and his three sheets, once
    F.shot(D, view, w, h, ...)                          one picture as an array, D a pose {bone: matrix}
    save(path, pictures, fps)                           an .mp4 with ffmpeg

It draws with OpenGL (moderngl) on the game's own three sheets, with the sums of LedgerBody.shader: painted light, the player's colour from the mask, lines that
glow. Light and grading are only near the game's. What counts for colour stands on the sheets of phases 3 and 5, this is for movement.

    pip install moderngl            on Linux without a screen also libegl1 and libgl1-mesa-dri
"""
import math, subprocess
import bpy
import moderngl
import numpy as np
from mathutils import Matrix, Vector
from PIL import Image
from kit import mesh, shapes
from kit.colour import PLAYERS, srgb_dec

VERT = """#version 330
in vec3 at; in vec3 nor; in vec2 uv; uniform mat4 cam; uniform mat4 sun; out vec3 P; out vec3 N; out vec2 T; out vec4 S;
void main(){ P=at; N=nor; T=uv; S=sun*vec4(at,1); gl_Position=cam*vec4(at,1); }"""
FRAG = """#version 330
in vec3 P; in vec3 N; in vec2 T; in vec4 S; uniform sampler2D alb, glo, msk; uniform sampler2DShadow dark; uniform vec3 eye, team, dir, sunc, sky, earth; uniform float t, power, fog; out vec4 o;
const vec3 LU=vec3(.2126,.7152,.0722); const vec3 NEON=vec3(.201,.776,.852);
vec3 enc(vec3 c){ c=clamp(c,0.,1.); return mix(c*12.92, 1.055*pow(c,vec3(1./2.4))-.055, step(.0031308,c)); }
void main(){
  vec3 n=normalize(N), v=normalize(eye-P); if(!gl_FrontFacing) n=-n;
  vec3 b=texture(alb,T).rgb, g=texture(glo,T).rgb, m=texture(msk,T).rgb; float y=max(b.g,.001), lum=dot(team,LU);
  vec3 cloth=team*y/.1927+max(.05-lum,0.)*.45; b=max(mix(vec3(dot(b,LU)),b,.82),0.); vec3 a=mix(b,clamp(cloth,0.,.9),m.r);
  vec3 s=S.xyz/S.w*.5+.5; float sh=0.; for(int i=-1;i<2;i++) for(int j=-1;j<2;j++) sh+=texture(dark,vec3(s.xy+vec2(i,j)/1600.,s.z-.0016)); sh/=9.;
  float d=max(dot(n,dir),0.); vec3 L=mix(earth,sky,n.z*.5+.5)+sunc*d*sh; float e=pow(1.-clamp(abs(dot(n,v)),0.,1.),2.5)*smoothstep(.5,1.5,P.z);
  float w=max(0.,sin(6.2831853*(m.b*2.-t*.32))), pu=.74+.9*pow(w,6.); vec3 E=((NEON*1.15+.10)*g.r*1.1+NEON*g.g*.42)*pu*power;
  o=vec4(enc((a*(L+.15)*.62+vec3(.25,.28,.31)*e)*1.45*fog+E),1); }"""
FLOOR = """#version 330
in vec3 P; in vec3 N; in vec2 T; in vec4 S; uniform sampler2DShadow dark; uniform vec3 ground, line; uniform vec2 run; uniform float grid; out vec4 o;
void main(){ vec3 s=S.xyz/S.w*.5+.5; float sh=0.; for(int i=-2;i<3;i++) for(int j=-2;j<3;j++) sh+=texture(dark,vec3(s.xy+vec2(i,j)/900.,s.z-.001)); sh/=25.;
  vec2 q=(P.xy+run)/grid, f=abs(fract(q)-.5), w=fwidth(q); float l=max(smoothstep(.5-w.x*1.2,.5,f.x),smoothstep(.5-w.y*1.2,.5,f.y)); float r=clamp(1.-length(P.xy)/9.,0.,1.);
  vec2 c=floor(q); float k=mod(c.x+c.y,2.)*.035; o=vec4((mix(ground+k,line,l*.55))*mix(.55,1.,sh)*mix(.96,1.,r),1); }"""
DEPTH = """#version 330
in vec3 at; uniform mat4 sun; void main(){ gl_Position=sun*vec4(at,1); }"""
NIL = """#version 330
void main(){}"""


def look(eye, to, up=(0, 0, 1)):
    e, t = np.array(eye, float), np.array(to, float); f = t - e; f /= np.linalg.norm(f); r = np.cross(f, up); r /= np.linalg.norm(r); u = np.cross(r, f); M = np.eye(4); M[0, :3], M[1, :3], M[2, :3] = r, u, -f; M[:3, 3] = -M[:3, :3] @ e; return M


def lens(fov, ratio, n=.5, f=80.): k = 1 / math.tan(math.radians(fov) / 2); return np.array([[k / ratio, 0, 0, 0], [0, k, 0, 0], [0, 0, (f + n) / (n - f), 2 * f * n / (n - f)], [0, 0, -1, 0]])
def box(r, n, f): return np.array([[1 / r, 0, 0, 0], [0, 1 / r, 0, 0], [0, 0, -2 / (f - n), -(f + n) / (f - n)], [0, 0, 0, 1]])


class Skin:
    """What stands in the FBX of one model: corners at rest, up to four bones each, which way a corner looks."""
    def __init__(s, parts, charts, bones, soft=34):
        shapes.CH[:] = charts; ob = mesh.build(parts, mesh.still(bones), {"m": bpy.data.materials.new("m")}, lambda p: "m"); me = ob.data; me.calc_loop_triangles(); n = len(me.loop_triangles); T = np.empty(n * 3, np.int64); me.loop_triangles.foreach_get("loops", T); lv = np.empty(len(me.loops), np.int64); me.loops.foreach_get("vertex_index", lv)
        no = np.empty(len(me.loops) * 3); me.corner_normals.foreach_get("vector", no); uv = np.empty(len(me.loops) * 2); me.uv_layers[0].data.foreach_get("uv", uv); s.names = list(bones); ix = {b: i for i, b in enumerate(s.names)}; W = []
        for p in parts: W += [[(ix[p.bone], 1.)]] * len(p.v) if p.weights is None else [sorted(((ix[b], w) for b, w in q.items()), key=lambda x: -x[1])[:4] for q in p.weights]
        k = lv[T]; v = np.empty(len(me.vertices) * 3); me.vertices.foreach_get("co", v); s.v = np.c_[v.reshape(-1, 3)[k], np.ones(len(k))]; s.n = no.reshape(-1, 3)[T]; s.uv = uv.reshape(-1, 2)[T].astype("f4"); s.tris = n
        s.b = np.array([[q[0] for q in w] + [0] * (4 - len(w)) for w in W])[k]; w = np.array([[q[1] for q in w] + [0.] * (4 - len(w)) for w in W])[k]; s.w = w / w.sum(1, keepdims=True); bpy.data.objects.remove(ob)

    def posed(s, D):
        M = np.array([[list(r) for r in D[b]] for b in s.names])[:, :3]; Q = np.einsum("ij,ijkl->ikl", s.w, M[s.b]); v = np.einsum("ijk,ik->ij", Q, s.v); n = np.einsum("ijk,ik->ij", Q[..., :3], s.n); n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9); return v.astype("f4"), n.astype("f4")


class Film:
    def __init__(s, hero, sheets, player=0, lod=0):
        from kit import export
        BN = hero.bones(); P, C = (hero.parts(), hero.charts()) if not lod else export.light(hero); s.hero, s.skin = hero, Skin(P, C, BN); s.c = c = moderngl.create_context(standalone=True, backend="egl") if not bpy.app.build_platform.startswith(b"Windows") else moderngl.create_context(standalone=True)
        s.man, s.flat, s.deep = c.program(vertex_shader=VERT, fragment_shader=FRAG), c.program(vertex_shader=VERT, fragment_shader=FLOOR), c.program(vertex_shader=DEPTH, fragment_shader=NIL); n = len(s.skin.v); s.bv, s.bn = c.buffer(reserve=n * 12, dynamic=True), c.buffer(reserve=n * 12, dynamic=True); bu = c.buffer(s.skin.uv.tobytes())
        s.vao = c.vertex_array(s.man, [(s.bv, "3f", "at"), (s.bn, "3f", "nor"), (bu, "2f", "uv")]); s.dao = c.vertex_array(s.deep, [(s.bv, "3f", "at")]); g = 30.; q = np.array([[-g, -g, 0], [g, -g, 0], [g, g, 0], [-g, -g, 0], [g, g, 0], [-g, g, 0]], "f4"); s.gao = c.vertex_array(s.flat, [(c.buffer(q.tobytes()), "3f", "at")])
        s.shade = c.depth_texture((2048, 2048)); s.shade.compare_func = "<="; s.shade.repeat_x = s.shade.repeat_y = False; s.sfb = c.framebuffer(depth_attachment=s.shade); s.fbs = {}; s.tex = []
        for i, (name, col) in enumerate((("Albedo", True), ("Glow", False), ("Mask", False))):
            a = np.asarray(Image.open(sheets / f"{hero.name}_{name}.png").convert("RGB").transpose(Image.FLIP_TOP_BOTTOM)); a = (srgb_dec(a / 255.) if col else a / 255.).astype("f2"); t = c.texture((a.shape[1], a.shape[0]), 3, a.tobytes(), dtype="f2"); t.build_mipmaps(); t.anisotropy = 4; t.use(i); s.tex.append(t)
        s.shade.use(3); [s.man[k].__setattr__("value", i) for i, k in enumerate(("alb", "glo", "msk", "dark"))]; s.flat["dark"].value = 3; s.wear(player)

    def wear(s, i): h = PLAYERS[i][1].lstrip("#") if isinstance(i, int) else i.lstrip("#"); s.team = tuple(float(q) for q in srgb_dec(np.array([int(h[k:k + 2], 16) / 255 for k in (0, 2, 4)])))

    def shot(s, *a, **k):
        """One picture. Two films may stand beside each other: each has its own context, and the one that draws has to be the current one."""
        with s.c: return s._shot(*a, **k)

    def _shot(s, D, view, w=640, h=640, time=0., run=(0., 0.), grid=.5, ground=(.47, .47, .46), line=(.33, .33, .33), power=1., samples=4, at=(0, 0, 0), more=None, bare=False, dark=True):
        """view: (turn, pitch, point it looks at, distance, lens), as in kit/stage.py. run: how far the floor has gone by. more: called with the camera's matrix once he is drawn.
        dark=False: he throws no shadow, neither on the ground nor on himself."""
        c = s.c; v, n = s.skin.posed(D); v = v + np.array(at, "f4"); s.bv.write(v.tobytes()); s.bn.write(n.tobytes()); az, pi, to, di, fo = view; a, p = math.radians(az), math.radians(pi); d = np.array([math.sin(a) * math.cos(p), -math.cos(a) * math.cos(p), math.sin(p)]); eye = np.array(to) + d * di
        cam = lens(fo, w / h) @ look(eye, to); sa, sp = math.radians(az - 48), math.radians(52); L = np.array([math.sin(sa) * math.cos(sp), -math.cos(sa) * math.cos(sp), math.sin(sp)]); mid = np.array([at[0], at[1], 1.2]); S = box(3.6, 1, 24) @ look(mid + L * 12, mid); up = lambda M: M.T.astype("f4").tobytes()
        c.enable(moderngl.DEPTH_TEST); c.disable(moderngl.CULL_FACE); s.sfb.use(); s.sfb.clear(depth=1.); s.deep["sun"].write(up(S)); s.dao.render() if dark else None
        if (w, h, samples) not in s.fbs: s.fbs[w, h, samples] = (c.framebuffer([c.renderbuffer((w, h), 4, samples=samples)], c.depth_renderbuffer((w, h), samples=samples)), c.framebuffer([c.renderbuffer((w, h), 4)]))
        f, o = s.fbs[w, h, samples]; f.use(); f.clear(*ground, 1.); [t.use(i) for i, t in enumerate(s.tex + [s.shade])]
        P = s.flat; P["cam"].write(up(cam)); P["sun"].write(up(S)); P["ground"].value, P["line"].value, P["run"].value, P["grid"].value = ground, line, tuple(run), grid; s.gao.render() if not bare else None
        P = s.man; P["cam"].write(up(cam)); P["sun"].write(up(S)); P["eye"].value, P["team"].value, P["dir"].value, P["sunc"].value, P["sky"].value, P["earth"].value, P["t"].value, P["power"].value, P["fog"].value = tuple(eye), s.team, tuple(L), (1.55, 1.46, 1.32), (.52, .56, .64), (.30, .28, .26), time, power, 1.
        c.enable(moderngl.CULL_FACE); s.vao.render(); c.disable(moderngl.CULL_FACE)                  # the game draws only the outside of a face, but both sides throw a shadow
        if more: more(cam, f)
        c.copy_framebuffer(o, f); return np.frombuffer(o.read(components=3), np.uint8).reshape(h, w, 3)[::-1].copy()


def save(path, frames, fps=30, crf=20):
    """frames: arrays of one size, made one after another."""
    p = None
    for a in frames:
        if p is None: h, w = a.shape[:2]; p = subprocess.Popen(["ffmpeg", "-y", "-loglevel", "error", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{w}x{h}", "-r", str(fps), "-i", "-", "-c:v", "libx264", "-pix_fmt", "yuv420p", "-crf", str(crf), "-preset", "slow", "-movflags", "+faststart", str(path)], stdin=subprocess.PIPE)
        p.stdin.write(a.tobytes())
    p.stdin.close(); p.wait(); return path
