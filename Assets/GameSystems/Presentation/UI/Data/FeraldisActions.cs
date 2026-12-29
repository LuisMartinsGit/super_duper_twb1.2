// FeraldisActions.cs
// The action-panel buttons of the Feraldis buildings that run orders rather
// than training (docs/Design/Age_1_Feraldis.md §4, §6.2):
//
//   Great Forge  one button per bay (click: next recipe), and Add Bay —
//                or, with every bay bought, Upgrade Bay (the lowest one)
//   Ritual buildings  draw the great unit, build its path (2026-12-20)
//   Blood Pool   its store
//   War Totem    its tier / blood readout and the four rites
//
// Every click is a CommandRouter.IssueFeraldisOrder — the order travels as a
// lockstep command and the executor re-validates it on every peer.

using System.Collections.Generic;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.Economy;
using TheWaningBorder.Entities;
using TheWaningBorder.Feraldis;
using TheWaningBorder.UI.Common;
using Unity.Entities;

namespace TheWaningBorder.UI.Data
{
    public static class FeraldisActions
    {
        private const string BayPrefix = "ForgeBay_";
        private const string AddBayId = "ForgeAddBay";
        private const string UpgradeBayPrefix = "ForgeUpgrade_";
        private const string RitePrefix = "TotemRite_";

        /// <summary>The Forge's buttons, or null when <paramref name="e"/> is not an owned, finished Great Forge.</summary>
        public static List<ActionButton> ForgeButtons(EntityManager em, Entity e)
        {
            if (!em.HasComponent<GreatForgeTag>(e) || !em.HasBuffer<ForgeBay>(e)) return null;
            if (em.HasComponent<UnderConstruction>(e) || !Owned(em, e)) return null;
            var me = GameSettings.LocalPlayerFaction;
            var list = new List<ActionButton>();
            var bays = em.GetBuffer<ForgeBay>(e, true);
            int lowest = -1;
            for (int i = 0; i < bays.Length; i++)
            {
                var bay = bays[i];
                GreatForgeSystem.PerMinute(em, e, i, out var spend, out var earn);
                var next = GreatForge.Next(bay.Recipe);
                list.Add(new ActionButton
                {
                    Id = BayPrefix + i,
                    Label = string.Format(Loc.T("Bay {0}: {1}"), i + 1, Loc.T(GreatForge.RecipeName(bay.Recipe)))
                            + " " + RomanLevel(bay.Level),
                    Tooltip = string.Format(Loc.T("Bay {0}, level {1}"), i + 1, bay.Level) + "\n"
                              + (bay.Recipe == ForgeRecipe.Hold ? Loc.T("Idle — spends and makes nothing.")
                                  : PerMinute(spend, "-") + "  ->  " + PerMinute(earn, "+") + " " + Loc.T("per minute"))
                              + "\n" + string.Format(Loc.T("Click: switch to {0}."), Loc.T(GreatForge.RecipeName(next)))
                              + (bay.Recipe == ForgeRecipe.Soulforge ? "\n" + Loc.T("Feeds on the slaves crewing the Forge.") : ""),
                    Enabled = true,
                    CanAfford = true,
                });
                if (bay.Level < 3 && (lowest < 0 || bay.Level < bays[lowest].Level)) lowest = i;
            }

            if (GreatForge.CanAddBay(em, e))
            {
                var cost = GreatForge.NextBayCost(em, e);
                list.Add(new ActionButton
                {
                    Id = AddBayId, Label = Loc.T("Add Bay"), Cost = cost,
                    Tooltip = Loc.T("Build another bay — each one costs more than the last."),
                    Enabled = true, CanAfford = FactionEconomy.CanAfford(em, me, cost),
                });
            }
            else if (lowest >= 0 && GreatForge.TryUpgradeCost(em, e, lowest, out var up))
            {
                list.Add(new ActionButton
                {
                    Id = UpgradeBayPrefix + lowest,
                    Label = string.Format(Loc.T("Upgrade Bay {0}"), lowest + 1), Cost = up,
                    Tooltip = Loc.T("Raise the bay's level: it works faster."),
                    Enabled = true, CanAfford = FactionEconomy.CanAfford(em, me, up),
                });
            }
            AddCrew(em, e, list);
            return list;
        }

        /// <summary>What a crewed building earns a minute as it is worked now, and
        /// of which resource. The Forge names what its bays earn most of. False
        /// for a building that takes no crew.</summary>
        public static bool CrewYield(EntityManager em, Entity e, out string resource, out float perMinute)
        {
            resource = "Supplies";
            perMinute = 0f;
            if (!em.HasComponent<ExtractorCrew>(e)) return false;
            if (em.HasBuffer<ForgeBay>(e))
            {
                int iron = 0, veilstone = 0;
                for (int i = 0; i < em.GetBuffer<ForgeBay>(e, true).Length; i++)
                {
                    GreatForgeSystem.PerMinute(em, e, i, out _, out var earn);
                    iron += earn.Iron;
                    veilstone += earn.Veilstone;
                }
                resource = iron > veilstone ? "Iron" : "Veilstone";
                perMinute = System.Math.Max(iron, veilstone);
                return true;
            }
            var r = Drove.ResourceOf(em, e);
            if (r == DroveResource.None) return false;
            var y = TheWaningBorder.World.TerritoryIncomeSystem.BuildingYieldForDisplay(em, e);
            resource = r.ToString();
            perMinute = r == DroveResource.Supplies ? y.Supplies : r == DroveResource.Iron ? y.Iron : y.Veilstone;
            return true;
        }

        /// <summary>"Brings in 75 Iron a minute with the slaves inside now."</summary>
        public static string CrewYieldLine(EntityManager em, Entity e)
            => CrewYield(em, e, out string res, out float n)
                ? string.Format(Loc.T("Brings in {0:0} {1} a minute with the slaves inside now."), n, Loc.T(res)) : "";

        private const string CrewLessId = "Crew_Less", CrewMoreId = "Crew_More";

        /// <summary>The Forge's own crew: one more, one fewer.</summary>
        private static void AddCrew(EntityManager em, Entity e, List<ActionButton> list)
        {
            if (!Drove.CanCrew(em, e)) return;
            var c = em.GetComponentData<ExtractorCrew>(e);
            string state = string.Format(Loc.T("{0} of {1} slaves at work, {2} wanted."), c.Count, c.Slots, c.Wanted)
                           + "\n" + CrewYieldLine(em, e)
                           + "\n" + Loc.T("The Forge works only as hard as its crew is full.");
            list.Add(new ActionButton
            {
                Id = CrewMoreId, Label = "+", Icon = ActionIcons.Plus(),
                Tooltip = "<b>" + Loc.T("One more slave") + "</b>\n" + state, Enabled = c.Wanted < c.Slots, CanAfford = true,
            });
            list.Add(new ActionButton
            {
                Id = CrewLessId, Label = "-", Icon = ActionIcons.Minus(),
                Tooltip = "<b>" + Loc.T("One slave fewer") + "</b>\n" + state, Enabled = c.Wanted > 0, CanAfford = true,
            });
        }

        /// <summary>The totem's rite buttons, or null when <paramref name="e"/> is not an owned, finished War Totem.</summary>
        public static List<ActionButton> TotemButtons(EntityManager em, Entity e)
        {
            if (!em.HasComponent<WarTotemTag>(e) || em.HasComponent<UnderConstruction>(e) || !Owned(em, e)) return null;
            if (!em.HasComponent<TotemLifetime>(e) || !em.HasComponent<TotemFervor>(e)) return new List<ActionButton>();
            var life = em.GetComponentData<TotemLifetime>(e);
            float stored = em.GetComponentData<TotemFervor>(e).Value;
            string state = string.Format(Loc.T("{0} — tier {1}. Stored blood {2:0}, drunk in all {3:0}."),
                Loc.T(WarTotemRites.TierName(life.Tier)), life.Tier, stored, life.Lifetime);
            var list = new List<ActionButton>();
            for (int r = 0; r < 4; r++)
            {
                var rite = (TotemRite)r;
                bool tierOk = life.Tier >= WarTotemRites.MinTier(rite);
                bool running = life.RiteRemaining > 0f && life.ActiveRite == rite;
                string tip = Loc.T(WarTotemRites.RiteName(rite)) + "\n" + Loc.T(RiteText(rite)) + "\n"
                             + string.Format(Loc.T("Costs {0:0} stored blood."), WarTotemRites.Cost(rite)) + "\n" + state;
                if (!tierOk) tip += "\n" + string.Format(Loc.T("Needs a tier {0} totem."), WarTotemRites.MinTier(rite));
                else if (running) tip += "\n" + Loc.T("Running.");
                else if (life.RiteCooldown > 0f) tip += "\n" + string.Format(Loc.T("Ready in {0:0} s."), life.RiteCooldown);
                list.Add(new ActionButton
                {
                    Id = RitePrefix + r,
                    Label = running ? "> " + Loc.T(WarTotemRites.RiteName(rite)) : Loc.T(WarTotemRites.RiteName(rite)),
                    Tooltip = tip,
                    Enabled = WarTotemRites.CanBegin(em, e, rite),
                    CanAfford = stored >= WarTotemRites.Cost(rite),
                });
            }
            return list;
        }

        private const string DrawId = "Ritual_Draw";
        private const string CancelId = "Ritual_Cancel";
        private const string PathPrefix = "Ritual_Path_";

        /// <summary>A ritual building's great unit and path add-ons (amendment 2026-12-20), or null.</summary>
        public static List<ActionButton> RitualButtons(EntityManager em, Entity e)
        {
            var d = Rituals.DefOf(em, e);
            if (d == null || !em.HasComponent<RitualHall>(e) || !Owned(em, e)) return null;
            var me = GameSettings.LocalPlayerFaction;
            var s = em.GetComponentData<RitualHall>(e);
            var unit = TechCatalog.Unit(d.unit);
            string name = Loc.T(unit.name);
            var list = new List<ActionButton>();
            bool fallen = s.Fallen != 0;
            int need = Rituals.Needed(em, e, d, s);

            if (s.Stage != RitualStage.Idle)
                list.Add(new ActionButton
                {
                    Id = CancelId,
                    Label = s.Stage == RitualStage.Gathering
                        ? string.Format(Loc.T("Blood {0}/{1}"), s.Given, need)
                        : string.Format(Loc.T("Rising in {0:0} s"), s.Left),
                    Tooltip = name + "\n" + (s.Stage == RitualStage.Gathering
                            ? Loc.T("Blood comes out of your Blood Pools as they fill. Idle slaves walk in by themselves, and slaves or Thralls right-clicked onto this building count too.")
                            : Loc.T("The ritual is under way."))
                        + (!fallen ? "\n" + Loc.T("Click: call it off. The price comes back, the dead do not.")
                            : s.Stage == RitualStage.Gathering ? "\n" + Loc.T("Click: stop calling slaves. Those already given still count.") : ""),
                    Enabled = !fallen || s.Stage == RitualStage.Gathering, CanAfford = true,
                });
            else if (fallen)
                list.Add(new ActionButton
                {
                    Id = DrawId,
                    Label = string.Format(Loc.T("Revive {0} {1}/{2}"), name, s.Given, need),
                    Tooltip = string.Format(Loc.T("{0} is dead. {1} blood and {2:0} seconds of ritual bring it back with everything built onto this building. It costs no resources."),
                            name, need, d.seconds)
                        + "\n" + string.Format(Loc.T("Your Blood Pools hold {0}."), Rituals.BloodHeld(em, me))
                        + "\n" + Loc.T("Click: take the blood from your pools and call every idle slave still needed. Or right-click this building with slaves or Thralls."),
                    Enabled = true, CanAfford = true,
                });
            else
            {
                bool stands = Rituals.UnitAlive(em, s);
                int pop = Rituals.Population(d);
                bool room = TheWaningBorder.Training.TrainingSystem.HasPopulationCapacity(em, me, pop, 0);
                var cost = Rituals.DrawCost(d);
                list.Add(new ActionButton
                {
                    Id = DrawId, Cost = cost,
                    Label = stands ? string.Format(Loc.T("{0} stands"), name)
                        : string.Format(Loc.T("Draw {0}"), name) + "\n" + string.Format(Loc.T("Blood {0}"), need),
                    Tooltip = name + "\n" + Loc.T(unit.description) + "\n"
                        + string.Format(Loc.T("Costs its price and {0} blood, then {1:0} seconds of ritual. Your Blood Pools hold {2}; what is missing is taken as the pools fill, or from slaves and Thralls sent here. One for each building; if the building falls, it falls too."),
                            need, d.seconds, Rituals.BloodHeld(em, me))
                        + "\n" + string.Format(Loc.T("It takes {0} population, and keeps it while it lies dead."), pop)
                        + (stands ? "\n" + Loc.T("Its great unit still stands") : !room ? "\n" + Loc.T("Not enough room in the population for its great unit") : ""),
                    Enabled = !stands && room, CanAfford = FactionEconomy.CanAfford(em, me, cost),
                });
            }

            if (d.borrows) Borrowed(em, e, d, s, list);
            else
                for (int i = 0; i < d.paths.Length; i++)
                {
                    var p = d.paths[i];
                    byte id = (byte)(i + 1);
                    if (s.Path != 0 && s.Path != id || s.RankPath != 0 && s.RankPath != id) continue;
                    bool building = s.RankPath == id, done = s.Rank >= p.ranks.Length;
                    var rank = p.ranks[System.Math.Min(s.Rank, p.ranks.Length - 1)];
                    var cost = Rituals.RankCost(rank);
                    string next = Loc.T(p.displayName) + " " + RomanLevel((byte)System.Math.Min(s.Rank + 1, p.ranks.Length));
                    list.Add(new ActionButton
                    {
                        Id = PathPrefix + id, Cost = building || done ? default : cost,
                        Label = building ? string.Format("{0}\n{1:0} s", next, s.RankLeft) : next,
                        Tooltip = next + "\n" + Loc.T(p.description) + "\n" + Loc.T(BoundBindings.Get(BoundBindings.IndexOf(rank.binding)).description)
                            + "\n" + (done ? Loc.T("Complete") : s.Path == 0
                                ? Loc.T("This building takes one path only. To change it, demolish the building.")
                                : Loc.T("The unit puts it on at this building, out of a fight.")),
                        Enabled = !building && !done, CanAfford = FactionEconomy.CanAfford(em, me, cost),
                    });
                }
            return list;
        }

        /// <summary>The Keep's giant: its relic, or a path built on another ritual building.</summary>
        private static void Borrowed(EntityManager em, Entity e, RitualDef d, RitualHall s, List<ActionButton> list)
        {
            void Add(byte id, string name, string text)
            {
                string no = Rituals.RefusePath(em, e, id);
                list.Add(new ActionButton
                {
                    Id = PathPrefix + id, Label = s.Path == id ? "> " + name : name,
                    Tooltip = name + "\n" + text + "\n" + (no == null ? Loc.T("Choose it before the giant is drawn.") : Loc.T(no)),
                    Enabled = no == null, CanAfford = true,
                });
            }
            var relic = BoundBindings.Get(BoundBindings.IndexOf(d.relic));
            Add(0, Loc.T(relic.displayName), Loc.T(relic.description));
            var all = Rituals.Cfg.rituals;
            for (int r = 0; r < all.Length; r++)
            {
                if (all[r].borrows) continue;
                for (int i = 0; i < all[r].paths.Length; i++)
                    if (Rituals.RankOwned(em, GameSettings.LocalPlayerFaction, all[r], i) > 0)
                        Add(Rituals.Borrow(r, i), Loc.T(all[r].paths[i].displayName), Loc.T(all[r].paths[i].description));
            }
        }

        /// <summary>The Blood Pool's store, as a cell that does nothing, or null.</summary>
        public static List<ActionButton> PoolButtons(EntityManager em, Entity e)
        {
            if (!em.HasComponent<BloodPoolState>(e) || em.HasComponent<UnderConstruction>(e) || !Owned(em, e)) return null;
            return new List<ActionButton>
            {
                new ActionButton
                {
                    Id = "Ritual_Pool",
                    Label = string.Format(Loc.T("Blood {0:0.#}/{1:0}"), em.GetComponentData<BloodPoolState>(e).Stored, Rituals.Cfg.poolCapacity),
                    Tooltip = Loc.T("Holds the blood of sacrifices. Rituals spend it before they call slaves, and while it is full every great unit regains Glow faster. Blood spilled nearby runs in. Right-click it with slaves or Thralls to throw them in."),
                    Enabled = false, CanAfford = true,
                },
            };
        }

        private const string SanctuaryTradeId = "SanctuaryTrade";

        /// <summary>The Runai Sanctuary's RP-for-veilstone trade (Age_1_Runai.md §5.1),
        /// or null when <paramref name="e"/> is not an owned, finished Sanctuary.
        /// It rides the same order channel as the Feraldis buttons.</summary>
        public static List<ActionButton> SanctuaryButtons(EntityManager em, Entity e)
        {
            if (!em.HasComponent<RunaiSanctuaryTag>(e) || em.HasComponent<UnderConstruction>(e) || !Owned(em, e)) return null;
            var cfg = TheWaningBorder.Runai.RunaiSanctuarySystem.Cfg;
            int have = FactionReligionPointsHelper.GetBalance(em, GameSettings.LocalPlayerFaction);
            return new List<ActionButton>
            {
                new ActionButton
                {
                    Id = SanctuaryTradeId,
                    Label = Loc.T("Trade for Veilstone"),
                    Tooltip = string.Format(Loc.T("Spend {0} religion points for {1} veilstone. You have {2}."),
                                            cfg.rpPerTrade, cfg.veilstonePerTrade, have),
                    Enabled = true,
                    CanAfford = TheWaningBorder.Runai.RunaiSanctuarySystem.CanTrade(em, e),
                },
            };
        }

        /// <summary>Run a Feraldis button. True when the id was one of ours.</summary>
        public static bool TryExecute(EntityManager em, Entity e, string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            if (id == DrawId || id == CancelId)
            {
                CommandRouter.IssueFeraldisOrder(em, e, Entity.Null, id == DrawId ? FeraldisOp.RitualDraw : FeraldisOp.RitualCancel);
                return true;
            }
            if (id.StartsWith(PathPrefix, System.StringComparison.Ordinal)
                && byte.TryParse(id.Substring(PathPrefix.Length), out byte path))
            {
                CommandRouter.IssueFeraldisOrder(em, e, Entity.Null, FeraldisOp.RitualPath, path);
                return true;
            }
            if (id == CrewLessId || id == CrewMoreId)
            {
                if (Drove.CanCrew(em, e))
                    CommandRouter.IssueFeraldisOrder(em, e, Entity.Null, FeraldisOp.CrewWanted,
                        System.Math.Max(0, em.GetComponentData<ExtractorCrew>(e).Wanted + (id == CrewMoreId ? 1 : -1)));
                return true;
            }
            if (id == SanctuaryTradeId)
            {
                CommandRouter.IssueFeraldisOrder(em, e, Entity.Null, FeraldisOp.SanctuaryTrade);
                return true;
            }
            if (id.StartsWith(BayPrefix, System.StringComparison.Ordinal)
                && int.TryParse(id.Substring(BayPrefix.Length), out int bay))
            {
                if (!em.HasBuffer<ForgeBay>(e)) return true;
                var bays = em.GetBuffer<ForgeBay>(e, true);
                if (bay < 0 || bay >= bays.Length) return true;
                int next = (int)GreatForge.Next(bays[bay].Recipe);
                CommandRouter.IssueFeraldisOrder(em, e, Entity.Null, FeraldisOp.ForgeSetRecipe, bay * 8 + next);
                return true;
            }
            if (id == AddBayId)
            {
                CommandRouter.IssueFeraldisOrder(em, e, Entity.Null, FeraldisOp.ForgeAddBay);
                return true;
            }
            if (id.StartsWith(UpgradeBayPrefix, System.StringComparison.Ordinal)
                && int.TryParse(id.Substring(UpgradeBayPrefix.Length), out int ub))
            {
                CommandRouter.IssueFeraldisOrder(em, e, Entity.Null, FeraldisOp.ForgeUpgradeBay, ub);
                return true;
            }
            if (id.StartsWith(RitePrefix, System.StringComparison.Ordinal)
                && int.TryParse(id.Substring(RitePrefix.Length), out int rite))
            {
                CommandRouter.IssueFeraldisOrder(em, e, Entity.Null, FeraldisOp.TotemRite, rite);
                return true;
            }
            return false;
        }

        private static string RiteText(TotemRite r) => r switch
        {
            TotemRite.Bloodlust => "Allies in range attack faster.",
            TotemRite.Hunger => "Allies in range heal over time.",
            TotemRite.RedMist => "Allies in range cannot drop below 1 HP.",
            _ => "The whole radius counts as blood.",
        };

        private static bool Owned(EntityManager em, Entity e)
            => em.HasComponent<FactionTag>(e) && em.GetComponentData<FactionTag>(e).Value == GameSettings.LocalPlayerFaction;

        private static string RomanLevel(byte l) => l switch { 2 => "II", 3 => "III", _ => "I" };

        private static string PerMinute(Cost c, string sign)
        {
            var parts = new List<string>();
            if (c.Supplies > 0) parts.Add(sign + c.Supplies + " " + Loc.T("supplies"));
            if (c.Iron > 0) parts.Add(sign + c.Iron + " " + Loc.T("iron"));
            if (c.Veilstone > 0) parts.Add(sign + c.Veilstone + " " + Loc.T("veilstone"));
            return parts.Count == 0 ? Loc.T("nothing") : string.Join(", ", parts);
        }
    }
}
