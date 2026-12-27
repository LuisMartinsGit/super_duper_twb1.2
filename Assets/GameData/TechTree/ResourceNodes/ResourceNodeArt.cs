// ResourceNodeArt.cs
// Which of the painted resource nodes the running map uses, and their materials
// (docs/Design/Art_Direction.md § 6.7). Loads a land's set with the first node that
// needs it and a weather's pictures only on a map that has that weather; lets go of
// all of it when the map closes. Presentation only: it reads nothing the simulation
// could differ by and writes nothing.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TheWaningBorder.World.Terrain;

namespace TheWaningBorder.Rendering
{
    public static class ResourceNodeArt
    {
        /// <summary>What a node at some place wears.</summary>
        public struct Look
        {
            public NodeLand Land;
            public NodeWeather Weather;
            public int Step;                           // how far the weather has come, in Steps
            public float Amount => Step / (float)Steps;
        }

        private const string Folder = "ResourceNodes/";
        private const int Steps = 8;                   // so many materials a node can have in one weather, at most
        private const int MaskSide = 256;              // the painted ground's mask as the nodes read it: 2 m or so a pixel
        private const float SnowOnRock = 1.65f * 1.25f;   // TWBCitadelLook.hlsl: LandAt, SnowOnRock

        private static readonly int WeatherMapId = Shader.PropertyToID("_WeatherMap"), ArrivalMapId = Shader.PropertyToID("_ArrivalMap");
        private static readonly int WeatherId = Shader.PropertyToID("_Weather"), PileId = Shader.PropertyToID("_Pile"), BounceId = Shader.PropertyToID("_Bounce");
        private static readonly int ShareId = Shader.PropertyToID("_TWBNodeWeatherShare");

        private static readonly Dictionary<NodeLand, ResourceNodeSet> _sets = new Dictionary<NodeLand, ResourceNodeSet>();
        private static readonly Dictionary<NodeLand, CursedNodeSet> _cursed = new Dictionary<NodeLand, CursedNodeSet>();
        private static readonly Dictionary<(NodeLand, NodeWeather), ResourceNodeWeatherSet> _weathers = new Dictionary<(NodeLand, NodeWeather), ResourceNodeWeatherSet>();
        private static readonly Dictionary<(NodeLand, NodeWeather, int, int), Material> _dressed = new Dictionary<(NodeLand, NodeWeather, int, int), Material>();
        private static UnityEngine.Terrain _terrain;
        private static Color32[] _mask;                // blue: which land, alpha: snow (PaintedGround.maskB)

        /// <summary>
        /// The one number a weather of the whole game can move: how much of each map's weather is there,
        /// 0 = clear, 1 = as the map's row says (ResourceNodeVisual.asset).
        /// </summary>
        public static float WeatherShare
        {
            get => Shader.GetGlobalFloat(ShareId);
            set => Shader.SetGlobalFloat(ShareId, Mathf.Clamp01(value));
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Begin()
        {
            Forget();
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
        }

        private static void OnSceneUnloaded(Scene _) { if (_terrain == null) Forget(); }

        /// <summary>Let go of everything; the next node loads what it needs again.</summary>
        public static void Forget()
        {
            foreach (var m in _dressed.Values) if (m != null) Object.Destroy(m);
            _dressed.Clear();
            _sets.Clear();
            _cursed.Clear();
            _weathers.Clear();
            _mask = null;
            _terrain = null;
        }

        /// <summary>What a node standing here wears, by its map's row.</summary>
        public static Look At(Vector3 place, ResourceNodeVisualConfig cfg)
        {
            var terrain = TerrainUtility.GetActiveTerrain();
            if (terrain != _terrain)
            {
                Forget();
                _terrain = terrain;
                WeatherShare = 1f;
            }
            var row = cfg.LookOf((terrain != null ? terrain.gameObject.scene : SceneManager.GetActiveScene()).name);
            var look = new Look { Land = row.land, Weather = row.weather };
            float amount = row.amount;
            if ((row.land != row.secondLand || row.asOnTheGround) && Painted(place, out var mask))
            {
                if (mask.b > 127) look.Land = row.secondLand;
                if (row.asOnTheGround) amount *= Mathf.Clamp01(mask.a / 255f * SnowOnRock);
            }
            look.Step = Mathf.RoundToInt(Mathf.Clamp01(amount) * Steps);
            if (look.Step == 0) look.Weather = NodeWeather.Clear;
            return look;
        }

/// <summary>
        /// Every node this map can show, as it will be worn: each land of the map's row, each kind in its four
        /// versions and the bed under them, in the row's weather. For the loading screen to draw once
        /// (BuildingPrefabPrewarm). The weathered materials are the ones the nodes then use, so nothing is made twice.
        /// </summary>
        public static void WarmUp(ResourceNodeVisualConfig cfg, System.Action<Mesh, Material> draw)
        {
            if (cfg == null) return;
            var terrain = TerrainUtility.GetActiveTerrain();
            if (terrain != _terrain)
            {
                Forget();
                _terrain = terrain;
                WeatherShare = 1f;
            }
            var row = cfg.LookOf((terrain != null ? terrain.gameObject.scene : SceneManager.GetActiveScene()).name);
            int step = Mathf.RoundToInt(Mathf.Clamp01(row.amount) * Steps);
            for (int i = 0; i < 2; i++)
            {
                if (i == 1 && row.secondLand == row.land) break;
                var look = new Look { Land = i == 0 ? row.land : row.secondLand, Weather = step == 0 ? NodeWeather.Clear : row.weather, Step = step };
                var set = Set(look.Land);
                if (set == null) continue;
                for (int kind = 0; kind < 3; kind++)
                {
                    var material = MaterialOf(look, (NodeKind)kind);
                    var all = kind == 0 ? set.supplies : kind == 1 ? set.iron : set.veilstone;
                    if (material == null || all == null) continue;
                    foreach (var mesh in all) if (mesh != null) draw(mesh, material);
                }
                var bed = BedOf(look);
                if (bed != null) draw(null, bed);
                // And as what the curse turns them into.
                var cursed = Cursed(look.Land);
                if (cursed == null) continue;
                for (int kind = 0; kind < 3; kind++)
                    foreach (var model in cursed.Of((NodeKind)kind)) if (model.mesh != null) draw(model.mesh, cursed.crystal);
                draw(cursed.heart, cursed.light);
            }
        }

        /// <summary>The land's nodes, or null when they are not in the project.</summary>
        public static ResourceNodeSet Set(NodeLand land)
        {
            if (!_sets.TryGetValue(land, out var set)) _sets[land] = set = Resources.Load<ResourceNodeSet>(Folder + land);
            return set;
        }

        /// <summary>What the curse turns the land's nodes into, or null when that is not in the project.</summary>
        public static CursedNodeSet Cursed(NodeLand land)
        {
            if (!_cursed.TryGetValue(land, out var set)) _cursed[land] = set = Resources.Load<CursedNodeSet>(Folder + "Cursed " + land);
            return set;
        }

        public static Material MaterialOf(in Look look, NodeKind kind)
        {
            var set = Set(look.Land);
            return set == null ? null : Dressed(look, set.MaterialOf(kind), (int)kind);
        }

        public static Material BedOf(in Look look)
        {
            var set = Set(look.Land);
            return set == null ? null : Dressed(look, set.bedMaterial, BedPart);
        }

        private const int BedPart = 3;                 // after the kinds

        /// <summary>The clear material itself, or a copy with the weather on it.</summary>
        private static Material Dressed(in Look look, Material clear, int part)
        {
            if (clear == null || look.Weather == NodeWeather.Clear) return clear;
            var key = (look.Land, look.Weather, look.Step, part);
            if (_dressed.TryGetValue(key, out var made) && made != null) return made;
            if (!_weathers.TryGetValue((look.Land, look.Weather), out var weather))
                _weathers[(look.Land, look.Weather)] = weather = Resources.Load<ResourceNodeWeatherSet>(Folder + look.Land + " " + look.Weather);
            if (weather == null) return clear;

            var layer = part == BedPart ? weather.bed : weather.LayerOf((NodeKind)part);
            made = new Material(clear) { name = $"{clear.name} ({look.Weather} {look.Step}/{Steps})" };
            made.SetTexture(WeatherMapId, layer.paint);
            made.SetTexture(ArrivalMapId, layer.arrival);
            made.SetFloat(WeatherId, look.Amount);
            if (part != BedPart)
            {
                made.SetFloat(PileId, weather.pile);
                made.SetVector(BounceId, Vector4.Scale(clear.GetVector(BounceId), weather.bounce));
            }
            return _dressed[key] = made;
        }

        /// <summary>The painted ground's mask at a place; false on a map that is not painted.</summary>
        private static bool Painted(Vector3 at, out Color32 mask)
        {
            mask = default;
            if (_terrain == null) return false;
            if (_mask == null) _mask = Read(_terrain);
            if (_mask.Length == 0) return false;
            Vector3 origin = _terrain.transform.position, size = _terrain.terrainData.size;
            int x = Mathf.Clamp((int)((at.x - origin.x) / size.x * MaskSide), 0, MaskSide - 1);
            int z = Mathf.Clamp((int)((at.z - origin.z) / size.z * MaskSide), 0, MaskSide - 1);
            mask = _mask[z * MaskSide + x];
            return true;
        }

        /// <summary>Mask B, small enough to keep, first row in the south. The picture itself is not readable: only the terrain's shader needs it.</summary>
        private static Color32[] Read(UnityEngine.Terrain terrain)
        {
            var look = terrain.GetComponent<TerrainLook>();
            var picture = look != null && look.ground != null ? look.ground.maskB : null;
            if (picture == null) return new Color32[0];
            var small = RenderTexture.GetTemporary(MaskSide, MaskSide, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var active = RenderTexture.active;
            var pixels = new Texture2D(MaskSide, MaskSide, TextureFormat.RGBA32, false, true);
            try
            {
                Graphics.Blit(picture, small);
                RenderTexture.active = small;
                pixels.ReadPixels(new Rect(0, 0, MaskSide, MaskSide), 0, 0);
                return pixels.GetPixels32();
            }
            finally
            {
                RenderTexture.active = active;
                RenderTexture.ReleaseTemporary(small);
                Object.Destroy(pixels);
            }
        }
    }
}
