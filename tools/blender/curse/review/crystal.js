// The curse's crystal: one shader for creatures, shots and taken nodes. The game's (TWB/Curse/Creature) is to look like this.
{
const T = THREE;
const U = {uTime: {value: 0}, uNight: {value: 0}, uSun: {value: new T.Vector3(-.3, .85, .4)}, uSunC: {value: new T.Color()}, uSky: {value: new T.Color()}, uLow: {value: new T.Color()}, uGnd: {value: new T.Color()}};
// Growing, and falling to pieces: every piece knows the point it grew from.
const MOVE = `
attribute vec3 aRoot; attribute vec4 aA, aB, iS;
vec3 h3(vec3 p){ p = fract(p * vec3(.1031, .1030, .0973) * 7.31 + .17); p += dot(p, p.yxz + 33.33); return fract((p.xxy + p.yxx) * p.zyx); }
mat3 spin(vec3 a, float t){ float c = cos(t), s = sin(t), k = 1. - c; return mat3(a.x*a.x*k+c, a.x*a.y*k+a.z*s, a.x*a.z*k-a.y*s, a.x*a.y*k-a.z*s, a.y*a.y*k+c, a.y*a.z*k+a.x*s, a.x*a.z*k+a.y*s, a.y*a.z*k-a.x*s, a.z*a.z*k+c); }
mat3 R = mat3(1.);
vec4 place(){
  float g = clamp((iS.x * 1.35 - aB.z) / .35, 0., 1.); g = g * g * (3. - 2. * g);
  vec4 w = modelMatrix * instanceMatrix * vec4(mix(aRoot, position, g), 1.);
  if (iS.z > 0.) { float t = iS.z; vec3 c = (modelMatrix * instanceMatrix * vec4(aRoot, 1.)).xyz, h = h3(aRoot * 9. + iS.w), v = vec3(h.x - .5, 0., h.y - .5) * 7. + vec3(0., 1.5 + 4. * h.z, 0.);
    float land = (v.y + sqrt(v.y * v.y + 2. * 14. * max(c.y - .08, 0.))) / 14., f = min(t, land); R = spin(normalize(h - .5), f * (4. + 9. * h.x));
    vec3 o = R * (w.xyz - c); w.xyz = c + vec3(v.x * f, v.y * f - 7. * f * f, v.z * f) + o * .85 * (1. - smoothstep(land + .5, land + 1.5 + h.y, t)); w.y = max(w.y, .01); }
  return w; }`;
const uni = T.UniformsUtils.merge([T.UniformsLib.lights, {}]); Object.assign(uni, U);
const crystal = new T.ShaderMaterial({uniforms: uni, lights: true, side: T.DoubleSide, extensions: {derivatives: true},
  vertexShader: `#include <common>
  #include <shadowmap_pars_vertex>
  ${MOVE}
  attribute vec4 aWas; varying vec4 vA, vB, vWas; varying vec3 vN, vW, vO; varying vec2 vS;
  void main(){ vec4 worldPosition = place(); vec3 n = normalize(R * mat3(modelMatrix) * mat3(instanceMatrix) * normal), transformedNormal = mat3(viewMatrix) * n;
    vA = aA; vB = aB; vWas = aWas; vN = n; vW = worldPosition.xyz; vO = position + aRoot * .37; vS = iS.yw; gl_Position = projectionMatrix * viewMatrix * worldPosition;
    #include <shadowmap_vertex>
  }`,
  fragmentShader: `#include <common>
  #include <packing>
  #include <lights_pars_begin>
  #include <shadowmap_pars_fragment>
  #include <shadowmask_pars_fragment>
  uniform float uTime, uNight; uniform vec3 uSun, uSunC, uSky, uLow; varying vec4 vA, vB, vWas; varying vec3 vN, vW, vO; varying vec2 vS;
  const vec3 INK = vec3(.020, .008, .050), VIOLET = vec3(.135, .045, .29), GREEN = vec3(.215, .37, .185), PALE = vec3(.70, .80, .62), HEART = vec3(.62, .045, .95);
  float cut(vec3 p, vec3 d, float s){ return floor(dot(p, d) * s); }
  float h1(float n){ return fract(sin(n * 12.9898) * 43758.5453); }
  void main(){
    vec4 A = clamp(vA, 0., 1.), B = clamp(vB, 0., 1.), was = clamp(vWas, 0., 1.); vec3 v = normalize(cameraPosition - vW), n = normalize(vN); if (dot(n, v) < 0.) n = -n; float face = max(dot(n, v), 0.);
    float beat = .86 + .14 * sin(uTime * 2.6 + fract(vS.y) * 6.28), charge = vS.x;
    if (B.w > .5) { vec3 c = mix(HEART * 1.15, vec3(1., .50, 1.), pow(face, 3.) * (.35 + .25 * charge)); float f = h1(cut(vO, vec3(.6, .7, .3), 9.) + cut(vO, vec3(-.7, .3, .6), 8.) * 7.); gl_FragColor = vec4(c * (.78 + .34 * f) * (beat + .25 * charge), 1.); }
    else {
      float t = A.x, sky = A.y, tone = A.z, glow = A.w;
      // planes inside the glass: seen along the bent ray, so that they slide as it turns
      float grain = floor(vS.y / 10. + .001) / 10.; vec3 q = (vO + refract(-v, n, .66) * .16 / grain) * grain; float a = h1(cut(q, vec3(.62, .66, .42), 4.6) + 3. * cut(q, vec3(-.72, .30, .62), 5.3) + 11. * cut(q, vec3(.15, -.55, .82), 3.9));
      float sun = max(dot(n, uSun), 0.) * getShadowMask(), up = n.y * .5 + .5;
      float x = .05 + .38 * sun + .25 * up * sky + .44 * (tone - .42) + .28 * (t - .25) + .30 * (a - .5); x = clamp(x, 0., 1.);
      vec3 c = mix(INK, VIOLET, smoothstep(0., .34, x)); c = mix(c, GREEN, smoothstep(.36, .62, x)); c = mix(c, PALE, smoothstep(.70, 1., x));
      vec3 old = pow(was.rgb, vec3(2.2)); float lum = dot(old, vec3(.3, .6, .1)); old = mix(vec3(lum), old, 1.15) * vec3(1.05, .92, 1.1); c = mix(c, max(old, 0.) * (.26 + .60 * x) + VIOLET * .22 * (1.2 - x), .72 * was.a);
      vec3 light = mix(uLow, uSky, up) * (.30 + .70 * sky) + uSunC * sun; c *= light;
      vec3 r = reflect(-v, n); float fres = pow(1. - face, 4.); c += uSky * mix(vec3(.5, .4, .7), vec3(.75, .95, .8), r.y * .5 + .5) * (.05 + .45 * fres) * sky;
      c += uSunC * pow(max(dot(r, uSun), 0.), 48.) * .75 * getShadowMask();
      float d = (1. - B.x) * B.y * 1.5, w = max(fwidth(d), .0001); float line = (1. - smoothstep(.006, .006 + max(w * 1.2, .007), d)) * min(1., .009 / w);
      c = mix(c, PALE * (light * .75 + .06), line * (.10 + .35 * t + .30 * sun));
      c += HEART * (pow(glow, 1.5) * (1.1 + .5 * a) * (beat + .55 * charge) + .03 * charge + (1. - sky) * .035);
      gl_FragColor = vec4(c, 1.); }
    #include <encodings_fragment>
  }`});
const depth = new T.ShaderMaterial({side: T.DoubleSide, vertexShader: `${MOVE} varying vec2 z; void main(){ gl_Position = projectionMatrix * viewMatrix * place(); z = gl_Position.zw; }`, fragmentShader: `#include <packing>
  varying vec2 z; void main(){ gl_FragColor = packDepthToRGBA(.5 * z.x / z.y + .5); }`});

const raw = s => { const b = atob(s), u = new Uint8Array(b.length); for (let i = 0; i < b.length; i++) u[i] = b.charCodeAt(i); return u.buffer; };
const floats = (s, k) => { const q = new Int16Array(raw(s)), f = new Float32Array(q.length); for (let i = 0; i < q.length; i++) f[i] = q[i] / 32767 * k; return f; };
// Every copy of one part, drawn at once.
class Part {
  constructor(g, scene, cap = 48, grain = 1) { this.grain = Math.round(grain * 10) * 10;
    const geo = new T.BufferGeometry(), at = (k, a, n, norm) => geo.setAttribute(k, new T.BufferAttribute(a, n, norm)); this.tris = g.n; this.name = g.name; this.n = 0;
    at('position', floats(g.pos, g.s), 3); at('aRoot', floats(g.root, g.s), 3); at('normal', new Int8Array(raw(g.nrm)), 3, true); at('aA', new Uint8Array(raw(g.a)), 4, true); at('aB', new Uint8Array(raw(g.b)), 4, true); at('aWas', g.was ? new Uint8Array(raw(g.was)) : new Uint8Array(g.n * 12), 4, true);
    this.iS = new T.InstancedBufferAttribute(new Float32Array(cap * 4), 4); geo.setAttribute('iS', this.iS); const m = this.mesh = new T.InstancedMesh(geo, crystal, cap); m.customDepthMaterial = depth; m.castShadow = m.receiveShadow = true; m.frustumCulled = false; m.count = 0; this.cap = cap; scene.add(m); }
  put(M, grown = 1, charge = 0, broken = 0, seed = 0) { if (this.n >= this.cap || grown <= 0) return; this.mesh.setMatrixAt(this.n, M); this.iS.setXYZW(this.n++, grown, charge, broken, this.grain + seed % 1); }
  flush() { this.mesh.count = this.n; this.mesh.visible = this.n > 0; this.mesh.instanceMatrix.needsUpdate = this.iS.needsUpdate = true; this.n = 0; }
}
// Light in the air: round glows, and the streaks shots leave.
class Glows {
  constructor(scene, cap = 260) { const g = new T.InstancedBufferGeometry(); g.setAttribute('position', new T.Float32BufferAttribute([-1, -1, 0, 1, -1, 0, 1, 1, 0, -1, 1, 0], 3)); g.setIndex([0, 1, 2, 0, 2, 3]); this.a = new T.InstancedBufferAttribute(new Float32Array(cap * 4), 4); this.b = new T.InstancedBufferAttribute(new Float32Array(cap * 4), 4); g.setAttribute('iA', this.a); g.setAttribute('iB', this.b); this.g = g; this.n = 0; this.cap = cap;
    const m = new T.Mesh(g, new T.ShaderMaterial({transparent: true, depthWrite: false, side: T.DoubleSide, blending: T.CustomBlending, blendSrc: T.OneFactor, blendDst: T.OneMinusSrcAlphaFactor, vertexShader: `attribute vec4 iA, iB; varying vec2 q; varying float p, flat_; void main(){ q = position.xy; p = iB.w; vec3 a = iA.xyz, b = iB.xyz; flat_ = 0.; vec4 w;
      if (length(b) < .001) { w = viewMatrix * vec4(a, 1.); w.xy += q * iA.w; w.z += iA.w * .3; } else if (b.y < -90.) { w = viewMatrix * vec4(a + vec3(q.x, 0., q.y) * iA.w, 1.); flat_ = b.y < -190. ? -1. : 0.; } else { vec3 d = b - a, s = normalize(cross(d, cameraPosition - a)); flat_ = 1.; w = viewMatrix * vec4(a + d * (q.y * .5 + .5) + s * q.x * iA.w, 1.); } gl_Position = projectionMatrix * w; }`,
      fragmentShader: 'varying vec2 q; varying float p, flat_; void main(){ float r = flat_ > .5 ? abs(q.x) : length(q), k = pow(max(1. - r, 0.), 2.2) * p; if (flat_ < -.5) { k = min(k * 1.6, .85); gl_FragColor = vec4(vec3(.60, .10, .80) * k, k); } else gl_FragColor = vec4(mix(vec3(.72, .16, 1.), vec3(1., .75, 1.), clamp(k * k, 0., 1.)) * k, 0.); }'})); m.frustumCulled = false; m.renderOrder = 5; scene.add(m); }
  dot(p, r, power) { if (this.n < this.cap) { this.a.setXYZW(this.n, p.x, p.y, p.z, r); this.b.setXYZW(this.n++, 0, 0, 0, power); } }
  floor(x, z, r, power, tint) { if (this.n < this.cap) { this.a.setXYZW(this.n, x, .05, z, r); this.b.setXYZW(this.n++, 0, tint ? -199 : -99, 0, power); } } // tint: colours the ground instead of lighting it
  line(a, b, w, power) { if (this.n < this.cap) { this.a.setXYZW(this.n, a.x, a.y, a.z, w); this.b.setXYZW(this.n++, b.x, b.y, b.z, power); } }
  flush() { this.g.instanceCount = this.n; this.a.needsUpdate = this.b.needsUpdate = true; this.n = 0; }
}
window.Curse = {U, Part, Glows, raw, floats};
}
