// TerrainWildsPass.cs
// DRESSES the maps of the wild lands (docs/Design/Maps/Compact_Maps.md and
// Trine_Hollow.md, § The look; 2026-12-28), one land each:
//   Sallowmere     a swamp: black pools, cypresses, reeds
//   Palecap        giant mushrooms on chalk
//   Redmarch       a red canyon with hoodoos and saguaros
//   Petalford      a spring valley in blossom
//   Trine Hollow   a crystal wilderness: rose, smoke and milk crystal, no glow
//
// The design is data, made by tools/maps/painted (its README says how):
//   <Prefix>/ (beside the scene)   the kit: textures and FBX meshes
//   tools/maps/<map>/<look>        the plan: where everything goes, and
//                                  look.json: the grounds of both lands, the
//                                  materials with their first numbers, which
//                                  kind wears which, what is sown
//
// It works as TerrainFenPass does, with the same tools (PaintedMapKit) and the
// same shaders; only that here the look is read, not written in code, so five
// maps share one pass. A material's numbers are written ONCE, when it is made;
// after that they are tuned by hand and a re-run leaves them alone. So with
// "<Prefix> Ground.asset".
//
// WALKABILITY IS NOT TOUCHED: the NoWalk slice is never changed, and the pass
// refuses to save if a single texel of it would. Whatever stands, stands on
// ground nobody could walk on before; nothing carries a collider.
//
// Re-runnable; MapBuilderCompact and MapBuilderTrineHollow run it after every
// rebuild. Reports to Temp/terrain-<scene>.txt.

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TheWaningBorder.World.Terrain;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static TheWaningBorder.Core.Maps.EditorTools.PaintedMapKit;

namespace TheWaningBorder.Core.Maps.EditorTools
{
    public sealed class TerrainWildsPass
    {
        public static readonly TerrainWildsPass
            Sallowmere = new TerrainWildsPass("Sallowmere", "Sallowmere", "Swamp", "sallowmere/swamp"),
            Palecap = new TerrainWildsPass("Palecap", "Palecap", "Mushrooms", "palecap/mushrooms"),
            Redmarch = new TerrainWildsPass("Redmarch", "Redmarch", "Redrock", "redmarch/redrock"),
            Petalford = new TerrainWildsPass("Petalford", "Petalford", "Blossom", "petalford/blossom"),
            TrineHollow = new TerrainWildsPass("Trine Hollow", "TrineHollow", "Crystal", "trine_hollow/crystal");

        const string Menu = "Waning Border/Maps/";

        [MenuItem(Menu + "Sallowmere: Dress Terrain (swamp)")] static void DressSallowmere() => Sallowmere.Run();
        [MenuItem(Menu + "Sallowmere: Dress Terrain (swamp) + Bake Lobby")] static void BothSallowmere() => Sallowmere.RunAndBake();
        [MenuItem(Menu + "Sallowmere: Bake Lobby")] static void BakeSallowmere() => Sallowmere.BakeLobby();
        [MenuItem(Menu + "Palecap: Dress Terrain (giant mushrooms)")] static void DressPalecap() => Palecap.Run();
        [MenuItem(Menu + "Palecap: Dress Terrain (giant mushrooms) + Bake Lobby")] static void BothPalecap() => Palecap.RunAndBake();
        [MenuItem(Menu + "Palecap: Bake Lobby")] static void BakePalecap() => Palecap.BakeLobby();
        [MenuItem(Menu + "Redmarch: Dress Terrain (red canyon)")] static void DressRedmarch() => Redmarch.Run();
        [MenuItem(Menu + "Redmarch: Dress Terrain (red canyon) + Bake Lobby")] static void BothRedmarch() => Redmarch.RunAndBake();
        [MenuItem(Menu + "Redmarch: Bake Lobby")] static void BakeRedmarch() => Redmarch.BakeLobby();
        [MenuItem(Menu + "Petalford: Dress Terrain (blossom valley)")] static void DressPetalford() => Petalford.Run();
        [MenuItem(Menu + "Petalford: Dress Terrain (blossom valley) + Bake Lobby")] static void BothPetalford() => Petalford.RunAndBake();
        [MenuItem(Menu + "Petalford: Bake Lobby")] static void BakePetalford() => Petalford.BakeLobby();
        [MenuItem(Menu + "Trine Hollow: Dress Terrain (crystal wilderness)")] static void DressTrineHollow() => TrineHollow.Run();
        [MenuItem(Menu + "Trine Hollow: Dress Terrain (crystal wilderness) + Bake Lobby")] static void BothTrineHollow() => TrineHollow.RunAndBake();
        [MenuItem(Menu + "Trine Hollow: Bake Lobby")] static void BakeTrineHollow() => TrineHollow.BakeLobby();

        // ════════════════════════════════════════════════════════════════
        // look.json, as tools/maps/painted/wild_plans.py writes it
        // ════════════════════════════════════════════════════════════════

#pragma warning disable 0649     // JsonUtility fills them
        [System.Serializable] sealed class Look
        {
            public bool hasWater, runs;
            public float waterX, waterZ, waterSide, drift, clear;
            public LandLook first, second;
            public MaterialLook[] materials;
            public KindLook[] kinds;
            public SownLook[] sown;
            public string stone;
        }
        [System.Serializable] sealed class LandLook { public string ground; public float tile, secondTile, turned; public Vector3 bounce; public CoverLook[] covers; }
        [System.Serializable] sealed class CoverLook { public string name, within; public float edge, brightness, share; public bool steep, water; }
        [System.Serializable] sealed class MaterialLook { public string name, shader; public bool atlas, leafy; public Grounds[] grounds; public Numbers[] vectors, colours; public Number[] floats; }
        [System.Serializable] struct Grounds { public string p, a, b; }
        [System.Serializable] struct Numbers { public string p; public float x, y, z, w; }
        [System.Serializable] struct Number { public string p; public float v; }
        [System.Serializable] sealed class KindLook { public string mesh, material; public bool stands; }
        [System.Serializable] sealed class SownLook { public string plan, mesh, material; public int kinds; public float wideMin, wideMax, tallMin, tallMax; }
#pragma warning restore 0649

        readonly string _folder, _map, _scene, _prefix, _plan;
        readonly PaintedMapKit _kit;

        TerrainWildsPass(string map, string scene, string prefix, string plan)
        {
            _map = map;
            _folder = "Assets/GameData/Scenes/Maps/" + map;
            _scene = scene;
            _prefix = prefix;
            _plan = "tools/maps/" + plan;
            _kit = new PaintedMapKit($"{_folder}/{prefix}", _plan);
        }

        string ScenePath => $"{_folder}/{_scene}.unity";
        string MinimapPath => $"{_folder}/{_map} Minimap.png";
        string WorksName => _prefix + " Works";
        string[] Planted => new[] { _prefix + " Rocks", _prefix + " Trees", _prefix + " Undergrowth" };

        public void Run() => Dress();
        public void RunAndBake() { if (Dress()) BakeLobby(); }
        public void BakeLobby() => _kit.BakeLobby(_prefix, ScenePath, _map);

        bool Dress() => Reported(_prefix, $"terrain-{_scene.ToLowerInvariant()}.txt", Dress);

        bool Dress(StringBuilder report)
        {
            if (!_kit.Open(ScenePath, $"{_folder}/{_scene} TerrainData.asset", new[] { "look.json", "grounds.csv", "kit.csv", "trees.csv", "works.csv" }, report, out var terrain, out var data)) return false;
            var look = JsonUtility.FromJson<Look>(File.ReadAllText(_plan + "/look.json"));
            ImportKit(look, report);
            var meshes = _kit.LoadMeshes(Planted.Append(WorksName).ToArray(), report, out bool sized, ("kit.csv", 2));
            if (!sized) return false;
            var ground = _kit.MakeGround($"{_kit.Kit}/{_prefix} Ground.asset", report, g => { g.first = Land(look.first); g.second = Land(look.second); }, look.first.ground, look.second.ground);
            if (ground == null) return false;
            var mats = look.materials.ToDictionary(m => m.name, Material);

            if (!_kit.Layers(data, null, report)) return false;
            var wears = look.kinds.ToDictionary(k => k.mesh, k => (mats[k.material], k.stands));
            if (!_kit.Plant(terrain, data, "trees.csv", meshes, n => wears[n.Substring(0, n.LastIndexOf(' '))], report)) return false;
            report.AppendLine(_kit.Sow(data, meshes, look.sown.Select(s => new Sown
            {
                plan = s.plan, mesh = s.mesh, kinds = s.kinds, mat = mats[s.material],
                wide = new Vector2(s.wideMin, s.wideMax), tall = new Vector2(s.tallMin, s.tallMax),
            }).ToArray()));
            EditorUtility.SetDirty(data);

            // The prefab keeps its identity, so the copy in the scene follows it.
            var works = Keep(terrain, _kit.Works(WorksName, $"{_kit.Kit}/{WorksName}.prefab", "works.csv", meshes, mats[look.stone], report), WorksName);
            var worn = _kit.BindTerrain(terrain, ground, MinimapPath);
            string water = "none on this map";
            if (look.hasWater)
            {
                var painted = Water(look);
                water = "painted";
                foreach (var m in look.materials)
                    if (m.shader.EndsWith("/Rock") && !BindWater(painted, mats[m.name])) water = "NO WATER PLANE";
            }
            report.AppendLine($"scene: works {(works != null ? "placed" : "MISSING")}, ground {(worn.ground != null ? "on" : "MISSING")}, paint {(worn.groundPaint != null ? "on" : "MISSING")}, " +
                              $"minimap picture {(worn.minimap != null ? "on" : "MISSING")}, water {water}");
            EditorSceneManager.MarkSceneDirty(terrain.gameObject.scene);
            EditorSceneManager.SaveScene(terrain.gameObject.scene);
            AssetDatabase.SaveAssets();
            return true;
        }

        void ImportKit(Look look, StringBuilder report)
        {
            int changed = _kit.ImportGround(MinimapPath);
            if (look.hasWater) changed += ImportTexture(_kit.Tex("Water Paint.png"), i => WholeMap(i, 4));
            changed += ImportTexture(_kit.Tex("Leaves.png"), i =>
            {
                WholeMap(i, 2);
                i.maxTextureSize = 2048;
                i.alphaIsTransparency = true;
                i.mipMapsPreserveCoverage = true;
                i.alphaTestReferenceValue = 0.45f;
            });
            foreach (var n in Planted) changed += _kit.ImportModel(n, false, true);
            changed += _kit.ImportModel(WorksName, true, false);      // a face of the masonry is one flat quad
            report.AppendLine($"kit import settings: {changed} file(s) set");
        }

        PaintedGround.Land Land(LandLook l) => new PaintedGround.Land
        {
            slice = _kit.Slice(l.ground), tile = l.tile, secondTile = l.secondTile, turned = l.turned, bounce = l.bounce,
            covers = l.covers.Select(c => _kit.Cover(c.name, c.edge, c.brightness, c.steep, string.IsNullOrEmpty(c.within) ? null : c.within, c.share)).ToArray(),
            pool = 1 + System.Array.FindIndex(l.covers, c => c.water),
        };

        Material Material(MaterialLook l) => _kit.Mat(l.name, l.shader, m =>
        {
            foreach (var g in l.grounds) m.SetVector(g.p, string.IsNullOrEmpty(g.b) ? _kit.Ground(g.a) : _kit.Ground(g.a, g.b));
            if (l.atlas) m.SetTexture("_Atlas", _kit.Texture("Leaves.png"));
            if (!l.leafy) return;
            m.SetFloat("_Leaves", 1f);
            m.EnableKeyword("_LEAVES");
        }, m =>
        {
            foreach (var v in l.vectors) m.SetVector(v.p, new Vector4(v.x, v.y, v.z, v.w));
            foreach (var v in l.floats) m.SetFloat(v.p, v.v);
            // The design's colours are linear, the inspector's are not.
            foreach (var v in l.colours) m.SetColor(v.p, new Color(v.x, v.y, v.z, v.w).gamma);
            // Nothing is wet on a map without water; BindWater says how high it stands on the others.
            if (l.shader.EndsWith("/Rock")) m.SetFloat("_WaterLevel", -100f);
        });

        Material Water(Look look) => _kit.Mat(_prefix + " Water", "TWB/Savannah/Water", m => { m.SetTexture("_Paint", _kit.Texture("Water Paint.png")); m.SetTexture("_Flow", _kit.Texture("Water Flow.png")); }, m =>
        {
            m.SetVector("_MapRect", new Vector4(look.waterX, look.waterZ, look.waterSide, look.waterSide));
            m.SetFloat("_Drift", look.drift);
            WaterIs(m, look.runs ? 1 : 0, look.clear);
        });
    }
}
