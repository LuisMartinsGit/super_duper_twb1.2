// FieldGuidePages.Game.cs
// The pages of the Field Guide that are read from the game itself: the tech tree
// from the units', buildings' and technologies' own assets (TechCatalog, with the
// gates the panels use), the sects from their tables, and the heroes' last
// abilities from the ability cards.

using System.Collections.Generic;
using UnityEngine;
using TheWaningBorder.Abilities;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.Data;
using TheWaningBorder.Economy;
using TheWaningBorder.UI.Data;

namespace TheWaningBorder.UI.Ingame
{
    internal static partial class FieldGuidePages
    {
        private const int TopLevel = 3;

        // Whose columns stand on which page of the tree, by building id.
        private static readonly string[] FirstHalls = { "Fortress", "Barracks", "TempleOfRidan", "Mine" };
        private static readonly string[] FirstBuildings = { "Hut", "GatherersHut", "VeilstoneMine", "Lookout", "Palisade" };
        private static readonly string[] ArmyHalls = { "Fortress", "Barracks", "ArcheryRange", "Alanthor_RoyalStable", "Alanthor_SiegeYard" };
        private static readonly string[] OtherHalls = { "GatherersHut", "Mine", "Alanthor_Wall", "VaultOfAlmierra", "TempleOfRidan" };
        private static readonly (string Id, byte Culture)[] Landmarks =
        {
            ("VaultOfAlmierra", Cultures.Alanthor), ("FiendstoneKeep", Cultures.Feraldis), ("ThessarasCrossing", Cultures.Runai),
        };

        // ── pictures ──

        internal static Sprite BuildingPicture(string id, byte culture, int level)
            => Portraits.Of(ActionIcons.Building(id, level > 0 ? culture : Cultures.None, level));

        internal static Sprite UnitPicture(string id, int level)
        {
            var tex = ActionIcons.Unit(id, level);
            if (tex == null && level < TopLevel) tex = ActionIcons.Unit(id, TopLevel);
            if (tex == null) tex = ActionIcons.Unit(CultureGate.BaseUnit(id), 0);
            return Portraits.Of(tex);
        }

        /// <summary>How much larger a picture has to be drawn for its figure to stand as large
        /// as the others. The foot soldiers of Alanthor are portraits; riders, heroes and
        /// the people of Age 0 stand whole and small in the middle of theirs.</summary>
        internal static float Closer(Sprite picture)
        {
            if (picture == null) return 1f;
            string n = picture.name;
            bool small = n.EndsWith("_L0", System.StringComparison.Ordinal) && n != "Alanthor_Scout_L0"
                || n.Contains("Outrider") || n.Contains("Cataphract");
            return small ? 1.45f : 1f;
        }

        // ── the tech tree ──

        private static void Tree(GuideChapter c)
        {
            var first = new List<GuideColumn>();
            foreach (var id in FirstHalls)
            {
                var col = Column(id, Cultures.None, 0);
                if (col == null) continue;
                Units(col, id, Cultures.None);
                // The Temple's research waits for the sects (OtherHalls).
                if (id != "TempleOfRidan") Research(col, id, Cultures.None, 0, null);
                first.Add(col);
            }
            var rest = new GuideColumn { Head = Loc.T("Other buildings"), Picture = BuildingPicture("Hut", Cultures.None, 0) };
            foreach (var id in FirstBuildings)
                if (TechCatalog.TryGetBuilding(id, out var b)) rest.Lines.Add(new GuideLine { Text = Loc.T(b.name) });
            rest.Lines.Add(new GuideLine { Head = true, Text = Loc.T("The way to Age 1") });
            foreach (var (id, culture) in Landmarks)
                if (GameEdition.Allows(culture) && TechCatalog.TryGetBuilding(id, out var b))
                    rest.Lines.Add(new GuideLine { Text = Loc.T(b.name) });
            first.Add(rest);
            Page(c, "T1", Loc.T("Age 0"), "Everyone begins with these.", first);

            string who = Loc.T(CultureConfig.Names[Cultures.Alanthor]);
            var units = new List<GuideColumn>();
            var army = new List<GuideColumn>();
            foreach (var id in ArmyHalls)
            {
                var u = Column(id, Cultures.Alanthor, 1);
                if (u == null) continue;
                Units(u, id, Cultures.Alanthor);
                units.Add(u);
                var r = Column(id, Cultures.Alanthor, 1);
                Research(r, id, Cultures.Alanthor, TopLevel, "Level {0}");
                army.Add(r);
            }
            Page(c, "T2", string.Format(Loc.T("{0}: soldiers"), who), "Who is trained where, and from which level of the building on.", units);
            Page(c, "T3", string.Format(Loc.T("{0}: research for the army"), who), "What each building has to teach, level by level.", army);

            var other = new List<GuideColumn>();
            foreach (var id in OtherHalls)
            {
                var col = Column(id, Cultures.Alanthor, 1);
                if (col == null) continue;
                Research(col, id, Cultures.Alanthor, TopLevel, id == "TempleOfRidan" ? "Sects at level {0}" : "Level {0}");
                if (col.Lines.Count > 0) other.Add(col);
            }
            Page(c, "T4", string.Format(Loc.T("{0}: the other research"), who), "Economy, walls and faith.", other);
        }

        private static void Page(GuideChapter c, string id, string title, string lede, List<GuideColumn> columns)
        {
            if (columns.Count == 0) return;
            var p = c.Page(id, title, lede);
            p.Parts.Add(new GuidePart { Kind = GuideKind.Columns, Columns = columns.Count, Tree = columns });
        }

        /// <summary>A building as this culture builds and names it.</summary>
        private static GuideColumn Column(string id, byte culture, int level)
        {
            if (!TechCatalog.TryGetBuilding(id, out var b)) return null;
            string name = TechCatalog.TryGetBuildingLevel(culture, id, 1, out var own) && !string.IsNullOrEmpty(own.displayName)
                ? own.displayName : b.name;
            return new GuideColumn { Head = Loc.T(name), Picture = BuildingPicture(id, culture, level) };
        }

        private static void Units(GuideColumn col, string buildingId, byte culture)
        {
            if (!TechCatalog.TryGetBuilding(buildingId, out var b) || b.trains == null) return;
            for (int level = 1; level <= TopLevel; level++)
            {
                bool headed = culture == Cultures.None;      // Age 0 has no levels
                foreach (var id in b.trains)
                {
                    if (!CultureGate.CanFactionTrain(id, culture) || CultureGate.IsSupersededByCulture(id, culture)) continue;
                    if (!TechCatalog.TryGetUnit(id, out var u) || Mathf.Max(1, u.minBuildingLevel) != level) continue;
                    if (!headed)
                    {
                        col.Lines.Add(new GuideLine { Head = true, Text = string.Format(Loc.T("Level {0}"), level) });
                        headed = true;
                    }
                    col.Lines.Add(new GuideLine { Text = Loc.T(u.name), Picture = UnitPicture(id, level) });
                }
            }
        }

        /// <summary>What is researched there, under the level that opens it. Without a
        /// heading: only what a building without levels offers everyone.</summary>
        private static void Research(GuideColumn col, string buildingId, byte culture, int upTo, string heading)
        {
            if (!TechCatalog.TryGetBuilding(buildingId, out var b) || b.research == null) return;
            var found = new List<(int Step, string Name)>();
            bool levels = false;
            foreach (var id in b.research)
                if (TechCatalog.TryGetTechnology(id, out var t) && t.minBuildingLevel > 1 && TechCatalog.CultureAllows(t, culture)) levels = true;
            for (int level = heading == null ? 0 : 1; level <= Mathf.Max(upTo, 0); level++)
            {
                found.Clear();
                foreach (var id in b.research)
                {
                    if (TechCatalog.IsGrantedByLevel(id) || !TechCatalog.TryGetTechnology(id, out var t)) continue;
                    if (!TechCatalog.CultureAllows(t, culture)) continue;
                    if ((heading == null ? t.minBuildingLevel : Mathf.Max(1, t.minBuildingLevel)) != level) continue;
                    found.Add((Steps(t), Loc.T(t.name)));
                }
                if (found.Count == 0) continue;
                // What another one leads to stands after it.
                found.Sort((x, y) => x.Step != y.Step ? x.Step.CompareTo(y.Step)
                    : string.Compare(x.Name, y.Name, System.StringComparison.CurrentCulture));
                col.Lines.Add(new GuideLine { Head = true, Text = heading == null || !levels ? Loc.T("Research") : string.Format(Loc.T(heading), level) });
                foreach (var f in found) col.Lines.Add(new GuideLine { Text = f.Name });
            }
        }

        /// <summary>How many others have to be researched first.</summary>
        private static int Steps(TechnologyDef t)
        {
            int n = 0;
            while (n < 8 && t.prerequisites != null && t.prerequisites.Length > 0
                   && TechCatalog.TryGetTechnology(t.prerequisites[0], out var before)) { t = before; n++; }
            return n;
        }

        /// <summary>The landmarks this edition has, and whose they are.</summary>
        private static GuideItem[] LandmarkItems()
        {
            var items = new List<GuideItem>();
            foreach (var (id, culture) in Landmarks)
                if (GameEdition.Allows(culture) && TechCatalog.TryGetBuilding(id, out var b))
                    items.Add(new GuideItem { Picture = BuildingPicture(id, Cultures.None, 0), Icon = "pillar", Head = Loc.T(b.name), Sub = Loc.T(CultureConfig.Names[culture]) });
            return items.ToArray();
        }

        // ── the sects ──

        private static void Sects(GuideChapter c)
        {
            for (int k = 0; k < 3; k++)
            {
                var cluster = (SectCluster)k;
                if (!SectConfig.ClusterInEdition(cluster)) continue;
                string culture = Loc.T(CultureConfig.Names[SectConfig.CultureOfCluster(cluster)]);
                string house = Loc.T(SectConfig.ClusterDisplayName(cluster));
                var items = new List<GuideItem>();
                for (int i = 0; i < SectConfig.SectCount; i++)
                {
                    string sect = SectConfig.IdAt(i);
                    if (SectConfig.ClusterOf(sect) != cluster) continue;
                    items.Add(new GuideItem
                    {
                        Icon = SectSigns.Emblem(sect), Head = SectInfo.ShortName(sect), Sub = SectSigns.Role(sect), Text = SectText(sect),
                    });
                }
                if (items.Count == 0) continue;
                c.Page("21" + (k == 0 ? "" : ((char)('a' + k)).ToString()),
                        house == culture ? string.Format(Loc.T("The sects of {0}"), culture) : house,
                        string.Format(Loc.T("The four sects of {0}, and who serves them."), culture))
                    .Tiles(2, items.ToArray());
            }
        }

        private static string SectText(string sect)
        {
            var s = new System.Text.StringBuilder();
            void Row(string what, string names)
            {
                if (string.IsNullOrEmpty(names)) return;
                if (s.Length > 0) s.Append('\n');
                s.Append("<b>").Append(Loc.T(what)).Append("</b>  ").Append(names);
            }
            string powers = "", last = null;
            for (int slot = 1; slot <= 3; slot++)
            {
                string name = SectLeverEffects.ActiveOf(sect, slot, 1).Name;
                if (name == null || name == last) continue;      // one power that only grows stronger
                last = name;
                powers += (powers.Length > 0 ? ", " : "") + Loc.T(name);
            }
            Row("Powers", powers);
            string hall = SectConfig.BuildingIdFor(sect);
            Row("Building", BuildingName(hall));
            Row("Soldiers", hall != null ? UnitName(SectConfig.UnitIdFor(sect)) : null);
            Row("Hero", UnitName(SectConfig.HeroIdFor(sect)));
            if (hall != null && TechCatalog.TryGetBuilding(hall, out var b) && b.research != null)
            {
                string all = "";
                foreach (var id in b.research)
                    if (TechCatalog.TryGetTechnology(id, out var t)) all += (all.Length > 0 ? ", " : "") + Loc.T(t.name);
                Row("Research", all);
            }
            return s.ToString();
        }

        private static string BuildingName(string id)
            => id != null && TechCatalog.TryGetBuilding(id, out var b) ? Loc.T(b.name) : null;

        private static string UnitName(string id)
            => id != null && TechCatalog.TryGetUnit(id, out var u) ? Loc.T(u.name) : null;

        // ── the heroes' last abilities ──

        /// <summary>What each last ability does, in one sentence (docs/Design/Heroes.md § 3).</summary>
        private static readonly Dictionary<string, string> LastWords = new Dictionary<string, string>
        {
            ["Call to the Banners"] = "A great army of veterans gathers round the king and fights for a time.",
            ["Foreclosure"] = "A large share of every enemy's stores becomes yours.",
            ["Stop the Hours"] = "Every enemy on the map stands frozen, and enemy heroes lose their abilities for a while.",
            ["The Great Rewind"] = "Your whole army is healed, and those who have just fallen come back.",
            ["The Realm Holds"] = "Enemies on your ground lose most of their health, and nothing can hurt your buildings for a time.",
            ["Windfall"] = "For a time every death near him pays you a part of its price, his own side's too.",
            ["Blood Oath"] = "For a time your whole army fights in a frenzy and cannot die.",
            ["The Last Levy"] = "Every Slave takes up arms where it stands and fights for a minute; those who live to the end of it die.",
            ["The World Alight"] = "Every enemy unit on the map burns, and all spilt blood catches fire.",
            ["Let It Fall"] = "Every enemy building in a wide circle crumbles; a capital, a landmark or a Temple loses half of what it has left.",
            ["The Full Account"] = "All the damage your enemies did to you in the last minute goes back to those who did it.",
            ["Exodus"] = "Your whole army crosses the map to the place you choose.",
        };

        private static void LastAbilities(GuidePage page)
        {
            var items = new List<GuideItem>();
            var seen = new HashSet<string>();
            // Whoever a building of this edition trains: a hero nobody trains is not in the game.
            foreach (var b in TechCatalog.GetAllBuildings())
            {
                if (b?.trains == null) continue;
                string sect = SectConfig.SectIdForBuilding(b.id);
                if (sect != null && !SectConfig.IsInEdition(sect)) continue;
                foreach (var id in b.trains)
                {
                    if (!GameEdition.Allows(CultureGate.RequiredCultureForUnit(id)) || !TechCatalog.TryGetUnit(id, out var u) || u.abilities == null) continue;
                    foreach (var name in u.abilities)
                    {
                        if (AbilityCatalog.IndexOf(name) < 0 || !AbilityCatalog.Get(name).IsUltimate || !seen.Add(id)) continue;
                        items.Add(new GuideItem
                        {
                            Picture = UnitPicture(id, 0), Icon = "crown_2", Head = Loc.T(u.name), Sub = Loc.T(name),
                            Text = LastWords.TryGetValue(name, out var says) ? Loc.T(says) : "",
                        });
                    }
                }
            }
            page.Points(2, items.ToArray());
        }
    }
}
