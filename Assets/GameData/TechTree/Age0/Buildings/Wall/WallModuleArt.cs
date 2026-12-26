// WallModuleArt.cs
// An authored wall PART — hub, curtain module or gatehouse — measured and
// fitted to the size the sim uses for it. Each piece has its OWN
// BuildingDefSO carrying its own prefab and presentation id (Hub/WallHub,
// Segment/WallSegment, Gate/WallGate, Tower/WallTower); this is what turns
// any of them into something the wall can draw.
//
// The wall is still ONE mesh per segment — the thing the player asked for and
// the thing that keeps a long wall at one draw call per material. What
// changed is where the geometry comes from: instead of a cross-section swept
// by WallCurveMesh (deleted 2026-10-20 — wall art is SO-only), the authored module is BAKED along the same curve, one
// copy per sim cell, and the copies are combined. Seamless, because the pitch
// is the module's own measured length, and art-driven, because the module is
// whatever the FBX says it is.
//
// Preparation happens once per prefab and is cached:
//   * every MeshFilter is collected with its material and its transform
//     relative to the model root;
//   * junk that rides along in a Blender export is dropped — anything with a
//     Camera or a Light, and any node whose footprint is absurd next to the
//     rest (the default 35 m ground plane);
//   * the remainder is measured, and a NORMALISING matrix is worked out that
//     turns the module into the sim's own frame: long horizontal axis along
//     +Z (the wall's run), ground at y = 0 (an "origin" child where the
//     art has one, else its lowest point), length exactly InstanceSpacing
//     (for the curtain: its roof's length, where it has a roof).
//     So the art does not have to be authored to the game's numbers — it is
//     fitted to them.

using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace TheWaningBorder.Rendering
{
    public sealed class WallModuleArt
    {
        /// <summary>One sub-mesh of the module, in the normalised frame.</summary>
        public readonly struct Piece
        {
            public readonly Mesh Mesh;
            public readonly int SubMesh;
            /// <summary>Index into <see cref="Materials"/>.</summary>
            public readonly int MaterialSlot;
            public readonly Matrix4x4 Local;
            public Piece(Mesh mesh, int subMesh, int materialSlot, Matrix4x4 local)
            { Mesh = mesh; SubMesh = subMesh; MaterialSlot = materialSlot; Local = local; }
        }

        public readonly List<Piece> Pieces = new List<Piece>();
        /// <summary>Distinct materials, in the order sub-meshes are written.</summary>
        public readonly List<Material> Materials = new List<Material>();
        /// <summary>Which of those slots carry the OWNER's colour — the blue
        /// posts on the authored module. They are tinted per renderer, so one
        /// shared material serves every faction's walls.</summary>
        public readonly HashSet<int> OwnershipSlots = new HashSet<int>();
        /// <summary>The module's length along the wall after normalising — the
        /// tiling pitch. Equals the fit length by construction.</summary>
        public float Length { get; private set; }
        /// <summary>The uniform scale the model was fitted by. Other wall
        /// pieces reuse it so the set stays at ONE world scale instead of each
        /// piece being stretched to its own footprint.</summary>
        public float Scale { get; private set; }
        /// <summary>Its height after normalising, for the construction rise.</summary>
        public float Height { get; private set; }
        /// <summary>Half its length along the wall (+Z) at GROUND level, after
        /// normalising: the parts standing in the first metre above the
        /// ground, so eaves and roofs that overhang are not counted (the
        /// whole piece when nothing stands there). The gatehouse's opening
        /// in the curtain is this wide (WallCurveVisual.OpenHalfOf).</summary>
        public float BodyHalfLength { get; private set; }
        public bool IsValid => Pieces.Count > 0;
        /// <summary>The prefab the pieces came from, for the paths that
        /// instantiate a module rather than baking it (a straight segment's
        /// per-cell visual).</summary>
        public GameObject Prefab { get; private set; }
        /// <summary>A painted piece (Art_Direction.md § 6.8): its curtain is
        /// not baked, every cell has a section of its own (PaintedWallRun).
        /// Null for every other art.</summary>
        public PaintedBuilding Painted { get; private set; }
        /// <summary>Model space -> the sim's module frame. Applied to an
        /// instantiated module so it matches the baked ones exactly.</summary>
        public Matrix4x4 Normalise { get; private set; }

        static readonly List<Vector3> _bodyVerts = new List<Vector3>();
        static readonly Dictionary<(GameObject, float, bool), WallModuleArt> _cache
            = new Dictionary<(GameObject, float, bool), WallModuleArt>();

        /// <summary>
        /// The prepared CURTAIN module for a wall level, from its slot in
        /// WallModuleArt.asset — the only place wall art comes from
        /// (docs/Design/Art_Direction.md § 13). Null when the slot is empty,
        /// which the callers report as missing art.
        /// </summary>
        public static WallModuleArt For(byte tier)
            => ForTier(WallPart.Curtain, tier,
                       TheWaningBorder.Entities.AlanthorWall.InstanceSpacing, orientAlongZ: true);

        /// <summary>The wall parts that carry per-level art.</summary>
        public enum WallPart { Curtain, Hub, Gate, Tower, BallistaMount, TrebuchetMount }

/// <summary>Every authored wall piece of every level and culture (WallModuleArt.asset), for the loading
        /// screen to draw their materials once (BuildingPrefabPrewarm).</summary>
        public static void CollectPrefabs(List<GameObject> into)
        {
            var cfg = Cfg;
            if (cfg == null) return;
            void Take(GameObject prefab) { if (prefab != null && !into.Contains(prefab)) into.Add(prefab); }
            if (cfg.pieces != null)
                foreach (var piece in cfg.pieces) if (piece != null) Take(piece.prefab);
            if (cfg.stoneLevels != null)
                foreach (var level in cfg.stoneLevels)
                {
                    if (level == null) continue;
                    Take(level.prefab); Take(level.hub); Take(level.segment); Take(level.gate);
                    Take(level.tower); Take(level.ballistaMount); Take(level.trebuchetMount);
                }
            if (cfg.cultureSets != null)
                foreach (var set in cfg.cultureSets)
                {
                    if (set == null) continue;
                    Take(set.curtain); Take(set.hub); Take(set.gate);
                    Take(set.tower); Take(set.ballistaMount); Take(set.trebuchetMount);
                }
        }

        private static WallModuleArtConfig _cfg;
        private static bool _cfgLoaded;
        private static WallModuleArtConfig Cfg
        {
            get
            {
                if (!_cfgLoaded)
                {
                    _cfg = TheWaningBorder.Core.Settings.ComponentConfig.Find<WallModuleArtConfig>();
                    _cfgLoaded = true;
                }
                return _cfg;
            }
        }

        /// <summary>
        /// The authored prefab for <paramref name="part"/> at wall level
        /// <paramref name="tier"/> (WallModuleArt.asset): that level's slot, or
        /// the nearest LOWER authored level from Stone up — a level with no art
        /// of its own still draws in stone rather than dropping back to timber.
        /// Null when nothing is authored for it.
        /// </summary>
        public static GameObject TierPrefab(WallPart part, byte tier)
        {
            var cfg = Cfg;
            if (cfg == null) return null;
            if (tier == 0) return PieceModel(cfg, part, 0);
            // Stone and up fall back DOWN to Stone, never to the palisade.
            for (int t = System.Math.Min((int)tier, TheWaningBorder.Entities.WallTiers.MaxLevel); t >= 1; t--)
            {
                var p = LevelModel(cfg, part, t);
                if (p != null) return p;
            }
            return null;
        }

        /// <summary>The palisade's piece (level 0).</summary>
        static GameObject PieceModel(WallModuleArtConfig cfg, WallPart part, int level)
        {
            if (cfg.pieces == null) return null;
            foreach (var p in cfg.pieces)
                if (p != null && p.part == part && p.level == level && p.prefab != null) return p.prefab;
            return null;
        }

        /// <summary>The stone wall's part at a level: its Wall_Lvl SO's slot.</summary>
        static GameObject LevelModel(WallModuleArtConfig cfg, WallPart part, int level)
        {
            if (cfg.stoneLevels == null) return null;
            foreach (var l in cfg.stoneLevels)
                if (l != null && l.level == level) return l.Part(part);
            return null;
        }

        /// <summary>
        /// <see cref="TierPrefab(WallPart, byte)"/> for an OWNER CULTURE: a
        /// culture with its own wall set (WallModuleArt.asset `cultureSets`,
        /// e.g. the Feraldis sturdy log wall) draws that set from level 1 up;
        /// an empty slot, the palisade level, or a culture without a set falls
        /// through to the shared level ladder. Data-driven: no culture is
        /// named here, the asset says which culture owns which set.
        /// </summary>
        public static GameObject TierPrefab(WallPart part, byte tier, byte culture)
        {
            var cfg = Cfg;
            if (cfg != null && cfg.cultureSets != null && tier >= 1 && culture != Cultures.None)
            {
                for (int i = 0; i < cfg.cultureSets.Length; i++)
                {
                    var set = cfg.cultureSets[i];
                    if (set == null || set.culture != culture) continue;
                    var p = part switch
                    {
                        WallPart.Curtain => set.curtain,
                        WallPart.Hub => set.hub,
                        WallPart.Gate => set.gate,
                        WallPart.Tower => set.tower,
                        WallPart.BallistaMount => set.ballistaMount,
                        _ => set.trebuchetMount,
                    };
                    if (p != null) return p;
                    break;
                }
            }
            return TierPrefab(part, tier);
        }

        /// <summary><see cref="For(byte)"/> for an owner culture — see
        /// <see cref="TierPrefab(WallPart, byte, byte)"/>.</summary>
        public static WallModuleArt For(byte tier, byte culture)
            => ForTier(WallPart.Curtain, tier,
                       TheWaningBorder.Entities.AlanthorWall.InstanceSpacing, orientAlongZ: true,
                       explicitScale: null, culture: culture);

        /// <summary>
        /// A wall part's art at a wall level: that level's slot in
        /// WallModuleArt.asset, fitted as <see cref="ForPrefab"/> fits; null
        /// when the slot is empty. <paramref name="culture"/> (the owner's,
        /// Cultures.None = shared ladder) selects a culture's own wall set when
        /// the asset has one.
        /// </summary>
        public static WallModuleArt ForTier(WallPart part, byte tier,
            float fitLength, bool orientAlongZ, float? explicitScale = null, byte culture = Cultures.None)
            => ForPrefab(TierPrefab(part, tier, culture), fitLength, orientAlongZ, explicitScale);

        /// <summary>Any authored wall part — hub, curtain module, gatehouse — measured and
        /// fitted to the size the SIM uses for it (<paramref name="fitLength"/>), or
        /// scaled by <paramref name="explicitScale"/> to share the curtain's scale.</summary>
        public static WallModuleArt ForPrefab(GameObject prefab, float fitLength, bool orientAlongZ,
                                              float? explicitScale = null)
        {
            if (prefab == null) return null;
            var key = (prefab, explicitScale ?? fitLength, orientAlongZ);
            if (_cache.TryGetValue(key, out var cached))
                return cached != null && cached.IsValid ? cached : null;

            var art = Prepare(prefab, fitLength, orientAlongZ, explicitScale);
            _cache[key] = art;                         // null results cache too
            return art != null && art.IsValid ? art : null;
        }

        /// <summary>
        /// Drop an authored part into the scene under <paramref name="parent"/>,
        /// already in the sim's frame. The path taken by the visuals that draw
        /// ONE of something (a hub, a gatehouse); the curtain bakes its copies
        /// into a single mesh instead — see WallArtMesh.
        /// </summary>
        public static GameObject Instantiate(WallModuleArt art, Transform parent, string name)
        {
            if (art == null || art.Prefab == null) return null;
            var go = Object.Instantiate(art.Prefab, parent);
            go.name = name;
            go.transform.localPosition = art.Normalise.GetColumn(3);
            go.transform.localRotation = art.Normalise.rotation;
            go.transform.localScale = art.Normalise.lossyScale;
            // Authored colliders would fight the sim's own pick box.
            foreach (var col in go.GetComponentsInChildren<Collider>(true)) Object.Destroy(col);
            return go;
        }

        /// <summary>Drop every cached module — the art changed under us.</summary>
        public static void Invalidate() => _cache.Clear();

        /// <summary>
        /// The part whose length IS the module's length — the wall proper.
        ///
        /// A tiling module is deliberately not a rectangle: the timbers set
        /// the repeat, and the foundation and cloth run LONGER so they lap
        /// into the next copy and hide the joint. Measuring the whole bounding
        /// box therefore measures the overlap as if it were the module, which
        /// spaces copies too far apart and gaps the timbers — 8.7 % of a
        /// module, about 26 cm, on Wall_segment.fbx.
        ///
        /// Found by name (the part or its material saying stake / beam /
        /// plank / timber / palisade / masonry / curtain), falling back to the
        /// TALLEST part, which on any wall is the wall itself rather than its
        /// footing.
        /// </summary>
        static bool IsPitchPart(string nodeName, string materialName)
        {
            if (IsOwnershipPart(nodeName, materialName, Color.white)) return false;
            foreach (string n in new[] { nodeName, materialName })
            {
                if (string.IsNullOrEmpty(n)) continue;
                string t = n.ToLowerInvariant();
                if (t.Contains("stake") || t.Contains("beam") || t.Contains("plank")
                    || t.Contains("timber") || t.Contains("palisade") || t.Contains("masonry")
                    || t.Contains("curtain")) return true;
            }
            return false;
        }

        static WallModuleArt Prepare(GameObject prefab, float fitLength, bool orientAlongZ,
                                     float? explicitScale = null)
        {
            var painted = prefab.GetComponent<PaintedBuilding>();
            if (painted != null) return OfPainted(prefab, painted, orientAlongZ);

            var filters = prefab.GetComponentsInChildren<MeshFilter>(includeInactive: true);
            if (filters == null || filters.Length == 0) return null;

            // ── Collect, dropping what a Blender export brings along ──
            var raw = new List<(MeshFilter f, Matrix4x4 local, Bounds world)>();
            var rootInv = prefab.transform.worldToLocalMatrix;
            foreach (var f in filters)
            {
                if (f.sharedMesh == null) continue;
                if (f.GetComponentInParent<Camera>() != null) continue;
                if (f.GetComponentInParent<Light>() != null) continue;
                var local = rootInv * f.transform.localToWorldMatrix;
                var b = f.sharedMesh.bounds;
                raw.Add((f, local, TransformBounds(local, b)));
            }
            if (raw.Count == 0) return null;

            // The default ground plane: a single node whose footprint dwarfs
            // everything else. Measured against the MEDIAN footprint so one
            // oversized node cannot drag the threshold up with it.
            var spans = new List<float>();
            foreach (var r in raw) spans.Add(Mathf.Max(r.world.size.x, r.world.size.z));
            spans.Sort();
            float median = spans[spans.Count / 2];
            float cull = Mathf.Max(median * 6f, 0.01f);

            var kept = new List<(MeshFilter f, Matrix4x4 local, Bounds world)>();
            foreach (var r in raw)
                if (Mathf.Max(r.world.size.x, r.world.size.z) <= cull) kept.Add(r);
            if (kept.Count == 0) kept = raw;

            // ── Measure what is left ──
            Bounds total = kept[0].world;
            for (int i = 1; i < kept.Count; i++) total.Encapsulate(kept[i].world);
            if (total.size.y <= 1e-4f) return null;

            // ── The REPEAT is the defining part's length, not the bounding
            //    box: the footing and the cloth overlap into the next copy on
            //    purpose (see IsPitchPart) ──
            bool havePitch = false;
            Bounds pitchBounds = default;
            foreach (var k in kept)
            {
                var rend = k.f.GetComponent<MeshRenderer>();
                var mat = rend != null ? rend.sharedMaterial : null;
                if (!IsPitchPart(k.f.gameObject.name, mat != null ? mat.name : null)) continue;
                if (!havePitch) { pitchBounds = k.world; havePitch = true; }
                else pitchBounds.Encapsulate(k.world);
            }
            if (!havePitch)
            {
                // Nothing named itself: the tallest part is the wall.
                var tallest = kept[0];
                foreach (var k in kept) if (k.world.size.y > tallest.world.size.y) tallest = k;
                pitchBounds = tallest.world;
            }

            // ── Normalise: base to y = 0, the defining part's long horizontal
            //    axis to the size the sim uses, and (for a run) turned to +Z ──
            bool alongX = pitchBounds.size.x > pitchBounds.size.z;
            // An explicit "Along" marker (an empty child) says which way the
            // module runs, whatever its proportions: the stone module is 4 m
            // deep and 3 m long, so "the longer side" picks the wrong axis.
            // Its local +Z points along the wall. (CastleArtAuthor adds it.)
            foreach (var t in prefab.GetComponentsInChildren<Transform>(true))
            {
                if (t.name != "Along") continue;
                var d = rootInv.MultiplyVector(t.forward);
                alongX = Mathf.Abs(d.x) > Mathf.Abs(d.z);
                break;
            }
            // The CURTAIN's ROOF sets the repeat (2026-12-08): the roofs must
            // meet from one copy to the next, and the walls under them may
            // run longer (the end faces that show when a neighbour is
            // breached). IsPitchPart does not name roofs, so they are
            // measured here, along the axis chosen above.
            // Only the curtain is fitted this way (explicitScale null): every
            // other piece is drawn at the curtain's scale.
            if (explicitScale == null)
            {
                bool haveRoof = false;
                Bounds roof = default;
                foreach (var k in kept)
                {
                    var rend = k.f.GetComponent<MeshRenderer>();
                    bool isRoof = k.f.gameObject.name.IndexOf("roof", System.StringComparison.OrdinalIgnoreCase) >= 0;
                    if (!isRoof && rend != null)
                        foreach (var m in rend.sharedMaterials)
                            if (m != null && IsRoofMaterial(m.name)) { isRoof = true; break; }
                    if (!isRoof) continue;
                    if (!haveRoof) { roof = k.world; haveRoof = true; }
                    else roof.Encapsulate(k.world);
                }
                if (haveRoof && (alongX ? roof.size.x : roof.size.z) > 1e-4f)
                {
                    var c = pitchBounds.center; var sz = pitchBounds.size;
                    if (alongX) { c.x = roof.center.x; sz.x = roof.size.x; }
                    else        { c.z = roof.center.z; sz.z = roof.size.z; }
                    pitchBounds = new Bounds(c, sz);
                }
            }

            float rawLength = alongX ? pitchBounds.size.x : pitchBounds.size.z;
            if (rawLength <= 1e-4f) return null;

            float scale = explicitScale ?? (fitLength / rawLength);

            // GROUND: an "origin" child marks it (2026-12-08) — footings
            // authored below it are buried, not lifted out of the ground.
            // Without one, the lowest point of the model is the ground.
            float groundY = total.min.y;
            foreach (var t in prefab.GetComponentsInChildren<Transform>(true))
            {
                if (!string.Equals(t.name, "origin", System.StringComparison.OrdinalIgnoreCase)) continue;
                groundY = rootInv.MultiplyPoint3x4(t.position).y;
                break;
            }

            // ALONG the wall: centred on the DEFINING part, so copies line up
            // on the timbers and the overlap hangs off both ends evenly.
            // ACROSS the wall: centred on the WHOLE module. The defining part
            // is one face of a stone wall ("Curtain" sits on its -Z face), and
            // centring on it drew the whole 4 m wall 2 m to one side of its
            // line — every run missed its hub centre (2026-10-02).
            // A free-standing piece (a hub, orientAlongZ false) has no run to
            // line up with: it is centred on its pivot, which the authored
            // round towers put at the drum's centre — its tallest part is one
            // quarter of the drum and sat ~1.6 m off.
            var centre = pitchBounds.center;
            // A free-standing piece is centred on its FOOTPRINT (2026-12-08):
            // the parts standing at ground level, so a body authored off its
            // pivot (the level 2 hub sat 0.15 m off) still lands on the
            // footprint, and a roof or flag that reaches out does not pull it.
            if (!orientAlongZ)
            {
                float band = 1f / Mathf.Max(explicitScale ?? (fitLength / rawLength), 1e-4f);
                bool haveFoot = false; Bounds foot = default;
                foreach (var k in kept)
                {
                    if (k.world.max.y < groundY + 0.05f || k.world.min.y > groundY + band) continue;
                    if (!haveFoot) { foot = k.world; haveFoot = true; } else foot.Encapsulate(k.world);
                }
                centre = haveFoot ? new Vector3(foot.center.x, 0f, foot.center.z) : Vector3.zero;
            }
            else if (alongX) centre.z = total.center.z;
            else centre.x = total.center.x;
            var toOrigin = Matrix4x4.Translate(new Vector3(-centre.x, -groundY, -centre.z));
            var turn = (orientAlongZ && alongX)
                ? Matrix4x4.Rotate(Quaternion.Euler(0f, 90f, 0f)) : Matrix4x4.identity;
            var fit = Matrix4x4.Scale(Vector3.one * scale);
            var normalise = fit * turn * toOrigin;

            var art = new WallModuleArt
            {
                Length = rawLength * scale,
                Height = (total.max.y - groundY) * scale,   // above ground only
                Scale = scale,
                Prefab = prefab,
                Normalise = normalise,
            };
            // The body's length at ground level (BodyHalfLength): measured on
            // the VERTICES standing in the first metre — a part's bounding box
            // also counts a sloped footing's buried end and opened the gate's
            // curtain 0.7 m too wide each side. A model whose big faces have
            // no vertex in that band falls back to the parts that cross it.
            if (orientAlongZ)
            {
                bool haveVert = false, haveBody = false;
                float vertHalf = 0f, bodyHalf = 0f, allHalf = 0f;
                foreach (var k in kept)
                {
                    var m = normalise * k.local;
                    var b = TransformBounds(m, k.f.sharedMesh.bounds);
                    float h = Mathf.Max(Mathf.Abs(b.min.z), Mathf.Abs(b.max.z));
                    allHalf = Mathf.Max(allHalf, h);
                    if (b.max.y < 0.05f || b.min.y > 1f) continue;
                    bodyHalf = Mathf.Max(bodyHalf, h); haveBody = true;
                    if (!k.f.sharedMesh.isReadable) continue;
                    k.f.sharedMesh.GetVertices(_bodyVerts);
                    foreach (var v in _bodyVerts)
                    {
                        var p = m.MultiplyPoint3x4(v);
                        if (p.y < 0.05f || p.y > 1f) continue;
                        vertHalf = Mathf.Max(vertHalf, Mathf.Abs(p.z)); haveVert = true;
                    }
                }
                art.BodyHalfLength = haveVert ? vertHalf : haveBody ? bodyHalf : allHalf;
            }
            foreach (var k in kept)
            {
                var rend = k.f.GetComponent<MeshRenderer>();
                var mats = rend != null ? rend.sharedMaterials : null;
                var mesh = k.f.sharedMesh;
                if (!mesh.isReadable)
                {
                    // Combining reads vertices: an unreadable mesh cannot be
                    // baked, and half a wall is worse than the procedural one.
                    Debug.LogWarning($"[WallModuleArt] '{mesh.name}' is not Read/Write enabled — " +
                                     "wall art ignored, falling back to the procedural wall. " +
                                     "WallArtReadablePostprocessor sets this for every model a wall " +
                                     "piece uses, so seeing this means it has not swept since: run " +
                                     "Waning Border > Art > Make Wall Art Bakeable.");
                    return null;
                }
                var local = normalise * k.local;
                for (int sm = 0; sm < mesh.subMeshCount; sm++)
                {
                    Material mat = mats != null && sm < mats.Length ? mats[sm] : null;
                    if (mat == null) mat = ProceduralMaterialHelper.BaseLit;
                    int slot = art.Materials.IndexOf(mat);
                    if (slot < 0)
                    {
                        slot = art.Materials.Count;
                        art.Materials.Add(mat);
                        if (IsOwnershipPart(k.f.name, mat.name, BaseColorOf(mat)))
                            art.OwnershipSlots.Add(slot);
                    }
                    art.Pieces.Add(new Piece(mesh, sm, slot, local));
                }
            }
            return art;
        }

        /// <summary>A painted piece is made to the sim's own sizes, on its
        /// own ground: there is nothing to measure. A gate's front looks out
        /// to the wall's right as the sections' fronts do (PaintedBend), and
        /// the view it stands under is turned half round
        /// (PresentationSpawnSystem.VisualRotation).</summary>
        static WallModuleArt OfPainted(GameObject prefab, PaintedBuilding painted, bool along)
        {
            if (painted.model == null || painted.model.body == null || painted.body == null) return null;
            float half = painted.model.body.bounds.extents.x - PaintedBuildingMesh.Room;
            var art = new WallModuleArt
            {
                Length = half * 2f, BodyHalfLength = half, Height = painted.model.height, Scale = 1f,
                Prefab = prefab, Painted = painted,
                Normalise = along ? Matrix4x4.Rotate(Quaternion.Euler(0f, -90f, 0f)) : Matrix4x4.identity,
            };
            art.Materials.Add(painted.body.sharedMaterial);
            art.Pieces.Add(new Piece(painted.model.body, 0, 0, art.Normalise));
            return art;
        }

        /// <summary>
        /// Is this part the module's OWNERSHIP marker — the piece that takes
        /// the player's colour?
        ///
        /// Two ways to say so, and the art only has to use one. By NAME, the
        /// project-wide rule every other building already follows: a part
        /// whose name carries "stripe", "faction", "team", "owner" or
        /// "player" (BuildingFactionColorMarker). Or by COLOUR: a material
        /// authored in the placeholder faction blue, which is how
        /// Wall_segment.fbx marks its posts. Colour is matched in HSV so a
        /// re-export at a different brightness still reads.
        /// </summary>
        public static bool IsOwnershipPart(string nodeName, string materialName, Color color)
        {
            // ROOFS keep their own colour (2026-12-08, supersedes the
            // 2026-10-02 "roofing takes the player's colour"): the player's
            // colour on a wall is its FLAGS (WallFlagDecorator). Checked first,
            // so a roof material named "*_Player" is not tinted either.
            if (IsRoofMaterial(materialName)) return false;
            if (NameSaysOwnership(nodeName) || NameSaysOwnership(materialName)) return true;

            // Faction blue, saturated. Not "anything bluish": a grey-blue
            // slate roof must not become the player's colour.
            Color.RGBToHSV(color, out float h, out float sv, out float v);
            var blue = FactionColors.ColorPool[0];
            Color.RGBToHSV(blue, out float bh, out _, out _);
            float dh = Mathf.Abs(Mathf.DeltaAngle(h * 360f, bh * 360f));
            return dh <= 22f && sv >= 0.55f && v >= 0.35f;
        }

        /// <summary>A roof's material — the castle kit's slate
        /// (Castle_Roof_01) or any material named for a roof.</summary>
        public static bool IsRoofMaterial(string materialName)
            => !string.IsNullOrEmpty(materialName)
               && materialName.IndexOf("roof", System.StringComparison.OrdinalIgnoreCase) >= 0;

        static bool NameSaysOwnership(string n)
        {
            if (string.IsNullOrEmpty(n)) return false;
            n = n.ToLowerInvariant();
            return n.Contains("stripe") || n.Contains("faction") || n.Contains("team")
                || n.Contains("owner") || n.Contains("player");
        }

        /// <summary>The material's authored base colour, whatever the shader
        /// calls it. "There is a colour node for this in the shader" — this is
        /// where we read it.</summary>
        public static Color BaseColorOf(Material m)
        {
            if (m == null) return Color.white;
            if (m.HasProperty("_BaseColor")) return m.GetColor("_BaseColor");
            if (m.HasProperty("_Color")) return m.GetColor("_Color");
            if (m.HasProperty("_MainColor")) return m.GetColor("_MainColor");
            if (m.HasProperty("_TintColor")) return m.GetColor("_TintColor");
            return Color.white;
        }

        static readonly MaterialPropertyBlock _tintBlock = new MaterialPropertyBlock();

        /// <summary>
        /// Tint every ownership part under <paramref name="root"/> with the
        /// owner's colour — the instantiated and procedural twin of the
        /// per-sub-mesh tint the baked curtain uses.
        ///
        /// Through a MaterialPropertyBlock, NEVER `renderer.materials`. That
        /// property clones a material per renderer, and a finished perimeter
        /// is hundreds of wall pieces: it is the exact batching collapse the
        /// wall's procedural builders were cleaned up to stop causing, which
        /// is why BuildingFactionColorMarker (which does use it) is not the
        /// tool for wall art.
        /// </summary>
        public static void ApplyOwnerColor(GameObject root, Color owner)
        {
            if (root == null) return;
            foreach (var rend in root.GetComponentsInChildren<Renderer>(true))
            {
                if (rend == null) continue;
                if (rend is ParticleSystemRenderer || rend is TrailRenderer || rend is LineRenderer) continue;
                var mats = rend.sharedMaterials;
                // A painted piece knows itself where its owner's colour goes.
                if (mats != null && mats.Length > 0 && PaintedBuildingArt.IsPainted(mats[0]))
                {
                    PaintedBuildingArt.SetOwner(rend, owner);
                    continue;
                }
                if (mats == null || mats.Length <= 1)
                {
                    var mat = rend.sharedMaterial;
                    if (!IsOwnershipPart(rend.gameObject.name, mat != null ? mat.name : null,
                                         BaseColorOf(mat))) continue;

                    // Read first: the procedural pieces already carry a block with
                    // their colour, metallic and smoothness in it.
                    rend.GetPropertyBlock(_tintBlock);
                    SetOwnerTint(_tintBlock, mat, owner);
                    rend.SetPropertyBlock(_tintBlock);
                    continue;
                }

                // Several materials (a kit hoarding: timber, stone, slate):
                // tint each ownership / roof SLOT on its own, so the timber
                // under a roof keeps its colour.
                bool nodeOwns = NameSaysOwnership(rend.gameObject.name);
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (!nodeOwns && !IsOwnershipPart(null, m != null ? m.name : null, BaseColorOf(m)))
                        continue;
                    rend.GetPropertyBlock(_tintBlock, i);
                    SetOwnerTint(_tintBlock, m, owner);
                    rend.SetPropertyBlock(_tintBlock, i);
                }
            }
        }

        // Synty's Foliage graph (the wind-driven banners) multiplies its
        // texture by these instead of _BaseColor.
        static readonly string[] FoliageColors =
            { "_Trunk_Base_Color", "_Trunk_Noise_Color", "_Leaf_Base_Color", "_Leaf_Noise_Color", "_Leaf_Noise_Large_Color" };

        /// <summary>
        /// Put the owner's colour for one ownership material into a property
        /// block — shared by the instantiated pieces (ApplyOwnerColor) and the
        /// baked curtain (WallCurveVisual). A "*_Player" material (the white
        /// banner cloth, Banner_Samurai_Player) wears the vivid player tint the
        /// same banner wears on every other building
        /// (BuildingFactionColorMarker.PlayerTint); posts and stripes take the
        /// swatch itself.
        /// </summary>
        public static void SetOwnerTint(MaterialPropertyBlock block, Material mat, Color owner)
        {
            // A PALETTE part (the level 3 lacquer beam): its red swatches take
            // the player's colour, every other swatch (the gold boss) stays.
            if (mat != null && mat.name.IndexOf(PlayerPaletteTag, System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                var pal = PlayerPalette(mat, owner);
                if (pal != null) block.SetTexture(PaletteProp, pal);
                return;
            }
            bool playerMat = mat != null
                && mat.name.IndexOf("_Player", System.StringComparison.OrdinalIgnoreCase) >= 0;
            var tint = playerMat ? BuildingFactionColorMarker.PlayerTint(owner) : owner;
            block.SetColor("_BaseColor", tint);
            block.SetColor("_Color", tint);
            if (mat != null)
            {
                if (mat.HasProperty("_StripeColor")) block.SetColor("_StripeColor", owner);
                foreach (var p in FoliageColors) if (mat.HasProperty(p)) block.SetColor(p, tint);
            }
        }

        // ── Player palettes ──
        // A material named "*_PlayerPalette" (Al_Lacquer_PlayerPalette, on the
        // level 3 wall's horizontal beams — WallBeamPlayerColour) samples a
        // small swatch palette. Its RED swatches are repainted in the owner's
        // colour, once per owner colour, and handed to the renderer through
        // its property block: one shared material still serves every faction.
        public const string PlayerPaletteTag = "_PlayerPalette";
        const string PaletteProp = "_Albedo_Map";   // Synty Generic_Basic's albedo
        static readonly Dictionary<(Texture, Color), Texture2D> _palettes = new Dictionary<(Texture, Color), Texture2D>();

        static Texture2D PlayerPalette(Material mat, Color owner)
        {
            if (!mat.HasProperty(PaletteProp)) return null;
            var src = mat.GetTexture(PaletteProp);
            if (src == null) return null;
            if (_palettes.TryGetValue((src, owner), out var cached) && cached != null) return cached;

            // Read through a render target: the palette need not be readable.
            var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32,
                                                RenderTextureReadWrite.sRGB);
            var prev = RenderTexture.active;
            Graphics.Blit(src, rt);
            RenderTexture.active = rt;
            var tex = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false)
            { name = src.name + "_Owner", filterMode = src.filterMode, wrapMode = TextureWrapMode.Clamp };
            tex.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);

            var tint = BuildingFactionColorMarker.PlayerTint(owner);
            Color.RGBToHSV(tint, out float th, out float ts, out float tv);
            var px = tex.GetPixels32();
            for (int i = 0; i < px.Length; i++)
            {
                Color c = px[i];
                Color.RGBToHSV(c, out float h, out float s, out float v);
                // Lacquer red (163,23,15) and its shade (102,13,10): red hue,
                // strongly saturated. Gold (219,158,41) is orange and keeps.
                bool red = (h < 0.03f || h > 0.97f) && s > 0.7f;
                if (!red) continue;
                var n = Color.HSVToRGB(th, ts, Mathf.Clamp01(tv * v / 0.64f));
                n.a = c.a;
                px[i] = n;
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            _palettes[(src, owner)] = tex;
            return tex;
        }

        static Bounds TransformBounds(Matrix4x4 m, Bounds b)
        {
            var c = m.MultiplyPoint3x4(b.center);
            var e = b.extents;
            var x = m.MultiplyVector(new Vector3(e.x, 0f, 0f));
            var y = m.MultiplyVector(new Vector3(0f, e.y, 0f));
            var z = m.MultiplyVector(new Vector3(0f, 0f, e.z));
            var ext = new Vector3(
                Mathf.Abs(x.x) + Mathf.Abs(y.x) + Mathf.Abs(z.x),
                Mathf.Abs(x.y) + Mathf.Abs(y.y) + Mathf.Abs(z.y),
                Mathf.Abs(x.z) + Mathf.Abs(y.z) + Mathf.Abs(z.z));
            return new Bounds(c, ext * 2f);
        }
    }
}
