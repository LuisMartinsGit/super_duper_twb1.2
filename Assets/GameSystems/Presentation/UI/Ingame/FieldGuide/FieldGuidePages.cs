// FieldGuidePages.cs
// What the Field Guide says: the rules of the game in short pages, chapter by
// chapter. The words are here in English and in Loc.Pt.FieldGuide.cs in
// Portuguese. Whatever the game can tell by itself (who is trained where, what a
// building's level opens, the sects, the heroes' last abilities, the keys as the
// player has set them) is read from it when the guide opens
// (FieldGuidePages.Game.cs), so those pages cannot fall behind it.
//
// The rules told here are those of docs/Design: change them there first. The
// pages name no balance numbers (GAME_MANUAL.md has the same rule); where one is
// wanted, the panel at the bottom of the screen shows the live one.

using System.Collections.Generic;
using UnityEngine;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.Input;

namespace TheWaningBorder.UI.Ingame
{
    /// <summary>How the entries of a part are laid out.</summary>
    internal enum GuideKind : byte { Tiles, Steps, Points, Keys, Wheel, Meter, HeroBar, Columns, Note }

    internal sealed class GuideItem
    {
        public string Icon;              // a pictogram in the look's metal ...
        public string Piece;             // ... or a piece of the look (the resources)
        public Sprite Picture;           // ... or a picture the game made of its own model
        public string Head, Sub, Text;
        public string[] Keys;            // what is pressed (a line of keys)
    }

    /// <summary>One line of a column of the tech tree.</summary>
    internal struct GuideLine
    {
        public string Text;
        public Sprite Picture;
        public bool Head;
    }

    internal sealed class GuideColumn
    {
        public string Head;
        public Sprite Picture;
        public readonly List<GuideLine> Lines = new List<GuideLine>();
    }

    internal sealed class GuidePart
    {
        public GuideKind Kind;
        public int Columns = 1;
        public GuideItem[] Items;
        public List<GuideColumn> Tree;
        public string Text;
    }

    internal sealed class GuidePage
    {
        /// <summary>What a tutorial step calls the page by (TutorialDirector).</summary>
        public string Id;
        public string Title, Lede;
        public GuideChapter Chapter;
        public readonly List<GuidePart> Parts = new List<GuidePart>();

        public GuidePage Add(GuideKind kind, int columns, params GuideItem[] items)
        {
            Parts.Add(new GuidePart { Kind = kind, Columns = columns, Items = items });
            return this;
        }

        public GuidePage Tiles(int columns, params GuideItem[] items) => Add(GuideKind.Tiles, columns, items);
        public GuidePage Steps(params GuideItem[] items) => Add(GuideKind.Steps, items.Length, items);
        public GuidePage Points(int columns, params GuideItem[] items) => Add(GuideKind.Points, columns, items);
        public GuidePage Keys(params GuideItem[] items) => Add(GuideKind.Keys, 2, items);

        public GuidePage Note(string text)
        {
            Parts.Add(new GuidePart { Kind = GuideKind.Note, Text = text });
            return this;
        }
    }

    internal sealed class GuideChapter
    {
        public string Name;
        public readonly List<GuidePage> Pages = new List<GuidePage>();

        public GuidePage Page(string id, string title, string lede)
        {
            var p = new GuidePage { Id = id, Title = Loc.T(title), Lede = Loc.T(lede), Chapter = this };
            Pages.Add(p);
            return p;
        }
    }

    internal static partial class FieldGuidePages
    {
        /// <summary>The whole guide, in the language and with the keys of now.</summary>
        public static List<GuideChapter> Build()
        {
            var all = new List<GuideChapter>();
            GuideChapter New(string name)
            {
                var c = new GuideChapter { Name = Loc.T(name) };
                all.Add(c);
                return c;
            }
            Controls(New("Controls"));
            Economy(New("Economy"));
            Army(New("Army"));
            Culture(New("Culture"));
            Territory(New("Territory"));
            Curse(New("The curse"));
            Religion(New("Religion"));
            Heroes(New("Heroes and victory"));
            Tree(New("Tech tree"));
            return all;
        }

        private static GuideItem I(string icon, string head, string text)
            => new GuideItem { Icon = icon, Head = Loc.T(head), Text = Loc.T(text) };

        private static GuideItem Res(string resource, string text)
            => new GuideItem { Piece = "res_" + resource, Head = Loc.T(resource), Text = Loc.T(text) };

        private static GuideItem Bld(string id, int level, string head, string text)
            => new GuideItem { Picture = BuildingPicture(id, Cultures.Alanthor, level), Head = Loc.T(head), Text = Loc.T(text) };

        /// <summary>A line of keys: the text, then what is pressed.</summary>
        private static GuideItem K(string text, params string[] keys) => new GuideItem { Text = text, Keys = keys };

        private static string Key(KeyAction action) => KeyBindings.NameOf(KeyBindings.Get(action));

        /// <summary>The four keys that move the view: "Arrow keys", or the player's own four.</summary>
        private static string PanKeys()
        {
            var up = KeyBindings.Get(KeyAction.PanUp);
            if (up == KeyCode.UpArrow && KeyBindings.Get(KeyAction.PanDown) == KeyCode.DownArrow
                && KeyBindings.Get(KeyAction.PanLeft) == KeyCode.LeftArrow && KeyBindings.Get(KeyAction.PanRight) == KeyCode.RightArrow)
                return Loc.T("Arrow keys");
            return Key(KeyAction.PanUp) + " " + Key(KeyAction.PanLeft) + " " + Key(KeyAction.PanDown) + " " + Key(KeyAction.PanRight);
        }

        // ── Controls ──────────────────────────────────────────────────────

        private static void Controls(GuideChapter c)
        {
            string left = Loc.T("Left click"), right = Loc.T("Right click"), shift = Loc.T("Shift"), ctrl = Loc.T("Ctrl");
            const string groups = "1 \u2013 0";

            c.Page("01", "Looking and selecting", "Everything starts with looking and clicking.")
                .Keys(
                    K(Loc.T("Move the view. The edge of the screen does the same."), PanKeys()),
                    K(Loc.T("Hold it, and drag the view."), Loc.T("Middle button")),
                    K(Loc.T("Nearer and farther. With Ctrl it turns the view."), Loc.T("Wheel")),
                    K(Loc.T("Click it to go there."), Loc.T("Minimap")),
                    K(Loc.T("Keep the view on the selected unit, on or off."), Key(KeyAction.FollowCamera)),
                    K(Loc.T("All your soldiers, wherever they are."), Key(KeyAction.SelectAllMilitary)),
                    K(Loc.T("One unit, or one building."), left),
                    K(Loc.T("Everyone in the box: soldiers before Workers, units before buildings."), Loc.T("Drag")),
                    K(Loc.T("Every unit of that kind on the screen. With Ctrl, on the whole map."), Loc.T("Double click")),
                    K(Loc.T("Save what is selected as a group."), ctrl, groups),
                    K(Loc.T("Call the group. Pressed twice, the view goes there too."), groups),
                    K(Loc.T("The next Worker with nothing to do."), Key(KeyAction.CycleIdleWorkers)));

            c.Page("02", "Giving orders", "A right click does what makes sense for what you point at.")
                .Keys(
                    K(Loc.T("Move, attack, repair, heal or go inside."), right),
                    K(Loc.T("Put the order at the end of the queue."), shift, right),
                    K(Loc.T("Attack-move: fight whatever stands in the way."), Key(KeyAction.AttackMove), right),
                    K(Loc.T("Patrol to that place and back."), Key(KeyAction.Patrol), right),
                    K(Loc.T("Turn the army the way you drag. A longer drag makes it narrower and deeper."), Loc.T("Right drag")),
                    K(Loc.T("The next formation: box, line, wedge, staggered."), Key(KeyAction.CycleFormation)),
                    K(Loc.T("Aggressive: goes for what it sees, then walks back to its post."), Key(KeyAction.AggressiveStance)),
                    K(Loc.T("Standard: hits back, and never follows."), Key(KeyAction.DefensiveStance)),
                    K(Loc.T("Defensive: does nothing by itself, not even hit back."), Key(KeyAction.HoldPosition)),
                    K(Loc.T("Stop."), Key(KeyAction.Stop)),
                    K(string.Format(Loc.T("Plan orders first, then carry them out together with {0}."), Key(KeyAction.PlanningExecute)), Key(KeyAction.PlanningMode)),
                    K(Loc.T("Cancel a plan, demolish a building, or kill the selected units."), "Del"))
                .Note(Loc.T("A unit you send somewhere does not stop to fight on its way. Use attack-move when it should."));

            c.Page("02b", "The panel at the bottom", "What lies flat is to be read. What is sunk into the panel is to be pressed.")
                .Tiles(3,
                    I("user", "Who is selected", "Health, attack, range, armour. Green is better than what the unit was trained with, red is worse."),
                    I("energy", "What it can do", "A unit's skills, a building's units and research, a Worker's buildings."),
                    I("flag", "What everyone obeys", "Orders, formation and stance. The one in use is lit and named."),
                    I("sandglass_1", "The dark dial", "A skill that was used goes dark, and clears as it recharges."),
                    I("control", "The small switch", "Lit, your units use the skill by themselves. Click it, or right-click the skill, to change that."),
                    I("palette", "The line in the edge", "It is your colour. The metal round it is your culture's."));
        }

        // ── Economy ───────────────────────────────────────────────────────

        private static void Economy(GuideChapter c)
        {
            c.Page("03", "What everything costs", "Three resources pay for your side, and a fourth for your sects.")
                .Tiles(2,
                    Res("Supplies", "From the Fortress, from supply nodes and from the huts on them. Almost everything costs some."),
                    Res("Iron", "From iron nodes and the Mines on them. For soldiers, engines and their weapons."),
                    Res("Veilstone", "From outcrops and the Veilstone Mines on them, the richest of them under the curse. For elite soldiers, siege and the best research."),
                    I("candle", "Religion Points", "From fighting the curse, from monuments and Sanctums. Earning them makes your sects grow, and they pay for sect soldiers and heroes."))
                .Note(Loc.T("Point at a resource in the lower left corner to see where every part of it comes from."));

            c.Page("04", "Nobody gathers", "The ground you hold pays you. Nothing has to be carried.")
                .Steps(
                    I(null, "Hold the ground", "Every node in your territory pays a little by itself."),
                    I(null, "Build on the node", "A Gatherer's Hut or a Mine on it pays far more, and locks the territory."),
                    I(null, "Raise the level", "One level-up counts for every building of that kind."),
                    I(null, "Watch what is left", "Every node runs dry one day. The bar over it shows what it still holds."))
                .Points(2,
                    I("gem_4", "Pure, normal and poor", "A pure node pays more and holds more. Those at home are all pure."),
                    I("block", "When a node is empty", "Its Mine pays a small share from then on, and its hut nothing. Any other building on it collapses."));

            c.Page("05", "Workers and plans", "Workers build and repair, and nothing else. You pay when you order.")
                .Steps(
                    I(null, "Plan", "White, and only you can see it."),
                    I(null, "Site", "A Worker breaks ground. Now everyone can see it, and attack it."),
                    I(null, "Building", "Finished, and at work."))
                .Points(2,
                    I("forward", "Several in a row", "Hold Shift while you place them."),
                    I("refresh", "If you change your mind", "Delete gives back the whole price of a plan or a site."),
                    I("flag", "Only on your own ground", "You build in territory you own, and nowhere else."),
                    I("exit_1", "A Worker sent elsewhere", "It gives up its plans, and you get their price back."),
                    I("hammer_1", "More hands", "Several Workers on one site finish it sooner."),
                    I("home", "Room for more", "Huts and the Fortress raise the limit of your population."));

            c.Page("05a", "Farm, Market and Vault", "What Alanthor lives on when the nodes run dry.")
                .Tiles(3,
                    Bld("Alanthor_Farm", 1, "Farm", "Right-click it with Workers to send them inside: each one there pays supplies. The more free ground around it, the more they bring."),
                    Bld("Alanthor_Market", 1, "Market", "Trades supplies and iron for veilstone. Every player shares its prices: buying raises them, selling lowers them."),
                    Bld("VaultOfAlmierra", 1, "Vault of Almi\u00e9rra", "Fill a bar with iron or with veilstone. While it is full, it pays you every minute."))
                .Points(2,
                    I("user", "A Farm grows its own hands", "One that is not full raises a new Worker inside now and then."),
                    I("shop", "One of each", "A player has a single Market and a single Vault."));
        }

        // ── Army ──────────────────────────────────────────────────────────

        private static void Army(GuideChapter c)
        {
            c.Page("06", "Who beats whom", "Every kind of soldier is made to beat another.")
                .Add(GuideKind.Wheel, 1,
                    I("ChoreographedVolleys", "Spears stop riders", "Cheap, and always worth having. A gallop ends at their points."),
                    I("FullGallop", "Riders run down archers", "They are among them before the second volley."),
                    I("archer", "Archers thin out foot soldiers", "The more of them shoot, the fewer arrive."),
                    I("target_1", "Crossbows pierce armour", "For heavy infantry and for heavy riders."),
                    I("hammer_2", "Siege breaks walls", "Nothing else can. And soldiers break siege."))
                .Note(Loc.T("Point at a unit's attack in the panel at the bottom to read what it is good against."));

            c.Page("07", "How a fight is decided", "Damage less armour, plus the bonus. The rest is where you stand.")
                .Tiles(3,
                    I("defense", "Armour", "It is taken off every blow. Light weapons barely scratch heavy armour."),
                    I("critical", "Bonus", "Extra damage against one kind of enemy. Armour does not stop it."),
                    I("growth", "High ground", "Whoever stands higher hits harder; whoever stands lower, less."),
                    I("dagger_2", "Flanks", "A blow from the side or from behind does more."),
                    I("fortress_2", "On a wall", "Men on a wall-walk hit harder and have more armour."),
                    I("arrowhead", "Formation", "Blades in front, bows behind, all at the pace of the slowest."))
                .Note(Loc.T("Soldiers burn buildings with torches. Walls fall only to siege."));

            c.Page("08", "Levels and research", "What makes an army better.")
                .Tiles(3,
                    I("home", "The level of a building", "Up to three. One level-up raises every building of that kind, and opens units and research."),
                    I("book_open", "Research", "For good, and for every unit it names: those you have and those still to come."),
                    I("crown_2", "Heroes", "The only units that grow by fighting."))
                .Points(2,
                    I("check", "The first level is free", "Every building gets it at age-up, and so does each one you build later."),
                    I("energy", "Skills", "Some research gives a unit a skill of its own. It stands in the middle of the panel at the bottom."));

            c.Page("09", "What you can see", "You know only what someone of yours has seen.")
                .Tiles(3,
                    I("question", "Black", "None of yours has ever seen it."),
                    I("map_1", "Grey", "You remember the ground, and the buildings as you last saw them."),
                    I("view_on", "Clear", "Seen now. Only here do enemies show, and only here can you aim a power."))
                .Points(2,
                    I("view", "Scouts", "They see far, and take no ground."),
                    I("fortress_1", "Watch Tower", "Cheap, and open to every culture from the first minute. It only looks."),
                    I("archer", "A shot gives the archer away", "When one of yours is hit, you see for a moment who shot."),
                    I("target_2", "Field Intelligence", "Late research at the Fortress. It marks every enemy in the territories where your soldiers stand."));
        }

        // ── Culture ───────────────────────────────────────────────────────

        private static void Culture(GuideChapter c)
        {
            c.Page("14", "A building opens the next age", "Everyone begins in Age 0, with the same buildings and the same people.")
                .Steps(
                    I(null, "Build a landmark", "Each culture has one of its own. The one you build decides which culture you are, for good."),
                    I(null, "Guard the site", "Nothing changes until it stands, and everyone can see it rise."),
                    I(null, "Your culture begins", "The Shelter becomes a Fortress, your people change with it, and every building gets its first level free."))
                .Points(3, LandmarkItems())
                .Note(Loc.T("From then on your soldiers can take new ground."));

            var page = c.Page("15", "The three cultures", "One beginning, and three ways to go on.");
            page.Tiles(3,
                Side(Cultures.Alanthor, "fortress_2", "Walls, towers and long bows. It holds what it has, trades, and grows stronger with time."),
                Side(Cultures.Feraldis, "axe_1", "Raiders with dark rites. Slaves do the work, and blood raises giants."),
                Side(Cultures.Runai, "compass_1", "Caravans on long roads. It lives from trade, moves fast, and can make peace with the curse."));
        }

        private static GuideItem Side(byte culture, string icon, string text)
            => new GuideItem
            {
                Icon = icon, Head = Loc.T(CultureConfig.Names[culture]), Text = Loc.T(text),
                Sub = GameEdition.Allows(culture) ? null : Loc.T("in a later edition"),
            };

        // ── Territory ─────────────────────────────────────────────────────

        private static void Territory(GuideChapter c)
        {
            c.Page("11", "Ground belongs to whoever stands on it", "From Age 1 your soldiers take a territory by standing in it.")
                .Add(GuideKind.Meter, 1,
                    I("user", "Who counts", "Soldiers, riders, engines and heroes. Workers and Scouts do not."),
                    I("mappin", "Where", "Only next to territory that is linked to your Fortress."),
                    I("skull_1", "Cursed ground", "Nobody can take a territory while any of it is cursed."),
                    I("flag", "How much", "As much as you can defend. There is no limit."));

            c.Page("12", "Hold it, lock it, lose it", "Ground is lost to an army, or to the curse.")
                .Tiles(3,
                    I("flag", "Held", "Yours, also when your soldiers have left. An enemy army standing there takes it from you."),
                    I("lock", "Locked", "With a building on a node, or a Fortress, nobody can take the ground until that is razed."),
                    I("bomb_1", "Lost", "Every building you have there collapses."))
                .Note(Loc.T("To take locked ground, raze what locks it. The game shows you those buildings through the fog."));

            c.Page("13", "No two territories are alike", "What kind it is decides which nodes it has.")
                .Tiles(3,
                    I("home", "Home", "Supplies, iron and an outcrop of veilstone, all of them pure."),
                    I("basket", "Ordinary ground", "Supplies, and often iron or veilstone."),
                    new GuideItem { Piece = "res_Iron", Head = Loc.T("Rich in iron"), Text = Loc.T("Iron, and nothing else.") },
                    new GuideItem { Piece = "res_Veilstone", Head = Loc.T("Rich in veilstone"), Text = Loc.T("The most of it on the map, with the curse on it from the start.") },
                    I("pillar", "Sanctum", "No nodes. It pays religion points and veilstone, and your sect powers recharge faster."),
                    I("map_1", "Empty ground", "Room to build, and a way through."))
                .Note(Loc.T("A Sanctum is taken by a large army that stands there a while with no enemy in it. It needs no link to your Fortress."));

            c.Page("10", "Walls and gates", "Draw them, and only siege can break them.")
                .Tiles(3,
                    Bld("Palisade", 0, "Palisade", "Timber, for every culture, from the first minute."),
                    Bld("Alanthor_Wall", 1, "Stone Wall", "Alanthor's own. Research at any Wall Hub raises all of it at once."),
                    Bld("Alanthor_Wall", 3, "Shielded Wall", "Its highest level. Foot soldiers can go up and fight from the top."))
                .Points(2,
                    I("edit", "Drawing one", "Press, and drag along the line. Going back over it takes it away again."),
                    I("entrance", "Gates and towers", "Turn a piece of the wall into one. Your own pass; an enemy has to break it."),
                    I("target_1", "Engines on the wall", "From its second level a stone wall carries engines, which shoot by themselves."),
                    I("hammer_2", "Where it breaks", "It falls piece by piece, and anyone can climb over the rubble."));
        }

        // ── The curse ─────────────────────────────────────────────────────

        private static void Curse(GuideChapter c)
        {
            c.Page("16", "What the curse does", "Nobody plays it. It takes ground, and it wants the Shardroot.")
                .Tiles(3,
                    I("skull_1", "Its nodes", "They rise on resource nodes, lock the territory, and keep a guard that grows."),
                    I("horn", "Its waves", "It marches on the players, and hunts whoever carries the Shardroot."),
                    I("trophy_1", "What you gain", "Its dead pay religion points, a destroyed node a whole one, and the ground can be taken again."))
                .Note(Loc.T("It is never gone for good. With no node left, it raises another."));

            c.Page("17", "Cursed ground", "Where the crystal grows, nothing of yours is safe.")
                .Points(2,
                    I("user", "Units", "They are slowed and hurt for as long as they stand on it."),
                    I("home", "Buildings", "They crumble, suffer more from every hit, and work slowly."),
                    I("orb", "Cleansing Ward", "A Litharch plants it. It clears a circle that keeps growing, and the curse attacks it first: guard it."),
                    I("energy_round", "Cleanse Pulse", "One strong burst. It clears the ground at once, and leaves nothing standing."),
                    I("flag", "Ground you hold", "In the territory of Alanthor and Feraldis the curse fades from its edge, except round a living node."),
                    I("candle", "It pays", "Cleared ground earns religion points."));
        }

        // ── Religion ──────────────────────────────────────────────────────

        private static void Religion(GuideChapter c)
        {
            string menu = Key(KeyAction.ReligionMenu);
            c.Page("18", "Where religion points come from", "What you earn makes your sects grow. What you save pays for sect soldiers and heroes.")
                .Tiles(4,
                    I("skull_1", "The curse's dead", "Whoever strikes last is paid. The bigger the creature, the more."),
                    I("bomb_1", "Its nodes", "A whole point for each one you destroy."),
                    I("orb", "Cleansing", "For every patch of cursed ground you clear."),
                    I("battle", "Enemy soldiers", "Less than the curse pays, but it adds up."),
                    I("candle", "The Temple", "A little while it stands, and more for each curse kill."),
                    I("flag", "Monuments", "A steady trickle while you hold them."),
                    I("pillar", "Sanctums", "Each one pays for as long as it is yours."),
                    I("fist", "Sect soldiers", "By the damage they do."))
                .Note(string.Format(Loc.T("You can also buy a point in the religion menu ({0}). Each one costs more than the last."), menu));

            c.Page("19", "Adopting a sect", "Nothing to pay and nothing to research: adopt it, and earn points.")
                .Steps(
                    I(null, "Temple of Ridan", "Without it you adopt nothing and cast nothing."),
                    I(null, "Adopt", "Free, at once, and for good. There is room for six."),
                    I(null, "It grows", "First power, second power, level II and its hero, strongest power, level III."))
                .Points(2,
                    I("balance_scale", "One or many", "Every point is shared by the sects that still grow. One climbs at full speed, three at a third of it."),
                    I("gem_4", "Sets", "All four sects of one culture, or two of each, bring a gift of their own."),
                    I("energy", "Casting", "From the column on the left edge, or with F1 to F6. Shift and Ctrl give the second and the third power."),
                    new GuideItem { Icon = "info", Head = string.Format(Loc.T("The menu ({0})"), menu), Text = Loc.T("For every sect, what comes next and in how many points.") });

            c.Page("20", "What a sect gives you", "Each is a small army, and a way to play.")
                .Tiles(3,
                    I("energy_round", "Powers", "Up to three, each stronger with the level of the sect."),
                    I("home", "Its building", "Workers raise it. It helps by standing there, trains the sect's people and sells its research."),
                    I("fist", "Its soldiers", "Far stronger than others. Each costs religion points besides its price."),
                    I("crown_2", "Its hero", "One, once the sect has reached level II."),
                    I("orb", "Its ward", "A Litharch can serve one sect for life, and then plants the ward of that sect."),
                    I("balance_scale", "The Petriarchy", "At the Temple a religion point also buys resources, and several buy an army of sect soldiers."));

            Sects(c);
        }

        // ── Heroes and victory ────────────────────────────────────────────

        private static void Heroes(GuideChapter c)
        {
            c.Page("23", "Heroes", "The strongest units there are. One of each, and they never lose a level.")
                .Add(GuideKind.HeroBar, 1,
                    I("fist", "Stronger", "Any hero beats any other unit alone, and is a match for any other hero."),
                    I("growth", "They grow", "From kills, up to level 10: more health, more damage, new abilities."),
                    I("refresh", "They come back", "A fallen hero is trained again at the level it had. The higher that was, the more it costs."),
                    I("energy", "They act by themselves", "Abilities cast themselves within the hero's sight. Only the one of level 10 waits for you."));

            LastAbilities(c.Page("24", "Level 10", "The one ability of a hero that you cast yourself. It can end a match."));

            c.Page("22", "Monuments", "They pay from the first minute, and everyone wants them.")
                .Steps(
                    I(null, "Stand in the circle", "Any unit takes it, a Worker too. While enemies share the circle, nobody does."),
                    I(null, "Hold it", "It pays religion points, in Age 0 already."),
                    I(null, "Explore the ruins", "You pay once, and get one of six blessings for good."))
                .Note(Loc.T("One monument knows where the Shardroot lies. Whoever explores it is told, and nobody else."));

            c.Page("25", "The Shardroot", "Hidden from the start. Only a hero can take it, and then everyone comes for it.")
                .Tiles(3,
                    I("crown_1", "Carry it", "The hero is Ascended: very hard to kill, and it throws crowds into the air. If it dies, everything near it dies too."),
                    I("mappin", "Set it down", "Nothing explodes. The power is gone, and any hero can pick it up."),
                    I("candle", "Enshrine it", "Very dear. Your army grows stronger, and a countdown to victory begins. If the Temple falls, it explodes."));

            c.Page("26", "Ways to win", "A match ends in one of three ways.")
                .Tiles(3,
                    I("trophy_1", "The last one standing", "A player is out when the last keystone falls: Fortress, Temple, landmark and sect buildings."),
                    I("gem_4", "The Shardroot", "Keep it in your Temple until the countdown ends."),
                    I("pillar", "The Sanctums", "Hold them all until the countdown ends. Where there are three or more, all but one is enough."))
                .Points(2,
                    I("time_1", "Nobody is taken by surprise", "Every countdown stands beside the clock, for everyone to see."),
                    I("hammer_1", "Rubble", "While another keystone stands, a fallen one can be raised again on its rubble for part of its price."),
                    I("book_open", "After the match", "The Game Review shows who did what, and the whole match on the map."));
        }
    }
}
