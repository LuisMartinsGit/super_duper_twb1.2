// FieldGuidePanel.cs
// The Field Guide: a book of short pages about the rules, opened from the pause
// menu. Chapters on the left, the page on the right, in the look of the side you
// play. (Until 2026-12-26 it was a set of painted cards, pictures in two
// languages that no longer agreed with the game.)
//
//   FieldGuidePages       what it says
//   FieldGuidePanel       the window, the list of chapters, turning the pages
//   FieldGuidePanel.Draw  how the parts of a page are laid out
//
// It stands on the pause menu, over its page, and goes with it: Esc closes the
// guide first and the menu after. Nothing here touches the simulation.

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.UI.Skin;

namespace TheWaningBorder.UI.Ingame
{
    public sealed partial class FieldGuidePanel : MonoBehaviour
    {
        // In screen points.
        private const float Wide = 1460f, High = 830f, Margin = 18f;
        private const float ListX = 26f, ListW = 306f, PageX = 372f, PageW = Wide - PageX - 44f;
        private const float Head = 92f, Foot = 82f;

        private static FieldGuidePanel _instance;

        private List<GuideChapter> _book;
        private readonly List<GuidePage> _pages = new List<GuidePage>();
        private GuidePage _page;
        private GuideChapter _open;
        private RectTransform _win, _content, _body;
        private SkinList _list;
        private TMP_Text _count;
        private SkinButton _back, _next;

        public static bool IsOpen => _instance != null && _instance.gameObject.activeInHierarchy;

        /// <summary>Opens the guide over the pause menu, where it was closed last.</summary>
        public static void Open(Transform parent)
        {
            var guide = Ensure(parent);
            string at = guide._page?.Id;
            // Written anew every time: the language, the keys and the look may have changed.
            guide.Write();
            TheWaningBorder.Audio.GameSounds.Play(TheWaningBorder.Audio.Sfx.UiOpen);
            guide.gameObject.SetActive(true);
            guide.transform.SetAsLastSibling();
            guide.Fit();
            guide.Turn(guide.Find(at) ?? guide._pages[0]);
        }

        /// <summary>Opens it at the first of these pages (a tutorial step names them).</summary>
        public static void OpenAt(Transform parent, IList<string> ids)
        {
            if (ids == null || ids.Count == 0) return;
            Open(parent);
            var page = _instance.Find(ids[0]);
            if (page != null) _instance.Turn(page);
        }

        public static bool CloseIfOpen()
        {
            if (!IsOpen) return false;
            TheWaningBorder.Audio.GameSounds.Play(TheWaningBorder.Audio.Sfx.UiCancel);
            _instance.gameObject.SetActive(false);
            return true;
        }

        private static FieldGuidePanel Ensure(Transform parent)
        {
            if (_instance != null && _instance.transform.parent == parent) return _instance;
            if (_instance != null) Destroy(_instance.gameObject);
            var rt = Kit.Fill(parent, "FieldGuide");
            _instance = rt.gameObject.AddComponent<FieldGuidePanel>();
            _instance.Build(rt);
            return _instance;
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        private void Build(RectTransform root)
        {
            var scrim = GameUIKit.Scrim(root, 0.62f);
            UITooltip.Relay(scrim.gameObject).OnLeftClick = () => CloseIfOpen();

            _win = Kit.Rect(root, "Window");
            _win.anchorMin = _win.anchorMax = _win.pivot = new Vector2(0.5f, 0.5f);
            _win.anchoredPosition = new Vector2(0f, 4f) * Kit.U;
            _win.sizeDelta = new Vector2(Wide, High) * Kit.U;
            Kit.Window(_win);
            // Quieter than elsewhere: there is a page to be read on it.
            _win.Find("Pattern").GetComponent<UnityEngine.UI.Image>().color = Kit.Seen(new Color(1f, 1f, 1f, 0.26f));

            Kit.Text(_win, "Title", 32f, High - 46f, Loc.T("Field Guide"), 34f, Ink.Accent, Face.Title);
            Kit.Close(_win, Wide - 40f, High - 44f, 32f, () => CloseIfOpen());
            Kit.Rule(_win, 26f, Wide - 26f, High - 78f);

            _list = SkinList.Make(_win, "Chapters", ListX, 30f, ListW, High - Head - 30f, 18f);
            Kit.Stile(_win, (ListX + ListW + PageX) * 0.5f, 34f, High - Head - 4f);

            Kit.Scroll(_win, "Page", PageX, Foot, PageW + 22f, High - Head - Foot, out _content);

            _back = Kit.Word(_win, "Previous", Loc.T("Previous"), PageX, 28f, 150f, 40f, () => Step(-1));
            _next = Kit.Word(_win, "Next", Loc.T("Next"), PageX + PageW - 150f, 28f, 150f, 40f, () => Step(1), "main");
            _count = Kit.Text(_win, "Count", PageX + PageW * 0.5f, 48f, "", 17f, Ink.Dim, Face.Text, Side.Centre);
        }

        /// <summary>A large interface on a small screen: the window stays whole.</summary>
        private void Fit()
        {
            float k = Mathf.Min(1f, (Kit.PointsHigh - Margin * 2f) / High, (Kit.Points(Screen.width) - Margin * 2f) / Wide);
            _win.localScale = new Vector3(k, k, 1f);
        }

        private void Write()
        {
            _book = FieldGuidePages.Build();
            _pages.Clear();
            foreach (var chapter in _book) _pages.AddRange(chapter.Pages);
            _page = null;
            _open = null;
        }

        private GuidePage Find(string id)
        {
            if (id == null) return null;
            foreach (var p in _pages) if (p.Id == id) return p;
            return null;
        }

        private void Step(int by)
        {
            int i = _pages.IndexOf(_page) + by;
            if (i >= 0 && i < _pages.Count) Turn(_pages[i]);
        }

        private void Turn(GuidePage page)
        {
            _page = page;
            _open = page.Chapter;
            int i = _pages.IndexOf(page);
            Kit.SetActive(_back, i > 0);
            Kit.SetActive(_next, i + 1 < _pages.Count);
            _count.text = (i + 1) + " / " + _pages.Count;
            List();
            Draw(page);
        }

        /// <summary>The chapters, with the pages of the open one under it.</summary>
        private void List()
        {
            _list.Begin();
            foreach (var chapter in _book)
            {
                var c = chapter;
                bool open = c == _open;
                _list.Head(c.Name, () =>
                {
                    if (_open != c) { Turn(c.Pages[0]); return; }
                    _open = null;
                    List();
                }, open);
                if (!open) continue;
                foreach (var page in c.Pages)
                {
                    var p = page;
                    _list.Line(p.Title, () => Turn(p), p == _page ? SkinList.Mark.Chosen : SkinList.Mark.None);
                }
            }
            _list.End();
        }
    }
}
