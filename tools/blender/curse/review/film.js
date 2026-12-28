// The picture as the game makes it: light is added up as light (linear, brighter than white if need be), bright spots bleed a little, and what is too bright rolls off instead of being cut.
{
const T = THREE;
class Film {
  constructor(ren) {
    this.ren = ren; const gl = ren.getContext(); this.ok = !!(gl.getExtension('EXT_color_buffer_float') || gl.getExtension('EXT_color_buffer_half_float')); this.cam = new T.OrthographicCamera(-1, 1, 1, -1, 0, 1); this.quad = new T.Mesh(new T.PlaneGeometry(2, 2)); this.quad.frustumCulled = false; this.scene = new T.Scene(); this.scene.add(this.quad);
    const pass = (body, u) => new T.ShaderMaterial({depthTest: false, depthWrite: false, uniforms: Object.assign({a: {value: null}, b: {value: null}, px: {value: new T.Vector2()}}, u), vertexShader: 'varying vec2 u; void main(){ u = uv; gl_Position = vec4(position.xy, 0., 1.); }', fragmentShader: `uniform sampler2D a, b; uniform vec2 px; varying vec2 u; ${body}`});
    const nine = 'vec3 s(float x, float y){ return texture2D(a, u + px * vec2(x, y)).rgb; } vec3 tent(){ return (s(0.,0.) * 4. + (s(-1.,0.) + s(1.,0.) + s(0.,-1.) + s(0.,1.)) * 2. + s(-1.,-1.) + s(1.,-1.) + s(-1.,1.) + s(1.,1.)) / 16.; }';
    this.bright = pass(nine + 'void main(){ vec3 c = min(tent(), vec3(12.)); float m = max(c.r, max(c.g, c.b)); gl_FragColor = vec4(c * max(m - .80, 0.) / max(m, .001), 1.); }'); this.down = pass(nine + 'void main(){ gl_FragColor = vec4(tent(), 1.); }'); this.up = pass(nine + 'void main(){ gl_FragColor = vec4(mix(texture2D(b, u).rgb, tent(), .62), 1.); }');
    this.out = pass(`uniform float glow; vec3 roll(vec3 x){ const float k = .70; return mix(x, k + (1. - k) * (1. - exp(-(x - k) / (1. - k))), step(k, x)); } void main(){ vec3 c = roll(texture2D(a, u).rgb + texture2D(b, u).rgb * glow); c = mix(c * 12.92, 1.055 * pow(max(c, .0031308), vec3(1. / 2.4)) - .055, step(.0031308, c)); gl_FragColor = vec4(c + (fract(sin(dot(gl_FragCoord.xy, vec2(12.9898, 78.233))) * 43758.5453) - .5) / 255., 1.); }`, {glow: {value: .55}});
  }
  size(w, h) { if (this.w === w && this.h === h) return; this.w = w; this.h = h; for (const t of [this.main, ...(this.mips || []), ...(this.ups || [])]) if (t) t.dispose(); const o = {type: T.HalfFloatType, minFilter: T.LinearFilter, magFilter: T.LinearFilter, depthBuffer: false}; this.main = new T.WebGLRenderTarget(w, h, {type: T.HalfFloatType, samples: 4}); this.mips = []; this.ups = []; for (let i = 0, a = w >> 1, b = h >> 1; i < 5 && a > 7 && b > 7; i++, a >>= 1, b >>= 1) { this.mips.push(new T.WebGLRenderTarget(a, b, o)); this.ups.push(new T.WebGLRenderTarget(a, b, o)); } }
  draw(m, a, b, to) { m.uniforms.a.value = a.texture; m.uniforms.b.value = b ? b.texture : null; m.uniforms.px.value.set(1 / a.width, 1 / a.height); this.quad.material = m; this.ren.setRenderTarget(to); this.ren.render(this.scene, this.cam); }
  // w, h: how large, in pixels; put: sets the place on the canvas just before the last pass
  render(scene, cam, w, h, put) {
    const r = this.ren; if (!this.ok) { r.setRenderTarget(null); if (put) put(); r.render(scene, cam); return; }
    this.size(w, h); const shadow = r.shadowMap.autoUpdate; r.setRenderTarget(this.main); r.render(scene, cam); r.shadowMap.autoUpdate = false; const M = this.mips; this.draw(this.bright, this.main, null, M[0]); for (let i = 1; i < M.length; i++) this.draw(this.down, M[i - 1], null, M[i]); let last = M[M.length - 1]; for (let i = M.length - 2; i >= 0; i--) { this.draw(this.up, last, M[i], this.ups[i]); last = this.ups[i]; }
    r.setRenderTarget(null); if (put) put(); this.quad.material = this.out; this.out.uniforms.a.value = this.main.texture; this.out.uniforms.b.value = last.texture; r.render(this.scene, this.cam); r.shadowMap.autoUpdate = shadow;
  }
}
Curse.Film = Film;
}
