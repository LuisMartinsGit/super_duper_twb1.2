/* The Ledger's motion: five walking legs that keep their feet planted, a turning upper body, arms, book, cogs and counter.
   Y up, facing +Z. Same logic, line for line, as LedgerRig.cs. Output: one rotation and one pivot position per bone, relative to the rest pose. */
(function (root) {
  const add = (a, b) => [a[0] + b[0], a[1] + b[1], a[2] + b[2]], sub = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]], mul = (a, k) => [a[0] * k, a[1] * k, a[2] * k];
  const dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2], cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
  const len = a => Math.sqrt(dot(a, a)), norm = a => { const l = len(a); return l > 1e-9 ? mul(a, 1 / l) : [0, 0, 0]; }, lerp3 = (a, b, t) => add(a, mul(sub(b, a), t)), flat = a => [a[0], 0, a[2]];
  const sat = x => Math.min(1, Math.max(0, x)), clamp = (x, a, b) => Math.min(b, Math.max(a, x)), smooth = t => t * t * (3 - 2 * t), D = Math.PI / 180, frac = x => x - Math.floor(x);
  const qmul = (a, b) => [a[3] * b[0] + a[0] * b[3] + a[1] * b[2] - a[2] * b[1], a[3] * b[1] - a[0] * b[2] + a[1] * b[3] + a[2] * b[0], a[3] * b[2] + a[0] * b[1] - a[1] * b[0] + a[2] * b[3], a[3] * b[3] - a[0] * b[0] - a[1] * b[1] - a[2] * b[2]];
  const qrot = (q, v) => { const u = [q[0], q[1], q[2]], t = mul(cross(u, v), 2); return add(add(v, mul(t, q[3])), cross(u, t)); }, qaxis = (a, r) => { const s = Math.sin(r / 2); return [a[0] * s, a[1] * s, a[2] * s, Math.cos(r / 2)]; }, qinv = q => [-q[0], -q[1], -q[2], q[3]], ONE = [0, 0, 0, 1];
  const qnorm = q => { const l = Math.hypot(...q); return q.map(x => x / l); };
  const between = (a, b) => { a = norm(a); b = norm(b); const c = cross(a, b), d = dot(a, b); return d < -.9999 ? qaxis(norm(cross(a, Math.abs(a[1]) < .9 ? [0, 1, 0] : [1, 0, 0])), Math.PI) : qnorm([c[0], c[1], c[2], 1 + d]); };
  /* rotation whose +Z is f and whose +Y leans toward u, as Quaternion.LookRotation */
  const look = (f, u) => { const z = norm(f), x = norm(cross(u, z)), y = cross(z, x), t = x[0] + y[1] + z[2]; let q; if (t > 0) { const s = Math.sqrt(t + 1) * 2; q = [(y[2] - z[1]) / s, (z[0] - x[2]) / s, (x[1] - y[0]) / s, s / 4]; } else if (x[0] > y[1] && x[0] > z[2]) { const s = Math.sqrt(1 + x[0] - y[1] - z[2]) * 2; q = [s / 4, (y[0] + x[1]) / s, (z[0] + x[2]) / s, (y[2] - z[1]) / s]; } else if (y[1] > z[2]) { const s = Math.sqrt(1 + y[1] - x[0] - z[2]) * 2; q = [(y[0] + x[1]) / s, s / 4, (z[1] + y[2]) / s, (z[0] - x[2]) / s]; } else { const s = Math.sqrt(1 + z[2] - x[0] - y[1]) * 2; q = [(z[0] + x[2]) / s, (z[1] + y[2]) / s, s / 4, (x[1] - y[0]) / s]; } return qnorm(q); };
  const spread = (n, k) => frac(n * k + .37);                                               // evenly scattered, same in every precision

  class LedgerRig {
    constructor(spec) {
      this.s = spec; this.head = {}; this.parent = {}; for (const b of spec.bones) { this.head[b.n] = b.h; this.parent[b.n] = b.p; }
      Object.assign(this, {turnSpeed: 480, swing: .4, minCycle: .28, maxCycle: .9, stride: .35, strideGain: .60, lift: .13, liftGain: .02, maxLift: .20, maxReach: .62, idleTolerance: .14, bodySink: .60, splay: .10, splayGain: .035, screenTilt: 22});
      this.w = {arm: 1.1, breathe: 1.3, page: 1.7, cloth: 3.1, cog: .5, tick: .9, tap: .46, swipeX: .665, swipeY: .455, tapLoop: 0};           // idle rhythms
      const h = this.head; this.legs = []; for (let i = 0; i < 5; i++) { const H = h[`leg${i}_hip`], K = h[`leg${i}_tibia`], A = h[`leg${i}_tarsus`], F = h[`foot${i}`]; this.legs.push({H, K, A, F, out: norm(flat(sub(F, H))), l1: len(sub(K, H)), l2: len(sub(A, K)), l3: len(sub(F, A)), p: F.slice(), from: F.slice(), t: 0, dur: .2, on: false, cyc: -9}); }
      this.reset([0, 0, 0], 0);
    }
    reset(pos, yaw) { Object.assign(this, {pos: pos.slice(), vel: [0, 0, 0], yaw, yawRate: 0, phase: 0, moving: false, time: 0, cog: 0, tick: 0, tilt: [0, 0], tiltV: [0, 0], bob: 0, fold: 0, power: 1, awake: true, operate: 0, tap: 0, speed: 0, lean: 0}); for (const l of this.legs) { l.p = add(pos, l.F); l.on = false; l.cyc = -9; } this.out = {}; }

    /* inp: pos, plus optional look (heading in radians), fold, power, operate (0..1), ground(x, z), cam (flat direction the camera looks in) */
    update(dt, inp) {
      dt = Math.max(dt, 1e-4); const G = inp.ground || ((x, z) => inp.pos[1]), ease = (k, a, b, r) => a + (b - a) * (1 - Math.exp(-dt * r)); this.time += dt;
      const raw = flat(mul(sub(inp.pos, this.pos), 1 / dt)); this.pos = inp.pos.slice(); this.vel = lerp3(this.vel, raw, 1 - Math.exp(-dt / .07)); const v = this.vel, sp = this.speed = len(v);
      this.fold = ease(0, this.fold, inp.fold || 0, 6); const pw = inp.power === undefined ? 1 : inp.power; this.awake = pw > .5; this.power = ease(0, this.power, pw, 2.2); this.operate = ease(0, this.operate, inp.operate || 0, 7);
      this.walk(dt, G); this.body(dt, inp); const c = inp.cam; this.lean = ease(0, this.lean, c ? this.screenTilt * (c[0] * Math.sin(this.yaw) + c[2] * Math.cos(this.yaw)) : 0, 5); this.pose(); return this.out;
    }

    walk(dt, G) {
      const v = this.vel, sp = this.speed, s = this.swing, was = this.moving; this.moving = sp > .15 && this.awake; const wide = !this.awake ? .70 : this.moving ? this.splay * sat(sp) + this.splayGain * sp : 0;
      const travel = this.stride + this.strideGain * sat(sp / 5), T = this.T = clamp(travel / (Math.max(sp, .15) * (1 - s)), this.minCycle, this.maxCycle), stance = (1 - s) * T;
      if (this.moving) { if (!was) { this.phase = 0; for (const l of this.legs) l.cyc = -9; } this.phase += dt / T; }
      let air = 0; for (const l of this.legs) air += l.on ? 1 : 0;
      this.legs.forEach((l, i) => {
        const home = [this.pos[0] + l.F[0] + l.out[0] * wide, 0, this.pos[2] + l.F[2] + l.out[2] * wide], err = len(flat(sub(l.p, home))), q = this.phase + i * .4, cyc = Math.floor(q), f = q - cyc;
        if (!l.on) {
          let go = 0; if (this.moving) { if (l.cyc !== cyc && f < s * .6) { go = (s - f) * T; l.cyc = cyc; } else if (err > .85) go = .16; }
          else if (err > this.idleTolerance && air < 2 && !this.legs[(i + 1) % 5].on && !this.legs[(i + 4) % 5].on) go = .24;
          if (go > 0) { l.on = true; l.t = 0; l.dur = Math.max(go, .08); l.from = l.p.slice(); air++; }
        }
        if (l.on) {
          l.t = Math.min(1, l.t + dt / l.dur); let off = this.moving ? mul(v, (1 - l.t) * l.dur + stance * .5) : [0, 0, 0]; const reach = this.maxReach + sp * (1 - l.t) * l.dur, o = len(off); if (o > reach) off = mul(off, reach / o);
          const to = add(home, off); to[1] = G(to[0], to[2]); const e = smooth(l.t), h = Math.min(this.maxLift, this.lift + this.liftGain * sp); l.p = [l.from[0] + (to[0] - l.from[0]) * e, l.from[1] + (to[1] - l.from[1]) * e + h * Math.sin(Math.PI * l.t), l.from[2] + (to[2] - l.from[2]) * e]; if (l.t >= 1) l.on = false;
        }
      });
    }

    body(dt, inp) {
      const v = this.vel, sp = this.speed, sub_ = smooth(sat(1 - this.power)); let gy = 0; for (const l of this.legs) gy += (l.on ? l.from[1] : l.p[1]) / 5;
      const bob = (this.moving ? .016 * Math.sin(this.phase * 4 * Math.PI) - .04 * sat(sp / 4) : .008 * Math.sin(this.time * this.w.breathe)) - sub_ * this.bodySink; this.bob += (gy + bob - this.bob) * (1 - Math.exp(-dt * 14));
      for (let k = 0; k < 2; k++) { const want = clamp(v[k * 2] * .9 * D, -4 * D, 4 * D), n = Math.max(1, Math.ceil(dt / .02)), h = dt / n; for (let j = 0; j < n; j++) { this.tiltV[k] += (81 * (want - this.tilt[k]) - 9 * this.tiltV[k]) * h; this.tilt[k] += this.tiltV[k] * h; } }
      const goal = inp.look !== undefined ? inp.look : sp > .25 ? Math.atan2(v[0], v[2]) : this.yaw, d = frac((goal - this.yaw) / (2 * Math.PI) + .5) * 2 * Math.PI - Math.PI, st = clamp(d * (1 - Math.exp(-dt * 9)), -this.turnSpeed * D * dt, this.turnSpeed * D * dt); this.yaw += st * this.power; this.yawRate += (st / dt - this.yawRate) * (1 - Math.exp(-dt * 6));
      this.cog += dt * this.power * (this.w.cog + .9 * sp + 3 * this.operate); this.tick += dt * this.power * (this.w.tick + 4 * this.operate); this.tap += dt * this.operate / this.w.tap;
    }

    set(n, q, p) { this.out[n] = {q, p}; }
    child(n, q) { const P = this.out[this.parent[n]], h = this.head, r = qrot(P.q, sub(h[n], h[this.parent[n]])); this.set(n, q ? qmul(P.q, q) : P.q, add(P.p, r)); }

    pose() {
      const h = this.head, t = this.time, w = this.w, on = this.power, sp = this.speed, go = sat(sp / 3), X = [1, 0, 0], Y = [0, 1, 0], base = [this.pos[0], this.bob, this.pos[2]];
      this.set('root', ONE, this.pos.slice()); const tq = qmul(qaxis(X, this.tilt[1]), qaxis([0, 0, 1], -this.tilt[0])), piv = [0, h.turret[1] * .85, 0], at = p => add(base, add(piv, qrot(tq, sub(p, piv))));
      this.set('lower', tq, at(h.lower));
      for (let i = 0; i < 5; i++) this.leg(i, at(this.legs[i].H));
      this.set('turret', qmul(tq, qaxis(Y, this.yaw)), at(h.turret)); this.child('torso', qaxis(X, (5 + 3.5 * go + .5 * Math.sin(t * w.breathe) + 2 * (1 - on)) * D)); this.child('crystal'); this.child('socket_screen', qaxis(X, this.lean * D));
      for (let k = 0; k < 5; k++) { const u = Math.pow(12, 4 - k), n = this.tick / u, e = Math.min(1, frac(n) * u * 4); this.child('wheel' + k, qaxis(X, -Math.max(0, Math.floor(n) - 1 + smooth(e)) * 30 * D)); }
      const F = Math.max(this.fold, 1 - on), open = 1 - F, ax = this.s.book_axis, puff = open * (1.2 * Math.sin(t * w.page) + 2.5 * go); this.child('book', qaxis(X, (.8 * Math.sin(t * w.breathe + 1)) * open * D));
      for (const [g, s] of [['L', 1], ['R', -1]]) {
        this.child('cover_' + g, qaxis(ax, -s * (F * 46 + puff) * D)); for (let k = 1; k < 5; k++) { const gap = 5 + 9 * k; this.child(`page${k}_${g}`, qaxis(ax, -s * (F * (46 + 2 * k - gap) + puff * (1 + .12 * k) + open * .8 * Math.sin(t * w.page * 1.5 - k * .8)) * D)); }
        this.child('cog_' + g, qaxis([0, 0, -1], this.cog * s)); this.child('cogb_' + g, qaxis([0, 0, -1], -this.cog * s * this.s.cogs.cogb)); this.child('cogc_' + g, qaxis([0, 0, -1], -this.cog * s * this.s.cogs.cogc)); this.arm(g, s);
      }
      for (let k = 0; k < 4; k++) { const wave = 4 * Math.sin(t * w.cloth - k * .9) * (.45 + .7 * go), lift = (k ? 13 : 3) * go, sw = clamp(-this.yawRate * 3.2, -16, 16) * (k ? 1 : .3); this.child('ribbon' + (k + 1), qmul(qaxis(Y, sw * D), qaxis(X, (wave + lift) * D))); }
    }

    /* flat three-bone leg: swing the hip toward the foot, place the ankle, then bend the knee between them */
    leg(i, H) {
      const l = this.legs[i], up = [0, 1, 0], F = l.p, o = flat(sub(F, H)), out = len(o) > .05 ? norm(o) : l.out, r = len(o) - len(flat(sub(l.F, l.H))), lean = clamp(12 + 38 * r, 2, 32) * D;
      let A = add(F, add(mul(out, -Math.sin(lean) * l.l3), mul(up, Math.cos(lean) * l.l3))); const d = sub(A, H), x = dot(d, out), y = d[1], L = clamp(Math.hypot(x, y), Math.abs(l.l1 - l.l2) + .02, (l.l1 + l.l2) * .998), th = Math.atan2(y, x) + Math.acos(clamp((l.l1 * l.l1 + L * L - l.l2 * l.l2) / (2 * l.l1 * L), -1, 1));
      const K = add(H, add(mul(out, Math.cos(th) * l.l1), mul(up, Math.sin(th) * l.l1))), k = L / Math.max(Math.hypot(x, y), 1e-6); if (k < 1) A = add(H, add(mul(out, x * k), mul(up, y * k)));
      const qh = between(l.out, out), qf = qmul(between(qrot(qh, sub(l.K, l.H)), sub(K, H)), qh), qt = qmul(between(qrot(qf, sub(l.A, l.K)), sub(A, K)), qf), qs = qmul(between(qrot(qt, sub(l.F, l.A)), sub(F, A)), qt);
      const n = `leg${i}_`; this.set(n + 'hip', qh, H); this.set(n + 'femur', qf, H); this.set(n + 'tibia', qt, K); this.set(n + 'tarsus', qs, A); l.gap = len(sub(add(A, qrot(qs, sub(l.F, l.A))), F));
    }

    arm(g, s) {
      const U = this.s.up, a = this.s.arm, t = this.time, w = this.w, f = v => [v[0] * s, v[1], v[2]], op = this.operate, on = this.power, go = sat(this.speed / 2.5), right = s < 0, mix = right ? 1 - .75 * go : .18 * Math.max(0, Math.sin(t * w.arm * .5)), q = a.reach, p = a.tap; let W = lerp3(q.W, p.W, mix), E = lerp3(q.E, p.E, mix), aim = lerp3(q.aim, p.aim, mix), curl = .25 + .2 * Math.sin(t * w.arm + s), point = 0;
      W = add(W, [.020 * Math.sin(t * w.arm + s), .026 * Math.sin(t * w.arm * 2 + s * 1.3) + .03 * go * Math.sin(this.phase * 4 * Math.PI + s), .022 * Math.sin(t * w.arm + 2 + s)]);
      if (op > .001) {                                                                     // working the holographic screen: quick right-hand taps, slow left-hand swipes
        const slope = Math.tan(this.lean * D), n = Math.floor(this.tap), u = this.tap - n, spot = m => { if (right && w.tapLoop) m = ((m % w.tapLoop) + w.tapLoop) % w.tapLoop; const v = spread(m, .754878), y = Math.cos(m * w.swipeY); return right ? [-.10 + .42 * spread(m, .618034), U + 1.27 + .40 * v, .84 + slope * (.40 * v - .135)] : [.16 + .30 * Math.sin(m * w.swipeX), U + 1.22 + .16 * y, .80 + Math.max(0, slope * (.16 * y - .185))]; }, m = smooth(sat(u / .55)), press = right ? Math.sin(Math.PI * sat((u - .55) / .4)) : 0, c = right ? lerp3(spot(n - 1), spot(n), m) : spot(this.tap);
        const Wo = add(c, [0, 0, .085 * press]); W = lerp3(W, Wo, op); E = lerp3(E, [1.06, U + 1.16, .50], op); aim = lerp3(aim, [-.10, right ? .05 : .22, 1], op); curl += (.2 - curl) * op; point = right ? op : 0;
      }
      if (on < .999) { W = lerp3([.50, U + 1.10, 1.04], W, on); E = lerp3([1.02, U + 1.12, .42], E, on); aim = lerp3([-.25, -.62, .74], aim, on); curl += (.9 - curl) * (1 - on); }
      const S = f(a.S), Wt = f(W), d = sub(Wt, S), L = clamp(len(d), Math.abs(a.up - a.fore) + .02, (a.up + a.fore) * .998), dir = norm(d), hint = sub(f(E), S), side = norm(sub(hint, mul(dir, dot(hint, dir)))), c = clamp((a.up * a.up + L * L - a.fore * a.fore) / (2 * a.up * L), -1, 1), El = add(S, add(mul(dir, a.up * c), mul(side, a.up * Math.sqrt(1 - c * c)))), We = add(S, mul(dir, L));
      const E0 = f(a.E), W0 = f(a.W), n0 = cross(sub(E0, S), sub(W0, E0)), n1 = cross(sub(El, S), sub(We, El)), up = [0, 1, 0], T = this.out.torso, h0 = this.head.torso, place = (n, r, at) => this.set(n + g, qmul(T.q, r), add(T.p, qrot(T.q, sub(at, h0))));
      place('upperarm_', qmul(look(sub(El, S), n1), qinv(look(sub(E0, S), n0))), S); place('forearm_', qmul(look(sub(We, El), n1), qinv(look(sub(W0, E0), n0))), El); place('hand_', qmul(look(f(norm(aim)), up), qinv(look(f(a.aim), up))), We);
      const lat = [a.lat[0], a.lat[1] * s, a.lat[2] * s], bend = (n, x) => this.child(n + g, qaxis(lat, x * D)); bend('fing0a_', -8 * curl * (1 - point)); bend('fing0b_', -26 * curl * (1 - point)); bend('fing1a_', -8 * curl - 14 * point); bend('fing1b_', -26 * curl - 44 * point); bend('thumba_', 10 * curl + 8 * point); bend('thumbb_', 16 * curl + 14 * point);
    }
  }
  if (typeof module !== 'undefined') module.exports = {LedgerRig, qrot, sub, add, qmul, qinv, len}; else root.LedgerRig = LedgerRig;
})(typeof window !== 'undefined' ? window : globalThis);
