// AirDrift.cs
// Rain, snow, and what the wind carries over each map (docs/Design/Sky_And_Weather.md
// § 3, 4). One draw call for each kind there is any of, no mesh and no particle that
// anybody keeps: the shader (Shaders/Sky/TWBAirDrift.shader) works out from a corner's
// number and the clock where its piece is. All this does is keep count of how far the
// wind has come for each kind.
//
// Lives on the DayNightCycle's object, as long as that does. Presentation only.

using UnityEngine;
using UnityEngine.Rendering;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.World;

namespace TheWaningBorder.Rendering
{
    public sealed class AirDrift : MonoBehaviour
    {
        private static readonly int MiddleId = Shader.PropertyToID("_Middle"), BoxId = Shader.PropertyToID("_Box"), WalkId = Shader.PropertyToID("_Walk"), SizeId = Shader.PropertyToID("_Size");
        private static readonly int OverId = Shader.PropertyToID("_Over"), StrayId = Shader.PropertyToID("_Stray"), ShineId = Shader.PropertyToID("_Shine"), SheetId = Shader.PropertyToID("_Sheet"), LeanId = Shader.PropertyToID("_Lean");
        private static readonly int OneId = Shader.PropertyToID("_ColourA"), OtherId = Shader.PropertyToID("_ColourB"), SpritesId = Shader.PropertyToID("_Sprites"), WhereId = Shader.PropertyToID("_Where");
        private static readonly string[] Keywords = { null, "_STREAK", "_CARD", "_RING" };

        private AirDriftConfig _cfg;
        private DayNightCycle _day;
        private Material[] _materials;
        private MaterialPropertyBlock[] _blocks;
        private Vector3[] _walked;

        /// <summary>The player's choice, or the asset's while there is none.</summary>
        public static bool Active => GameSettings.WeatherEffects ?? (ComponentConfig.Require<AirDriftConfig>()?.enabled ?? false);
        private bool Wanted => GameSettings.WeatherEffects ?? _cfg.enabled;

        void Awake()
        {
            _cfg = ComponentConfig.Require<AirDriftConfig>();
            _day = GetComponent<DayNightCycle>();
            if (_cfg == null || _cfg.shader == null || _cfg.kinds == null || _day == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) { enabled = false; return; }
            _materials = new Material[Keywords.Length];
            for (int i = 0; i < Keywords.Length; i++)
            {
                _materials[i] = CoreUtils.CreateEngineMaterial(_cfg.shader);
                if (_cfg.sprites != null) _materials[i].SetTexture(SpritesId, _cfg.sprites);
                if (Keywords[i] != null) _materials[i].EnableKeyword(Keywords[i]);
            }
        }

        void OnDestroy()
        {
            if (_materials != null) foreach (var m in _materials) CoreUtils.Destroy(m);
        }

        void LateUpdate()
        {
            var camera = PresentationState.MainCamera;
            var climate = _day.Climate;
            if (!Wanted || camera == null || climate == null) return;
            if (_blocks == null || _blocks.Length != _cfg.kinds.Length)
            {
                _blocks = new MaterialPropertyBlock[_cfg.kinds.Length];
                for (int i = 0; i < _blocks.Length; i++) _blocks[i] = new MaterialPropertyBlock();
                _walked = new Vector3[_cfg.kinds.Length];
            }

            var weather = _day.Weather;
            Vector3 focus = _day.Focus();
            float away = Vector3.Distance(camera.transform.position, focus);
            for (int i = 0; i < _cfg.kinds.Length; i++)
            {
                var kind = _cfg.kinds[i];
                if (kind == null || kind.count <= 0) continue;
                float carried = kind.carried * weather.Force;
                _walked[i] += new Vector3(weather.Wind.x * carried, -kind.falls, weather.Wind.y * carried) * Time.deltaTime;
                float much = Much(kind, climate, weather, _day.Night, out int land) * Seen(kind, away);
                int count = Mathf.RoundToInt(kind.count * Mathf.Clamp01(much));
                if (count > 0) Draw(kind, _blocks[i], _walked[i], count, land, focus, camera, weather, carried);
            }
        }

        private float Much(AirKind kind, Climate climate, in WeatherNow weather, float night, out int land)
        {
            float much = 0f;
            land = 0;
            if (Holds(_cfg.inRain, kind.name)) much += weather.Rain;
            if (Holds(_cfg.inSnow, kind.name)) much += weather.Snow;
            if (climate.air != null)
                foreach (var a in climate.air)
                    if (a.what == kind.name)
                    {
                        much += a.amount * Mathf.Lerp(kind.byDay, kind.byNight, night) * (1f - kind.washedOut * Mathf.Max(weather.Rain, weather.Wet * 0.7f));
                        land = a.land;
                    }
            return much;
        }

        private static bool Holds(string[] names, string name)
        {
            if (names != null) foreach (var n in names) if (n == name) return true;
            return false;
        }

        /// <summary>Near and far have their own kinds, which hand over to each other.</summary>
        private static float Seen(AirKind kind, float away)
        {
            float s = 1f;
            if (kind.nearest > 0f) s *= Mathf.InverseLerp(kind.nearest * 0.75f, kind.nearest * 1.25f, away);
            if (kind.farthest > 0f) s *= Mathf.InverseLerp(kind.farthest * 1.25f, kind.farthest * 0.75f, away);
            return s;
        }

        private void Draw(AirKind kind, MaterialPropertyBlock block, Vector3 walked, int count, int land, Vector3 focus, Camera camera, in WeatherNow weather, float carried)
        {
            Vector3 box = Vector3.Max(kind.box, Vector3.one * 0.1f);
            // It reaches a little under what is looked at, so that it falls onto low ground too.
            Vector3 middle = new Vector3(focus.x, kind.ground ? 0f : focus.y + box.y * 0.5f - 3f, focus.z);
            block.SetVector(MiddleId, new Vector4(middle.x, middle.y, middle.z, Time.time));
            block.SetVector(BoxId, new Vector4(box.x, box.y, box.z, kind.unlike));
            block.SetVector(WalkId, new Vector4(walked.x, walked.y, walked.z, kind.longer));
            block.SetVector(SizeId, new Vector4(kind.smallest, kind.largest, kind.pixels, Mathf.Max(kind.longer, 0.01f)));
            block.SetVector(OverId, new Vector4(kind.ground ? 1f : 0f, kind.from, kind.to, kind.soft));
            block.SetVector(StrayId, new Vector4(kind.strays, kind.strayRate, kind.turns, kind.gusts));
            block.SetVector(ShineId, new Vector4(kind.opacity, kind.shines, kind.lit, kind.flickers));
            block.SetVector(SheetId, new Vector4(kind.picture, Mathf.Max(kind.pictures, 1), kind.overLava, kind.rim));
            block.SetVector(WhereId, new Vector4(kind.overWater, land, 0f, 0f));
            Vector3 way = new Vector3(weather.Wind.x * carried, -Mathf.Max(kind.falls, 0.01f), weather.Wind.y * carried).normalized;
            block.SetVector(LeanId, way);
            block.SetColor(OneId, kind.one);
            block.SetColor(OtherId, kind.other);
            var how = new RenderParams(_materials[(int)kind.shape])
            {
                camera = camera,
                matProps = block,
                worldBounds = new Bounds(focus, new Vector3(box.x + 20f, 400f, box.z + 20f)),
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false,
                lightProbeUsage = LightProbeUsage.Off,
            };
            Graphics.RenderPrimitives(how, MeshTopology.Triangles, count * 6);
        }
    }
}
