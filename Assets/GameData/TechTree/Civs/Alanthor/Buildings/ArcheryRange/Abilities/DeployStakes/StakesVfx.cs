// StakesVfx.cs
// Deploy Stakes on screen: one model per planted stake (StakeTrap), where the
// simulation put it, pointing where its bowman faced. It rises out of the
// ground when planted and goes when the stake does.
//
// WHO SEES IT: your own and your allies' stakes always; another faction's
// only while the ground it stands on is in your sight.
//
// Presentation only: reads StakeTrap, writes nothing the simulation reads.
// The model and its size are StakesVfx.asset's.

using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;
using TheWaningBorder.Abilities;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.World.FogOfWar;

namespace TheWaningBorder.Rendering
{
    [UpdateInGroup(typeof(PresentationSystemGroup))]
    public partial class StakesVfx : SystemBase
    {
        private StakesVfxConfig _cfg;
        private StakesVfxConfig Cfg
            => _cfg != null ? _cfg : (_cfg = ComponentConfig.Require<StakesVfxConfig>());

        private sealed class View
        {
            public GameObject Go;
            public float Age;
            public bool Seen;
        }

        private readonly Dictionary<Entity, View> _views = new Dictionary<Entity, View>();
        private readonly List<Entity> _gone = new List<Entity>();
        private EntityQuery _stakes;
        private Transform _root;

        protected override void OnCreate()
        {
            _stakes = GetEntityQuery(ComponentType.ReadOnly<StakeTrap>(), ComponentType.ReadOnly<LocalTransform>());
        }

        protected override void OnDestroy()
        {
            foreach (var kv in _views) if (kv.Value.Go != null) Object.Destroy(kv.Value.Go);
            _views.Clear();
            if (_root != null) Object.Destroy(_root.gameObject);
        }

        protected override void OnUpdate()
        {
            if (_stakes.IsEmptyIgnoreFilter && _views.Count == 0) return;
            var cfg = Cfg;
            if (cfg == null || cfg.stakePrefab == null) return;
            float dt = UnityEngine.Time.deltaTime;
            var local = GameSettings.LocalPlayerFaction;
            bool all = GameSettings.IsSpectating;

            foreach (var kv in _views) kv.Value.Seen = false;

            using var ents = _stakes.ToEntityArray(Allocator.Temp);
            using var traps = _stakes.ToComponentDataArray<StakeTrap>(Allocator.Temp);
            using var xfs = _stakes.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            for (int i = 0; i < ents.Length; i++)
            {
                if (!_views.TryGetValue(ents[i], out var v))
                {
                    if (_root == null) _root = new GameObject("Stakes").transform;
                    var go = Object.Instantiate(cfg.stakePrefab, _root);
                    go.name = "Stake";
                    foreach (var c in go.GetComponentsInChildren<Collider>()) Object.Destroy(c);
                    v = new View { Go = go };
                    _views[ents[i]] = v;
                }
                v.Seen = true;
                v.Age += dt;

                bool show = all || !Alliances.AreHostile(local, traps[i].Faction)
                            || FogOfWarSystem.IsVisibleToFaction(local, xfs[i].Position);
                if (v.Go.activeSelf != show) v.Go.SetActive(show);
                if (!show) continue;

                // Rising out of the ground.
                float k = cfg.riseSeconds > 0f ? Mathf.Clamp01(v.Age / cfg.riseSeconds) : 1f;
                var p = xfs[i].Position;
                var t = v.Go.transform;
                t.position = new Vector3(p.x, p.y, p.z);
                Quaternion rot = xfs[i].Rotation;
                t.rotation = rot * Quaternion.Euler(0f, cfg.yawOffset, 0f);
                t.localScale = new Vector3(cfg.scale, cfg.scale * k, cfg.scale);
            }

            _gone.Clear();
            foreach (var kv in _views) if (!kv.Value.Seen) _gone.Add(kv.Key);
            for (int i = 0; i < _gone.Count; i++)
            {
                if (_views[_gone[i]].Go != null) Object.Destroy(_views[_gone[i]].Go);
                _views.Remove(_gone[i]);
            }
        }
    }
}
