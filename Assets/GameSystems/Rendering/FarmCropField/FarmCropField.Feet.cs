// FarmCropField.Feet.cs
// Whoever walks through a field leaves a wake in it: round every unit the player
// sees the crop lies flat, away from the feet, and rises again after a while. So
// a unit in the corn is never lost in it, nor the ring it stands in.
//
// A field somebody walks through has a small picture of its own (how trodden, red),
// read by FarmCrop.shader; one nobody has entered costs nothing. The maps' tall
// grass does the same over the whole map (TallGrassMask).

using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using TheWaningBorder.Core;
using TheWaningBorder.Entities;

namespace TheWaningBorder.Rendering
{
    public partial class FarmCropField
    {
        private const int FeetSide = 72;                 // pixels along a side: 2.7 or so a metre
        private const float FeetInterval = 1f / 30f;

        private sealed class Feet
        {
            public Texture2D Picture;
            public byte[] Pixels;
            public float2 Corner;                        // world XZ of its south-west corner
            public float Size;                           // metres along a side
            public float SettledAt;                      // from then on it stands as before
            public bool Trodden;                         // this tick
        }

        private static readonly int ID_FieldFeet = Shader.PropertyToID("_FieldFeet"), ID_FieldFeetST = Shader.PropertyToID("_FieldFeetST");
        private static readonly ComponentType[] QT_Units =
        {
            ComponentType.ReadOnly<PresentationId>(),
            ComponentType.ReadOnly<LocalTransform>(),
            ComponentType.ReadOnly<UnitTag>(),
        };
        private CachedEntityQuery QC_Units;
        private float _nextTread, _treadAt, _rise;

        private void Tread(EntityManager em, FarmCropFieldConfig cfg, EntityViewManager views)
        {
            if (UnityEngine.Time.unscaledTime < _nextTread) return;
            _nextTread = UnityEngine.Time.unscaledTime + FeetInterval;

            // Match time: while the game is paused the corn holds still too.
            float now = UnityEngine.Time.time;
            _rise += 255f * math.clamp(now - _treadAt, 0f, 0.25f) / math.max(0.1f, cfg.riseSeconds);
            _treadAt = now;
            int rise = (int)_rise;
            _rise -= rise;

            foreach (var f in _drawn)
            {
                if (f.Trodden == null || f.Trodden.SettledAt <= 0f) continue;
                f.Trodden.Trodden = true;                 // still rising
                var px = f.Trodden.Pixels;
                for (int i = 0; i < px.Length; i++) px[i] = (byte)math.max(px[i] - rise, 0);
            }

            var query = QC_Units.Get(em, QT_Units);
            query.CompleteDependency();
            var entityHandle = em.GetEntityTypeHandle();
            var transformHandle = em.GetComponentTypeHandle<LocalTransform>(true);
            float reach = FarmRing.OuterRadius + cfg.footReach;
            using (var chunks = query.ToArchetypeChunkArray(Allocator.Temp))
                for (int c = 0; c < chunks.Length && views != null; c++)
                {
                    var entities = chunks[c].GetNativeArray(entityHandle);
                    var transforms = chunks[c].GetNativeArray(ref transformHandle);
                    for (int i = 0; i < entities.Length; i++)
                    {
                        float2 at = transforms[i].Position.xz;
                        bool asked = false;
                        foreach (var f in _drawn)
                        {
                            if (math.distancesq(at, f.Position.xz) > reach * reach) continue;
                            // The view's own state: the fog has already decided, and a wake in the fog would give a unit away.
                            if (!asked && (!views.TryGetView(entities[i], out var view) || view == null || !view.activeInHierarchy)) break;
                            asked = true;
                            Step(f, at, now, cfg);
                        }
                    }
                }

            foreach (var f in _drawn)
            {
                var t = f.Trodden;
                if (t == null || !t.Trodden) continue;
                t.Trodden = false;
                t.Picture.SetPixelData(t.Pixels, 0);
                t.Picture.Apply(false, false);
                if (now > t.SettledAt) t.SettledAt = 0f;
            }
        }

        private static void Step(Field f, float2 at, float now, FarmCropFieldConfig cfg)
        {
            var t = f.Trodden;
            if (t == null)
            {
                t = f.Trodden = new Feet { Pixels = new byte[FeetSide * FeetSide], Size = 2f * (FarmRing.OuterRadius + 1f) };
                t.Corner = f.Position.xz - t.Size * 0.5f;
                t.Picture = new Texture2D(FeetSide, FeetSide, TextureFormat.R8, false, true)
                {
                    name = "FarmFieldFeet",
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                };
            }
            t.Trodden = true;
            t.SettledAt = now + cfg.riseSeconds + FeetInterval * 2f;

            float perMetre = FeetSide / t.Size, flat = cfg.footFlat, stands = math.max(cfg.footReach, flat + 0.05f);
            float2 p = (at - t.Corner) * perMetre;
            int2 lo = math.max((int2)math.floor(p - stands * perMetre), 0), hi = math.min((int2)math.ceil(p + stands * perMetre), FeetSide - 1);
            for (int y = lo.y; y <= hi.y; y++)
                for (int x = lo.x; x <= hi.x; x++)
                {
                    float d = math.distance(new float2(x + 0.5f, y + 0.5f), p) / perMetre;
                    var v = (byte)(255f * math.saturate((stands - d) / (stands - flat)));
                    if (v > t.Pixels[y * FeetSide + x]) t.Pixels[y * FeetSide + x] = v;
                }
        }

        private static void WearFeet(MaterialPropertyBlock p, Field f)
        {
            var t = f.Trodden;
            bool any = t != null && t.SettledAt > 0f;
            p.SetTexture(ID_FieldFeet, any ? t.Picture : Texture2D.blackTexture);
            p.SetVector(ID_FieldFeetST, any ? new Vector4(1f / t.Size, 1f / t.Size, -t.Corner.x / t.Size, -t.Corner.y / t.Size) : Vector4.zero);
        }

        private static void ReleaseFeet(Field f)
        {
            if (f.Trodden != null && f.Trodden.Picture != null) Object.Destroy(f.Trodden.Picture);
            f.Trodden = null;
        }
    }
}
