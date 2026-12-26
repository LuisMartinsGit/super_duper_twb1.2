// IdleBuilderButton.cs
// The HUD's idle-builder button (2026-10-09). Shows how many of the local
// player's builders stand idle; a click selects the next one and pans the
// camera to it, one at a time — the same cycle as the idle-worker hotkey
// (Input/IdleWorkerCycler). Hidden while spectating. It sits in the dock's
// stores, on the line under the people; the refresh rate is
// IdleBuilderButton.asset.

using UnityEngine;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.Input;
using TheWaningBorder.UI.Skin;

namespace TheWaningBorder.UI.Ingame
{
    public sealed class IdleBuilderButton : MonoBehaviour
    {
        static IdleBuilderButtonConfig Cfg => IdleBuilderButtonConfig.I;

        private SkinButton _button;
        private SkinText _ink;
        private float _nextRefresh;
        private int _count = -1;

        private void Awake()
        {
            _button = Kit.Word(transform, "IdleBuilders", "", 16f, 187f, 100f, 24f, OnClick, "pill", 15f);
            _ink = _button.Label.GetComponent<SkinText>();
            UITooltip.Bind(_button.gameObject, Loc.T(
                "Idle builders: select the next builder with nothing to do and move the camera to it. " +
                "Click again for the next one (hotkey B)."));
            Refresh();
        }

        private void Update()
        {
            bool show = !GameSettings.IsSpectating;
            Kit.SetActive(_button, show);
            if (show && Time.unscaledTime >= _nextRefresh) Refresh();
        }

        private void Refresh()
        {
            _nextRefresh = Time.unscaledTime + Mathf.Max(0.1f, Cfg.refreshSeconds);
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            int n = world != null && world.IsCreated ? IdleWorkerCycler.CountIdle(world.EntityManager) : 0;
            if (n == _count) return;
            _count = n;
            _button.Label.text = n + " " + Loc.T("Idle");
            _button.Faint = n == 0;
            _ink.Colour(n > 0 ? Ink.Accent : Ink.Dim);
        }

        private void OnClick()
        {
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return;
            IdleWorkerCycler.SelectNext(world.EntityManager);
            Refresh();
        }
    }
}
