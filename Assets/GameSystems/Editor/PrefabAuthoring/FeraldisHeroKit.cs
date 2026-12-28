// FeraldisHeroKit.cs
// The heroes of the four Feraldis sects (docs/Design/Sects.md § 6), mixed from the
// Synty kits as EliteKit's are, but in Feraldis' stuff: dark cloth, rusted iron,
// ashen skin, coals. No gold, no timber. They have a palette of their own, so the
// Alanthor soldiers' shared one is never written from here.
//
//   War   Drovemaster  hood, iron yoke with chains, a chain for a whip
//   Ash   Cinderwife   charred robes, a pan of coals on her back, a coal staff
//   Ruin  Wrecker      mason's apron, iron plates, a great hammer wound with chain
//   Wrath Penitent     sackcloth, iron mask, the chains he never took off
//
//   Waning Border > Art > Units > Author Feraldis Heroes   (Temp/feraldis_heroes/)

using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using L = TheWaningBorder.EditorTools.LegionarySpearmanAuthor;

namespace TheWaningBorder.EditorTools
{
    public static partial class InfantryKit
    {
        /// <summary>A straight chain: it hangs 2.25 m down from its origin.</summary>
        const string Chain = "Assets/Synty/PolygonGeneric/Prefabs/Props/SM_Gen_Prop_Chain_01.prefab";
        const float ChainLength = 2.25f;

        // ── Feraldis' stuff ────────────────────────────────────────────

        static float Speck(Vector3 p, float size)
        {
            float n = Mathf.Sin(Mathf.Floor(p.x / size) * 12.99f + Mathf.Floor(p.y / size) * 78.23f + Mathf.Floor(p.z / size) * 37.72f) * 43758.55f;
            return n - Mathf.Floor(n);
        }

        static (Role, Color32) Shade(Role r, float a, float b, float c, float k) => (r, new Color32((byte)Mathf.Min(255f, a * k), (byte)Mathf.Min(255f, b * k), (byte)Mathf.Min(255f, c * k), 255));

        /// <summary>Dark iron, eaten by rust in patches.</summary>
        static (Role, Color32)? Rusted(Color32 c, Vector3 p)
        {
            float k = 0.6f + 0.7f * V(c);
            return Speck(p, 0.05f) < 0.4f ? Shade(Role.Matte, 98, 60, 42, k) : Shade(Role.Steel, 74, 70, 72, k);
        }

        static bool IsSkin(Color32 c)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            return h > 0.02f && h < 0.0745f && s > 0.25f && s < 0.62f && v > 0.62f;
        }

        /// <summary>A soldier's body in Feraldis' stuff; the kit's cloth stays the player's colour.</summary>
        static (Role, Color32)? Grim(Color32 c, Vector3 p)
        {
            var r = Classify(c, Role.Gold).Item1;
            if (r == Role.Cloth) return null;
            if (r == Role.Gold || r == Role.Steel) return Rusted(c, p);
            float v = V(c);
            return IsSkin(c) ? Shade(Role.Matte, 176, 146, 130, v) : Shade(Role.Matte, 88, 78, 74, 0.35f + v * 0.7f);
        }

        /// <summary>Burnt: coal black, with the glow still in the cracks.</summary>
        static (Role, Color32)? Charred(Color32 c, Vector3 p)
        {
            if (Classify(c, Role.Gold).Item1 == Role.Cloth) return null;
            float v = V(c);
            if (IsSkin(c)) return Shade(Role.Matte, 150, 122, 112, v);
            return Speck(p, 0.045f) < 0.05f ? Shade(Role.Ember, 70, 16, 4, 1f) : Shade(Role.Matte, 62, 54, 52, 0.4f + v * 0.7f);
        }

        static (Role, Color32)? Coals(Color32 c, Vector3 p)
            => Speck(p, 0.05f) < 0.6f ? Shade(Role.Ember, 70, 16, 4, 1f) : Shade(Role.Matte, 40, 32, 30, 1f);

        static Part Iron(string prefab, float scale, Vector3 move, string bone = "Head", Func<Vector3, Vector3> warp = null)
            => new Part { prefab = prefab, scale = scale, move = move, bone = bone, warp = warp, paint = Rusted };

        /// <summary>A chain laid along a line of points, as many lengths of it as that takes.</summary>
        static Part[] Links(float thick, string bone, params Vector3[] way)
        {
            Vector3 At(float s)
            {
                s = Mathf.Clamp01(s) * (way.Length - 1);
                int i = Mathf.Min((int)s, way.Length - 2);
                Vector3 a = way[Mathf.Max(0, i - 1)], b = way[i], c = way[i + 1], d = way[Mathf.Min(way.Length - 1, i + 2)];
                float f = s - i;
                return 0.5f * (2f * b + (c - a) * f + (2f * a - 5f * b + 4f * c - d) * f * f + (3f * b - a - 3f * c + d) * f * f * f);
            }
            float length = 0f;
            for (int i = 0; i < 100; i++) length += Vector3.Distance(At(i / 100f), At((i + 1) / 100f));
            int n = Mathf.Max(1, Mathf.RoundToInt(length / (ChainLength * thick)));
            return Enumerable.Range(0, n).Select(k => Iron(Chain, 1f, Vector3.zero, bone, v =>
            {
                float s = (k + Mathf.Clamp(-v.y / ChainLength, 0f, 1f)) / n;
                var ahead = (At(s + 0.004f) - At(s - 0.004f)).normalized;
                var side = Vector3.Cross(ahead, Mathf.Abs(ahead.y) > 0.9f ? Vector3.forward : Vector3.up).normalized;
                return At(s) + (side * v.x + Vector3.Cross(side, ahead) * v.z) * thick;
            })).ToArray();
        }

        /// <summary>Points of a chain wound round an upright body or shaft.</summary>
        static Vector3[] Wound(float turns, Vector3 from, Vector3 to, float x, float z)
            => Enumerable.Range(0, Mathf.CeilToInt(turns * 10f) + 1).Select(i =>
            {
                float s = i / Mathf.Ceil(turns * 10f), a = s * turns * 6.2832f;
                return Vector3.Lerp(from, to, s) + new Vector3(Mathf.Sin(a) * x, 0f, Mathf.Cos(a) * z);
            }).ToArray();

        static Part[] All(params object[] parts) => parts.SelectMany(p => p is Part one ? new[] { one } : (Part[])p).ToArray();

        /// <summary>Sackcloth, washed out; the vest is the player's.</summary>
        static (Role, Color32)? Sackcloth(Color32 c, Vector3 p)
        {
            if (Mathf.Abs(c.r - 140) < 10 && Mathf.Abs(c.g - 100) < 10 && Mathf.Abs(c.b - 68) < 10) return Cloth(0.55f);
            return IsSkin(c) ? Grim(c, p) : Shade(Role.Matte, 128, 118, 106, 0.4f + V(c) * 0.6f);
        }

        /// <summary>A weapon of rusted iron whose edge shows the weapon techs.</summary>
        static Part Forged(string path, int tier, float scale, float from) => Wep(path, scale, (c, p) => (tier > 0 && p.y > from ? Edge(c, tier) : null) ?? Rusted(c, p));

        static Elite[] FeraldisHeroRecipes() => new[]
        {
            new Elite
            {
                name = "Drovemaster", id = "Sect_Drovemaster", dir = Sects + "War/Units/Drovemaster/", clips = L.Clips, gold = Role.Matte,
                body = () => All(Paint(Body(KChr + "Headsman_01.prefab", Zone.All), Grim), Paint(Shells(RSoldier, RomanShoulders), Rusted),
                    // The yoke, thick, across the back of his neck; a chain with a collar's weight at each end.
                    Iron(J + "Weapons/J_SM_Wep_Staff_01.prefab", 1f, new Vector3(0f, 1.52f, -0.17f), "Spine_03", v => new Vector3(v.y * 0.62f, v.x * 2f, v.z * 2f)),
                    Links(0.55f, "Spine_03", new Vector3(-0.66f, 1.5f, -0.17f), new Vector3(-0.66f, 1.2f, -0.18f), new Vector3(-0.64f, 0.95f, -0.2f)),
                    Links(0.55f, "Spine_03", new Vector3(0.66f, 1.5f, -0.17f), new Vector3(0.66f, 1.2f, -0.18f), new Vector3(0.64f, 0.95f, -0.2f)),
                    Links(0.5f, "Spine_03", Wound(1f, new Vector3(0f, 1.42f, 0f), new Vector3(0f, 1.42f, 0f), 0.2f, 0.17f))),
                head = () => new[] { Paint(Mask("2"), Grim) },
                back = Cape, backScale = 0.85f,
                main = t => All(Forged(J + "Weapons/J_SM_Wep_Club_01.prefab", t, 0.36f, 0.1f),
                    Links(0.5f, "", new Vector3(0f, 0.4f, 0f), new Vector3(0f, 0.75f, 0.1f), new Vector3(0f, 0.9f, 0.45f), new Vector3(0f, 0.65f, 0.85f), new Vector3(0f, 0.2f, 1.0f), new Vector3(0f, -0.25f, 0.85f), new Vector3(0f, -0.5f, 0.5f))),
            },
            new Elite
            {
                name = "Cinderwife", id = "Sect_Cinderwife", dir = Sects + "Ash/Units/Cinderwife/", clips = MageClips, ranged = true, gold = Role.Matte,
                body = () => All(Paint(Body(KChr + "FortuneTeller_01.prefab", Zone.All), Charred),
                    Iron(R + "Props/R_SM_Prop_Brazier_04.prefab", 0.5f, new Vector3(0f, 1.2f, -0.34f), "Spine_03", v => new Vector3(v.x, v.y * 1.3f, v.z)),
                    Paint(Iron(R + "Props/R_SM_Prop_Brazier_04_Insert_02.prefab", 0.5f, new Vector3(0f, 1.2f, -0.34f), "Spine_03", v => new Vector3(v.x, v.y * 1.5f, v.z)), Coals),
                    Links(0.4f, "Spine_03", new Vector3(-0.18f, 1.36f, -0.3f), new Vector3(-0.17f, 1.46f, -0.08f), new Vector3(-0.13f, 1.4f, 0.11f), new Vector3(-0.1f, 1.22f, 0.16f)),
                    Links(0.4f, "Spine_03", new Vector3(0.18f, 1.36f, -0.3f), new Vector3(0.17f, 1.46f, -0.08f), new Vector3(0.13f, 1.4f, 0.11f), new Vector3(0.1f, 1.22f, 0.16f))),
                head = () => new[] { new Part { prefab = JAtt + "Hood_01.prefab", headSpace = true, paint = (c, p) => Cloth(Mathf.Lerp(0.3f, 0.6f, V(c))) } },
                main = t => new[]
                {
                    Paint(Wep(K + "Weapons/K_SM_Wep_Staff_04.prefab", 1.1f), (c, p) => p.y > 0.55f && V(c) > 0.5f ? t >= 3 ? Is(Role.Shard, 70, 190, 225) : Coals(c, p) : Rusted(c, p)),
                },
            },
            new Elite
            {
                name = "Wrecker", id = "Sect_Wrecker", dir = Sects + "Ruin/Units/Wrecker/", clips = TwoHandClips, gold = Role.Matte,
                body = () => All(Paint(Body(KChr + "Blacksmith_Male_01.prefab", Zone.All), Grim), Paint(Shells(Samurai3, SamuraiShoulders), Grim),
                    Links(0.8f, "Spine_02", new Vector3(-0.2f, 1.5f, -0.02f), new Vector3(-0.13f, 1.38f, 0.19f), new Vector3(0.05f, 1.2f, 0.21f), new Vector3(0.22f, 1.05f, 0.05f), new Vector3(0.12f, 1.12f, -0.19f), new Vector3(-0.08f, 1.32f, -0.2f), new Vector3(-0.2f, 1.5f, -0.02f)),
                    Links(0.8f, "Hips", new Vector3(0.2f, 1.0f, 0.08f), new Vector3(0.25f, 0.75f, 0.1f), new Vector3(0.24f, 0.5f, 0.08f))),
                head = () => new[] { Paint(Roman("Helmet_08"), Grim) },
                main = t => All(Forged(K + "Weapons/K_SM_Wep_Hammer_05.prefab", t, 1.35f, 0.6f),
                    Links(0.6f, "", Wound(4f, new Vector3(0f, 0.2f, 0f), new Vector3(0f, 0.75f, 0f), 0.06f, 0.06f))),
                mainAt = new Vector3(0.09f, 0.03f, 0.1f),
            },
            new Elite
            {
                name = "Penitent", id = "Sect_Penitent", dir = Sects + "Wrath/Units/Penitent/", clips = DuelClips, gold = Role.Matte,
                body = () => All(Paint(Body(KPeasant, Zone.All), Sackcloth),
                    Links(0.75f, "Spine_02", Wound(3f, new Vector3(0f, 1.0f, 0.01f), new Vector3(0f, 1.32f, 0.01f), 0.23f, 0.2f)),
                    Links(0.6f, "Spine_03", Wound(1f, new Vector3(0f, 1.47f, 0f), new Vector3(0f, 1.47f, 0f), 0.14f, 0.14f)),
                    Links(0.7f, "Spine_03", new Vector3(0f, 1.46f, -0.14f), new Vector3(0.03f, 1.2f, -0.26f), new Vector3(0f, 0.8f, -0.25f), new Vector3(0.04f, 0.45f, -0.26f))),
                head = () => new[] { Paint(Mask("1"), Rusted) },
                main = t => All(Forged(K + "Weapons/K_SM_Wep_Mace_02.prefab", t, 0.95f, 0.35f),
                    Links(0.6f, "", Wound(3f, new Vector3(0f, 0.02f, 0f), new Vector3(0f, 0.35f, 0f), 0.05f, 0.05f))),
                off = t => All(Links(0.7f, "", Wound(2f, new Vector3(0f, -0.05f, 0f), new Vector3(0f, 0.08f, 0f), 0.08f, 0.08f)),
                    Links(0.7f, "", new Vector3(0f, 0.08f, 0f), new Vector3(0f, 0.3f, 0.02f), new Vector3(0f, 0.6f, 0f))),
            },
        };

        [MenuItem("Waning Border/Art/Units/Author Feraldis Heroes")]
        public static void AuthorFeraldisHeroes()
        {
            Directory.CreateDirectory("Temp/feraldis_heroes");
            var log = new StringBuilder();
            _set = "FeraldisHeroes";
            try
            {
                ResetPalette();
                var heroes = FeraldisHeroRecipes();
                foreach (var e in heroes)
                {
                    var c = L.BuildController(e.dir + e.name + ".controller", e.clips, log);
                    Save(EliteRig(e, c, log), e.dir, e.name, c, log);
                }
                WritePalette(log);
                AssetDatabase.SaveAssets();
                for (int c = 0; c < 4; c++)
                {
                    int clip = c;
                    Row("Temp/feraldis_heroes/all_" + c + ".png", heroes.Select<Elite, Func<GameObject>>(e => () =>
                        Posed(e.dir + e.name + ".prefab", e.clips[clip], clip == 2 ? 0.45f : clip == 3 ? 0.9f : 0.2f, 1, 0)).ToArray(), c == 0, px: 440);
                }
                foreach (var e in heroes)
                {
                    var go = Posed(e.dir + e.name + ".prefab", e.clips[0], 0.2f, 1, 0);
                    try { LegionaryShot.Shoot(LegionaryShot.BoundsOf(go), 200f, 8f, 256, 256, UnitGearIcons.UnitsDir + e.id + "_L0.png", false, true); }
                    finally { Object.DestroyImmediate(go); }
                }
                AssetDatabase.Refresh();
            }
            finally { _set = "Infantry"; ResetPalette(); }
            File.WriteAllText("Temp/feraldis_heroes/author.txt", log.ToString());
            Debug.Log("[FeraldisHeroes] done");
        }
    }
}
