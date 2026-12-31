// CurseLookProbe.Heroes.cs
// The orders of the curse look probe (CurseLookProbe.cs) for heroes of either side. Groups are the film's
// ("raise", CurseLookProbe.Film.cs):
//
//         paint <faction> <0..11>            that player wears that colour of the pool (FactionColors) until the run ends;
//                                            before "raise": who already stands there keeps his
//         level <group> <1..10>              these heroes have earned that much
//         cast <group> <slot> [x z]          each of them casts the ability in that slot (0 is its first), aimed at that
//                                            point, past the rule that a hero's skills cast themselves; not past its cooldown
//         ready <group>                      no ability of theirs is cooling down any more
//         hush <group>                       ... all of them are, for as long as the run may take: nothing casts itself
//         book <group>                       each of them in a line: level, health, what it can cast and how long that cools
//         give <group> <faction>             they are that player's from now on
//         deed <group> <gesture>             each Guildmaster among them makes that gesture (GuildmasterHero.Gesture) and
//                                            nothing else happens: to look at the clip alone
//         tell <group>                       everybody in it in a line: whose he is, health, what drives him, what is on him
//         bank <faction>                     what that player owns, and his people against what he can feed
//         ail <group> [health]               slowed, bleeding, condemned and taunted by whoever is nearest, and so hurt
//         queue <group> x z x z ...          these walks one after another, as with Shift
//         round <group> <faction> x z r      whoever of that player is within r of there belongs to the group from now on
//         sum <group>                        all of it in one line: whose, how many walk, how many are after somebody, where
//         press <group> <metres> <metres>    clicks all over somebody so high and so wide: how many of them find him
//
// Nothing here is part of the game.

using System.Collections.Generic;
using System.Text;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using TheWaningBorder.Abilities;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Economy;
using TheWaningBorder.Rendering;

namespace TheWaningBorder.EditorTools
{
    public static partial class CurseLookProbe
    {
        static bool IsHero(string order) => order == "paint" || order == "level" || order == "cast" || order == "ready" || order == "hush" || order == "book" || order == "give" || order == "deed"
                                            || order == "tell" || order == "bank" || order == "ail" || order == "queue" || order == "round" || order == "sum" || order == "press";

        static readonly Dictionary<int, int> _wore = new Dictionary<int, int>();

        static void Hero(string[] p)
        {
            switch (p[0])
            {
                case "paint":
                {
                    int who = (int)(Faction)System.Enum.Parse(typeof(Faction), p[1]);
                    if (!_wore.ContainsKey(who)) _wore[who] = FactionColors.GetColorIndex(who);
                    FactionColors.SetFactionColor(who, (int)F(p, 2));
                    _log.AppendLine($"paint: {p[1]} wears {FactionColors.ColorNames[(int)F(p, 2)]}");
                    break;
                }
                case "level":
                    foreach (var e in Of(p[1]))
                        if (Em.Exists(e) && Em.HasComponent<HeroExperience>(e)) Em.SetComponentData(e, new HeroExperience { Xp = HeroProgressionConfig.XpToReach((int)F(p, 2)) });
                    break;
                case "ready":
                case "hush":
                    foreach (var e in Of(p[1]))
                    {
                        if (!Em.Exists(e) || !Em.HasComponent<AbilityCooldowns>(e)) continue;
                        var cools = default(AbilityCooldowns);
                        for (int i = 0; p[0] == "hush" && i < UnitAbilities.Count; i++) cools.Set(i, 9999f);
                        Em.SetComponentData(e, cools);
                    }
                    break;
                case "cast":
                    foreach (var e in Of(p[1]))
                    {
                        if (Health(e) <= 0) continue;
                        float3? aim = p.Length > 4 ? (float3)Ground(F(p, 3), F(p, 4)) : (float3?)null;
                        CommandRouter.StampAbilityAim(Em, e, aim);
                        CommandRouter.IssueAbilityDirect(Em, e, Entity.Null, (int)F(p, 2));
                    }
                    break;
                case "book":
                    foreach (var e in Of(p[1])) _log.AppendLine($"{p[1]}: {Book(e)}");
                    break;
                case "deed":
                    foreach (var view in Object.FindObjectsByType<GuildmasterHero>(FindObjectsSortMode.None))
                        if (view.TryGetComponent<TheWaningBorder.Core.EntityReference>(out var link) && Of(p[1]).Contains(link.Entity))
                            view.Play((GuildmasterHero.Gesture)System.Enum.Parse(typeof(GuildmasterHero.Gesture), p[2]));
                    break;
                case "tell":
                    for (int i = 0; i < Of(p[1]).Count; i++) _log.AppendLine($"{p[1]} {i}: {Tell(Of(p[1])[i])}");
                    break;
                case "bank":
                {
                    var who = (Faction)System.Enum.Parse(typeof(Faction), p[1]);
                    FactionEconomy.TryGetResources(Em, who, out var has);
                    FactionEconomy.TryGetBank(Em, who, out var bank);
                    var people = Em.HasComponent<FactionPopulation>(bank) ? Em.GetComponentData<FactionPopulation>(bank) : default;
                    _log.AppendLine($"{who} at {Time.time:F1}: {has.Supplies} supplies, {has.Iron} iron, {has.Veilstone} veilstone; {people.Current} of {people.Max} people");
                    break;
                }
                case "ail":
                    foreach (var e in Of(p[1]))
                    {
                        if (Health(e) <= 0) continue;
                        TransientState.Set(Em, e, new SpellDebuff { SpeedReduction = 0.5f, TimeRemaining = 60f });
                        TransientState.Set(Em, e, new Condemned { DamageMultiplier = 1.25f, TimeRemaining = 60f });
                        if (!Em.HasComponent<Bleeding>(e)) Em.AddComponentData(e, new Bleeding { DamagePerSecond = 0.1f, Remaining = 60f, Source = Faction.White });
                        if (p.Length > 2) Em.SetComponentData(e, new Health { Value = (int)F(p, 2), Max = Em.GetComponentData<Health>(e).Max });
                    }
                    break;
                case "queue":
                    foreach (var e in Of(p[1]))
                        for (int i = 2; Health(e) > 0 && i + 1 < p.Length; i += 2)
                            CommandRouter.IssueQueuedWaypoint(Em, e, QueuedCommandType.Move, Ground(F(p, i), F(p, i + 1)), Entity.Null);
                    break;
                case "round":
                {
                    var who = (Faction)System.Enum.Parse(typeof(Faction), p[2]);
                    var of = Of(p[1]);
                    of.Clear();
                    using (var q = Em.CreateEntityQuery(ComponentType.ReadOnly<UnitTag>(), ComponentType.ReadOnly<FactionTag>(), ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadOnly<Health>()))
                    using (var all = q.ToEntityArray(Unity.Collections.Allocator.Temp))
                        foreach (var e in all)
                            if (Em.GetComponentData<FactionTag>(e).Value == who && Health(e) > 0
                                && math.distance(Em.GetComponentData<LocalTransform>(e).Position.xz, new float2(F(p, 3), F(p, 4))) <= F(p, 5)) of.Add(e);
                    _log.AppendLine(Sum(p[1]));
                    break;
                }
                case "sum": _log.AppendLine(Sum(p[1])); break;
                case "press":
                    foreach (var e in Of(p[1]))
                    {
                        if (Health(e) <= 0) continue;
                        Vector3 at = Em.GetComponentData<LocalTransform>(e).Position, right = GameCamera.transform.right;
                        int it = 0, all = 0;
                        for (float up = 0.1f; up < 0.95f; up += 0.1f)
                            for (float side = -0.4f; side < 0.5f; side += 0.2f)
                            {
                                all++;
                                if (Under(at + Vector3.up * (up * F(p, 2)) + right * (side * F(p, 3))) == e) it++;
                            }
                        string box = TheWaningBorder.Rendering.EntityViewManager.Instance.TryGetView(e, out var view) && view.TryGetComponent<BoxCollider>(out var b)
                            ? $"{b.size.x * view.transform.lossyScale.x:F2} x {b.size.y * view.transform.lossyScale.y:F2} x {b.size.z * view.transform.lossyScale.z:F2} m" : "none";
                        _log.AppendLine($"{p[1]}: {it} of {all} clicks find him; click box {box}, radius {Em.GetComponentData<Radius>(e).Value:F2} m");
                    }
                    break;
                case "give":
                    foreach (var e in Of(p[1]))
                        if (Health(e) > 0) Em.SetComponentData(e, new FactionTag { Value = (Faction)System.Enum.Parse(typeof(Faction), p[2]) });
                    break;
            }
        }

        static string Book(Entity e)
        {
            if (!Em.Exists(e)) return "gone";
            var line = new StringBuilder();
            var at = Em.GetComponentData<LocalTransform>(e).Position;
            line.Append($"{Em.GetComponentData<FactionTag>(e).Value} at ({at.x:F1}, {at.z:F1}), {Health(e)} of {Em.GetComponentData<Health>(e).Max} hp");
            if (Em.HasComponent<HeroLevel>(e)) line.Append($", level {Em.GetComponentData<HeroLevel>(e).Value}");
            if (Em.HasComponent<UnitAbilities>(e))
            {
                var has = Em.GetComponentData<UnitAbilities>(e);
                var cools = Em.HasComponent<AbilityCooldowns>(e) ? Em.GetComponentData<AbilityCooldowns>(e) : default;
                for (int i = 0; i < UnitAbilities.Count; i++)
                {
                    var card = AbilityCatalog.Get(has.Get(i));
                    if (card != null) line.Append($"; {i} {card.Name}{(AbilityQuery.IsUnlocked(Em, e, card) ? "" : " (not yet)")} {cools.Get(i):F1} s");
                }
            }
            return line.ToString();
        }

        static string Tell(Entity e)
        {
            if (!Em.Exists(e)) return "gone";
            var line = new StringBuilder($"{Em.GetComponentData<FactionTag>(e).Value}, {Health(e)} of {Em.GetComponentData<Health>(e).Max} hp{State(e)}");
            if (TransientState.Active<SpellDebuff>(Em, e)) line.Append(", SLOWED");
            if (TransientState.Active<Condemned>(Em, e)) line.Append(", CONDEMNED");
            if (Em.HasComponent<Bleeding>(e)) line.Append(", BLEEDS");
            if (TheWaningBorder.Sects.GuildmasterLargesse.IsDrawn(Em, e)) line.Append(", AFTER THE COINS");
            if (TransientState.Active<CommandQueueActive>(Em, e)) line.Append($", {Em.GetBuffer<QueuedCommand>(e).Length} more orders");
            return line.ToString();
        }

        static string Sum(string group)
        {
            var whose = new SortedDictionary<string, int>();
            int alive = 0, walk = 0, prey = 0;
            float3 mid = float3.zero;
            foreach (var e in Of(group))
            {
                if (Health(e) <= 0) continue;
                alive++;
                mid += Em.GetComponentData<LocalTransform>(e).Position;
                string of = $"{Em.GetComponentData<FactionTag>(e).Value} {(Em.HasComponent<PresentationId>(e) ? Em.GetComponentData<UnitTag>(e).Class.ToString() : "")}";
                whose[of] = whose.TryGetValue(of, out int n) ? n + 1 : 1;
                if (Em.HasComponent<DesiredDestination>(e) && Em.GetComponentData<DesiredDestination>(e).Has != 0) walk++;
                if (Em.HasComponent<Target>(e) && Em.GetComponentData<Target>(e).Value != Entity.Null) prey++;
            }
            if (alive > 0) mid /= alive;
            return $"{group} at {Time.time:F1}: {alive} alive ({string.Join(", ", System.Linq.Enumerable.Select(whose, w => w.Value + " " + w.Key))}), {walk} walk, {prey} after somebody, round ({mid.x:F0}, {mid.z:F0})";
        }

        /// <summary>Everybody in his own colour again.</summary>
        static void Unpaint()
        {
            foreach (var w in _wore) FactionColors.SetFactionColor(w.Key, w.Value);
            _wore.Clear();
        }
    }
}
