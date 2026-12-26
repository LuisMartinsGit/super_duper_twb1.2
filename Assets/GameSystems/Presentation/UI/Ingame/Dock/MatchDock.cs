// MatchDock.cs
// The bottom panel of a match (docs/Design/UI_Skins.md): one body with four
// zones, left to right -
//
//   stores | who is selected | tray A | tray B
//
// ONE RULE RUNS THROUGH IT: what lies flat on the panel is there to be read, what
// sits in a sunk tray can be pressed. Tray A holds what the selection can do of
// its own (a unit's skills and abilities, what a building makes, what a Worker
// builds); tray B what every unit can be told (orders, formation, stance), or
// the sects' buildings while Workers are selected.
//
// The panel is as long as what it has to show: nothing selected leaves the
// stores alone. It never moves a zone, so a button is always where it was.
//
// This class owns the body and the places; the zones fill themselves
// (StoresPanel, SelectionCard, ActionsPanelPrefabBinder).

using UnityEngine;
using UnityEngine.UI;
using TheWaningBorder.UI.Skin;

namespace TheWaningBorder.UI.Ingame
{
    public sealed class MatchDock : MonoBehaviour
    {
        // ── the places, in screen points (tools/ui_skins/geo.py draws by the same numbers) ──
        public const float Top = 250f;                              // the top edge between two joints
        public const float StoresEnd = 132f, WhoEnd = 452f;
        public const float AX = 460f, AY = 10f, AW = 292f, AH = 216f;   // tray A
        public const float BX = 762f, BW = 172f;                        // tray B, as high as A
        public const float PortraitX = 190f, PortraitY = 190f, PortraitR = 47f;

        private static readonly string[] Bodies = { "dock0", "dock1", "dock2", "dock3" };
        private static readonly string[] Lines = { "dock0_pl", "dock1_pl", "dock2_pl", "dock3_pl" };
        private static readonly float[] Ends = { StoresEnd + 8f, WhoEnd + 6f, 767f, 949f };
        private const float BodyX = -12f, BodyY = -4f;

        public static MatchDock Instance { get; private set; }

        /// <summary>The zones' common ground: a screen hung from its lower left corner.</summary>
        public RectTransform Root { get; private set; }

        /// <summary>Set by the zones whenever they have something to show.</summary>
        public bool Who, TrayA, TrayB;

        private SkinImage _body, _line;
        private RectTransform _hit;
        private int _shown = -1;

        /// <summary>How much of the screen's width the panel takes now, in screen points.</summary>
        public float Width => _shown < 0 ? 0f : Ends[_shown];

        private void Awake()
        {
            Instance = this;
            Root = Kit.Stage(transform, "Dock", 0f, 0f);
            // The hit area first, so that everything on the panel is above it.
            var hit = Kit.Flat(Root, "Hit", Color.clear, ray: true);
            _hit = hit.rectTransform;
            _body = Kit.Piece(Root, "Body", Bodies[0]).GetComponent<SkinImage>();
            var line = Kit.Piece(Root, "PlayerLine", Lines[0]);
            line.gameObject.AddComponent<SkinTint>().Player();
            _line = line.GetComponent<SkinImage>();
            UISkins.Changed += Resize;
            Show(0);
        }

        private void OnDestroy()
        {
            UISkins.Changed -= Resize;
            if (Instance == this) Instance = null;
        }

        private void LateUpdate()
        {
            int v = TrayB ? 3 : TrayA ? 2 : Who ? 1 : 0;
            if (v != _shown) Show(v);
            // The tutorial hides the stores until there is a camp: with nobody
            // selected either, there is nothing to put metal under.
            bool bare = v == 0 && StoresHidden();
            Kit.SetActive(_body, !bare);
            Kit.SetActive(_line, !bare);
            Kit.SetActive(_hit, !bare);
        }

        private CanvasGroup _stores;

        private bool StoresHidden()
        {
            if (_stores == null)
            {
                var zone = Root.Find("GameUI_ResourcePanel");
                if (zone == null || !zone.TryGetComponent(out _stores)) return false;
            }
            return _stores.alpha < 0.01f;
        }

        private void Show(int v)
        {
            _shown = v;
            _body.Show(Bodies[v]);
            _line.Show(Lines[v]);
            Kit.Place(_hit, 0f, 0f, Ends[v], Top);
            Resize();
        }

        private void Resize()
        {
            Fit(_body);
            Fit(_line);
        }

        private static void Fit(SkinImage piece)
        {
            var s = piece.Image.sprite;
            if (s == null) return;
            var size = s.rect.size / Kit.U;
            Kit.Place(piece.Image.rectTransform, BodyX, BodyY, size.x, size.y);
        }
    }
}
