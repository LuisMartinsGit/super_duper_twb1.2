// The look of a lobbed siege stone (Feraldis engines, Keep emplacement), and the
// loads the engines of Alanthor shoot, which have no smoke but a trail of light
// (ProjectileVisualSystem.Arrows.cs) and burst in light (UnitSkillVfx).
//
// The stone the player sees IS the simulation's projectile (decision 118):
// ProjectileVisualSystem moves this visual with the ECS entity and plays the
// burst the frame that entity dies, so the stone, its burst and its damage
// can never disagree about where or when. The Synty FX_CatapultShot effect is
// used for its parts only — rock mesh, smoke trail, impact bursts. Its own
// particle physics (a stone with world collision, launched on a second,
// unsynchronised arc) is not run at all: that is what burst on the engine
// itself and landed away from the damage.

using UnityEngine;

namespace TheWaningBorder.Rendering
{
    public static class SiegeStoneFx
    {
        private const string FxResource = "Prefabs/Effects/FX_CatapultShot";
        /// <summary>Rock size when the effect carries none (metres across).</summary>
        private const float FallbackStoneSize = 0.7f;
        /// <summary>Tumble of the rock in flight, degrees per second.</summary>
        public const float TumbleDegreesPerSecond = 300f;

        /// <summary>
        /// Build the two inactive templates: the flying stone (rock mesh with
        /// the smoke trail as a child) and the impact burst. Either may come
        /// back null when the effect prefab is missing.
        /// </summary>
        public static void Build(out GameObject stone, out GameObject impact)
        {
            stone = null;
            impact = null;
            var prefab = Resources.Load<GameObject>(FxResource);
            if (prefab == null) return;

            var source = Object.Instantiate(prefab);
            source.SetActive(false);

            // ── The stone: the root system's rock, drawn as a plain mesh. ──
            stone = new GameObject("SiegeStoneTemplate");
            stone.SetActive(false);
            Object.DontDestroyOnLoad(stone);

            var rootPs = source.GetComponent<ParticleSystem>();
            var rootRenderer = source.GetComponent<ParticleSystemRenderer>();
            Mesh mesh = rootRenderer != null ? rootRenderer.mesh : null;
            Material mat = rootRenderer != null ? rootRenderer.sharedMaterial : null;
            float size = rootPs != null ? rootPs.main.startSize.constantMax : 0f;
            if (size < 0.05f) size = FallbackStoneSize;

            GameObject rock;
            if (mesh != null && mat != null)
            {
                rock = new GameObject("Rock");
                rock.AddComponent<MeshFilter>().sharedMesh = mesh;
                rock.AddComponent<MeshRenderer>().sharedMaterial = mat;
            }
            else
            {
                rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                rock.name = "Rock";
                var col = rock.GetComponent<Collider>();
                if (col != null) Object.Destroy(col);
                var r = rock.GetComponent<Renderer>();
                r.sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"))
                { color = new Color(0.36f, 0.34f, 0.32f) };
            }
            rock.transform.SetParent(stone.transform, false);
            rock.transform.localScale = Vector3.one * size;

            // ── The trail: the effect's Smoke_Trail, emitting on its own. ──
            var trailSrc = source.transform.Find("Smoke_Trail");
            if (trailSrc != null)
            {
                var trail = Object.Instantiate(trailSrc.gameObject, stone.transform, false);
                trail.name = "Trail";
                trail.transform.localPosition = Vector3.zero;
                trail.SetActive(true);
                foreach (var ps in trail.GetComponentsInChildren<ParticleSystem>(true))
                {
                    var m = ps.main;
                    m.loop = true;
                    m.playOnAwake = true;
                    m.simulationSpace = ParticleSystemSimulationSpace.World;
                    var c = ps.collision;
                    c.enabled = false;
                }
            }

            // ── The burst: the effect's Impact systems, played once. ──
            impact = new GameObject("SiegeStoneImpactTemplate");
            impact.SetActive(false);
            Object.DontDestroyOnLoad(impact);
            for (int i = 0; i < source.transform.childCount; i++)
            {
                var child = source.transform.GetChild(i);
                if (!child.name.StartsWith("Impact")) continue;
                var burst = Object.Instantiate(child.gameObject, impact.transform, false);
                burst.transform.localPosition = Vector3.zero;
                burst.SetActive(true);
                foreach (var ps in burst.GetComponentsInChildren<ParticleSystem>(true))
                {
                    var m = ps.main;
                    m.loop = false;
                    m.playOnAwake = true;
                    m.simulationSpace = ParticleSystemSimulationSpace.World;
                    var c = ps.collision;
                    c.enabled = false;
                }
            }
            if (impact.transform.childCount == 0)
            {
                Object.Destroy(impact);
                impact = null;
            }

            Object.Destroy(source);
        }

        /// <summary>Metres across: the ball of the cannon on a wall.</summary>
        private const float BallSize = 0.42f;

        /// <summary>A copy of the stone without its smoke.</summary>
        private static GameObject Clear(GameObject stone, string title)
        {
            if (stone == null) return null;
            var clear = Object.Instantiate(stone);
            clear.name = title;
            clear.SetActive(false);
            Object.DontDestroyOnLoad(clear);
            var smoke = clear.transform.Find("Trail");
            if (smoke != null) Object.DestroyImmediate(smoke.gameObject);      // now: what is made after this copies it
            return clear;
        }

        /// <summary>The ball of the cannon on a wall (docs/Design/Age_1_Alanthor.md
        /// § Ballista and Cannon emplacements): dark iron that still glows from the
        /// charge. Inactive, like the stone it is made from; null without one.</summary>
        public static GameObject Ball(GameObject stone)
        {
            var ball = Clear(stone, "CannonBallTemplate");
            if (ball == null) return null;
            var rock = ball.transform.Find("Rock");
            if (rock == null) return ball;
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            rock.GetComponent<MeshFilter>().sharedMesh = sphere.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(sphere);
            var iron = new Material(ProceduralPrimitive.LitShader) { name = "Cannon Ball", color = new Color(0.08f, 0.09f, 0.10f) };
            if (iron.HasProperty("_BaseColor")) iron.SetColor("_BaseColor", new Color(0.08f, 0.09f, 0.10f));
            if (iron.HasProperty("_Metallic")) iron.SetFloat("_Metallic", 0.6f);
            if (iron.HasProperty("_Smoothness")) iron.SetFloat("_Smoothness", 0.5f);
            if (iron.HasProperty("_EmissionColor"))
            {
                iron.EnableKeyword("_EMISSION");
                iron.SetColor("_EmissionColor", new Color(0.10f, 0.42f, 0.50f));
            }
            rock.GetComponent<MeshRenderer>().sharedMaterial = iron;
            rock.localScale = Vector3.one * BallSize;
            return ball;
        }

        /// <summary>The ball of the Siege Yard's cannon (Art_Direction.md § 6.10): no
        /// iron, a ball of the light the engine has gathered.</summary>
        public static GameObject Aether(GameObject ball, Material paint, float size)
        {
            if (ball == null || paint == null) return null;
            var light = Clear(ball, "AetherBallTemplate");
            var rock = light.transform.Find("Rock");
            if (rock == null || !rock.TryGetComponent<MeshRenderer>(out var r)) return light;
            r.sharedMaterial = paint;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rock.localScale = Vector3.one * size;
            return light;
        }

        /// <summary>The stone from a Worker's sling: the same rock, so many metres across.</summary>
        public static GameObject Pebble(GameObject stone, float size)
        {
            var pebble = Clear(stone, "SlingStoneTemplate");
            var rock = pebble != null ? pebble.transform.Find("Rock") : null;
            if (rock == null) return pebble;
            var box = rock.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh != null ? f.sharedMesh.bounds.size : Vector3.one;
            rock.localScale = Vector3.one * (size / Mathf.Max(0.01f, Mathf.Max(box.x, Mathf.Max(box.y, box.z))));
            if (rock.TryGetComponent<MeshRenderer>(out var r)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return pebble;
        }

        private const string LoadName = "Load";

        /// <summary>What a Catapult of the Siege Yard throws: whatever lies on its arm
        /// (<see cref="Lay"/>). It hangs below the rock's place, so that it turns about
        /// its own middle.</summary>
        public static GameObject Load(GameObject stone)
        {
            var thrown = Clear(stone, "CatapultLoadTemplate");
            var rock = thrown != null ? thrown.transform.Find("Rock") : null;
            if (rock == null) return thrown;
            if (rock.TryGetComponent<MeshRenderer>(out var r)) Object.DestroyImmediate(r);
            if (rock.TryGetComponent<MeshFilter>(out var f)) Object.DestroyImmediate(f);
            rock.localScale = Vector3.one;
            var load = new GameObject(LoadName);
            load.transform.SetParent(rock, false);
            load.AddComponent<MeshFilter>();
            load.AddComponent<MeshRenderer>();
            return thrown;
        }

        private static readonly int ChargeId = Shader.PropertyToID("_Charge");
        private static MaterialPropertyBlock _lit;

        /// <summary>This one was on the arm. False: there was nothing.</summary>
        public static bool Lay(GameObject thrown, MeshFilter from)
        {
            var load = from != null ? thrown.transform.Find("Rock/" + LoadName) : null;
            if (load == null || from.sharedMesh == null || !from.TryGetComponent<MeshRenderer>(out var worn)) return false;
            load.GetComponent<MeshFilter>().sharedMesh = from.sharedMesh;
            var r = load.GetComponent<MeshRenderer>();
            r.sharedMaterials = worn.sharedMaterials;
            _lit ??= new MaterialPropertyBlock();
            _lit.SetVector(ChargeId, new Vector4(1f, 0.5f, 0f, 0f));      // the light in it is all gathered
            r.SetPropertyBlock(_lit);
            load.localScale = from.transform.lossyScale;
            load.localPosition = -Vector3.Scale(from.sharedMesh.bounds.center, load.localScale);
            return true;
        }

        /// <summary>A recycled stone leaves the engine: rock shown, trail restarted clean.</summary>
        public static void Launch(GameObject stone)
        {
            var rock = stone.transform.Find("Rock");
            if (rock != null) rock.gameObject.SetActive(true);
            foreach (var ps in stone.GetComponentsInChildren<ParticleSystem>(true))
            {
                ps.Clear(true);
                ps.Play(true);
            }
        }

        /// <summary>The stone has landed: the rock goes, the smoke already in the air stays to thin out.</summary>
        public static void Land(GameObject stone)
        {
            var rock = stone.transform.Find("Rock");
            if (rock != null) rock.gameObject.SetActive(false);
            foreach (var ps in stone.GetComponentsInChildren<ParticleSystem>(true))
                ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        /// <summary>Tumble the rock (the trail does not turn with it).</summary>
        public static void Tumble(GameObject stone, float dt)
        {
            var rock = stone.transform.Find("Rock");
            if (rock != null) rock.Rotate(TumbleDegreesPerSecond * dt, TumbleDegreesPerSecond * 0.37f * dt, 0f, Space.Self);
        }

        /// <summary>Replay a recycled burst from its start.</summary>
        public static void Burst(GameObject impact)
        {
            foreach (var ps in impact.GetComponentsInChildren<ParticleSystem>(true))
            {
                ps.Clear(true);
                ps.Play(true);
            }
        }
    }
}
