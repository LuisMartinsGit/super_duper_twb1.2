// FloatingIncomeDisplay.cs
// Shows floating "+N" text above income-generating buildings when they tick
// BFME2-style income visualization. Drawn over the scene, not in it: a roof
// never hides it.

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Unity.Entities;
using Unity.Transforms;
using Unity.Collections;
using TheWaningBorder.Economy;
using TheWaningBorder.UI.Common;
using TheWaningBorder.UI.Skin;
using EntityWorld = Unity.Entities.World;

namespace TheWaningBorder.UI.Ingame
{
    /// <summary>
    /// Spawns floating "+N" text above income-generating buildings when they tick.
    /// Detects ticks by watching the SuppliesIncome.Elapsed timer reset.
    /// </summary>
    public class FloatingIncomeDisplay : MonoBehaviour
    {
        [SerializeField] private float floatHeight = 1.5f;
        [SerializeField] private float floatDuration = 1.5f;
        [SerializeField] private float letterSize = 20f;
        private const int MostAtOnce = 48;

        private struct Popup
        {
            public Vector3 World;
            public string Text;
            public float Spawn;
        }

        private readonly List<Popup> _popups = new();
        private readonly List<TMP_Text> _labels = new();
        private RectTransform _canvas;
        private Camera _cam;

        // Track per-entity elapsed to detect tick resets
        private readonly Dictionary<Entity, float> _prevElapsed = new();

        // ECS refs
        private EntityWorld _world;
        private EntityManager _em;
        private EntityQuery _incomeQuery;

        void Start()
        {
            _world = EntityWorld.DefaultGameObjectInjectionWorld;
            if (_world == null || !_world.IsCreated) return;
            _em = _world.EntityManager;

            _incomeQuery = _em.CreateEntityQuery(
                ComponentType.ReadOnly<SuppliesIncome>(),
                ComponentType.ReadOnly<FactionTag>(),
                ComponentType.ReadOnly<LocalTransform>());

            // A child of this object: it goes with the match.
            var go = new GameObject("FloatingIncome-Canvas", typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 58;   // over the health bars, under the panels
            go.GetComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            _canvas = (RectTransform)go.transform;
        }

        void Update()
        {
            if (_world == null || !_world.IsCreated || _canvas == null) return;
            DetectAndShowTicks();
            Draw();
        }

        private void Draw()
        {
            float now = Time.time;
            for (int i = _popups.Count - 1; i >= 0; i--)
                if (now - _popups[i].Spawn >= floatDuration) _popups.RemoveAt(i);

            var cam = _cam != null ? _cam : (_cam = Camera.main);
            var colour = WorldOverlayPalette.Accent;
            int shown = 0;
            for (int i = 0; cam != null && i < _popups.Count; i++)
            {
                var p = _popups[i];
                float t = (now - p.Spawn) / floatDuration;
                var screen = cam.WorldToScreenPoint(p.World + Vector3.up * (floatHeight * t));
                if (screen.z <= 0f) continue;
                while (_labels.Count <= shown) _labels.Add(Kit.Floating(_canvas, "Income", letterSize));
                var label = _labels[shown++];
                Kit.SetActive(label, true);
                label.text = p.Text;
                colour.a = 1f - t * t;
                label.color = colour;
                label.rectTransform.position = new Vector3(screen.x, screen.y, 0f);
            }
            for (int i = shown; i < _labels.Count; i++) Kit.SetActive(_labels[i], false);
        }

        private void DetectAndShowTicks()
        {
            // Observer perspective: income popups belong to the viewed
            // player; with no view faction there is no economy to narrate.
            var view = GameSettings.ViewFaction;
            if (view == null) return;
            var localFaction = view.Value;

            using var entities = _incomeQuery.ToEntityArray(Allocator.Temp);
            using var factions = _incomeQuery.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var transforms = _incomeQuery.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            using var incomes = _incomeQuery.ToComponentDataArray<SuppliesIncome>(Allocator.Temp);

            for (int i = 0; i < entities.Length; i++)
            {
                if (factions[i].Value != localFaction) continue;
                if (_em.HasComponent<UnderConstruction>(entities[i])) continue;

                var income = incomes[i];
                if (income.PerTick <= 0f || income.Interval <= 0f) continue;
                if (!TheWaningBorder.Economy.CapitalIncome.Pays(_em, entities[i])) continue;

                float elapsed = income.Elapsed;
                var entity = entities[i];

                if (_prevElapsed.TryGetValue(entity, out float prev))
                {
                    // Detect timer reset (elapsed wrapped around to less than prev)
                    if (elapsed < prev - 0.1f)
                    {
                        int amount = (int)income.PerTick;
                        if (amount > 0)
                        {
                            Vector3 pos = (Vector3)transforms[i].Position + Vector3.up * 2f;
                            SpawnText($"+{amount}", pos);
                        }
                    }
                }

                _prevElapsed[entity] = elapsed;
            }
        }

        private void SpawnText(string text, Vector3 position)
        {
            if (_popups.Count >= MostAtOnce) _popups.RemoveAt(0);
            _popups.Add(new Popup { World = position, Text = text, Spawn = Time.time });
        }
    }
}
