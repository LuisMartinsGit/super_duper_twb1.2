// The three creatures as the game is to show them: painted crystal in a soft light, colours that turn with the eye, ink round
// every crystal. Every kind is one draw for all of it; its parts are placed by a small table of turns and places.
{
const T = THREE, {U, raw} = Curse, UP = new T.Vector3(0, 1, 0);
Object.assign(U, {uKey: {value: new T.Color()}, uFill: {value: new T.Color()}, uBack: {value: new T.Color()}, uRes: {value: new T.Vector2(1, 1)}, uPx: {value: 1}});
const PLACE = `
precision highp sampler2D;
attribute vec4 iS; attribute float aSeg; uniform sampler2D uPose; mat3 R; vec3 O;
vec4 place(){ int s = int(aSeg + .5) * 3; vec4 a = texelFetch(uPose, ivec2(s, gl_InstanceID), 0), b = texelFetch(uPose, ivec2(s + 1, gl_InstanceID), 0), c = texelFetch(uPose, ivec2(s + 2, gl_InstanceID), 0); R = transpose(mat3(a.xyz, b.xyz, c.xyz)); O = vec3(a.w, b.w, c.w); return vec4(R * position + O, 1.); }`;
const FRAG = `#include <common>
  #include <packing>
  #include <lights_pars_begin>
  #include <shadowmap_pars_fragment>
  #include <shadowmask_pars_fragment>
  uniform sampler2D uPaint, uMask; uniform float uTime, uNight; uniform vec3 uSun, uKey, uFill, uBack; varying vec2 vU; varying vec3 vN, vW, vK; varying vec4 vS;
  void main(){
    vec3 c = pow(texture2D(uPaint, vU).rgb, vec3(2.2)), k = texture2D(uMask, vU).rgb, v = normalize(cameraPosition - vW), n = normalize(vN); float inside = 0.; if (!gl_FrontFacing) { n = -n; inside = 1.; }
    float nl = dot(n, uSun), nv = clamp(dot(n, v), 0., 1.), up = n.y, shade = getShadowMask(), charge = vS.y, vein = step(.5, vK.z), glow = k.r, gloss = k.g * (1. - inside), open_ = k.b;
    // light: soft across the edge of the shadow, blue from above, warm from the ground
    float d = pow(clamp(.5 + .5 * nl, 0., 1.), 1.8) * mix(.42, 1., mix(1., shade, smoothstep(-.1, .35, nl))); vec3 light = d * uKey + (.5 + .5 * up) * uFill + (.5 - .5 * up) * uBack; light *= 1. - .62 * inside;
    // light that runs through the dark body only while the creature gathers itself
    float lit = clamp((charge - .15) / .85, 0., 1.4); glow = mix(glow * (1. + .55 * max(charge - .15, 0.)), glow * lit * 1.5, vein); c = mix(c, vec3(.52, .20, 1.), vein * min(glow, 1.));
    vec3 o = c * light; float key = (uKey.r + uKey.g + uKey.b) / 2.43; vec3 h = normalize(uSun + v);
    o += pow(clamp(dot(n, h), 0., 1.), 28.) * gloss * .55 * (vec3(.80, .95, 1.) * .6 + c * .8) * key * (.35 + .65 * shade);
    o += pow(1. - nv, 3.) * (.35 + .65 * clamp(up, 0., 1.)) * open_ * vec3(.30, .62, .78) * .55 * (1. - .45 * uNight) * (1. - inside);
    // each face turns from aqua over blue to pink as it turns to the eye, never through green or brown
    float w = cos((nv * 2.6 + vK.x) * 6.28318); o *= 1. + vec3(.26 * w, -.10 * w, .08 * w * w - .04) * vK.y * (1. - inside);
    o += pow(glow, 1.5) * (c * .75 + mix(vec3(.10, .28, .32), vec3(.26, .06, .42), vein)) * (1.15 + .35 * uNight); gl_FragColor = vec4(o * vS.x, 1.);
    #include <encodings_fragment>
  }`;
const tl = new T.TextureLoader(), pic = u => { const t = tl.load(u); t.flipY = true; t.anisotropy = 8; t.encoding = T.LinearEncoding; return t; };
class Herd {
  // drawn: whether ink goes round its pieces
  constructor(j, scene, cap, base, drawn = true) {
    const g = new T.InstancedBufferGeometry(), at = (k, a, n, norm) => g.setAttribute(k, new T.BufferAttribute(a, n, norm)), J = this.joints = j.joints; this.tris = j.n; this.cap = cap; this.count = J.length; this.marks = j.marks; this.num = Object.fromEntries(J.map((p, i) => [p.name, i]));
    const q = new Int16Array(raw(j.pos)), p = new Float32Array(q.length); for (let i = 0; i < q.length; i++) p[i] = q[i] / 32767 * j.s;
    at('position', p, 3); at('normal', new Int8Array(raw(j.nrm)), 3, true); at('aOut', new Int8Array(raw(j.out)), 3, true); at('uv', new Uint16Array(raw(j.uv)), 2, true); at('aSeg', new Float32Array(new Uint8Array(raw(j.seg))), 1); at('aK', new Uint8Array(raw(j.extra)), 3, true);
    this.iS = new T.InstancedBufferAttribute(new Float32Array(cap * 4), 4); g.setAttribute('iS', this.iS); g.instanceCount = 0; this.geo = g;
    this.data = new Float32Array(cap * J.length * 12); this.tex = new T.DataTexture(this.data, J.length * 3, cap, T.RGBAFormat, T.FloatType);
    const uni = T.UniformsUtils.merge([T.UniformsLib.lights, {}]); Object.assign(uni, U, {uPose: {value: this.tex}, uPaint: {value: pic(base + '_c.jpg')}, uMask: {value: pic(base + '_m.jpg')}});
    const paint = new T.ShaderMaterial({uniforms: uni, lights: true, side: T.DoubleSide, vertexShader: `#include <common>
      #include <shadowmap_pars_vertex>
      ${PLACE}
      attribute vec3 aK; varying vec2 vU; varying vec3 vN, vW, vK; varying vec4 vS;
      void main(){ vec4 worldPosition = place(); vec3 n = normalize(R * normal), transformedNormal = mat3(viewMatrix) * n; vU = uv; vN = n; vW = worldPosition.xyz; vK = aK; vS = iS; gl_Position = projectionMatrix * viewMatrix * worldPosition;
        #include <shadowmap_vertex>
      }`, fragmentShader: FRAG});
    // ink: the back of every crystal a little larger. From afar it lies further behind, so that only the outline of the whole is left of it and not every crystal's own
    const ink = new T.ShaderMaterial({uniforms: uni, side: T.BackSide, vertexShader: `${PLACE} attribute vec3 aOut; uniform vec2 uRes; uniform float uPx;
      void main(){ vec4 w = viewMatrix * place(); float far = -w.z * 2. / (projectionMatrix[1][1] * uRes.y); w.xyz *= 1. + max(0., far * uPx - .0045) * 9. / -w.z; vec4 p = projectionMatrix * w; vec3 o = R * aOut; float k = length(o) / max(length(aOut), .001); vec4 q = projectionMatrix * vec4(mat3(viewMatrix) * o, 0.); vec2 s = q.xy * uRes; s /= max(length(s), 1e-5); p.xy += s * max(uPx * .85, .0062 * projectionMatrix[1][1] * .5 * uRes.y / p.w) * min(1., k * 1.4) * 2. / uRes * p.w; gl_Position = p; }`, fragmentShader: 'void main(){ gl_FragColor = vec4(.014, .018, .054, 1.); }'});
    this.all = []; for (const m of drawn ? [paint, ink] : [paint]) { const o = new T.Mesh(g, m); o.frustumCulled = false; o.receiveShadow = m === paint; scene.add(o); this.all.push(o); }
    const cast = new T.Mesh(g, new T.MeshBasicMaterial({colorWrite: false, depthWrite: false})); cast.customDepthMaterial = new T.ShaderMaterial({side: T.DoubleSide, uniforms: {uPose: {value: this.tex}}, vertexShader: `${PLACE} varying vec2 z; void main(){ gl_Position = projectionMatrix * viewMatrix * place(); z = gl_Position.zw; }`, fragmentShader: `#include <packing>
      varying vec2 z; void main(){ gl_FragColor = packDepthToRGBA(.5 * z.x / z.y + .5); }`}); cast.castShadow = true; cast.frustumCulled = false; scene.add(cast); this.all.push(cast); this.n = 0; }
  // one of them from the numbers a motion gives (Moves): place, turn and size of every part, for one that stands at x, y, z and looks along yaw
  set(P, x, y, z, yaw, charge = 0, scale = 1, light = 1) { if (this.n >= this.cap) return; const o = this.n * this.count * 12, d = this.data, c = Math.cos(yaw) * scale, s = Math.sin(yaw) * scale;
    for (let i = 0; i < this.count; i++) { const k = i * 8, a = P[k + 3], b = P[k + 4], e = P[k + 5], w = P[k + 6], g = P[k + 7], j = this.joints[i].at, u = o + i * 12, xx = (1 - 2 * (b * b + e * e)) * g, xy = 2 * (a * b - e * w) * g, xz = 2 * (a * e + b * w) * g, yx = 2 * (a * b + e * w) * g, yy = (1 - 2 * (a * a + e * e)) * g, yz = 2 * (b * e - a * w) * g, zx = 2 * (a * e - b * w) * g, zy = 2 * (b * e + a * w) * g, zz = (1 - 2 * (a * a + b * b)) * g;
      const tx = P[k] - xx * j[0] - xy * j[1] - xz * j[2], ty = P[k + 1] - yx * j[0] - yy * j[1] - yz * j[2], tz = P[k + 2] - zx * j[0] - zy * j[1] - zz * j[2]; d[u] = c * xx + s * zx; d[u + 1] = c * xy + s * zy; d[u + 2] = c * xz + s * zz; d[u + 3] = c * tx + s * tz + x; d[u + 4] = yx * scale; d[u + 5] = yy * scale; d[u + 6] = yz * scale; d[u + 7] = ty * scale + y; d[u + 8] = c * zx - s * xx; d[u + 9] = c * zy - s * xy; d[u + 10] = c * zz - s * xz; d[u + 11] = c * tz - s * tx + z; }
    this.iS.setXYZW(this.n++, light, charge, 0, 0); }
  // where a point of a part (at rest) is in the world just now, for a pose P set like that
  where(P, name, p, x, y, z, yaw) { const i = this.num[name], k = i * 8, j = this.joints[i].at, q = new T.Quaternion(P[k + 3], P[k + 4], P[k + 5], P[k + 6]).normalize(), g = P[k + 7], v = new T.Vector3((p[0] - j[0]) * g, (p[1] - j[1]) * g, (p[2] - j[2]) * g).applyQuaternion(q); v.x += P[k]; v.y += P[k + 1]; v.z += P[k + 2]; v.applyAxisAngle(UP, yaw); v.x += x; v.y += y; v.z += z; return v; }
  mark(P, name, i, x, y, z, yaw) { const m = this.marks[name]; return this.where(P, m.part, m.at[i < 0 ? m.at.length + i : i], x, y, z, yaw); }
  flush() { this.geo.instanceCount = this.n; for (const m of this.all) m.visible = this.n > 0; this.tex.needsUpdate = this.iS.needsUpdate = true; this.n = 0; }
}
// The motions as they were baked: thirty times a second every part's place, turn and size.
class Moves {
  constructor(j) { this.clips = {}; for (const k in j) { const c = this.clips[k] = {...j[k], d: new Int16Array(raw(j[k].at))}; this.n = c.d.length / c.frames / 8; } }
  // how it stands t seconds into the clip; a loop goes on for ever, anything else ends in its last frame. Returns what charge it has there.
  at(name, t, out) { const c = this.clips[name], m = c.frames, u = c.loop ? ((t / c.seconds) % 1 + 1) % 1 * m : Math.min(Math.max(t / c.seconds, 0), 1) * (m - 1), i = Math.min(Math.floor(u), m - 1), k = c.loop ? (i + 1) % m : Math.min(i + 1, m - 1), f = u - i, a = i * this.n * 8, b = k * this.n * 8, d = c.d;
    for (let s = 0; s < this.n * 8; s += 8) { let dot = 0; for (let r = 3; r < 7; r++) dot += d[a + s + r] * d[b + s + r]; const g = dot < 0 ? -f : f; for (let r = 0; r < 3; r++) out[s + r] = (d[a + s + r] * (1 - f) + d[b + s + r] * f) / 32767 * c.far; let l = 0; for (let r = 3; r < 7; r++) { const v = d[a + s + r] * (1 - f) + d[b + s + r] * g; out[s + r] = v; l += v * v; } l = 1 / Math.sqrt(l); for (let r = 3; r < 7; r++) out[s + r] *= l; out[s + 7] = (d[a + s + 7] * (1 - f) + d[b + s + 7] * f) / 32767 * 4; }
    return c.charge[i] * (1 - f) + c.charge[k] * f; }
  // out: a, on its way to b
  static mix(a, b, w, out) { for (let s = 0; s < a.length; s += 8) { let dot = 0, l = 0; for (let r = 3; r < 7; r++) dot += a[s + r] * b[s + r]; for (let r = 0; r < 8; r++) { const v = a[s + r] * (1 - w) + b[s + r] * (r > 2 && r < 7 && dot < 0 ? -w : w); out[s + r] = v; if (r > 2 && r < 7) l += v * v; } l = 1 / Math.sqrt(l); for (let r = 3; r < 7; r++) out[s + r] *= l; } }
  round(name) { return this.clips[name].round; }
}
// Light and dust in the air. kind: 0 a round glow, 1 a line, 2 a star, 3 a glow on the ground, 4 a ring on the ground. cover: how much of what is behind it a sprite hides (dust).
class Lights {
  constructor(scene, cap = 2600) { const g = new T.InstancedBufferGeometry(); g.setAttribute('position', new T.Float32BufferAttribute([-1, -1, 0, 1, -1, 0, 1, 1, 0, -1, 1, 0], 3)); g.setIndex([0, 1, 2, 0, 2, 3]); for (const k of ['a', 'b', 'c']) { this[k] = new T.InstancedBufferAttribute(new Float32Array(cap * 4), 4); g.setAttribute('i' + k.toUpperCase(), this[k]); } this.g = g; this.n = 0; this.cap = cap;
    const m = new T.Mesh(g, new T.ShaderMaterial({transparent: true, depthWrite: false, side: T.DoubleSide, blending: T.CustomBlending, blendSrc: T.OneFactor, blendDst: T.OneMinusSrcAlphaFactor, vertexShader: `attribute vec4 iA, iB, iC; varying vec2 q; varying vec4 col; varying float kind, more, high; void main(){ q = position.xy; high = 1.; col = iC; kind = iB.w; more = iB.x; vec3 a = iA.xyz, b = iB.xyz; vec4 w;
      if (kind < .5) { w = viewMatrix * vec4(a, 1.); w.xy += q * iA.w; high = (a.y + viewMatrix[1][1] * q.y * iA.w) / (iA.w * (col.a > 0. ? .7 : .45)); if (col.a == 0.) w.z += iA.w * .3; } else if (kind < 1.5) { vec3 d = b - a, s = normalize(cross(d, cameraPosition - a) + vec3(1e-6)); w = viewMatrix * vec4(a + d * (q.y * .5 + .5) + s * q.x * iA.w, 1.); } else if (kind < 2.5) { w = viewMatrix * vec4(a, 1.); float s = sin(b.x), c = cos(b.x); w.xy += mat2(c, s, -s, c) * q * iA.w; w.z += .12; } else w = viewMatrix * vec4(a + vec3(q.x, 0., q.y) * iA.w, 1.); gl_Position = projectionMatrix * w; }`,
      fragmentShader: `varying vec2 q; varying vec4 col; varying float kind, more, high; void main(){ float k, r = length(q); if (kind < .5 || (kind > 2.5 && kind < 3.5)) k = pow(max(1. - r, 0.), 2.2); else if (kind < 1.5) k = pow(max(1. - abs(q.x), 0.), 2.); else if (kind < 2.5) { vec2 a = abs(q); k = (exp(-a.x * 26.) * pow(max(1. - a.y, 0.), 2.) + exp(-a.y * 26.) * pow(max(1. - a.x, 0.), 2.) + exp(-r * 13.)) * .8; } else { float e = (r - .84) / max(more, .02); k = r < 1. ? exp(-e * e) * smoothstep(1., .94, r) : 0.; }
        k *= smoothstep(0., 1., high); if (col.a > 0.) { k = min(1., k * 1.5); gl_FragColor = vec4(col.rgb * k * col.a, k * col.a); } else { float l = max(col.r, max(col.g, col.b)); gl_FragColor = vec4(mix(col.rgb, vec3(l), kind > 2.5 ? .12 * k : clamp(k * k * .8, 0., 1.)) * k * (kind > 2.5 ? .8 : 1.), min(l, 1.) * k * (kind > 2.5 ? .8 : .5)); } }`})); m.frustumCulled = false; m.renderOrder = 6; scene.add(m); }
  put(p, r, kind, c, k, bx = 0, by = 0, bz = 0, cover = 0) { if (this.n >= this.cap || k <= 0) return; const n = this.n++; this.a.setXYZW(n, p.x, p.y, p.z, r); this.b.setXYZW(n, bx, by, bz, kind); if (cover) this.c.setXYZW(n, c[0], c[1], c[2], cover * k); else this.c.setXYZW(n, c[0] * k, c[1] * k, c[2] * k, 0); }
  dot(p, r, c, k) { this.put(p, r, 0, c, k); }
  puff(p, r, c, k) { this.put(p, r, 0, c, k, 0, 0, 0, 1); }
  line(a, b, w, c, k) { this.put(a, w, 1, c, k, b.x, b.y, b.z); }
  star(p, r, c, k, turn = 0) { this.put(p, r, 2, c, k, turn); }
  floor(x, z, r, c, k) { this.put({x, y: .05, z}, r, 3, c, k); }
  ring(x, z, r, w, c, k) { this.put({x, y: .06, z}, r, 4, c, k, w); }
  flush() { this.g.instanceCount = this.n; this.a.needsUpdate = this.b.needsUpdate = this.c.needsUpdate = true; this.n = 0; }
}
Object.assign(Curse, {Herd, Moves, Lights});
}
