// CaravanVisualSystem.cs
// The cargo on a Runai wagon (docs/Design/Age_1_Runai.md §3.2): sacks for
// supplies, bars for iron, crystals for veilstone, in up to three heaps along
// the bed. They grow while the wagon is loaded and are more the more the trip is
// worth, so a rich caravan is known from afar by its owner and by whoever hunts it.
//
// The art is a stand-in (developer, 2026-12-30: "ignore the buildings and units
// for now"): the sacks are those of the wagon's prefab, whose place is that of the
// middle heap; bars and crystals are one small mesh a heap, made here once for
// every height and shared by all wagons. The heaps hang on the wagon's view, so
// they drive, turn and disappear under fog with it. Presentation only.

using System.Collections.Generic;
using TheWaningBorder.Runai;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace TheWaningBorder.Rendering
{
    public class CaravanVisualSystem : MonoBehaviour
    {
        /// <summary>The prefab's sacks: the cargo of supplies, and where the middle heap lies.</summary>
        private const string SacksChild = "SM_Prop_Sack_Stack_01";
        /// <summary>Things in the highest heap, heaps on a full wagon and the metres from one
        /// to the next: how much room there is on the bed, not balance.</summary>
        private const int MostItems = 18, Heaps = 3;
        private const float HeapStep = 1.06f;
        /// <summary>Seconds between two looks at a wagon's load.</summary>
        private const float LookEvery = 0.2f;

        private sealed class Heap
        {
            public Transform Sacks;
            public MeshFilter Pile;
            public MeshRenderer PileFace;
            public CaravanGood Dressed;          // the resource the pile's material is made for
        }

        private sealed class Cargo
        {
            public GameObject View;              // the view it hangs on; a new view gets new heaps
            public readonly Heap[] Of = new Heap[Heaps];
            public Vector3 SacksScale;
            public CaravanGood Good;
            public int Items = -1;
            public float LookAt;
            public int Seen;
        }

        private readonly Dictionary<Entity, Cargo> _cargo = new();
        private readonly List<Entity> _gone = new();
        private int _pass;

        private static readonly ComponentType[] QT_Caravans =
            { ComponentType.ReadOnly<RunaiCaravan>(), ComponentType.ReadOnly<Health>() };
        private TheWaningBorder.Core.CachedEntityQuery _caravans;

        private static readonly Mesh[] _bars = new Mesh[MostItems + 1], _crystals = new Mesh[MostItems + 1];

        private void Update()
        {
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            var views = EntityViewManager.Instance;
            if (world == null || !world.IsCreated || views == null) return;
            var em = world.EntityManager;
            var q = _caravans.Get(em, QT_Caravans);
            if (_cargo.Count == 0 && q.IsEmptyIgnoreFilter) return;

            _pass++;
            using (var ents = q.ToEntityArray(Allocator.Temp))
                for (int i = 0; i < ents.Length; i++)
                {
                    if (!views.TryGetView(ents[i], out var view) || view == null) continue;
                    if (!_cargo.TryGetValue(ents[i], out var c) || c.View != view)
                        _cargo[ents[i]] = c = Make(view, i);
                    c.Seen = _pass;
                    // Under fog the whole view is off, and what hangs on it with it.
                    if (Time.time < c.LookAt || !view.activeInHierarchy) continue;
                    c.LookAt = Time.time + LookEvery;
                    if (RunaiFleet.TryDescribe(em, ents[i], out var card)) Show(c, card);
                }

            _gone.Clear();
            foreach (var kv in _cargo) if (kv.Value.Seen != _pass) _gone.Add(kv.Key);
            foreach (var e in _gone) _cargo.Remove(e);        // the heaps went with the view
        }

        private static Cargo Make(GameObject view, int i)
        {
            var c = new Cargo { View = view, LookAt = Time.time + LookEvery * (i % 5) / 5f };
            Transform sacks = null;
            foreach (var t in view.GetComponentsInChildren<Transform>(true))
                if (t.name == SacksChild) { sacks = t; break; }
            c.SacksScale = sacks != null ? sacks.localScale : Vector3.one;
            Vector3 middle = sacks != null ? view.transform.InverseTransformPoint(sacks.position) : new Vector3(0f, 1f, 0f);
            for (int h = 0; h < Heaps; h++)
            {
                // The middle of the bed is loaded first, then what lies before and behind it.
                var at = middle + Vector3.forward * (h == 0 ? 0f : h == 1 ? HeapStep : -HeapStep);
                var heap = c.Of[h] = new Heap();
                // A view that is worn again (the pool) still has the heaps of the last wagon.
                string name = "Cargo" + h;
                var old = view.transform.Find(name);
                var pile = old != null ? old.gameObject : new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                pile.transform.SetParent(view.transform, false);
                pile.transform.localPosition = at;
                pile.layer = view.layer;
                heap.Pile = pile.GetComponent<MeshFilter>();
                heap.PileFace = pile.GetComponent<MeshRenderer>();
                heap.PileFace.enabled = false;
                if (sacks == null) continue;
                if (h == 0) heap.Sacks = sacks;
                else
                {
                    var more = view.transform.Find("Sacks" + h);
                    heap.Sacks = more != null ? more : Object.Instantiate(sacks.gameObject, view.transform).transform;
                    heap.Sacks.name = "Sacks" + h;
                    heap.Sacks.localPosition = at;
                    heap.Sacks.localRotation = sacks.localRotation * Quaternion.Euler(0f, 97f * h, 0f);
                }
                heap.Sacks.gameObject.SetActive(false);
            }
            return c;
        }

        private static void Show(Cargo c, in RunaiFleet.Card card)
        {
            // The root keeps a poor load visible and a rich one on the wagon.
            float worth = card.Pays <= 0 ? 0f : Mathf.Sqrt(Mathf.Clamp01(card.Pays / Mathf.Max(1f, RunaiFleet.BestTrip)));
            const int most = MostItems * Heaps;
            int items = worth <= 0f ? 0 : Mathf.Clamp(Mathf.CeilToInt(most * worth * (card.Loading ? card.Loaded : 1f)), 0, most);
            if (items == c.Items && card.Good == c.Good) return;
            c.Items = items;
            c.Good = card.Good;
            for (int h = 0; h < Heaps; h++) Show(c.Of[h], c.SacksScale, card.Good, Mathf.Clamp(items - h * MostItems, 0, MostItems));
        }

        private static void Show(Heap heap, Vector3 sacksScale, CaravanGood good, int items)
        {
            bool sacks = good == CaravanGood.Supplies && heap.Sacks != null;
            if (heap.Sacks != null)
            {
                heap.Sacks.gameObject.SetActive(sacks && items > 0);
                heap.Sacks.localScale = sacksScale * Mathf.Lerp(0.6f, 1f, items / (float)MostItems);
            }
            heap.PileFace.enabled = !sacks && items > 0;
            if (sacks || items == 0) return;
            bool iron = good == CaravanGood.Iron;
            heap.Pile.sharedMesh = iron ? Bars(items) : Crystals(items);
            if (heap.Dressed == good) return;
            heap.Dressed = good;
            if (iron) ProceduralMaterialHelper.SetProperties(heap.PileFace, new Color(0.50f, 0.54f, 0.60f), 0.3f, 0.3f);
            else ProceduralMaterialHelper.SetEmissiveWithProperties(heap.PileFace, new Color(0.25f, 0.62f, 0.70f), EmissiveLadder.Veilstone, 0.22f, 0f, 0.3f);
        }

        // ── the two piles ──────────────────────────────────────────────

        /// <summary>Ingots, four a layer, each layer laid across the one below.</summary>
        private static Mesh Bars(int n)
        {
            if (_bars[n] != null) return _bars[n];
            var v = new List<Vector3>(); var t = new List<int>();
            const float length = 1.05f, width = 0.22f, height = 0.15f, step = 0.27f;
            for (int i = 0; i < n; i++)
            {
                int layer = i / 4, k = i % 4;
                var turn = Quaternion.Euler(0f, layer % 2 * 90f + (i * 37 % 7 - 3) * 1.3f, 0f);
                var at = turn * new Vector3((k - 1.5f) * step, 0f, (i * 53 % 5 - 2) * 0.015f) + Vector3.up * (layer * height);
                // Narrower at the top, as they come out of the mould.
                var c = new Vector3[8];
                for (int s = 0; s < 8; s++)
                {
                    bool top = s >= 4;
                    float x = (s % 4 == 1 || s % 4 == 2 ? 1f : -1f) * width * 0.5f * (top ? 0.72f : 1f);
                    float z = (s % 4 >= 2 ? 1f : -1f) * length * 0.5f * (top ? 0.92f : 1f);
                    c[s] = at + turn * new Vector3(x, top ? height * 0.94f : 0f, z);
                }
                Quad(v, t, c[4], c[7], c[6], c[5]);
                Quad(v, t, c[0], c[4], c[5], c[1]);
                Quad(v, t, c[1], c[5], c[6], c[2]);
                Quad(v, t, c[2], c[6], c[7], c[3]);
                Quad(v, t, c[3], c[7], c[4], c[0]);
            }
            return _bars[n] = Finish("CaravanBars" + n, v, t);
        }

        /// <summary>Crystals set in a heap, the tallest in the middle.</summary>
        private static Mesh Crystals(int n)
        {
            if (_crystals[n] != null) return _crystals[n];
            var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i < n; i++)
            {
                float a = i * 2.39996f, far = Mathf.Sqrt(i / (float)MostItems) * 0.56f;
                float high = Mathf.Lerp(0.98f, 0.42f, far / 0.56f) * (0.86f + i * 29 % 7 * 0.045f);
                float r = Mathf.Lerp(0.16f, 0.10f, far / 0.56f);
                var foot = new Vector3(Mathf.Cos(a) * far, -0.05f, Mathf.Sin(a) * far);
                var lean = Quaternion.Euler(Mathf.Sin(a) * far * 62f, i * 47f, -Mathf.Cos(a) * far * 62f);
                Vector3 P(int s, float y, float k) => foot + lean * new Vector3(Mathf.Cos(s * Mathf.PI / 3f) * r * k, y, Mathf.Sin(s * Mathf.PI / 3f) * r * k);
                var tip = foot + lean * new Vector3(r * 0.18f, high, 0f);
                for (int s = 0; s < 6; s++)
                {
                    Quad(v, t, P(s, 0f, 0.8f), P(s, high * 0.72f, 1f), P(s + 1, high * 0.72f, 1f), P(s + 1, 0f, 0.8f));
                    Triangle(v, t, P(s, high * 0.72f, 1f), tip, P(s + 1, high * 0.72f, 1f));
                }
            }
            return _crystals[n] = Finish("CaravanCrystals" + n, v, t);
        }

        private static void Quad(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Triangle(v, t, a, b, c);
            Triangle(v, t, a, c, d);
        }

        private static void Triangle(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c)
        {
            t.Add(v.Count); t.Add(v.Count + 1); t.Add(v.Count + 2);
            v.Add(a); v.Add(b); v.Add(c);
        }

        /// <summary>Every face has corners of its own: flat, like the rest of the props.</summary>
        private static Mesh Finish(string name, List<Vector3> v, List<int> t)
        {
            var m = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}
