// HoverTint.cs
// The unit or building under the cursor is drawn lighter, so the player sees
// what a click will land on before clicking (2026-12-12).
//
// The entity is RTSInputManager.HoveredEntity - the same pick a click makes -
// so the tint and the click can never disagree.
//
// HOW IT IS DRAWN. The base colour of every material on the hovered view is
// raised toward white through a MaterialPropertyBlock, and put back when the
// cursor leaves. No material is instanced and no shader is involved, so it
// works on the building shader, the unit atlases and the procedural rigs
// alike. A renderer that already carries a property block (the procedural
// rigs colour themselves that way) keeps it: only its base colour is changed,
// and on leaving only its base colour is restored.
//
// How much lighter is on HoverTint.asset: less by day than by night, because
// pale stone in the midday sun has little room left before it burns out.
//
// Presentation only: it reads the hovered entity and writes renderers.

using System.Collections.Generic;
using Unity.Entities;
using UnityEngine;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.Input;
using TheWaningBorder.Rendering;
using TheWaningBorder.World;
using EntityWorld = Unity.Entities.World;

namespace TheWaningBorder.UI.World
{
    public sealed class HoverTint : MonoBehaviour
    {
        private static HoverTintConfig _cfg;
        private static HoverTintConfig Cfg
            => _cfg != null ? _cfg : (_cfg = ComponentConfig.Require<HoverTintConfig>());

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private struct Tinted
        {
            public Renderer Renderer;
            /// <summary>-1: the renderer-wide block was changed; otherwise the material index.</summary>
            public int MaterialIndex;
            public int PropertyId;
            public Color Original;
            /// <summary>The block was empty before: clear it on restore.</summary>
            public bool WasEmpty;
        }

        private readonly List<Tinted> _tinted = new List<Tinted>();
        private readonly List<Renderer> _scratch = new List<Renderer>();
        private MaterialPropertyBlock _block;
        private Entity _current = Entity.Null;
        private GameObject _currentView;

        void Awake() => _block = new MaterialPropertyBlock();

        void LateUpdate()
        {
            var hovered = RTSInputManager.HoveredEntity;
            GameObject view = null;
            if (hovered != Entity.Null)
            {
                var world = EntityWorld.DefaultGameObjectInjectionWorld;
                var evm = EntityViewManager.Instance;
                if (world == null || !world.IsCreated || evm == null
                    || !world.EntityManager.Exists(hovered)
                    || !evm.TryGetView(hovered, out view) || view == null
                    || !view.activeInHierarchy)
                {
                    hovered = Entity.Null;
                    view = null;
                }
            }

            // Same entity AND same view object: nothing to do. (A building's
            // view is replaced when it levels up - the new one needs tinting.)
            if (hovered == _current && view == _currentView) return;

            Restore();
            _current = hovered;
            _currentView = view;
            if (view != null) Apply(view);
        }

        void OnDisable() => Restore();

        private void Apply(GameObject view)
        {
            _scratch.Clear();
            view.GetComponentsInChildren(false, _scratch);
            for (int r = 0; r < _scratch.Count; r++)
            {
                var rend = _scratch[r];
                if (rend is ParticleSystemRenderer || rend is TrailRenderer || rend is LineRenderer) continue;
                var mats = rend.sharedMaterials;
                if (mats == null || mats.Length == 0) continue;

                if (rend.HasPropertyBlock())
                {
                    // Renderer-wide block in use: change its base colour only.
                    rend.GetPropertyBlock(_block);
                    if (!TryColour(_block, mats[0], out int id, out Color original)) continue;
                    _block.SetColor(id, Lighter(original));
                    rend.SetPropertyBlock(_block);
                    _tinted.Add(new Tinted { Renderer = rend, MaterialIndex = -1, PropertyId = id, Original = original });
                    continue;
                }

                // No block yet: one per material, so each keeps its own colour.
                for (int m = 0; m < mats.Length; m++)
                {
                    rend.GetPropertyBlock(_block, m);
                    bool empty = _block.isEmpty;
                    if (!TryColour(_block, mats[m], out int id, out Color original)) continue;
                    _block.SetColor(id, Lighter(original));
                    rend.SetPropertyBlock(_block, m);
                    _tinted.Add(new Tinted
                    {
                        Renderer = rend, MaterialIndex = m, PropertyId = id, Original = original, WasEmpty = empty,
                    });
                }
            }
            _scratch.Clear();
        }

        private void Restore()
        {
            for (int i = 0; i < _tinted.Count; i++)
            {
                var t = _tinted[i];
                if (t.Renderer == null) continue;   // the view was destroyed
                if (t.MaterialIndex < 0)
                {
                    t.Renderer.GetPropertyBlock(_block);
                    _block.SetColor(t.PropertyId, t.Original);
                    t.Renderer.SetPropertyBlock(_block);
                }
                else if (t.WasEmpty)
                {
                    t.Renderer.SetPropertyBlock(null, t.MaterialIndex);
                }
                else
                {
                    t.Renderer.GetPropertyBlock(_block, t.MaterialIndex);
                    _block.SetColor(t.PropertyId, t.Original);
                    t.Renderer.SetPropertyBlock(_block, t.MaterialIndex);
                }
            }
            _tinted.Clear();
            _current = Entity.Null;
            _currentView = null;
        }

        /// <summary>The base colour this renderer draws with: the block's
        /// when it sets one, else the material's.</summary>
        private static bool TryColour(MaterialPropertyBlock block, Material mat, out int id, out Color colour)
        {
            id = 0; colour = Color.white;
            if (mat == null) return false;
            if (mat.HasProperty(BaseColorId)) id = BaseColorId;
            else if (mat.HasProperty(ColorId)) id = ColorId;
            else return false;
            colour = block.HasColor(id) ? block.GetColor(id) : mat.GetColor(id);
            return true;
        }

        private static Color Lighter(Color c)
        {
            float a = c.a;
            float night = DayNightCycle.Current != null ? DayNightCycle.Current.Night : 1f;
            var lit = Color.Lerp(c, Color.white, Cfg.towardWhite) * Mathf.Lerp(Cfg.boostByDay, Cfg.boostByNight, night);
            lit.a = a;
            return lit;
        }
    }
}
