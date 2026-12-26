// PaintedBuildingFilm.Wards.cs
// The wards of the Litharchs in a film (docs/Design/Art_Direction.md § 6.8): more
// orders of PaintedBuildingFilm.
//
//   "0 ward Bounty 4 -6 Blue"    Cleansing, Healing, Lookout, Bounty or Repair, raised there as a Litharch raises it, on the build
//                                grid: an actor
//   "3 cleanse 10 2 12"          a Cleanse Pulse lands there, twelve metres to its edge and its own band beyond that
//   "-5 curse 10 2 14"           the ground there is cursed, fourteen metres to its edge (a film with "curse": true)
//   "0 ghost Healing 4 -6 no"    what the player sees under the cursor while he looks for a place for it: he may put it there, or not
//   "0 cues heal"                from this moment on cues_heal.txt, next to the film's log, says when which ward was raised, has
//                                pulsed or paid or was heard to push back the curse, and how wide a Cleansing Ward's circle is, in
//                                seconds of the shot: a film is silent, and this is where its sounds belong
//   "5 slay 3 4 -6 Blue"         the three of that side's units that stand nearest to there fall down dead: what a Bounty Ward pays for
//   "-20 pace 12"                the match runs twelve times as fast as the film from now on; "8 pace 0.25": at a quarter of its speed
//   "0 survey"                   survey.txt says once more what stands where

using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using TheWaningBorder.Abilities;
using TheWaningBorder.Border;
using TheWaningBorder.Entities;
using TheWaningBorder.Rendering;
using TheWaningBorder.Sects;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

namespace TheWaningBorder.EditorTools
{
    public static partial class PaintedBuildingFilm
    {
        private static bool DoWard(EntityManager em, string[] a)
        {
            switch (a[1])
            {
                case "ward":
                {
                    var side = Side(a.Length > 5 ? a[5] : "Blue");
                    var at = Place(a[3], a[4]);
                    Entity ward;
                    if (a[2] == "Cleansing")
                    {
                        // As LitharchCleanse.Begin has it.
                        var card = AbilityCatalog.Get("Cleanse");
                        float pulse = CleanseWardSystemConfig.I.pulseSeconds;
                        ward = CleanseWard.Create(em, CleanseWard.SiteFor(at), side, card.Radius, card.EffectValue(AbilityEffectKind.CleanseMaxRadius, card.Radius),
                            card.EffectValue(AbilityEffectKind.CleanseGround) * pulse, card.EffectValue(AbilityEffectKind.CleanseFalloff));
                    }
                    else
                    {
                        var kind = (SectWardKind)System.Enum.Parse(typeof(SectWardKind), a[2]);
                        ward = SectWards.Create(em, kind, SectWards.SiteFor(kind, at), side);
                    }
                    _actors.Add(new Actor { Entity = ward });
                    return true;
                }
                case "cleanse":
                    // As LitharchCleanse.Pulse has it.
                    float band = AbilityCatalog.Get("Cleanse Pulse").EffectValue(AbilityEffectKind.CleanseFalloff);
                    CurseGroundSystem.ClearDisk(Place(a[2], a[3]), F(a[4]), band);
                    CleansePulseSignals.Post(Place(a[2], a[3]), F(a[4]), band);
                    return true;
                case "curse": CurseGroundSystem.CurseDisk(Place(a[2], a[3]), F(a[4])); return true;
                case "ghost":
                {
                    // As UnitAbilityRows and GroundPlacement have it.
                    var kind = a[2] == "Cleansing" ? default : (SectWardKind)System.Enum.Parse(typeof(SectWardKind), a[2]);
                    var ghost = a[2] == "Cleansing" ? CleanseWardVisual.Build() : TheWaningBorder.UI.World.AbilityBuildingGhost.ForBuilding(SectWards.BuildingId(kind));
                    var at = Place(a[3], a[4]);
                    ghost.transform.position = a[2] == "Cleansing" ? CleanseWard.SiteFor(at) : SectWards.SiteFor(kind, at);
                    TheWaningBorder.UI.Ingame.WorkerCommandPanel.PaintGhost(ghost, a[5] == "yes");
                    return true;
                }
                case "cues": Listen(F(a[0]), a[2]); return true;
                case "pace": Time.timeScale = F(a[2]); return true;
                case "survey": Survey(); return true;
                case "slay":
                {
                    float3 at = Place(a[3], a[4]);
                    var side = Side(a[5]);
                    using var query = em.CreateEntityQuery(ComponentType.ReadOnly<UnitTag>(), ComponentType.ReadOnly<FactionTag>(), ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadWrite<Health>());
                    using var all = query.ToEntityArray(Allocator.Temp);
                    foreach (var e in all.ToArray().Where(e => em.GetComponentData<FactionTag>(e).Value == side && em.GetComponentData<Health>(e).Value > 0)
                                 .OrderBy(e => math.distancesq(em.GetComponentData<LocalTransform>(e).Position, at)).Take(int.Parse(a[2])).ToArray())
                    {
                        var health = em.GetComponentData<Health>(e);
                        health.Value = 0;
                        em.SetComponentData(e, health);
                    }
                    return true;
                }
            }
            return false;
        }

        // ── when there is something to hear ───────────────────────────────

        private const float Never = -1000f;             // of WardPulseVfx's clocks
        private static readonly FieldInfo Wards = typeof(WardPulseVfx).GetField("_wards", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly FieldInfo CleansePulses = typeof(WardPulseVfx).GetField("_loose", BindingFlags.NonPublic | BindingFlags.Instance);
        private static readonly Dictionary<object, float[]> _toldOf = new Dictionary<object, float[]>();
        private static WardPulseVfx _heardOf;
        private static float _filmFrame;                // Time.frameCount when the shot's clock says 0: the match may run faster or slower than it
        private static string _cues;

        private static void Listen(float at, string name)
        {
            _heardOf = Object.FindFirstObjectByType<WardPulseVfx>();
            _toldOf.Clear();
            _filmFrame = Time.frameCount + 1 - at * Time.captureFramerate;      // what is ordered in this frame is seen in the next
            _cues = $"{Dir}/cues_{name}.txt";
            File.WriteAllText(_cues, "");
            Application.onBeforeRender -= Tell;
            Application.onBeforeRender += Tell;
        }

        /// <summary>Every frame, after WardPulseVfx: what has changed on the clock of each ward.</summary>
        private static void Tell()
        {
            if (!_running || _heardOf == null) { Application.onBeforeRender -= Tell; return; }
            foreach (var w in ((IDictionary)Wards.GetValue(_heardOf)).Values)
            {
                float Of(string field) => (float)w.GetType().GetField(field).GetValue(w);
                float[] now = { Of("GrownAt"), Of("PulsedAt"), Of("PaidAt"), Pushed(w) };
                if (!_toldOf.TryGetValue(w, out var before)) before = new[] { Never, Never, Never, Never };
                string kind = w.GetType().GetField("Kind").GetValue(w).ToString();
                bool great = (bool)w.GetType().GetField("Great").GetValue(w);
                if (now[0] != before[0] && now[0] > 0f) Write("raised", Time.time, kind);
                if (now[1] != before[1])
                {
                    Write(great ? "great" : now[0] > 0f ? "first" : "pulse", now[1], kind);
                    if (kind == "Cleansing") Write("radius=" + Of("Radius").ToString("F2", CultureInfo.InvariantCulture), now[1], kind);
                }
                if (now[2] != before[2]) Write("paid", now[2], kind);
                if (now[3] != before[3] && now[3] > Never) Write("pushes", Time.time, kind);
                _toldOf[w] = now;
            }
            foreach (var l in (IEnumerable)CleansePulses.GetValue(_heardOf))
            {
                float[] now = { Pushed(l) };
                if (!_toldOf.TryGetValue(l, out var before)) { before = new[] { Never }; Write("cleanse", (float)l.GetType().GetField("Since").GetValue(l), "Pulse"); }
                if (now[0] != before[0] && now[0] > Never) Write("pushes", Time.time, "Pulse");
                _toldOf[l] = now;
            }
        }

        /// <summary>When the wall of light that was heard to push last set out; Never as long as none was.</summary>
        private static float Pushed(object of)
        {
            var drive = of.GetType().GetField("Drive").GetValue(of);
            object Of(string field) => drive.GetType().GetField(field).GetValue(drive);
            return (bool)Of("Quiet") && (bool)Of("Meets") ? ((CurseField.Wall)Of("Wall")).Begins : Never;
        }

        private static void Write(string what, float at, string kind)
            => File.AppendAllText(_cues, string.Format(CultureInfo.InvariantCulture, "{0:F3} {1} {2}\n",
                (Time.frameCount - _filmFrame) / Mathf.Max(1, Time.captureFramerate) + (at - Time.time) / Mathf.Max(0.01f, Time.timeScale), kind, what));
    }
}
