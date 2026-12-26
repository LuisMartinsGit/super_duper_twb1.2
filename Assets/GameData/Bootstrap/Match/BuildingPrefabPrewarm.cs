// BuildingPrefabPrewarm.cs
// Pulls every building prefab variant into memory and forces a one-frame
// off-screen render so URP shader variants compile before gameplay starts.
// Without this, the first time a level-up swap (or culture-choice respawn)
// instantiates a prefab the engine has never drawn, Unity stalls compiling
// shader variants and the building flashes its fallback colour while we're
// already mid-dissolve. Running this during the loading screen pays the
// cost up front so the dissolve renders cleanly every time.
//
// 2026-10-10: the list is every building and building-level SO's prefab
// (TechCatalog.AllBuildingPrefabs) plus the legacy Resources art. It used to
// be only the Resources list, which by then held none of the live TechTree
// prefabs — the Trading Outpost's House_1 met its first frame at age-up.
//
// 2026-12-26: PrewarmMaterials draws everything else too, without instantiating it:
// units, per-culture buildings, ability effects, wall pieces, what stands in the
// scene, the effects made in code (EffectWarmUp) and the map's resource nodes.

// HUMAN REVIEW: DONE

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TheWaningBorder.UI.Menus;

namespace TheWaningBorder.Bootstrap
{
    public static class BuildingPrefabPrewarm
    {
        // Per-renderer layer used by the off-screen prewarm camera so the
        // prefabs we're warming don't render to the player's main camera.
        // 30 is reserved for this — adjust if it collides with project layers.
        private const int PrewarmLayer = 30;

        /// <summary>
        /// Run the prewarm. Yields per-prefab so the LoadingScreen can update
        /// its progress bar between assets instead of freezing for the full
        /// duration in one stall.
        /// </summary>
        public static IEnumerator PrewarmAll()
        {
            // We're called from SpawnDelayHelper at the 88 % mark and own
            // the 88 → 99 % slice of the loading bar. SpawnDelayHelper sets
            // the final 100 % after PrewarmAll returns.
            const float ProgressStart = 0.88f;
            const float ProgressEnd   = 0.99f;
            const float ProgressSpan  = ProgressEnd - ProgressStart;

            LoadingScreen.SetStatus("Loading Buildings...");

            // The live prefabs come from the SOs (building + level); the
            // Resources list below is the legacy art still reachable through
            // the spawn path's Resources fallbacks.
            var prefabs = TechCatalog.AllBuildingPrefabs();
            foreach (var path in CollectPaths())
            {
                var legacy = Resources.Load<GameObject>(path);
                if (legacy != null && !prefabs.Contains(legacy)) prefabs.Add(legacy);
            }
            int total = prefabs.Count;
            if (total == 0) yield break;

            // Off-screen camera that renders only the prewarm layer.
            var camGo = new GameObject("PrewarmCamera"){
                hideFlags = HideFlags.HideAndDontSave
            };
            var cam = camGo.AddComponent<Camera>();
            cam.enabled         = false; // we trigger Render() manually
            cam.cullingMask     = 1 << PrewarmLayer;
            cam.clearFlags      = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.nearClipPlane   = 0.05f;
            cam.farClipPlane    = 200f;
            cam.fieldOfView     = 60f;
            cam.depth           = -100;

            var rt = new RenderTexture(64, 64, 16, RenderTextureFormat.ARGB32);
            rt.hideFlags = HideFlags.HideAndDontSave;
            cam.targetTexture = rt;

            // Stage the prefabs far below the world so even if a stray
            // renderer ends up on the default layer it can't be seen.
            var stagePos = new Vector3(99999f, -99999f, 99999f);
            cam.transform.position = stagePos + new Vector3(0f, 5f, -10f);
            cam.transform.LookAt(stagePos);

            int loaded = 0;
            GameObject lastInstance = null;
            for (int i = 0; i < prefabs.Count; i++)
            {
                var prefab = prefabs[i];
                LoadingScreen.SetProgress(ProgressStart + ((float)i / total) * ProgressSpan);

                if (prefab != null)
                {
                    var instance = Object.Instantiate(prefab, stagePos, Quaternion.identity);
                    instance.name = $"Prewarm_{prefab.name}";
                    SetLayerRecursive(instance, PrewarmLayer);

                    // Render this prefab off-screen — the GPU pass triggers
                    // shader-variant compilation for whatever keywords the
                    // material set demands (shadows, lightmaps, fog, etc.).
                    cam.Render();

                    // Hold onto the last instantiated prefab for the dissolve
                    // shader prewarm pass below; destroy the rest.
                    if (i < prefabs.Count - 1) Object.Destroy(instance);
                    else lastInstance = instance;
                    loaded++;
                }

                // Yield so the loading screen UI can repaint and so we don't
                // jam compilation into a single mega-stall.
                yield return null;
            }

            // Dissolve / band shader prewarm — apply our custom level-up
            // shaders to a held-over prefab and render once, so their
            // variants are compiled now instead of stalling on the first
            // in-game level-up swap (which used to flash blue / pink while
            // URP compiled them inline).
            yield return PrewarmDissolveShaders(lastInstance, cam);

            // The painted buildings' other forms: breaking, going up, fire, smoke.
            yield return TheWaningBorder.Rendering.PaintedWarmUp.Run(cam, stagePos, PrewarmLayer);

            // Units and ability effects: the first soldier trained, the first
            // arrow and the first spell used to be drawn for the first time in
            // the match.
            yield return PrewarmMaterials(cam, stagePos);

            if (lastInstance != null) Object.Destroy(lastInstance);

            cam.targetTexture = null;
            rt.Release();
            Object.Destroy(rt);
            Object.Destroy(camGo);

            LoadingScreen.SetProgress(ProgressEnd);
            LoadingScreen.SetStatus($"Warmed {loaded} prefab(s)");
            yield return null;
        }

        private static List<string> CollectPaths()
        {
            // ‘Resources/Prefabs/Buildings/…’ paths only — Resources.Load
            // handles the relative root.
            const string root = "Prefabs/Buildings/";
            var paths = new List<string>(64);

            #region BASE BUILDINGS LIST
            // Base prefabs (no culture / no level)
            paths.Add(root + "Hall");
            paths.Add(root + "Barracks");
            paths.Add(root + "Hut");
            paths.Add(root + "GatherersHut");
            paths.Add(root + "House");
            paths.Add(root + "FiendstoneKeep");
            paths.Add(root + "VaultOfAlmiérra");

            #endregion
            #region ALANTHOR BUILDINGS LIST
            // Alanthor capital (legacy Hall_al_N art)

            paths.Add(root+"Hall_al_1");
            paths.Add(root+"Hall_al_2");
            paths.Add(root+"Hall_al_3");

            // Alanthor Barracks

            paths.Add(root+"Barracks_al_1");
            paths.Add(root+"Barracks_al_2");
            paths.Add(root+"Barracks_al_3");

            // Alanthor Archety Range

            paths.Add(root+"ArcheryRange_al_1");
            paths.Add(root+"ArcheryRange_al_2");
            paths.Add(root+"ArcheryRange_al_3");

            // Alanthor House

            paths.Add(root+"House_al_1_A");
            paths.Add(root+"House_al_2_A");
            paths.Add(root+"House_al_3_A");
            paths.Add(root+"House_al_1_B");
            paths.Add(root+"House_al_2_B");
            paths.Add(root+"House_al_3_B");

            // Alanthor Royal Stable

            paths.Add(root+"RoyalStable_al_1");
            paths.Add(root+"RoyalStable_al_2");
            paths.Add(root+"RoyalStable_al_3");

            // Alanthor Forge

            paths.Add(root+"RoyalForge_al_1");
            paths.Add(root+"RoyalForge_al_2");
            paths.Add(root+"RoyalForge_al_3");

            // Alanthor Temple of Ridan

            paths.Add(root+"TempleOfRidan_al_1");
            paths.Add(root+"TempleOfRidan_al_2");
            paths.Add(root+"TempleOfRidan_al_3");
            paths.Add(root+"TempleOfRidan_al_4");
            paths.Add(root+"TempleOfRidan_al_5");

            // Alanthor Walls

            paths.Add(root+"WallHub_al_1");
            paths.Add(root+"WallHub_al_2");
            paths.Add(root+"WallHub_al_3");

            paths.Add(root+"WallSegment_al_1");
            paths.Add(root+"WallSegment_al_2");
            paths.Add(root+"WallSegment_al_3");

            paths.Add(root+"WallTower_al_1");
            paths.Add(root+"WallTower_al_2");
            paths.Add(root+"WallTower_al_3");

            paths.Add(root+"WallEmplacement_al_1");
            paths.Add(root+"WallEmplacement_al_2");
            paths.Add(root+"WallEmplacement_al_3");

            paths.Add(root+"WallGate_al_1");
            paths.Add(root+"WallGate_al_2");
            paths.Add(root+"WallGate_al_3");

            #endregion
            #region FERALDIS BUILDINGS LIST

            #endregion
            #region RUNAI BUILDINGS LIST

            #endregion
            #region SECT BUILDINGS LIST
            #endregion

            // TO DO: Add the first four sect chappels + unique buildings.

            return paths;
        }

        // How many stand-ins are drawn before the loading screen gets a frame.
        private const int MaterialsAFrame = 24;

        /// <summary>One thing to draw: a mesh with its materials, or (no mesh) a decal.</summary>
        private struct StandIn
        {
            public Mesh Mesh;
            public Material[] Materials;
            public bool Shadows;
        }

        /// <summary>
        /// Draws once, off screen, every material the match can show that the
        /// building prefabs above did not: the units', the buildings'
        /// per-culture prefabs', the ability effects', every wall piece's, what
        /// already stands in the scene (the projectile templates are there,
        /// switched off), the effects made in code (EffectWarmUp) and this
        /// map's resource nodes. So the shader variants they ask for exist,
        /// and their textures are on the graphics card, before the match shows
        /// them.
        ///
        /// Nothing is instantiated: a unit's view scripts expect an entity
        /// behind them. Each renderer is stood in for by a bare MeshRenderer
        /// with its mesh (a quad for particles, lines and trails) and its
        /// materials; a decal by a projector. A material is drawn once however
        /// many things share it.
        /// </summary>
        private static IEnumerator PrewarmMaterials(Camera cam, Vector3 stagePos)
        {
            LoadingScreen.SetStatus("Loading Units And Effects...");

            var quadGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Mesh quad = quadGo.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(quadGo);

            var seen = new HashSet<Material>();
            var standIns = new List<StandIn>(256);
            var renderers = new List<Renderer>(64);
            var materials = new List<Material>(8);

            void OfRenderer(Renderer r)
            {
                materials.Clear();
                r.GetSharedMaterials(materials);
                if (r is ParticleSystemRenderer p && p.trailMaterial != null) materials.Add(p.trailMaterial);
                bool fresh = false;
                foreach (var m in materials) fresh |= m != null && seen.Add(m);
                if (!fresh) return;
                Mesh mesh = r is SkinnedMeshRenderer skinned ? skinned.sharedMesh
                          : r is MeshRenderer && r.TryGetComponent<MeshFilter>(out var filter) ? filter.sharedMesh
                          : quad;
                standIns.Add(new StandIn
                {
                    Mesh = mesh != null ? mesh : quad,
                    Materials = materials.ToArray(),
                    Shadows = r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off,
                });
            }

            void OfMaterial(Mesh mesh, Material material, bool decal)
            {
                if (material == null || !seen.Add(material)) return;
                standIns.Add(new StandIn { Mesh = decal ? null : mesh != null ? mesh : quad, Materials = new[] { material } });
            }

            // 1. Prefabs: units, per-culture buildings, ability effects, wall pieces.
            var prefabs = TechCatalog.AllOtherPrefabs();
            var abilities = Resources.Load<TheWaningBorder.Abilities.AbilityCatalogSO>("AbilityCatalog");
            if (abilities != null && abilities.abilities != null)
                foreach (var a in abilities.abilities)
                    if (a != null && a.vfxPrefab != null && !prefabs.Contains(a.vfxPrefab)) prefabs.Add(a.vfxPrefab);
            TheWaningBorder.Rendering.WallModuleArt.CollectPrefabs(prefabs);
            foreach (var prefab in prefabs)
            {
                if (prefab == null) continue;
                prefab.GetComponentsInChildren(true, renderers);
                foreach (var r in renderers) OfRenderer(r);
            }

            // 2. What stands in the scene, switched off or not: the arrow, bolt,
            //    stone, ball and laser templates wait there for the first shot.
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (r != null && r.gameObject.layer != PrewarmLayer) OfRenderer(r);

            // 3. The effects made in code.
            var meshed = new List<Material>(32);
            var projected = new List<Material>(4);
            var owned = new List<Material>(4);
            TheWaningBorder.Rendering.EffectWarmUp.Collect(meshed, projected, owned);
            foreach (var m in meshed) OfMaterial(quad, m, false);
            foreach (var m in projected) OfMaterial(null, m, true);

            // 4. This map's resource nodes, in its lands and weather.
            TheWaningBorder.Rendering.ResourceNodeArt.WarmUp(
                TheWaningBorder.Core.Settings.ComponentConfig.Find<TheWaningBorder.Rendering.ResourceNodeVisualConfig>(),
                (mesh, material) => OfMaterial(mesh, material, mesh == null));

            // Drawn a few at a time, so the loading screen keeps moving.
            var stage = new GameObject("Prewarm Materials");
            stage.transform.position = stagePos;
            int waiting = 0;
            foreach (var s in standIns)
            {
                if (s.Mesh == null)
                    TheWaningBorder.Rendering.EffectWarmUp.Projector(s.Materials[0], stage.transform, PrewarmLayer);
                else
                {
                    var go = new GameObject("Warm") { layer = PrewarmLayer };
                    go.transform.SetParent(stage.transform, false);
                    go.AddComponent<MeshFilter>().sharedMesh = s.Mesh;
                    var stand = go.AddComponent<MeshRenderer>();
                    stand.sharedMaterials = s.Materials;
                    stand.shadowCastingMode = s.Shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                if (++waiting < MaterialsAFrame) continue;
                cam.Render();
                Clear(stage.transform);
                waiting = 0;
                yield return null;
            }
            // 5. The unit skills' shapes, which are drawn without any object.
            TheWaningBorder.Rendering.SkillLight.WarmUp(cam, stagePos, PrewarmLayer);
            cam.Render();
            yield return null;
            Object.Destroy(stage);
            foreach (var m in owned) if (m != null) Object.Destroy(m);
            yield return null;
        }

        private static void Clear(Transform stage)
        {
            for (int i = stage.childCount - 1; i >= 0; i--) Object.Destroy(stage.GetChild(i).gameObject);
        }

        private static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            for (int i = 0; i < go.transform.childCount; i++)
                SetLayerRecursive(go.transform.GetChild(i).gameObject, layer);
        }

        // Force compilation of the level-up dissolve and wave-band shaders by
        // applying them to the held-over prefab and rendering once. Without
        // this, the FIRST in-game level-up swap stalls compiling these
        // shaders inline, briefly rendering the building with a fallback
        // material (the blue / pink "shader compiling" placeholder).
        private static IEnumerator PrewarmDissolveShaders(GameObject probe, Camera cam)
        {
            if (probe == null) yield break;

            LoadingScreen.SetStatus("Warming up dissolve effect…");

            // Loaded from Assets/Shaders/Resources/ — nothing else references
            // these, so Shader.Find alone returned null in a player build and
            // the prewarm silently did nothing (first building then hitched
            // while the shader compiled). Shader.Find is the rename fallback.
            var dissolveShader = Resources.Load<Shader>("BuildingLitDissolve")
                                 ?? Shader.Find("TheWaningBorder/BuildingLitDissolve");
            var bandShader     = Resources.Load<Shader>("BuildingWaveBand")
                                 ?? Shader.Find("TheWaningBorder/BuildingWaveBand");

            // Track every Material instance we allocate so we can destroy
            // them after rendering — Unity won't GC stray Material assets.
            var allocated = new List<Material>(32);

            // ── Pass 1: Lit dissolve material on every Renderer ──────────
            if (dissolveShader != null)
            {
                var renderers = probe.GetComponentsInChildren<Renderer>(includeInactive: false);
                for (int i = 0; i < renderers.Length; i++)
                {
                    var r = renderers[i];
                    if (r is ParticleSystemRenderer) continue;
                    var originals = r.sharedMaterials;
                    if (originals == null || originals.Length == 0) continue;

                    var swap = new Material[originals.Length];
                    for (int j = 0; j < originals.Length; j++)
                    {
                        var m = new Material(dissolveShader);
                        // Default the wave to mid-progress so both clipped
                        // and unclipped fragment branches compile.
                        m.SetFloat("_DissolveAmount", 0.5f);
                        swap[j] = m;
                        allocated.Add(m);
                    }
                    r.sharedMaterials = swap;
                }
                cam.Render();
                yield return null;
            }

            // ── Pass 2: Wave-band overlay on a single MeshFilter ─────────
            // Adds a child renderer using BuildingWaveBand so its variants
            // (additive transparent + ZTest LEqual) are compiled too.
            if (bandShader != null)
            {
                var anyMf = probe.GetComponentInChildren<MeshFilter>(includeInactive: false);
                if (anyMf != null && anyMf.sharedMesh != null)
                {
                    var bandGo = new GameObject("BandPrewarm");
                    bandGo.transform.SetParent(anyMf.transform, worldPositionStays: false);
                    bandGo.layer = PrewarmLayer;

                    var bf = bandGo.AddComponent<MeshFilter>();
                    bf.sharedMesh = anyMf.sharedMesh;

                    var br = bandGo.AddComponent<MeshRenderer>();
                    var bandMat = new Material(bandShader);
                    bandMat.SetFloat("_DissolveAmount", 0.5f);
                    bandMat.SetFloat("_Intensity", 1f);
                    br.sharedMaterial = bandMat;
                    allocated.Add(bandMat);

                    cam.Render();
                    Object.Destroy(bandGo);
                    yield return null;
                }
            }

            // Free the temporary Material instances.
            for (int i = 0; i < allocated.Count; i++)
                if (allocated[i] != null) Object.Destroy(allocated[i]);
        }
    }
}
