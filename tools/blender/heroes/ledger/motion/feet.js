// node feet.js <folder with spec.json>: walks at five speeds in twelve directions, stops, works, shuts down. Reports how far planted feet slide.
const fs = require('fs'), {LedgerRig, sub, len} = require('./rig.js'), dir = process.argv[2], spec = JSON.parse(fs.readFileSync(dir + '/spec.json')), dt = 1 / 60; let dump = [];
for (const sp of [1, 2, 3, 4, 5]) {
  let gap = 0, air = 0, airMin = 9, slip = 0, off = 0, bobs = [], n = 0, steps = 0, T = 0, knee = 0;
  for (let h = 0; h < 12; h++) {
    const a = h * 30 * Math.PI / 180, r = new LedgerRig(spec); let pos = [0, 0, 0], prev = null;
    for (let i = 0; i < 300; i++) {
      const go = i < 200 ? Math.min(1, i / 12) : 0; pos = [pos[0] + Math.sin(a) * sp * go * dt, 0, pos[2] + Math.cos(a) * sp * go * dt]; r.update(dt, {pos});
      const up = r.legs.filter(l => l.on).length; if (i > 40 && i < 200) { air = Math.max(air, up); airMin = Math.min(airMin, up); bobs.push(r.bob); T = r.T; }
      r.legs.forEach((l, k) => { gap = Math.max(gap, l.gap); if (prev && !l.on && !prev[k].on) slip = Math.max(slip, len(sub(l.p, prev[k].p))); if (prev && l.on && !prev[k].on) steps++; if (i > 40) off = Math.max(off, len(sub([l.p[0], 0, l.p[2]], [pos[0] + l.F[0], 0, pos[2] + l.F[2]]))); });
      prev = r.legs.map(l => ({p: l.p.slice(), on: l.on})); n++;
      if (sp === 3 && i >= 100 && i < 148 && h % 2 === 0 && i % 2 === 0 || sp === 5 && i >= 100 && i < 130 && h % 3 === 0 && i % 2 === 0) dump.push({tag: `${sp} m/s heading ${h * 30}`, pos, out: JSON.parse(JSON.stringify(r.out))});
    }
    const err = Math.max(...r.legs.map(l => len(sub([l.p[0], 0, l.p[2]], [pos[0] + l.F[0], 0, pos[2] + l.F[2]])))); if (err > .15) console.log('not settled', sp, h * 30, err.toFixed(2));
  }
  console.log(`${sp} m/s: cycle ${T.toFixed(2)} s, foot error ${(gap * 1000).toFixed(1)} mm, planted slip ${(slip * 1000).toFixed(2)} mm, feet up ${airMin}-${air}, furthest from home ${off.toFixed(2)} m, bob ${((Math.max(...bobs) - Math.min(...bobs)) * 100).toFixed(1)} cm, steps ${steps}`);
}
const r = new LedgerRig(spec); let pos = [0, 0, 0]; for (let i = 0; i < 700; i++) { r.update(dt, {pos, operate: i > 60 && i < 330 ? 1 : 0, fold: i > 360 && i < 480 ? 1 : 0, power: i > 540 ? 0 : 1, look: i < 60 ? 0 : i < 330 ? 1.2 : 0}); if (i % 12 === 0) dump.push({tag: i < 60 ? 'idle' : i < 330 ? 'operate' : i < 360 ? 'idle2' : i < 480 ? 'fold' : i < 540 ? 'unfold' : 'power down', pos, out: JSON.parse(JSON.stringify(r.out))}); }
console.log('stand and act: foot error', (Math.max(...r.legs.map(l => l.gap)) * 1000).toFixed(1), 'mm');
fs.writeFileSync(dir + '/dump.json', JSON.stringify(dump)); console.log('frames for the collision test', dump.length);
