// ActionsPanelPrefabBinder.Queue.cs
// What a building is making, in a column beside its grid: the first in front,
// with the light of its progress round it; a run of the same thing is one coin
// with a number. A click takes the last of that run out and gives back its price
// (what is already being trained cannot be taken back, a research can). Under
// the queue, apart from everything that makes something: tear it down.

using Unity.Entities;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.UI.Data;
using TheWaningBorder.UI.Skin;

namespace TheWaningBorder.UI.Ingame
{
    public sealed partial class ActionsPanelPrefabBinder
    {
        private const int QueueCoins = 3;
        private const float QueuePitch = 43f;
        private const float CoinR = 17f;                 // the picture in a coin

        private sealed class QueueCoin
        {
            public SkinButton Face;
            public Image Icon, Ring;
            public TMP_Text Count;
            public int Index = -1;      // the last item of the run
            public string Name;
            public bool First;
        }

        private RectTransform _queueRoot;
        private readonly QueueCoin[] _queue = new QueueCoin[QueueCoins];
        private TMP_Text _queueMore;
        private SkinButton _raze;
        private Entity _queueBuilding;

        private void BuildQueue()
        {
            _queueRoot = Kit.Fill(_gridRoot, "Queue");
            for (int i = 0; i < QueueCoins; i++)
            {
                var q = _queue[i] = new QueueCoin();
                float y = MatchDock.AY + MatchDock.AH - 27f - QueuePitch * i;
                q.Face = Kit.Press(_queueRoot, "Queue" + i, "coin", SideX, y, 0.92f, () => CancelQueued(q));
                q.Icon = Portrait(q.Face.transform, 24f * 0.92f, CoinR * 0.92f);
                q.Ring = Kit.Shape(q.Face.transform, "Ring", "arc_s", Ink.Ready, 24f * 0.92f, 24f * 0.92f, 48f, 48f);
                q.Ring.type = Image.Type.Filled;
                q.Ring.fillMethod = Image.FillMethod.Radial360;
                q.Ring.fillOrigin = (int)Image.Origin360.Top;
                q.Count = CoinCount(q.Face.transform);
                q.Face.gameObject.AddComponent<ActionSlotRightClick>().OnRight = () => CancelQueued(q);
                UITooltip.Bind(q.Face.gameObject, () => QueueTip(q));
            }
            _queueMore = Kit.Text(_queueRoot, "More", SideX, MatchDock.AY + MatchDock.AH - 27f - QueuePitch * QueueCoins + 12f, "",
                13f, Ink.Dim, Face.Bold, Side.Centre, 50f);
            _raze = Kit.Press(_queueRoot, "Raze", "coin", SideX, GridY - 3f * CellPitch, 0.86f, () => SelectionDelete.Run());
            var skull = Kit.Icon(_raze.transform, "Icon", "skull_2", 24f * 0.86f, 24.5f * 0.86f, 19f);
            skull.color = new Color(1f, 0.62f, 0.5f, 1f);
            UITooltip.Bind(_raze.gameObject, () => SelectionDelete.Tip());
        }

        /// <summary>A picture cut round, for a coin whose middle is at c, c.</summary>
        private static Image Portrait(Transform coin, float c, float r)
        {
            var round = Kit.Piece(coin, "Round", "disc");
            Kit.PlaceMiddle(round.rectTransform, c, c, 2f * r + 0.5f, 2f * r + 0.5f);
            round.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var icon = Kit.Flat(round.transform, "Icon", Color.white);
            icon.preserveAspect = true;
            Kit.PlaceMiddle(icon.rectTransform, r, r, 2f * r + 2f, 2f * r + 2f);
            return icon;
        }

        private static TMP_Text CoinCount(Transform coin)
        {
            var t = Kit.Text(coin, "Count", 43f, 9f, "", 14.5f, Ink.Free, Face.Bold, Side.Right, 40f);
            t.color = Color.white;
            return t.Halo();
        }

        private void RenderQueue(EntityManager em)
        {
            _queueBuilding = _entity;
            bool can = SelectionDelete.Possible(em);
            Kit.SetActive(_raze, can);
            int shown = 0, more = 0;
            if (em.HasBuffer<ProductionQueueItem>(_entity))
            {
                var queue = em.GetBuffer<ProductionQueueItem>(_entity);
                float progress = -1f;
                if (em.HasComponent<ProductionState>(_entity))
                {
                    var ps = em.GetComponentData<ProductionState>(_entity);
                    if (ps.Busy != 0 && ps.Total > 0f) progress = Mathf.Clamp01((ps.Total - ps.Remaining) / ps.Total);
                }
                for (int i = 0; i < queue.Length;)
                {
                    int run = 1;
                    while (i + run < queue.Length && queue[i + run].Kind == queue[i].Kind && queue[i + run].Id == queue[i].Id) run++;
                    if (shown < QueueCoins) PaintCoin(em, _queue[shown++], queue[i], i, run, i == 0 ? progress : -1f);
                    else more += run;
                    i += run;
                }
            }
            for (int i = shown; i < QueueCoins; i++) Kit.SetActive(_queue[i].Face, false);
            Say(_queueMore, more > 0 ? "+" + more : "");
        }

        private void PaintCoin(EntityManager em, QueueCoin q, in ProductionQueueItem item, int first, int run, float progress)
        {
            Kit.SetActive(q.Face, true);
            q.Name = EntityActionExtractor.DescribeProductionItem(item);
            q.Index = first + run - 1;
            q.First = first == 0 && run == 1;
            string id = item.Id.ToString();
            bool unit = item.Kind == ProductionKind.Train;
            Sprite face = null, sign = null;
            if (unit) face = Portraits.Unit(em, OwnFaction(em), id);
            else if (item.Kind == ProductionKind.Research)
            {
                var tex = ActionIcons.Tech(id);
                if (tex != null) face = PlainSprite(new ActionButton { Id = id, Icon = tex });
                if (face != null && UISkins.TryIcon(face.name, out _)) { sign = face; face = null; }
            }
            else if (item.Kind == ProductionKind.Conversion)
                face = Portraits.Of(ActionIcons.Building(id, CultureConfig.GetCompletedCulture(em, OwnFaction(em)),
                    TheWaningBorder.Buildings.FactionBuildingLevels.Get(em, OwnFaction(em), id)));
            if (face == null && sign == null && _symbols != null
                && !_symbols.TryGetValue(id, out sign) && !_symbols.TryGetValue(q.Name, out sign))
                _symbols.TryGetValue(unit ? "Unit" : "Building", out sign);
            Portraits.Seat(q.Icon, face, sign, unit, CoinR * 0.92f, 2f * CoinR * 0.92f);
            Say(q.Count, run > 1 ? run.ToString() : "");
            bool ring = progress >= 0f;
            if (q.Ring.enabled != ring) q.Ring.enabled = ring;
            q.Ring.fillAmount = ring ? progress : 0f;
        }

        private static string QueueTip(QueueCoin q)
            => q.First
                ? "<b>" + q.Name + "</b>\n" + Loc.T("In production.")
                : "<b>" + q.Name + "</b>\n" + Loc.T("In the queue. Click to take one out and get its price back.");

        private void CancelQueued(QueueCoin q)
        {
            var em = EM(out bool ok);
            if (!ok || q.Index < 0 || !em.Exists(_queueBuilding)) return;
            if (q.Index >= CommandRouter.GetProductionQueueLength(em, _queueBuilding)) return;
            if (q.Index == 0)
            {
                // A unit already in training cannot be taken back; a research can.
                var queue = em.GetBuffer<ProductionQueueItem>(_queueBuilding);
                bool running = em.HasComponent<ProductionState>(_queueBuilding)
                    && em.GetComponentData<ProductionState>(_queueBuilding).Busy != 0;
                if (running && queue[0].Kind != ProductionKind.Research) return;
            }
            CommandRouter.IssueCancelProduction(em, _queueBuilding, q.Index, CommandSource.LocalPlayer);
            _timer = RefreshInterval;
        }
    }
}
