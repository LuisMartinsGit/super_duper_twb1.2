// BuildingRiseData.cs
// Stores per-piece original local positions for sequential construction rise.
// Piece ORDER: when the model's parts are labeled 1..N (a number at the START
// of the transform name — "1", "03_roof", "2_Walls"; a labeled GROUP passes
// its number down to its meshes), parts rise in ascending numerical order and
// parts SHARING a number rise TOGETHER in one shared slot (one construction
// step). Pieces without a label (any helper parented onto the visual before
// this snapshot — the game itself adds no banner or flag, 2026-07-15) form a
// final step after the numbered ones — they must NOT disable numeric mode.
// Only when NO piece has a label does the visual use the legacy order:
// per-piece slots by ascending world Y (lowest first, top last).
//
// LEADING digits only (2026-10-30). The label used to be the first digit run
// ANYWHERE in the name, so a prefab assembled by hand from Synty pieces
// ("SM_Bld_Castle_Roof_S_Half_01", "SM_Bld_Castle_Wall_04 (3)") rose in the
// order of the kit's catalogue numbers — roofs before walls. A kit piece's
// trailing number is its catalogue index, never a construction step; the
// step is the `N_Name` group the authors put pieces under.

using System.Collections.Generic;
using UnityEngine;

namespace TheWaningBorder.Rendering
{
    public class BuildingRiseData : MonoBehaviour
    {
        private Transform[] _pieces;
        // FULL local rest position, not just Y. The sink direction is derived
        // from world up per piece (see ApplyRise), so the offset can land on
        // any local axis and the restore has to put all three back.
        private Vector3[] _restLocal;
        private float[] _slotStart;       // when this piece begins its rise (in [0..1])
        private float _slotWidth;         // duration of each piece's slot
        private bool _initialized;
        private bool _underConstructionLastFrame;
        // A prefab whose groups are named "N [effect] - ..." plays its own
        // construction sequence (BuildingConstructionSequence); this
        // component then only forwards to it.
        private BuildingConstructionSequence _sequence;
        // A painted building (Art_Direction.md § 6.8) goes up in its own way:
        // this component only tells it how far the work is.
        private PaintedBuilding _painted;

        /// <summary>
        /// True when the snapshot found at least one movable piece. False for
        /// visuals whose only renderer sits on the ROOT (e.g. single-mesh FBX
        /// prefabs — CollectPieces only walks children, and the root can't be
        /// piece-animated because SyncTransforms owns its position). Callers
        /// must fall back to the rigid root sink in that case; calling
        /// ApplyRise would silently do nothing and the building would start
        /// fully above ground.
        /// </summary>
        public bool HasPieces => _painted != null || _sequence != null
            || (_initialized && _pieces != null && _pieces.Length > 0);

        /// <summary>
        /// Forward the rise to an authored sequence that lives BELOW this
        /// root — a wall hub's art is one child of the hub's root, and its
        /// "N [effect]" groups are that child's children (2026-12-08). False
        /// (nothing changed) when the art has no authored groups.
        /// </summary>
        public bool UseSequence(BuildingConstructionSequence sequence)
        {
            if (sequence == null) return false;
            sequence.Build();
            if (!sequence.HasSteps) return false;
            _initialized = true;
            _sequence = sequence;
            _pieces = new Transform[0];
            return true;
        }

        public void Init()
        {
            if (_initialized) return;
            _initialized = true;

            _painted = GetComponentInChildren<PaintedBuilding>(true);     // below the root of a wall's hub
            if (_painted != null)
            {
                _pieces = new Transform[0];
                return;
            }

            if (BuildingConstructionSequence.IsAuthoredOn(transform))
            {
                var sequence = GetComponent<BuildingConstructionSequence>()
                            ?? gameObject.AddComponent<BuildingConstructionSequence>();
                sequence.Build();
                if (sequence.HasSteps)
                {
                    _sequence = sequence;
                    _pieces = new Transform[0];
                    return;
                }
            }

            var collected = new List<Transform>();
            var labels = new List<int>();
            for (int i = 0; i < transform.childCount; i++)
                CollectPieces(transform.GetChild(i), collected, labels, NoLabel);

            int n = collected.Count;
            _pieces = new Transform[n];
            _restLocal = new Vector3[n];
            _slotStart = new float[n];
            if (n == 0) return;

            var worldYs = new float[n];
            bool anyLabeled = false;
            for (int i = 0; i < n; i++)
            {
                _pieces[i] = collected[i];
                _restLocal[i] = collected[i].localPosition;
                worldYs[i] = collected[i].position.y;
                if (labels[i] != NoLabel) anyLabeled = true;
            }

            if (anyLabeled)
            {
                // NUMERIC MODE. One slot per DISTINCT label, ascending — so
                // parts sharing a number rise simultaneously as one step.
                // Unlabeled pieces (any helper parented onto the visual)
                // become the final step
                // instead of knocking the whole model out of numeric mode.
                for (int i = 0; i < n; i++)
                {
                    if (labels[i] == NoLabel) labels[i] = int.MaxValue;
                }

                var distinct = new List<int>();
                for (int i = 0; i < n; i++)
                {
                    if (!distinct.Contains(labels[i])) distinct.Add(labels[i]);
                }
                distinct.Sort();

                _slotWidth = 1f / distinct.Count;
                for (int i = 0; i < n; i++)
                    _slotStart[i] = distinct.IndexOf(labels[i]) * _slotWidth;
                return;
            }

            // LEGACY MODE (no numbers anywhere): rank pieces by ascending
            // world Y so the lowest physical piece rises first and the
            // highest finishes last, each in its own slot of width 1/n.
            var rankByPiece = new int[n];
            var indices = new int[n];
            for (int i = 0; i < n; i++) indices[i] = i;
            System.Array.Sort(indices, (a, b) => worldYs[a].CompareTo(worldYs[b]));
            for (int rank = 0; rank < n; rank++)
                rankByPiece[indices[rank]] = rank;

            _slotWidth = 1f / n;
            for (int i = 0; i < n; i++)
                _slotStart[i] = rankByPiece[i] * _slotWidth;
        }

        private const int NoLabel = int.MinValue;

        // Renderer-bearing transforms are pieces; pure grouping transforms
        // (no Renderer, has children) recurse so FBX-wrapped prefabs animate
        // per-mesh instead of as one rigid block. A grouping transform's
        // numeric label is inherited by every piece beneath it (nearest
        // labeled ancestor wins, the piece's own name wins over both).
        private static void CollectPieces(Transform t, List<Transform> output,
            List<int> labels, int inheritedLabel)
        {
            // Inactive branches are not part of the visible model — the
            // multi-variant prefabs keep their culture Lv1-Lv3 models
            // deactivated behind Lv0 during construction, and those must
            // never join the rise (or flash visible).
            if (!t.gameObject.activeSelf) return;

            int label = TryExtractLabel(t.name, out int value) ? value : inheritedLabel;

            bool hasOwnRenderer = t.GetComponent<Renderer>() != null;
            if (hasOwnRenderer || t.childCount == 0)
            {
                output.Add(t);
                labels.Add(label);
                return;
            }
            for (int i = 0; i < t.childCount; i++)
                CollectPieces(t.GetChild(i), output, labels, label);
        }

        /// <summary>The run of digits the name STARTS with ("12" -> 12,
        /// "03_roof" -> 3). False when the name does not begin with a digit
        /// ("Part_12", "SM_Bld_Castle_Wall_04" — a kit piece's catalogue
        /// number is not a construction step).</summary>
        private static bool TryExtractLabel(string name, out int value)
        {
            value = 0;
            if (string.IsNullOrEmpty(name) || !char.IsDigit(name[0])) return false;

            int i = 0;
            long parsed = 0;
            while (i < name.Length && char.IsDigit(name[i]))
            {
                parsed = parsed * 10 + (name[i] - '0');
                if (parsed > int.MaxValue) { parsed = int.MaxValue; break; }
                i++;
            }
            value = (int)parsed;
            return true;
        }

        /// <summary>
        /// The LOCAL offset that sinks a piece by <paramref name="sinkDepth"/>
        /// world units straight down.
        /// <para>
        /// Uses InverseTransformVector (rotation AND scale), not
        /// InverseTransformDirection (rotation only). Imported FBX hierarchies
        /// carry a unit-conversion scale — measured at 100x on the Blender
        /// building exports — so treating a world-space sink depth as a local
        /// offset buried the pieces a hundred times too deep and they streaked
        /// in from off-screen. Hand-authored prefabs sit at scale 1, where this
        /// is identical to the old maths.
        /// </para>
        /// </summary>
        private static Vector3 LocalSink(Transform piece, float sinkDepth)
        {
            Vector3 world = Vector3.down * sinkDepth;
            var parent = piece.parent;
            return parent == null ? world : parent.InverseTransformVector(world);
        }

        /// <summary>Position each piece based on overall construction progress (0..1). One piece rises at a time.</summary>
        public void ApplyRise(float ratio, float sinkDepth)
        {
            if (_painted != null)
            {
                _painted.Work(ratio);
                _underConstructionLastFrame = true;
                return;
            }
            if (_sequence != null)
            {
                _sequence.Apply(ratio);
                _underConstructionLastFrame = true;
                return;
            }
            if (!_initialized || _pieces == null || _slotWidth <= 0f) return;

            for (int i = 0; i < _pieces.Length; i++)
            {
                var c = _pieces[i];
                if (c == null) continue;

                float pieceProgress = Mathf.Clamp01((ratio - _slotStart[i]) / _slotWidth);
                float eased = 1f - (1f - pieceProgress) * (1f - pieceProgress);

                // Sink along WORLD down, expressed in the piece's parent space
                // — not along local -Y. Models exported from Blender carry the
                // Z-up -> Y-up conversion as a -90 deg X rotation on the root
                // node, so under that root a local +Y offset points along world
                // -Z: the pieces slid in horizontally instead of rising out of
                // the ground. Identical to the old maths whenever the parent is
                // unrotated, so hand-authored prefabs are unaffected.
                c.localPosition = _restLocal[i] + LocalSink(c, sinkDepth) * (1f - eased);
            }
            _underConstructionLastFrame = true;
        }

        /// <summary>
        /// Snap pieces back to rest the first frame after construction ends.
        /// Returns true exactly on that transition frame (so callers can fire
        /// a one-shot completion effect), false otherwise.
        /// </summary>
        public bool NotifyConstructionComplete()
        {
            if (!_underConstructionLastFrame) return false;
            _underConstructionLastFrame = false;
            if (_painted != null) { _painted.Done(); return true; }
            if (_sequence != null) { _sequence.Complete(); return true; }
            if (!_initialized || _pieces == null) return true;
            for (int i = 0; i < _pieces.Length; i++)
            {
                if (_pieces[i] == null) continue;
                _pieces[i].localPosition = _restLocal[i];
            }
            return true;
        }
    }
}
