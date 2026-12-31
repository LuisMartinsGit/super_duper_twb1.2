// node clips.js <folder with spec.json>: bakes the walking code into clips.json, 30 pictures a second, in place.
const fs = require('fs'), {LedgerRig, sub, len} = require('./rig.js'), dir = process.argv[2], spec = JSON.parse(fs.readFileSync(dir + '/spec.json')), dt = 1 / 60, TAU = 2 * Math.PI, P = TAU / 13, out = {};
const copy = o => JSON.parse(JSON.stringify(o)), rebase = (o, x) => { for (const b of Object.values(o)) b.p = [b.p[0] - x[0], b.p[1], b.p[2] - x[2]]; return o; };
function clip(name, frames, warm, rhythm, step, loop) { const r = new LedgerRig(spec); Object.assign(r.w, rhythm); let pos = [0, 0, 0]; const F = []; r.time = -warm * dt;
  for (let i = 0; i < warm + frames * 2 + (loop ? 1 : 0); i++) { const inp = step(i - warm, r); if (inp.v) pos = [pos[0] + inp.v[0] * dt, 0, pos[2] + inp.v[2] * dt]; r.update(dt, {pos, ...inp}); if (i >= warm && (i - warm) % 2 === 0) F.push(rebase(copy(r.out), pos)); }
  if (loop) { const a = F[0], b = F[frames]; let e = 0; for (const n in a) if (!/^(cog|wheel)/.test(n)) e = Math.max(e, len(sub(a[n].p, b[n].p))); console.log(name, 'loop gap', (e * 1000).toFixed(2), 'mm over', frames, 'frames'); F.length = frames + 1; } out[name] = {frames: F, loop: !!loop}; }
const w8 = TAU / 8, w4 = TAU / 4, slow = {arm: 2 * w8, breathe: 2 * w8, page: 2 * w8, cloth: 4 * w8, cog: 8 * P / 8, tick: 0}, v = .35 / .12;
clip('idle', 240, 480, slow, () => ({}), true);
clip('scuttle', 120, 480 * 2, {arm: 2 * w4, breathe: 2 * w4, page: 2 * w4, cloth: 2 * w4, cog: 26 * P / 4 - .9 * v, tick: 0}, () => ({v: [0, 0, v]}), true);
clip('operate', 120, 480 * 2, {arm: 2 * w4, breathe: 2 * w4, page: 2 * w4, cloth: 2 * w4, cog: 26 * P / 4 - 3, tick: 0, tap: .5, tapLoop: 8, swipeX: TAU / 8, swipeY: TAU / 8}, () => ({operate: 1}), true);
clip('fold', 36, 480, slow, i => ({fold: i >= 0 ? 1 : 0}), false); clip('power_down', 90, 480, slow, i => ({power: i >= 0 ? 0 : 1}), false);
fs.writeFileSync(dir + '/clips.json', JSON.stringify(out)); console.log('scuttle speed', v.toFixed(3), 'm/s', Object.entries(out).map(([k, c]) => `${k}:${c.frames.length}`).join(' '));
