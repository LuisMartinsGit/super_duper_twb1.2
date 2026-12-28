// CurseCreatureView.Acts.cs
// What each of the three does, by the clock of the system that fights for it, and the light
// that goes with it. See CurseCreatureView.cs.

using Unity.Entities;
using UnityEngine;
using TheWaningBorder.Audio;
using TheWaningBorder.Border;

namespace TheWaningBorder.Rendering
{
    public sealed partial class CurseCreatureView
    {
        // The places light starts from.
        private CurseCreatureMoves.Mark _edgeR, _edgeL, _starR, _starL, _muzzle, _bore, _horn, _stars;
        private readonly CurseCreatureMoves.Mark[] _prisms = new CurseCreatureMoves.Mark[GodsplinterState.Prisms];
        private int _orb;

        /// <summary>The light that stands on the cut edges of the Godsplinter's front: the sky's, not its own.</summary>
        private static readonly Vector3 Warm = new Vector3(1f, 0.955f, 0.71f);

        // Where the tips were a frame ago: what is quick leaves light in the air.
        private Vector3 _tipR, _midR, _tipL, _midL;
        private bool _trails;
        private Vector3 _goal;                          // where the Godsplinter means to strike when it flies
        private static readonly Vector3 FlightStreak = new Vector3(2.6f, 2.9f, -0.9f);

        /// <summary>The group it feeds a point with, how surely (0 to 1), and where the end of its lance is and points to.</summary>
        internal VeilstingerLink Link { get; private set; }
        internal float Feeds { get; private set; }
        /// <summary>Seconds into the round in which its lance kicks.</summary>
        internal float LinkClock => _stands;
        internal Vector3 Tip { get; private set; }
        internal Vector3 Way { get; private set; }

        private void Bound(EntityManager em)
        {
            switch (kind)
            {
                case CurseCreatureKind.Crystalling:
                    _edgeR = _moves.MarkOf("edgeR");
                    _edgeL = _moves.MarkOf("edgeL");
                    _starR = _moves.MarkOf("starR");
                    _starL = _moves.MarkOf("starL");
                    _clock = em.HasComponent<AttackCooldown>(Who) ? em.GetComponentData<AttackCooldown>(Who).Timer : 0f;
                    break;
                case CurseCreatureKind.Veilstinger:
                    _muzzle = _moves.MarkOf("muzzle");
                    _bore = _moves.MarkOf("barrel");
                    _clock = em.GetComponentData<VeilstingerState>(Who).CooldownTimer;
                    break;
                default:
                    _muzzle = _moves.MarkOf("muzzle");
                    _bore = _moves.MarkOf("bore");
                    _horn = _moves.MarkOf("horn");
                    _stars = _moves.MarkOf("stars");
                    _orb = _moves.PartOf("Orb");
                    for (int i = 0; i < _prisms.Length; i++) _prisms[i] = _moves.MarkOf("turret" + i);
                    break;
            }
        }

        /// <summary>One look at the simulation: does something begin?</summary>
        private void Watch(EntityManager em, CurseCreatures all, float dt)
        {
            Rise(em, all, dt);
            switch (kind)
            {
                case CurseCreatureKind.Crystalling: Slashes(em); break;
                case CurseCreatureKind.Veilstinger: Shoots(em, dt); break;
                default: Fights(em, dt); break;
            }
        }

        // The clock runs down from one blow to the next. It winds up while the last of it runs, so
        // that the first cut falls with the blow; the very first of a fight comes without a warning.
        private void Slashes(EntityManager em)
        {
            float left = em.GetComponentData<AttackCooldown>(Who).Timer, cut = _moves[CreatureClip.Slash].Hits[0];
            bool struck = left > _clock + 0.2f && _rises <= 0f;
            _clock = left;
            if (struck)
            {
                if (_act != CreatureClip.Slash || Mathf.Abs(_actAt - cut) > 0.25f) Begin(CreatureClip.Slash, cut - 0.05f);
            }
            else if (left > 0f && left <= cut && _act == CreatureClip.None && _speed < 1f && em.GetComponentData<Target>(Who).Value != Entity.Null) Begin(CreatureClip.Slash, cut - left);
        }

        private void Shoots(EntityManager em, float dt)
        {
            Link = em.GetComponentData<VeilstingerLink>(Who);
            Feeds = Mathf.MoveTowards(Feeds, Link.Linked && _rises <= 0f ? 1f : 0f, dt * 3.5f);
            var s = em.GetComponentData<VeilstingerState>(Who);
            float leaves = _moves[CreatureClip.Shoot].Hits[0], left = Mathf.Max(s.CooldownTimer, s.AimTimeRequired - s.AimTimer);
            bool shot = s.CooldownTimer > _clock + 0.2f && _rises <= 0f;
            _clock = s.CooldownTimer;
            if (Link.Linked) { if (_act == CreatureClip.Shoot && _actAt < leaves) Break(); }
            else if (shot)
            {
                if (_act != CreatureClip.Shoot || Mathf.Abs(_actAt - leaves) > 0.25f) Begin(CreatureClip.Shoot, leaves - 0.03f);
            }
            else if (s.AimTimer > 0f && left > 0f && left <= leaves && _act == CreatureClip.None) Begin(CreatureClip.Shoot, leaves - left);
        }

        private void Fights(EntityManager em, float dt)
        {
            var s = em.GetComponentData<GodsplinterState>(Who);
            if (s.Act == GodsplinterAct.Bombard) Keep(CreatureClip.Bombard, s.ActTime);
            else if (s.Act == GodsplinterAct.Ram) Keep(CreatureClip.Ram, s.ActTime);
            else if (s.Act == GodsplinterAct.Fly)
            {
                Keep(CreatureClip.Fly, s.ActTime);
                _goal = s.ActAt;
            }
            else if (_act != CreatureClip.None && _actAt < _moves[_act].Seconds - 0.2f) Break();

            if (s.Volleying != 0) _volley = _volley > 0f && Mathf.Abs(_volley + dt - s.VolleyTime) < 0.09f ? _volley + dt : Mathf.Max(1e-4f, s.VolleyTime);
            else if (_volley > 0f) { _volley += dt; if (_volley >= _moves[CreatureClip.Volley].Seconds) _volley = 0f; }
        }

        private void Pose(ref CreaturePose p)
        {
            if (_act != CreatureClip.None)
            {
                p.Act = _act;
                p.ActAt = _actAt;
                p.ActWeight = ActWeight();
            }
            if (Feeds > 0f && kind == CurseCreatureKind.Veilstinger)
            {
                // Its lance up at the point, and its feet with it as long as it stands.
                float w = CurseAir.Ramp(0f, 1f, Feeds);
                if (p.Act == CreatureClip.None) { p.Act = CreatureClip.Link; p.ActAt = _stands; p.ActWeight = w * (1f - _goes); }
                p.Over = CreatureClip.Link;
                p.OverAt = _stands;
                p.OverWeight = w;
            }
            else if (_volley > 0f)
            {
                float end = _moves[CreatureClip.Volley].Seconds;
                p.Over = CreatureClip.Volley;
                p.OverAt = _volley;
                p.OverWeight = CurseAir.Ramp(0f, In * 2f, _volley) * (1f - CurseAir.Ramp(end - Out, end, _volley));
            }
        }

        /// <summary>In the middle of a motion something lands (what flies is CurseCreatures.Shots').</summary>
        private void Struck(CurseCreatures all, CreatureClip act, int i)
        {
            var air = all.Air;
            if (act == CreatureClip.Slash)
            {
                var at = transform.TransformPoint(new Vector3(i == 0 ? 0.25f : -0.25f, 0.8f, 1.35f));
                air.Splinters(at, 3, 0.5f, 3f, 1.6f);
                air.Flash(at, 0.5f, air.Ice, 0.7f, true);
                if (i == 0) GameSounds.PlayAt(Sfx.CreatureSlash, At);           // both cuts are in it
            }
            else if (act == CreatureClip.Ram)
            {
                var at = transform.TransformPoint(i == 0 ? new Vector3(0f, 1.9f, 4.4f) : new Vector3(0f, 0.3f, 3.0f));
                air.Rams(at, i == 1);
                all.Shake(at, i == 0 ? 0.6f : 1f);
                GameSounds.PlayAt(i == 0 ? Sfx.CreatureHorn : Sfx.CreatureWeight, at);
            }
            else if (act == CreatureClip.Fly)
            {
                air.TakesOff(At, transform.forward);
                all.Shake(At, 0.5f);
                GameSounds.PlayAt(Sfx.CreatureFlies, At);
            }
        }

        /// <summary>The end of its flight.</summary>
        private void Smashes(CurseCreatures all)
        {
            var at = transform.TransformPoint(new Vector3(0f, 1.7f, 2.2f));
            all.Air.Smash(at, transform.forward);
            all.Shake(at, 1.8f);
            GameSounds.PlayAt(Sfx.CreatureSmash, at);
        }

        private Vector3 Place(CurseCreatures all, in CurseCreatureMoves.Mark mark, int i) =>
            transform.TransformPoint(all.Poses.At(Row, mark.Part, mark.At[i < 0 ? mark.At.Length + i : i]));

        /// <summary>The light about it. Its row has been worked out; <paramref name="near"/>: near enough for the smallest of it.</summary>
        internal void Shine(CurseCreatures all, bool near)
        {
            var air = all.Air;
            float c = all.Poses.Gathered(Row), whole = _broken ? 0f : 1f;
            switch (kind)
            {
                case CurseCreatureKind.Crystalling: ShineSlashing(all, air, c, whole, near); break;
                case CurseCreatureKind.Veilstinger: ShineShooting(all, air, c, whole, near); break;
                default: ShineHuge(all, air, c, whole, near); break;
            }
        }

        private void ShineSlashing(CurseCreatures all, CurseAir air, float c, float whole, bool near)
        {
            // Its blades leave light in the air.
            bool fast = _act == CreatureClip.Slash && _actAt > 0.26f && _actAt < 0.74f && near;
            if (fast)
            {
                Vector3 tipR = Place(all, _edgeR, -1), midR = Place(all, _edgeR, 4), tipL = Place(all, _edgeL, -1), midL = Place(all, _edgeL, 4);
                if (_trails)
                {
                    air.Leave(_tipR, tipR, 0.075f, air.Ice, 0.95f, 0.20f);
                    air.Leave(_midR, midR, 0.05f, air.Pale, 0.5f, 0.15f);
                    air.Leave(_tipL, tipL, 0.075f, air.Ice, 0.95f, 0.20f);
                    air.Leave(_midL, midL, 0.05f, air.Pale, 0.5f, 0.15f);
                }
                _tipR = tipR;
                _midR = midR;
                _tipL = tipL;
                _midL = midL;
            }
            _trails = fast;
            if (whole <= 0f || c < 0.02f || !near) return;
            float r = 0.17f + 0.30f * Mathf.Clamp01(c - 0.2f), k = 0.45f + Mathf.Clamp01(c);
            air.Lights.Star(Place(all, _starR, 0), r, air.Ice, (0.55f + 0.5f * Mathf.Sin(_stands * 3f)) * k, 0.5f);
            air.Lights.Star(Place(all, _starL, 0), r, air.Ice, (0.55f + 0.5f * Mathf.Sin(_stands * 3f + 2f)) * k, 0.5f);
        }

        private void ShineShooting(CurseCreatures all, CurseAir air, float c, float whole, bool near)
        {
            Vector3 p = Tip = Place(all, _muzzle, 0);
            Way = (p - Place(all, _bore, 0)).normalized;
            if (whole <= 0f) return;
            air.Lights.Dot(p, 0.18f + 0.40f * c * c, air.Ice, 0.10f + 0.80f * c);
            if (c <= 0.2f || !near) return;
            air.Lights.Star(p, 0.30f + 0.80f * c, air.Pale, 0.75f * c, _stands * 0.8f);
            if (Feeds > 0.5f) return;                   // what it gathers goes straight on to the point
            for (int i = 0; i < 3; i++) air.Arc(p, 0.13f + 0.11f * i + 0.10f * c, _stands * (7f + 2f * i) + i * 2.1f, i, air.Ice, 0.75f * c, 0.017f);
            for (int i = 0; i < 7; i++)
            {
                float t = _stands * 1.9f + i / 7f, u = t % 1f, q = i * 2.399f + Mathf.Floor(t) * 1.7f, r = 0.75f * Mathf.Pow(1f - u, 1.4f) + 0.05f;
                air.Lights.Dot(p + new Vector3(Mathf.Cos(q), Mathf.Sin(q * 1.3f), Mathf.Sin(q)) * r, 0.05f, air.Pale, 1.2f * c * u);
            }
        }

        private void ShineHuge(CurseCreatures all, CurseAir air, float c, float whole, bool near)
        {
            // Under the ground, and in pieces, it does not shine.
            float up = _rises > 0f ? CurseAir.Ramp(0.5f, 1.4f, _moves[CreatureClip.Rise].Seconds - _rises) : 1f, k = up * whole, o = all.Poses.Size(Row, _orb);
            Vector3 p = Place(all, _muzzle, 0);
            Tip = p;
            Way = (p - Place(all, _bore, 0)).normalized;
            if (k > 0.5f && o > 0.15f)
            {
                air.Lights.Dot(p, 0.50f * o + 0.8f * c * c, air.Violet, 0.30f + 0.55f * c);
                air.Lights.Star(p, 0.7f * o + 1.6f * c * c, air.Pale, 0.30f + 0.7f * c, 0.4f + _stands * 0.3f);
                int n = !near ? 0 : c > 0.3f ? 5 : 2;
                for (int i = 0; i < n; i++) air.Arc(p, 0.20f * o + 0.06f * i + 0.22f * c, _stands * (3.4f + i) + i * 1.9f, i, i % 2 == 1 ? air.Ice : air.Violet, 0.32f + 0.6f * c, 0.016f + 0.012f * c);
            }
            if (k > 0.5f)
            {
                for (int i = 0; near && i < _stars.At.Length; i++)
                {
                    float g = Mathf.Max(0f, Mathf.Sin(_stands * 1.1f + i * 1.9f));
                    g *= g * g;
                    air.Lights.Star(Place(all, _stars, i), 0.30f + 0.45f * g, Warm, 0.35f + 0.75f * g, 0.35f);
                }
                var hits = _moves[CreatureClip.Volley].Hits;
                for (int i = 0; i < _prisms.Length; i++)
                {
                    float hot = _volley > 0f ? Mathf.Clamp01(1f - Mathf.Abs(_volley - hits[i] + 0.06f) * 6f) : 0f;
                    air.Lights.Dot(Place(all, _prisms[i], 1), 0.14f + 0.5f * hot, air.Violet, 0.28f + 1.1f * hot);
                }
            }
            bool swings = _act == CreatureClip.Ram && _actAt > 0.68f && _actAt < 1.1f, flies = _act == CreatureClip.Fly && !Dying;
            if (flies && _actAt < GodsplinterCombatSystem.FlightLeaves)
            {
                air.Lane(At, _goal, TheWaningBorder.Data.Border.BorderSettings.Get().godsplinterFlightWidth, _actAt / GodsplinterCombatSystem.FlightLeaves);
                flies = false;
            }
            if (flies)
            {
                Vector3 tipR = transform.TransformPoint(FlightStreak), horn = Place(all, _horn, -1),
                    tipL = transform.TransformPoint(Vector3.Scale(FlightStreak, new Vector3(-1f, 1f, 1f)));
                if (_trails)
                {
                    air.Leave(_tipR, tipR, 0.17f, air.Ice, 0.9f, 0.40f);
                    air.Leave(_tipL, tipL, 0.17f, air.Ice, 0.9f, 0.40f);
                    air.Leave(_midR, horn, 0.34f, air.Violet, 0.9f, 0.45f);
                    air.Rush(At, transform.forward);
                }
                _tipR = tipR;
                _tipL = tipL;
                _midR = horn;
            }
            else if (swings)
            {
                Vector3 tip = Place(all, _horn, -1), low = Place(all, _horn, 3);
                if (_trails)
                {
                    air.Leave(_tipR, tip, 0.22f, air.Ice, 0.9f, 0.30f);
                    air.Leave(_midR, low, 0.16f, air.Pale, 0.5f, 0.24f);
                }
                _tipR = tip;
                _midR = low;
            }
            _trails = swings || flies;
        }

        /// <summary>The end of one of its prisms, and where it points: a dart of its volley leaves there.</summary>
        internal void Prism(CurseCreatures all, int i, out Vector3 tip, out Vector3 way)
        {
            i = Mathf.Clamp(i, 0, _prisms.Length - 1);
            tip = Place(all, _prisms[i], 1);
            way = (tip - Place(all, _prisms[i], 0)).normalized;
        }
    }
}
