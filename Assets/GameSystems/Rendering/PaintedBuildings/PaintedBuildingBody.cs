// PaintedBuildingBody.cs
// All there is to see of one painted building (docs/Design/Art_Direction.md
// § 6.8), and which of its forms it has right now: standing whole, broken and
// breaking (PaintedBuildingFall), going up (PaintedBuildingRise); and the ground
// round it (PaintedFooting). It belongs to a view (PaintedBuilding), and when the
// building is destroyed to what remains of it (PaintedRemains), which outlives the
// view.
//
// The clips are read when they are first needed. Until one is there the building
// keeps the form it has.

using System.Collections.Generic;
using TheWaningBorder.World.Terrain;
using UnityEngine;

namespace TheWaningBorder.Rendering
{
    public sealed class PaintedBuildingBody
    {
        private readonly PaintedBuildingModel _model;
        private readonly MeshRenderer _standing, _flames;       // none: rubble laid down as such
        private readonly bool _onWall;                          // a section of a wall: it follows the wall, and has no ground of its own
        private readonly PaintedBuildingArt.Look _look;
        private readonly List<PaintedFooting.Lamp> _lamps = new List<PaintedFooting.Lamp>();

        private Transform _home;
        private Material _worn;                                 // what the standing building wears
        private bool _anew;                                     // some of it has changed
        private bool _told;                                     // whose it is (Own)
        private PaintedFooting _footing;
        private PaintedBuildingClip _fallClip, _riseClip;
        private PaintedBuildingFall _fall;
        private PaintedBuildingRise _rise;
        private Vector4 _plane = new Vector4(0f, 0f, 0f, 1f);
        private Color _owner = Color.white;
        private float _faded = 1f, _groundLeft = 1f;
        private bool _wasAlive = true;
        private Vector4 _bend, _gaps, _beat, _signs;
        private float _doors;

        private int _state;                                     // PaintedBuildingFall: 0 whole .. 3 rubble
        private int _wasSo;                                     // the state it was in when it was first seen
        private bool _building, _built;
        private float _work;

        public PaintedBuildingBody(Transform home, PaintedBuildingModel model, MeshRenderer standing, MeshRenderer flames, bool onWall = false)
        {
            _home = home;
            _model = model;
            _standing = standing;
            _flames = flames;
            _onWall = onWall;
            _look = PaintedBuildingArt.At(home.position);
            foreach (var l in model.lamps) _lamps.Add(new PaintedFooting.Lamp { Place = PaintedBuildingMesh.ToOwn(l.place), Light = l.light, Reach = l.reach });
            if (_standing != null) _signs = _gaps = PaintedBuildingArt.GapsOf(_standing.sharedMaterial);
            if (_standing != null) PaintedBuildingArt.Dress(_standing.material, _look);     // a copy of its own, from now on
        }

        public PaintedBuildingModel Model => _model;

        /// <summary>The rubble has come to rest.</summary>
        public bool Lies => _fall != null && _fall.Stage == PaintedBuildingFall.Rubble && _fall.Rests;

        /// <summary>Metres from the ground to the top of what lies there.</summary>
        public float HeightOfRubble => _fall != null ? _fall.HeightOfRubble : _model.height;

        /// <summary>There is nothing to show it breaking with: its clip is not in the game.</summary>
        public bool CannotFall => _fallClip != null && _fallClip.Now == PaintedBuildingClip.State.Missing;

        /// <summary>It stands whole, and nothing about it changes: it needs no Tick.</summary>
        public bool Idle => !_building && _fall == null && _state == 0 && !_anew;

        // ─── What it is told ──────────────────────────────────────────────

        /// <summary>Below this share of its health its breakdown is read into memory, so that it is there when it is needed.</summary>
        private const float Endangered = 0.9f;

        /// <summary>It has this share of its health left. at once: nobody has looked at it for a while.</summary>
        public void Hurt(float share, bool atOnce)
        {
            var cfg = PaintedBuildingArt.Config;
            if (cfg == null) return;
            if (share < Endangered) Expect(); else if (share > 0.5f * (1f + Endangered)) Forget();
            int now = share < cfg.criticalBelow ? PaintedBuildingFall.Critical : share < cfg.damagedBelow ? PaintedBuildingFall.Damaged : 0;
            // Repaired only when it is well past a limit, or every hit and every stroke of the hammer would turn it over.
            while (now < _state && share < (_state == PaintedBuildingFall.Critical ? cfg.criticalBelow : cfg.damagedBelow) + cfg.repairedAbove) now++;
            Become(now, atOnce);
        }

        /// <summary>The state it goes to (PaintedBuildingFall). at once: it has been so for a while, only nobody saw it.</summary>
        public void Become(int state, bool atOnce)
        {
            if (state == _state && !atOnce) return;
            _state = state;
            if (!atOnce) return;
            if (_fall != null) _fall.Jump(state); else _wasSo = state;
        }

        /// <summary>It may break soon: its clip should be there by then.</summary>
        public void Expect()
        {
            if (_fallClip == null) _fallClip = PaintedBuildingClip.Take(_model.id + "_fall");
        }

        /// <summary>It is sound: the clip may go again.</summary>
        public void Forget()
        {
            if (_fall != null || _fallClip == null || _state > 0) return;
            _fallClip.Drop();
            _fallClip = null;
        }

        /// <summary>It is being built, or was finished a moment ago and the last of it still lands.</summary>
        public bool Rises => _building;

        /// <summary>It comes down, or lies: it is past breaking where it stands.</summary>
        public bool Falls => _fall != null && _fall.Stage == PaintedBuildingFall.Rubble;

        /// <summary>It is a building site: the work on it is not done.</summary>
        public bool IsSite => _building && !_built;

        /// <summary>It is a building site, and the work is this far. anew: nobody has seen it for a while.</summary>
        public void Build(float progress, bool anew)
        {
            if (!_building)
            {
                _building = true;
                _riseClip = PaintedBuildingClip.Take(_model.id + "_build");
                Whole(false);
            }
            _work = progress;
            if (_rise == null) return;
            if (anew) _rise.Seen(progress); else _rise.Reach(progress);
        }

        /// <summary>The work is done.</summary>
        public void Finish()
        {
            if (!_building || _built) return;
            _built = true;
            _work = 1f;
            _rise?.Finish();
        }

        /// <summary>Its owner's colour, for what nobody else paints: a section of a wall, or rubble that has no standing building to take
        /// it from.</summary>
        public void Own(Color owner)
        {
            _owner = owner;
            _told = _anew = true;
            if (_standing != null) PaintedBuildingArt.SetOwner(_standing.sharedMaterial, owner);
        }

        /// <summary>The wall it is a section of runs so where it stands (PaintedBend).</summary>
        public void Follow(Vector4 bend)
        {
            _bend = bend;
            _plane = new Vector4(0f, 0f, 0f, 1f);
            _anew = true;
            if (_standing != null)
            {
                PaintedBuildingArt.SetBend(_standing.sharedMaterial, bend);
                // The shader moves its corners: the bounds have to reach as far.
                var room = _model.body.bounds;
                float rise = Mathf.Max(Mathf.Abs(bend.z), Mathf.Abs(bend.w)), bow = Mathf.Abs(bend.x) * PaintedBend.Section * PaintedBend.Section * 0.25f;
                room.Expand(new Vector3(0f, rise, bow) * 2f);
                _standing.localBounds = room;
            }
            if (_fall != null) _fall.Bend = bend;
            if (_rise != null) _rise.Bend = bend;
        }

        /// <summary>Its doors are so far open, 0..1.</summary>
        public void Doors(float open)
        {
            _doors = open;
            if (_worn != null) PaintedBuildingArt.SetDoors(_worn, open);
            if (_fall != null) _fall.Doors = open;
            if (_rise != null) _rise.Doors = open;
        }

        /// <summary>A ward pulses (WardPulseVfx): light goes through its crystals. x: the height it has reached, y: half as wide as it is,
        /// metres; z: how strong it is there; w: how much brighter everything is that shines by itself, and its light on the ground.</summary>
        public void Beat(Vector4 beat)
        {
            if (beat == _beat) return;
            _beat = beat;
            if (_worn != null) PaintedBuildingArt.SetBeat(_worn, beat);
            _fall?.Beat(beat);
            _rise?.Beat(beat);
            if (_fall == null && _rise == null) _footing?.Shine(_lamps, _faded * (1f + beat.w));
        }

        /// <summary>These of its numbered pieces are left out (PaintedWallGaps).</summary>
        public void Gaps(Vector4 gaps)
        {
            if (gaps == _gaps) return;
            _gaps = gaps;
            _anew = true;
            if (_standing != null) PaintedBuildingArt.SetGaps(_standing.sharedMaterial, gaps);
        }

        /// <summary>It follows this path, counted from 1; 0: none yet. Its model carries a sign for every path, numbered in their order,
        /// and only the one of its own is seen. A building without signs shows no difference.</summary>
        public void Path(int path)
        {
            if (_signs == Vector4.zero) return;
            int all = Mathf.RoundToInt(_signs.x);
            Gaps(new Vector4(path > 0 ? all & ~(1 << (path - 1)) : all, _signs.y, _signs.z, _signs.w));
        }

        /// <summary>The rubble goes as the work on it goes on (PaintedBuildingFall.Sweep).</summary>
        public void Sweep(float progress, float since, PaintedBuildingFall.Way way, Vector2 wave)
        {
            _groundLeft = progress >= 0f ? 1f - Mathf.Clamp01(since / 1.2f) : 1f;
            if (_fall == null) return;
            _fall.Sweep(progress, since, way, wave);
            _fall.Show(progress < Swept);
        }

        /// <summary>When the work has got this far, nothing is left of the rubble it goes up on.</summary>
        public const float Swept = 0.118f;

        // ─── Where it is ──────────────────────────────────────────────────

        /// <summary>The ground under it changed, or it was moved: its slope as a plane, so that sand and snow are blown against the
        /// foot where the foot is.</summary>
        public void Stand()
        {
            if (_onWall) return;                                // it follows the wall (Follow)
            var room = _model.body.bounds;
            float reach = Mathf.Max(1f, Mathf.Min(room.extents.x, room.extents.z) - PaintedBuildingMesh.Room), mean = 0f, right = 0f, back = 0f, foot = _home.position.y;
            for (int i = -1; i <= 1; i++)
                for (int k = -1; k <= 1; k++)
                {
                    Vector3 at = _home.TransformPoint(PaintedBuildingMesh.FromOwn(new Vector3(i * reach, k * reach, 0f)));
                    float h = TerrainUtility.GetHeight(at.x, at.z) - foot;
                    mean += h / 9f;
                    right += i * h / (6f * reach);
                    back += k * h / (6f * reach);
                }
            _plane = new Vector4(right, back, mean, 1f);
            _anew = true;
            if (_footing == null)
            {
                var cfg = PaintedBuildingArt.Config;
                if (cfg == null) return;
                _footing = new PaintedFooting(_home, cfg, room);
                PaintedBuildingArt.Dress(_footing.Material, _look);
                if (_standing != null && !_building) Settle(); else _footing.Fade(0f);
            }
            _footing.Stand();
        }

        public void MoveTo(Transform home)
        {
            _home = home;
            if (_standing != null) _standing.transform.SetParent(home, false);
            if (_flames != null) _flames.transform.SetParent(home, false);
            _footing?.MoveTo(home);
            _fall?.MoveTo(home);
            _rise?.MoveTo(home);
        }

        // ─── What is to be seen ───────────────────────────────────────────

        /// <param name="dt">Seconds since the last time.</param>
        /// <param name="alive">Its fires, its smoke and its light are to be seen.</param>
        /// <param name="left">How much of them, and of the ground round it, is left: less than 1 when it goes.</param>
        public void Tick(float dt, bool alive, float left = 1f)
        {
            Dress();
            float there = PaintedBuildingArt.There(_fall?.Worn ?? _rise?.Worn ?? _worn) * left;
            if (_building) { Rise(dt, there, alive); return; }

            if (_fall == null && _state > 0)
            {
                Expect();
                if (_fallClip.Poll() && PaintedBuildingArt.Config != null)
                {
                    _fall = new PaintedBuildingFall(_home, Layer, _fallClip, PaintedBuildingArt.Config, _look.Land) { Bend = _bend, Doors = _doors };
                    if (_wasSo > 0) _fall.Jump(_wasSo);
                    _wasSo = 0;
                    _anew = true;
                    Whole(false);
                    Dress();
                }
            }
            if (_fall == null)
            {
                // Whole, or its clip is still being read. Only a level-up still changes anything.
                if (there != _faded) { _footing?.Fade(there); _footing?.Shine(_lamps, there); _faded = there; }
                return;
            }
            _fall.Step(dt, _state, PaintedBuildingArt.Config != null ? PaintedBuildingArt.Config.catchUp : 1f);
            if (_fall.Stage == 0 && _fall.Healed)
            {
                _fall.Destroy();
                _fall = null;
                Whole(true);
                Settle();
                return;
            }
            if (alive || _wasAlive || !_fall.Rests || _groundLeft < 1f) _fall.Draw(_footing, there, alive, _plane);
            _wasAlive = alive;
            _faded = there * _groundLeft;
            _footing?.Fade(_faded);
        }

        private void Rise(float dt, float there, bool alive)
        {
            if (_rise == null)
            {
                if (!_riseClip.Poll())
                {
                    if (_riseClip.Now == PaintedBuildingClip.State.Missing) Raised();
                    return;
                }
                if (PaintedBuildingArt.Config == null) { Raised(); return; }
                bool onRubble = PaintedRemains.At(_home.position, _model.id) != null;
                _rise = new PaintedBuildingRise(_home, Layer, _riseClip, PaintedBuildingArt.Config, _look.Land, onRubble, _work) { Bend = _bend, Doors = _doors };
                if (_built) _rise.Finish();
                _anew = true;
                Dress();
            }
            _rise.Tick(dt);
            // Hurt already: it breaks now, and does not wait for its machines to get in step with the standing building's.
            if (_rise.Stands || (_rise.Landed && _state > 0 && _fallClip != null && _fallClip.Poll())) { Raised(); return; }
            if (_rise.OnRubble) PaintedRemains.At(_home.position, _model.id)?.Sweep(_rise.Progress, _rise.Clock, WayOf(_model.id), _rise.Wave);
            _rise.Draw(_footing, there, alive, _plane);
        }

        /// <summary>Finished: the standing building takes over.</summary>
        public void Raised()
        {
            _rise?.Destroy();
            _rise = null;
            _riseClip?.Drop();
            _riseClip = null;
            _building = _built = false;
            Whole(true);
            Settle();
        }

        private static PaintedBuildingFall.Way WayOf(string id)
            => id.StartsWith("al") ? PaintedBuildingFall.Way.TakenAway : id.StartsWith("fe") ? PaintedBuildingFall.Way.IntoTheFurnace
             : id.StartsWith("ru") ? PaintedBuildingFall.Way.ByMagic : PaintedBuildingFall.Way.CarriedOff;

        private int Layer => _standing != null ? _standing.gameObject.layer : _home.gameObject.layer;

        /// <summary>The standing building's own model is there, or not. Switched off as an object: a level-up's wave draws over
        /// every mesh that is on.</summary>
        private void Whole(bool there)
        {
            if (_standing != null) _standing.gameObject.SetActive(there);
            if (_flames != null) _flames.gameObject.SetActive(there);
        }

        /// <summary>The ground of the standing building.</summary>
        private void Settle()
        {
            if (_footing == null) return;
            _footing.Ground(_model.ground, _model.ground, 0f, 0f);
            _footing.Shine(_lamps);
            _footing.Fade(1f);
            _faded = 1f;
        }

        /// <summary>The standing building's material is its own copy, made here, by its owner's colour or by a level-up's wave: when
        /// another one takes its place that one is dressed too. What breaks or goes up wears the same. After the first
        /// copy only sharedMaterial is touched: Renderer.material would put another one in the place of the wave's, which the wave then
        /// neither moves on nor takes back.</summary>
        private void Dress()
        {
            var worn = _standing != null ? _standing.sharedMaterial : null;
            if (worn != null && (worn != _worn || _anew))
            {
                _worn = worn;
                PaintedBuildingArt.Dress(worn, _look);
                PaintedBuildingArt.SetGround(worn, _plane);
                PaintedBuildingArt.SetDoors(worn, _doors);
                PaintedBuildingArt.SetGaps(worn, _gaps);
                PaintedBuildingArt.SetBeat(worn, _beat);
                if (_onWall) PaintedBuildingArt.SetBend(worn, _bend);
                if (_told) PaintedBuildingArt.SetOwner(worn, _owner);
                _anew = true;
            }
            if (_standing == null && _anew)
            {
                if (_worn == null) _worn = new Material(PaintedBuildingArt.Config.standing);
                PaintedBuildingArt.Dress(_worn, _look);
                PaintedBuildingArt.SetGround(_worn, _plane);
                PaintedBuildingArt.SetOwner(_worn, _owner);
            }
            _fall?.Wear(_worn, _anew);
            _rise?.Wear(_worn, _anew);
            _anew = false;
        }

        public void Destroy()
        {
            _fall?.Destroy();
            _rise?.Destroy();
            _fallClip?.Drop();
            _riseClip?.Drop();
            _footing?.Destroy();
            if (_worn != null && !PaintedBuildingArt.Waves(_worn)) Object.Destroy(_worn);
        }
    }
}
