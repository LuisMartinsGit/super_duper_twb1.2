// TechCatalog.cs
// Static replacement for the former `TechTreeDB` MonoBehaviour singleton.
// Part of: Data/TechTree/
//
// Loads the ScriptableObject catalog (Resources/TechTreeCatalog) lazily on first access
// and serves the same unit/building/tech/sect lookups the old TechTreeDB.Instance did,
// plus a presentationId -> prefab registry used by the prefab-based spawn path.
// Units, buildings, technologies and building levels ALL come from the SOs the
// catalog references. There is no JSON fallback (TechTree.json was deleted
// 2026-10-03): a missing SO is a loud load-time error, never a silent backstop.
//
// No GameObject / scene wiring needed — it is a pure static service.

using System.Collections.Generic;
using UnityEngine;
using TheWaningBorder.Data;

public static class TechCatalog
{
    private const string CatalogResourceName = "TechTreeCatalog";

    // ─── storage ───────────────────────────────────────────────────────────
    private static bool _loaded;
    private static readonly Dictionary<string, UnitDef> _unitsById = new();
    private static readonly Dictionary<string, BuildingDef> _buildingsById = new();
    private static readonly Dictionary<string, TechnologyDef> _technologiesById = new();
    // Source SOs, so TryGet* can refresh the cached def from the asset each call —
    // that is what makes Inspector edits apply to the next-spawned entity ("on the fly").
    private static readonly Dictionary<string, UnitDefSO> _unitSOsById = new();
    private static readonly Dictionary<string, BuildingDefSO> _buildingSOsById = new();
    /// <summary>Cultured building levels, keyed "Culture|buildingId|level".</summary>
    private static readonly Dictionary<string, BuildingLevelDefSO> _buildingLevels = new();
    /// <summary>Every tech some building level grants (BuildingLevelDefSO.grantsTechs,
    /// decision 53) — never offered as research.</summary>
    private static readonly HashSet<string> _grantedTechs = new();
    /// <summary>The levels that grant anything, in catalog order (the grant pass
    /// walks this, so its order is the same on every peer).</summary>
    private static readonly List<BuildingLevelDefSO> _grantingLevels = new();
    private static readonly Dictionary<string, TechDefSO> _techSOsById = new();
    // presentationId -> prefab (for the prefab-based spawn path). null prefab = primitive fallback.
    private static readonly Dictionary<int, GameObject> _prefabByPid = new();
    private static readonly Dictionary<int, string> _unitIdByPid = new();
    // presentationId -> animator controller (assigned at spawn when the prefab's
    // own Animator has no controller, e.g. variant-of-FBX prefabs).
    private static readonly Dictionary<int, RuntimeAnimatorController> _controllerByPid = new();

    /// <summary>
    /// Always true (mirrors the old `TechTreeDB.Instance != null`, which was true once the
    /// singleton existed regardless of data). Accessing it also lazy-loads the catalog, so
    /// rerouted null-guards both compile and trigger the load.
    /// </summary>
    public static bool IsReady { get { EnsureLoaded(); return true; } }

    // ─── lifecycle ─────────────────────────────────────────────────────────
    private static void EnsureLoaded()
    {
        if (_loaded) return;
        _loaded = true;           // set first — prevents re-entrancy from BuildCosts.SyncFromTechTree()
        Build();
    }

    /// <summary>Force a reload (e.g. after editing the catalog at runtime).</summary>
    public static void ReloadFromCatalog()
    {
        _loaded = false;
        EnsureLoaded();
    }

    // ─── Post-load derivations the live SO refresh must not undo ─────────
    //
    // TryGetBuilding re-stamps the authored SO over the cached def on every
    // call ("live refresh", so tuning an asset in the editor takes effect
    // without a reload). That silently reverted everything Build() derived
    // AFTER the SOs were loaded, because ApplyTo copies the whole def:
    //
    //   * the era overrides below — TempleOfRidan.asset shipped minEra 0, so
    //     the Temple was placeable in Age 0 despite the code forcing 2. The
    //     comment on that forcing promised "a stale SO minEra can never
    //     quietly re-open the rush"; it could, and did.
    //   * RebuildResearchLists — CLAUDE.md makes TechDefSO.researchAt the one
    //     source of truth for the research host and derives every building's
    //     research[] from it. A refresh put the hand-authored array back.
    //
    // Recording the derived values and re-applying them after ApplyTo keeps the
    // refresh doing what it is for (stat tuning) without letting it reach the
    // fields Build() owns.
    private static readonly Dictionary<string, int> _eraOverrides = new();
    private static readonly Dictionary<string, string[]> _derivedResearch = new();
    // The edition prune's rosters: the live refresh re-copied the SO's trains[]
    // (which still lists the stripped Feraldis/Runai units) over the pruned
    // def, so the demo offered and validated stripped units.
    private static readonly Dictionary<string, string[]> _derivedTrains = new();

    private static void ReapplyDerived(string id, BuildingDef def)
    {
        if (def == null) return;
        if (_eraOverrides.TryGetValue(id, out int era)) def.minEra = era;
        if (_derivedResearch.TryGetValue(id, out var research)) def.research = research;
        if (_derivedTrains.TryGetValue(id, out var trains)) def.trains = trains;
    }

    private static void Build()
    {
        _unitsById.Clear(); _buildingsById.Clear(); _technologiesById.Clear();
        _unitSOsById.Clear(); _buildingSOsById.Clear(); _techSOsById.Clear(); _buildingLevels.Clear();
        _grantedTechs.Clear(); _grantingLevels.Clear();
        _prefabByPid.Clear(); _controllerByPid.Clear(); _unitIdByPid.Clear();
        _eraOverrides.Clear(); _derivedResearch.Clear(); _derivedTrains.Clear();

        var catalog = UnityEngine.Resources.Load<TechTreeCatalog>(CatalogResourceName);

        // 1-2. Everything comes from the SO catalog. A missing catalog means the
        //      game has no data at all — say so loudly; there is nothing to fall
        //      back to (TechTree.json was deleted 2026-10-03).
        if (catalog == null)
        {
            Debug.LogError("[TechCatalog] No TechTreeCatalog at Resources/TechTreeCatalog — the game " +
                "has NO unit, building or technology data. Every SO is referenced from that asset " +
                "(add the missing reference to Resources/TechTreeCatalog.asset).");
        }
        else
        {
            if (catalog.technologies != null)
            {
                foreach (var so in catalog.technologies)
                {
                    if (so == null || string.IsNullOrEmpty(so.id)) continue;
                    _technologiesById[so.id] = so.ToDef();
                    _techSOsById[so.id] = so;
                }
            }
            LoadFromCatalog(catalog);
        }

        // 3. Ensure required buildings exist + Temple fixup (only adds/repairs missing).
        ApplyBuildingDefaults();

        // 3b. Seed the Alanthor capital units (Ledger + King Lexor) so they
        //     resolve before their UnitDefSO assets exist in the catalog. Same
        //     fallback pattern as ApplyBuildingDefaults — SO wins if authored.
        ApplyUnitDefaults();

        // 4. Sync the static BuildCosts lookup with the now-loaded data.
        BuildCosts.SyncFromTechTree();

        // 4b. Derive every building's research list from the technologies' own
        //     researchAt. This is the whole point of making researchAt the source
        //     of truth: the player grid reads BuildingDef.research[] and the AI
        //     reads tech.researchAt, and while those were authored separately they
        //     disagreed on 69 of 91 technologies -- techs that no building listed,
        //     so no player could ever research them. Now one field feeds both.
        RebuildResearchLists();

        // 5. Cross-reference audit (2026-08-11, "make the tech tree fool
        //    proof") — every dangling reference surfaces LOUDLY at load
        //    instead of as a silent runtime stall.
        // 4c. The edition prune runs LAST, after every default and derived
        //     list: the defaults step above rebuilt the Fortress / Barracks
        //     rosters after an earlier prune, so the demo still offered (and
        //     the validator still flagged) every stripped Feraldis/Runai unit.
        if (catalog != null) PruneEditionStripped(catalog.editionStripped);

        ValidateCrossReferences();
    }

    /// <summary>
    /// One-shot cross-reference audit run at the end of Build(). Every
    /// dangling reference in the tree is a SILENT runtime stall: a tech
    /// whose prerequisite does not exist can never be researched, a
    /// building that trains an unknown unit shows a dead button, a
    /// researchAt host the AI cannot resolve starves its research ladder
    /// (2026-08-11 match: the Survey line stalled 57 minutes and the map's
    /// iron ran out — this audit exists so that CLASS of failure is a
    /// console warning at boot, not a frozen match at minute 40).
    /// </summary>
    /// <summary>
    /// Rewrite each building's <c>research</c> array from the technologies that
    /// name it in <c>researchAt</c>. Buildings keep any tech they already listed
    /// that no longer names them, so a hand-authored entry is reported by the
    /// audit rather than silently dropped here.
    /// </summary>
    /// <summary>The authoring asset behind a technology, when it is SO-backed.</summary>
    public static bool TryGetTechnologySO(string id, out TechDefSO so)
    {
        EnsureLoaded();
        return _techSOsById.TryGetValue(id ?? "", out so);
    }

    /// <summary>
    /// Drops the ids this build's edition stripped (TechTreeCatalog.editionStripped)
    /// from every list that names them. The defs are runtime copies (ToDef), so
    /// the SOs are untouched. In the project the list is empty and this is a no-op.
    /// </summary>
    private static void PruneEditionStripped(List<string> stripped)
    {
        if (stripped == null || stripped.Count == 0) return;
        var gone = new HashSet<string>(stripped);

        string[] Keep(string[] ids)
        {
            if (ids == null || ids.Length == 0) return ids;
            int kept = 0;
            for (int i = 0; i < ids.Length; i++) if (!gone.Contains(ids[i] ?? "")) kept++;
            if (kept == ids.Length) return ids;
            var result = new string[kept];
            for (int i = 0, k = 0; i < ids.Length; i++) if (!gone.Contains(ids[i] ?? "")) result[k++] = ids[i];
            return result;
        }

        foreach (var b in _buildingsById.Values)
        {
            if (b == null) continue;
            b.trains = Keep(b.trains);
            b.research = Keep(b.research);
            if (!string.IsNullOrEmpty(b.id))
            {
                _derivedTrains[b.id] = b.trains;
                if (_derivedResearch.ContainsKey(b.id)) _derivedResearch[b.id] = b.research;
            }
        }
        foreach (var t in _technologiesById.Values)
            if (t != null) t.prerequisites = Keep(t.prerequisites);

        Debug.Log($"[TechCatalog] Edition {GameEdition.Id}: {gone.Count} stripped id(s) pruned from the tree.");
    }

    private static void RebuildResearchLists()
    {
        var byHost = new Dictionary<string, List<string>>();
        foreach (var tech in _technologiesById.Values)
        {
            if (tech == null || string.IsNullOrEmpty(tech.researchAt)) continue;
            // A level grants it (decision 53): never offered as research.
            if (_grantedTechs.Contains(tech.id)) continue;
            if (!byHost.TryGetValue(tech.researchAt, out var list))
                byHost[tech.researchAt] = list = new List<string>();
            if (!list.Contains(tech.id)) list.Add(tech.id);
        }

        foreach (var kv in _buildingsById)
        {
            var def = kv.Value;
            if (def == null) continue;
            byHost.TryGetValue(kv.Key, out var derived);

            // Anything the building listed that no tech claims: keep it so the
            // audit below can name it. Dropping it here would hide the drift.
            var merged = derived != null ? new List<string>(derived) : new List<string>();
            if (def.research != null)
                foreach (var id in def.research)
                    if (!string.IsNullOrEmpty(id) && !merged.Contains(id) && !_grantedTechs.Contains(id)) merged.Add(id);

            def.research = merged.Count > 0 ? merged.ToArray() : System.Array.Empty<string>();
            _derivedResearch[kv.Key] = def.research;
        }

        // A researchAt pointing at a building that does not exist would otherwise
        // be invisible: no building lists the tech, so nothing renders it.
        foreach (var host in byHost.Keys)
            if (!_buildingsById.ContainsKey(host))
                Debug.LogWarning("[TechTreeValidator] " +
                     $"technolog{(byHost[host].Count == 1 ? "y" : "ies")} " +
                     $"[{string.Join(", ", byHost[host])}] research at '{host}', " +
                     "which is not a known building -- they can never be researched");
    }

    private static void ValidateCrossReferences()
    {
        int issues = 0;
        void Warn(string msg)
        {
            issues++;
            Debug.LogWarning("[TechTreeValidator] " + msg);
        }

        // Hosts the AI research ladder can resolve — mirrors the
        // SimpleAISystem.TryResearchTechWithReason host switch.
        var aiHosts = new HashSet<string>
        {
            "Barracks", "Fortress", "ArcheryRange", "GatherersHut", "Hut", "Mine",
            "Alanthor_RoyalStable", "Alanthor_SiegeYard",
            "TempleOfRidan",
        };

        // Techs reachable through building research lists (the sweep path).
        var sweepReachable = new HashSet<string>();
        foreach (var b in _buildingsById.Values)
        {
            if (b?.research == null) continue;
            for (int i = 0; i < b.research.Length; i++)
            {
                string t = b.research[i];
                if (string.IsNullOrEmpty(t)) continue;
                sweepReachable.Add(t);
                if (!_technologiesById.ContainsKey(t))
                    Warn($"building '{b.id}' lists research '{t}' which has no technology def");
            }
        }

        foreach (var tech in _technologiesById.Values)
        {
            if (tech == null) continue;
            if (tech.prerequisites != null)
                for (int i = 0; i < tech.prerequisites.Length; i++)
                {
                    string p = tech.prerequisites[i];
                    if (!string.IsNullOrEmpty(p) && !_technologiesById.ContainsKey(p))
                        Warn($"tech '{tech.id}' requires '{p}' which does not exist — it can NEVER be researched");
                }

            bool ladderReachable = string.IsNullOrEmpty(tech.researchAt)
                || aiHosts.Contains(tech.researchAt);
            if (!ladderReachable && !sweepReachable.Contains(tech.id))
                Warn($"tech '{tech.id}' is unreachable: researchAt '{tech.researchAt}' has no AI host and no building lists it");
        }

        // A FREE BUILDING is a silent balance hole, not a cheap building. The
        // cost the player pays comes from the SO (BuildCosts.SyncFromTechTree
        // copies it over the code table unconditionally), so an SO whose cost
        // block was never filled in ships that building at zero — which is
        // exactly what nine of them were doing until 2026-08-28, the Hall
        // included. It cannot be papered over with "keep the code value when
        // the SO reads zero": that is the `if (def.hp > 0)` pattern CLAUDE.md
        // forbids, and it makes the SO authoritative only when it happens to be
        // filled in. Fix the data; this is what makes the data loud.
        foreach (var b in _buildingsById.Values)
        {
            if (b == null || b.cost == null) continue;
            if (b.cost.Supplies == 0 && b.cost.Iron == 0
                && b.cost.Veilstone == 0)
                Warn($"building '{b.id}' costs NOTHING — its SO cost block is all zeros, " +
                     "so it is free to build. Author the cost on the asset.");
        }

        foreach (var b in _buildingsById.Values)
        {
            if (b?.trains == null) continue;
            for (int i = 0; i < b.trains.Length; i++)
            {
                string u = b.trains[i];
                if (string.IsNullOrEmpty(u)) continue;
                if (!_unitsById.ContainsKey(u))
                    Warn($"building '{b.id}' trains '{u}' which has no unit def");
                if (!TheWaningBorder.Entities.UnitFactory.HasRecipe(u))
                    Warn($"building '{b.id}' trains '{u}' which has no UnitFactory recipe — it would spawn the default husk");
            }
        }

        foreach (var u in _unitsById.Values)
        {
            if (u == null) continue;
            if (u.minBuildingLevel > 4)
                Warn($"unit '{u.id}' needs building level {u.minBuildingLevel} — nothing levels that high (military L3, Temple L4): impossible gate");
            if (!TheWaningBorder.Entities.UnitFactory.HasRecipe(u.id))
                Warn($"unit '{u.id}' has a def but no UnitFactory recipe — trainable in UI, broken at spawn");
        }

        // Every sect's unit resolves end-to-end for all 12 sects.
        foreach (var sectId in TheWaningBorder.Economy.SectConfig.AllSectIds)
        {
            string unitId = TheWaningBorder.Economy.SectConfig.UnitIdFor(sectId);
            if (unitId == null)
            {
                Warn($"sect '{sectId}' has no sect unit mapping");
                continue;
            }
            if (!_unitsById.ContainsKey(unitId))
                Warn($"sect '{sectId}' unit '{unitId}' has no unit def");
            if (!TheWaningBorder.Entities.UnitFactory.HasRecipe(unitId))
                Warn($"sect '{sectId}' unit '{unitId}' has no UnitFactory recipe");
        }

        // ── stat audit ────────────────────────────────────────────────────
        // Entity factories read def fields straight (TechCatalog.Unit /
        // .Building) with no `if (> 0)` guard, because a guard is just a magic
        // number wearing a disguise. That trade only holds if a hole in the SO
        // is LOUD here instead of silently spawning a 0-HP unit mid-match.
        foreach (var u in _unitsById.Values)
        {
            if (u == null) continue;
            if (u.hp <= 0f)          Warn($"unit '{u.id}' has hp {u.hp} — spawns unkillable-adjacent or instantly dead");
            if (u.lineOfSight <= 0f) Warn($"unit '{u.id}' has lineOfSight {u.lineOfSight} — it will never acquire a target");
            if (u.radius <= 0f)      Warn($"unit '{u.id}' has radius {u.radius} — no collision or selection footprint");
        }
        foreach (var b in _buildingsById.Values)
        {
            if (b == null) continue;
            if (b.hp <= 0f)          Warn($"building '{b.id}' has hp {b.hp}");
            if (b.lineOfSight <= 0f) Warn($"building '{b.id}' has lineOfSight {b.lineOfSight}");
        }

        // ── fields that used to be code tables (2026-10-03, item 34) ──────
        // Each of these was a switch in C# that the SO now owns; a hole in
        // the asset must be as loud as a missing hp, because there is no
        // code number behind it any more.
        foreach (var u in _unitsById.Values)
        {
            if (u == null || !_unitSOsById.ContainsKey(u.id)) continue;
            if (u.populationCost < 0) Warn($"unit '{u.id}' has populationCost {u.populationCost}");
        }
        foreach (var kv in _buildingSOsById)
        {
            var so = kv.Value;
            if (so == null) continue;
            if (so.footprintCells.x <= 0 || so.footprintCells.y <= 0)
                Warn($"building '{kv.Key}' has footprintCells {so.footprintCells} — it has no footprint to place, stamp or path around");
            if (so.buildTime <= 0f)
                Warn($"building '{kv.Key}' has buildTime {so.buildTime} — its construction site would finish instantly");
            if (so.slotIncomePerMinute != null && so.slotIncomePerMinute.Length > 0)
            {
                if (so.slotIncomePerMinute.Length != 3)
                    Warn($"building '{kv.Key}' slotIncomePerMinute has {so.slotIncomePerMinute.Length} rungs — an extractor needs one per level (3)");
                foreach (var r in so.slotIncomePerMinute)
                    if (r <= 0f) Warn($"building '{kv.Key}' slotIncomePerMinute has a rung of {r}");
            }
            if (so.garrisonSlots > 0 && so.garrisonArrowsPerOccupant <= 0)
                Warn($"building '{kv.Key}' holds {so.garrisonSlots} garrison but its occupants add no arrows");
        }
        foreach (var extractor in new[] { "GatherersHut", "Mine", "VeilstoneMine" })
            if (_buildingSOsById.TryGetValue(extractor, out var ex) && ex != null
                && (ex.slotIncomePerMinute == null || ex.slotIncomePerMinute.Length == 0))
                Warn($"extractor '{extractor}' has no slotIncomePerMinute — its slot pays nothing");
        if (_buildingSOsById.TryGetValue("VaultOfAlmierra", out var vault) && vault != null)
        {
            if (vault.vaultBarCapacity == null || vault.vaultBarCapacity.Length < 4
                || System.Array.Exists(vault.vaultBarCapacity, c => c <= 0))
                Warn("building 'VaultOfAlmierra' needs four positive vaultBarCapacity entries — a bar without one can never fill");
            if (vault.vaultSubBars <= 0)
                Warn("building 'VaultOfAlmierra' has vaultSubBars 0 — its bars draw as one block");
            for (int l = 1; l <= 3; l++)
                if (TryGetBuildingLevel(Cultures.Alanthor, "VaultOfAlmierra", l, out var vl)
                    && (vl.vaultBarCapacity == null || vl.vaultBarCapacity.Length < 4
                        || System.Array.Exists(vl.vaultBarCapacity, c => c <= 0)
                        || vl.vaultBarIncomePerMinute == null || vl.vaultBarIncomePerMinute.Length < 4
                        || System.Array.Exists(vl.vaultBarIncomePerMinute, c => c <= 0)))
                    Warn($"VaultOfAlmierra_Lvl{l} needs four positive vaultBarCapacity and vaultBarIncomePerMinute entries — the Vault's bars read them at that level (decision 85)");
        }
        foreach (var lvl in _buildingLevels.Values)
        {
            if (lvl == null) continue;
            if (lvl.hpMultiplier <= 0f)
                Warn($"building level '{lvl.name}' has hpMultiplier {lvl.hpMultiplier}");
            if ((lvl.buildingId == "GatherersHut" || lvl.buildingId == "Mine") && lvl.slotIncomePerMinute <= 0f)
                Warn($"building level '{lvl.name}' is an extractor rung with slotIncomePerMinute {lvl.slotIncomePerMinute}");
            if (lvl.grantsTechs != null)
                foreach (var t in lvl.grantsTechs)
                    if (!string.IsNullOrEmpty(t) && !_technologiesById.ContainsKey(t))
                        Warn($"building level '{lvl.name}' grants '{t}' which has no technology def");
        }

        if (issues == 0)
            Debug.Log("[TechTreeValidator] tech tree cross-references clean");
        else
            Debug.LogWarning($"[TechTreeValidator] {issues} issue(s) found — every one is a silent stall or dead button at runtime");
    }

    private static void LoadFromCatalog(TechTreeCatalog catalog)
    {
        if (catalog.units != null)
        {
            foreach (var so in catalog.units)
            {
                if (so == null || string.IsNullOrEmpty(so.id)) continue;
                _unitsById[so.id] = so.ToDef();
                _unitSOsById[so.id] = so;
                if (so.presentationId != 0) _unitIdByPid[so.presentationId] = so.id;
                if (so.prefab != null && so.presentationId != 0) _prefabByPid[so.presentationId] = so.prefab;
                if (so.animatorController != null && so.presentationId != 0)
                    _controllerByPid[so.presentationId] = so.animatorController;
            }
        }
        if (catalog.buildings != null)
        {
            foreach (var so in catalog.buildings)
            {
                if (so == null || string.IsNullOrEmpty(so.id)) continue;
                _buildingsById[so.id] = so.ToDef();
                _buildingSOsById[so.id] = so;
                if (so.prefab != null && so.presentationId != 0) _prefabByPid[so.presentationId] = so.prefab;
            }
        }
        if (catalog.buildingLevels != null)
        {
            foreach (var so in catalog.buildingLevels)
            {
                if (so == null || string.IsNullOrEmpty(so.buildingId) || string.IsNullOrEmpty(so.culture))
                    continue;
                _buildingLevels[LevelKey(so.culture, so.buildingId, so.level)] = so;
                if (so.grantsTechs != null && so.grantsTechs.Length > 0)
                {
                    _grantingLevels.Add(so);
                    foreach (var t in so.grantsTechs)
                        if (!string.IsNullOrEmpty(t)) _grantedTechs.Add(t);
                }
            }
        }
    }

    /// <summary>True when a building level grants this tech (decision 53):
    /// it is never researched, so no building offers it.</summary>
    public static bool IsGrantedByLevel(string techId)
    {
        if (string.IsNullOrEmpty(techId)) return false;
        EnsureLoaded();
        return _grantedTechs.Contains(techId);
    }

    /// <summary>The building levels that grant techs, in catalog order.</summary>
    public static IReadOnlyList<BuildingLevelDefSO> GrantingLevels
    {
        get { EnsureLoaded(); return _grantingLevels; }
    }

    private static string LevelKey(string culture, string buildingId, int level)
        => culture + "|" + buildingId + "|" + level;

    /// <summary>
    /// The cultured level of a building (BuildingLevelDefSO): <paramref name="culture"/>
    /// is the Cultures byte, <paramref name="buildingId"/> the ladder's Age 0 id.
    /// False for level 0, no culture, or a level nobody authored.
    /// </summary>
    public static bool TryGetBuildingLevel(byte culture, string buildingId, int level,
        out BuildingLevelDefSO def)
    {
        def = null;
        if (level <= 0 || culture == Cultures.None || string.IsNullOrEmpty(buildingId)) return false;
        EnsureLoaded();
        if (culture >= CultureConfig.Names.Length) return false;
        return _buildingLevels.TryGetValue(LevelKey(CultureConfig.Names[culture], buildingId, level), out def)
               && def != null;
    }

    /// <summary>True when this culture has ANY authored level for the building —
    /// i.e. its ladder is data, so a missing rung is a data bug.</summary>
    public static bool HasBuildingLevels(byte culture, string buildingId)
    {
        for (int l = 1; l <= 3; l++)
            if (TryGetBuildingLevel(culture, buildingId, l, out _)) return true;
        return false;
    }

    // ─── lookups (mirror the old TechTreeDB instance API) ────────────────────
    public static bool TryGetUnit(string id, out UnitDef def)
    {
        EnsureLoaded();
        if (_unitSOsById.TryGetValue(id, out var so) && so != null &&
            _unitsById.TryGetValue(id, out var cached))
        {
            so.ApplyTo(cached);   // live refresh
        }
        return _unitsById.TryGetValue(id, out def);
    }

    public static bool TryGetBuilding(string id, out BuildingDef def)
    {
        EnsureLoaded();
        if (_buildingSOsById.TryGetValue(id, out var so) && so != null &&
            _buildingsById.TryGetValue(id, out var cached))
        {
            so.ApplyTo(cached);
            ReapplyDerived(id, cached);
        }
        return _buildingsById.TryGetValue(id, out def);
    }

    public static bool TryGetTechnology(string id, out TechnologyDef def) { EnsureLoaded(); return _technologiesById.TryGetValue(id, out def); }

    public static UnitDef GetUnit(string id) => TryGetUnit(id, out var def) ? def : null;
    public static BuildingDef GetBuilding(string id) => TryGetBuilding(id, out var def) ? def : null;

    // ─── never-null stat accessors (the factory contract) ────────────────────
    // Entity factories used to carry a private `DefaultHP = 800f` ladder and
    // fold the def in with `if (def.hp > 0) hp = def.hp;`. That made the SO the
    // source of truth only when it happened to be filled in, and a magic number
    // the source of truth silently whenever it was not — which is how 50 stat
    // fields ended up living in C# where no designer could find them.
    //
    // These two return a def ALWAYS, so a factory can read `def.hp` straight.
    // A missing id is a data bug, not a runtime branch: it is reported once
    // here and again by the load-time stat audit in ValidateCrossReferences.
    private static readonly HashSet<string> _reportedMissingDefs = new();

    /// <summary>The unit's def. Never null — logs once and returns a stub if the id is unknown.</summary>
    public static UnitDef Unit(string id)
    {
        if (TryGetUnit(id, out var def) && def != null) return def;
        if (_reportedMissingDefs.Add("unit:" + id))
            Debug.LogError($"[TechCatalog] No UnitDefSO for '{id}'. Every stat this unit " +
                "spawns with is now a stub. Author the SO and add it to Resources/TechTreeCatalog.");
        return StubUnit(id);
    }

    /// <summary>The building's def. Never null — logs once and returns a stub if the id is unknown.</summary>
    public static BuildingDef Building(string id)
    {
        if (TryGetBuilding(id, out var def) && def != null) return def;
        if (_reportedMissingDefs.Add("building:" + id))
            Debug.LogError($"[TechCatalog] No BuildingDefSO for '{id}'. Every stat this building " +
                "spawns with is now a stub. Author the SO and add it to Resources/TechTreeCatalog.");
        return StubBuilding(id);
    }

    // hp 1 rather than 0: a stub entity should be visibly broken, not
    // instantly dead in a way that reads as a combat bug.
    private static UnitDef StubUnit(string id) => new UnitDef
    {
        id = id, name = id, hp = 1f, speed = 1f, lineOfSight = 1f, radius = 0.5f,
        defense = new DefenseBlock(), cost = new CostBlock(),
    };

    private static BuildingDef StubBuilding(string id) => new BuildingDef
    {
        id = id, name = id, hp = 1f, lineOfSight = 1f, radius = 1f,
        defense = new DefenseBlock(), cost = new CostBlock(),
    };
    public static TechnologyDef GetTechnology(string id) { EnsureLoaded(); return _technologiesById.TryGetValue(id, out var def) ? def : null; }

    /// <summary>
    /// A building's authored footprint in 2 m build cells, read straight off
    /// its SO (no def refresh: BuildingSizeConfig asks this on hot paths).
    /// False when the id has no BuildingDefSO — the code-seeded ids
    /// (chapels, the curse's well) that BuildingSizeConfig still sizes itself.
    /// </summary>
    public static bool TryGetFootprintCells(string id, out Vector2Int cells)
    {
        cells = default;
        if (string.IsNullOrEmpty(id)) return false;
        EnsureLoaded();
        if (!_buildingSOsById.TryGetValue(id, out var so) || so == null) return false;
        cells = so.footprintCells;
        return true;
    }

    /// <summary>
    /// The authoring asset behind a building, read without the def refresh
    /// (for per-tick readers such as the territory income). False when the
    /// id has no BuildingDefSO.
    /// </summary>
    public static bool TryGetBuildingSO(string id, out BuildingDefSO so)
    {
        so = null;
        if (string.IsNullOrEmpty(id)) return false;
        EnsureLoaded();
        return _buildingSOsById.TryGetValue(id, out so) && so != null;
    }

    /// <summary>True when the id is backed by a BuildingDefSO in the catalog.</summary>
    public static bool HasBuildingSO(string id)
    {
        if (string.IsNullOrEmpty(id)) return false;
        EnsureLoaded();
        return _buildingSOsById.TryGetValue(id, out var so) && so != null;
    }

    /// <summary>
    /// A number a behaviour-by-id tech carries as DATA: the first
    /// effectsList entry of <paramref name="techId"/> whose Stat is
    /// <paramref name="stat"/>. Used for the effects the generic unit engine
    /// does not apply itself (build speed, train speed, building HP, the
    /// charge's numbers — see TechEffectEntry).
    /// </summary>
    public static bool TryGetTechEffect(string techId, string stat, out float value)
    {
        value = 0f;
        if (string.IsNullOrEmpty(techId) || !TryGetTechnology(techId, out var tech)
            || tech?.effectsList == null) return false;
        foreach (var fx in tech.effectsList)
            if (fx != null && fx.Stat == stat) { value = fx.Value; return true; }
        return false;
    }

    /// <summary>
    /// <see cref="TryGetTechEffect"/> for an effect the code REQUIRES: a
    /// missing entry is a data bug, reported once, and reads as 0 (no
    /// effect) — never as a code-side number.
    /// </summary>
    public static float TechEffect(string techId, string stat)
    {
        if (TryGetTechEffect(techId, stat, out var v)) return v;
        if (_reportedMissingDefs.Add("effect:" + techId + "|" + stat))
            Debug.LogError($"[TechCatalog] Tech '{techId}' has no '{stat}' entry in its effectsList " +
                "— the effect does nothing. Author it on the TechDefSO.");
        return 0f;
    }

    /// <summary>presentationId -> prefab for the spawn path. False = no prefab assigned (caller uses a primitive).</summary>
    /// <summary>
    /// THE BUILDING'S VISUAL, FROM ITS SO ONLY (2026-10-20, Art_Direction.md
    /// § 13). Level N (> 0, a culture complete): the culture's level SO's
    /// model; a building with no ladder: its base SO's culture look, if it
    /// has one; otherwise (level 0, under construction, no culture): the base
    /// SO's model. No branches, no procedural art, no Resources ladder.
    /// False with <paramref name="missing"/> naming the SO that lacks its
    /// model — a data bug the caller reports loudly.
    /// </summary>
    public static bool TryGetBuildingVisual(string buildingId, string ladderId, byte culture, int level,
        out GameObject prefab, out string missing)
    {
        EnsureLoaded();
        prefab = null; missing = null;
        if (string.IsNullOrEmpty(buildingId)) { missing = "(no building id)"; return false; }
        _buildingSOsById.TryGetValue(buildingId, out var so);
        string ladder = string.IsNullOrEmpty(ladderId) ? buildingId : ladderId;
        if (level > 0 && culture != Cultures.None && HasBuildingLevels(culture, ladder))
        {
            if (TryGetBuildingLevel(culture, ladder, level, out var lvl))
            {
                if (lvl.prefab != null) { prefab = lvl.prefab; return true; }
                missing = lvl.name; return false;
            }
            missing = $"{ladder} level {level} ({culture})"; return false;
        }
        if (so == null) { missing = buildingId + " (no SO)"; return false; }
        if (culture != Cultures.None && level > 0 && so.culturePrefabs != null)
        {
            string cname = culture < CultureConfig.Names.Length ? CultureConfig.Names[culture] : null;
            foreach (var cp in so.culturePrefabs)
                if (cp.prefab != null && cp.culture == cname) { prefab = cp.prefab; return true; }
        }
        if (so.prefab != null) { prefab = so.prefab; return true; }
        missing = so.name; return false;
    }

    /// <summary>Where a building's shots leave from at this culture and level:
    /// the same SO its model comes from (TryGetBuildingVisual). Null when none are
    /// authored (a wall piece, a curse node).</summary>
    public static Vector3[] BuildingFirePoints(string buildingId, string ladderId, byte culture, int level)
    {
        EnsureLoaded();
        if (string.IsNullOrEmpty(buildingId)) return null;
        string ladder = string.IsNullOrEmpty(ladderId) ? buildingId : ladderId;
        if (level > 0 && culture != Cultures.None && TryGetBuildingLevel(culture, ladder, level, out var lvl))
            return lvl.firePoints;
        return _buildingSOsById.TryGetValue(buildingId, out var so) ? so.firePoints : null;
    }

    /// <summary>The building SO carrying <paramref name="presentationId"/>
    /// (first in catalog order) — the fallback for entities BuildingIds.Of
    /// does not name.</summary>
    public static string BuildingIdForPresentation(int presentationId)
    {
        EnsureLoaded();
        foreach (var kv in _buildingSOsById)
            if (kv.Value != null && kv.Value.presentationId == presentationId) return kv.Key;
        return null;
    }

    /// <summary>The unit a presentation id draws.</summary>
    public static bool TryGetUnitId(int presentationId, out string id)
    {
        EnsureLoaded();
        return _unitIdByPid.TryGetValue(presentationId, out id);
    }

    public static bool TryGetPrefab(int presentationId, out GameObject prefab)
    {
        EnsureLoaded();
        return _prefabByPid.TryGetValue(presentationId, out prefab);
    }

    /// <summary>
    /// presentationId -> animator controller authored on the unit's SO. False =
    /// none assigned (the spawn path leaves the prefab's own Animator untouched).
    /// </summary>
    public static bool TryGetController(int presentationId, out RuntimeAnimatorController controller)
    {
        EnsureLoaded();
        return _controllerByPid.TryGetValue(presentationId, out controller);
    }

    /// <summary>
    /// Every distinct prefab a building can show: each building SO's own and
    /// each building-level SO's. The loading screen renders them once so no
    /// level-up or age-up meets one for the first time mid-match.
    /// </summary>
    public static List<GameObject> AllBuildingPrefabs()
    {
        EnsureLoaded();
        var seen = new HashSet<GameObject>();
        var list = new List<GameObject>();
        foreach (var so in _buildingSOsById.Values)
            if (so != null && so.prefab != null && seen.Add(so.prefab)) list.Add(so.prefab);
        foreach (var lvl in _buildingLevels.Values)
            if (lvl != null && lvl.prefab != null && seen.Add(lvl.prefab)) list.Add(lvl.prefab);
        return list;
    }

    /// <summary>Every prefab a match can show that is not a building's own or a level's: the units', and the
    /// buildings' per-culture ones. The loading screen draws their materials once (BuildingPrefabPrewarm).</summary>
    public static List<GameObject> AllOtherPrefabs()
    {
        EnsureLoaded();
        var seen = new HashSet<GameObject>();
        var list = new List<GameObject>();
        foreach (var so in _unitSOsById.Values)
            if (so != null && so.prefab != null && seen.Add(so.prefab)) list.Add(so.prefab);
        foreach (var so in _buildingSOsById.Values)
        {
            if (so == null || so.culturePrefabs == null) continue;
            foreach (var c in so.culturePrefabs)
                if (c.prefab != null && seen.Add(c.prefab)) list.Add(c.prefab);
        }
        return list;
    }

    public static IReadOnlyDictionary<string, UnitDef> AllUnits { get { EnsureLoaded(); return _unitsById; } }
    public static IReadOnlyDictionary<string, BuildingDef> AllBuildings { get { EnsureLoaded(); return _buildingsById; } }
    public static IReadOnlyDictionary<string, TechnologyDef> AllTechnologies { get { EnsureLoaded(); return _technologiesById; } }

    public static IEnumerable<BuildingDef> GetAllBuildings() { EnsureLoaded(); return _buildingsById.Values; }
    public static IEnumerable<UnitDef> GetAllUnits() { EnsureLoaded(); return _unitsById.Values; }
    public static IEnumerable<TechnologyDef> GetAllTechnologies() { EnsureLoaded(); return _technologiesById.Values; }

    // ─── helpers (ported from TechTreeDB) ────────────────────────────────────

    // The Temple of Ridan's heal ladder (inherited from the cut Shrine of
    // Ridan, docs/Design/Religion.md §2).
    private static readonly string[] TempleResearch =
        { "HeightenedMasses", "WarriorPriests", "PiousMasses", "FervoredMasses" };

    private static void ApplyBuildingDefaults()
    {
        // RANGED IS AN AGE-1 UNLOCK (design 2026-08-11, Combat_Pacing.md
        // beat 0): the Age-0 archer rush was uncounterable, so the Archery
        // Range era-gates to 2. Forced here as the code-side backstop so a
        // stale SO/JSON minEra can never quietly re-open the rush.
        if (_buildingsById.TryGetValue("ArcheryRange", out var range) && range != null)
            range.minEra = 2;
        _eraOverrides["ArcheryRange"] = 2;


        // THE TEMPLE IS AN AGE 0 BUILDING (docs/Design/Religion.md §2,
        // 2026-09-29). It costs a Religion Point, and the first one comes from
        // fighting the curse — that, not the age, is its gate. The Shrine of
        // Ridan is cut; its Litharch and research live here now.
        _eraOverrides["TempleOfRidan"] = 0;
        if (!_buildingsById.ContainsKey("TempleOfRidan"))
        {
            EnsureBuildingDefault("TempleOfRidan", "Temple of Ridan", "Sect expansion, training, research", 1500, 18, 2.5f, 2, new[] { "Litharch" }, TempleResearch);
        }
        else
        {
            var existing = _buildingsById["TempleOfRidan"];
            existing.minEra = 0;
            existing.name = "Temple of Ridan";
            existing.role = "Sect expansion, training, research";
            if (existing.trains == null || existing.trains.Length == 0)
                existing.trains = new[] { "Litharch" };
            if (existing.research == null || existing.research.Length == 0)
                existing.research = TempleResearch;
            _buildingsById["TempleOfRidan"] = existing;
        }

        // Sect buildings (docs/Design/Sects.md section 1). Seeded in code for
        // the same reason the sect UNITS are: no BuildingDefSO exists yet, and
        // the build menu iterates GetAllBuildings — a building with no def
        // never gets a button, however well its factory is wired. An authored
        // SO loaded above wins; this only fills the gap.
        //
        // Alanthor cluster only so far. The other eight land with their pass.
        SeedSectBuilding("Sect_Reliquary",   "Reliquary",    "Antiquity sect building. Trains the Artificer.",
                         900f,  16f, "Sect_Artificer",  "Cartography");
        SeedSectBuilding("Sect_MendingHall", "Mending Hall", "Renewal sect building. Trains the Scar Guard.",
                         750f,  14f, "Sect_ScarGuard",   "FieldHospital");
        SeedSectBuilding("Sect_Stonehold",   "Stonehold",    "Fortitude sect building. Trains the Sallyguard.",
                         1800f, 12f, "Sect_Sallyguard", "DeepFoundations");
        SeedSectBuilding("Sect_Treasury",    "Treasury",     "Prosperity sect building. Trains the Collector.",
                         850f,  15f, "Sect_Collector", "CharterOfWorks");
        SeedSectBuilding("Sect_MusterYard",  "Muster Yard",  "War sect building. Trains the Warbreaker.",
                         1100f, 14f, "Sect_Warbreaker",  "EndlessMuster");
    }

    /// <summary>
    /// Seed one sect building. Every sect building has the same shape — it
    /// trains exactly its sect's unit and sells exactly its sect's research —
    /// so only hp / line of sight / the two ids differ.
    ///
    /// minEra 1 deliberately: the real gate is adoption, checked in
    /// EntityExtractors.GetBuildingActions, and an era gate on top of it would
    /// only be able to hide a building the player has already paid RP for.
    /// </summary>
    private static void SeedSectBuilding(string id, string name, string role,
        float hp, float los, string unitId, string techId)
        => EnsureBuildingDefault(id, name, role, hp, los, radius: 1.6f, minEra: 1,
                                 trains: new[] { unitId }, research: new[] { techId });

    /// <summary>
    /// Seed the two Alanthor capital units in code so they train, show in
    /// the UI, and resolve their cost/training-time before a UnitDefSO exists in
    /// the catalog. Only fills gaps — an authored SO (loaded above) already sits
    /// in _unitsById and is left untouched. Stats mirror the entity factories
    /// (Ledger.cs / KingLexor.cs); numbers are placeholders (owner tunes later).
    /// </summary>
    private static void ApplyUnitDefaults()
    {
        // Gap-fillers only: the authored UnitDefSO wins whenever it loads.
        // (tools/calculator is a generated view of the SOs, not a source.)
        EnsureUnitDefault(new UnitDef
        {
            id = "Ledger", name = "Ledger", unitClass = "support",
            hp = 140f, speed = 3.5f, lineOfSight = 10f, trainingTime = 30f,
            damage = 0f, damageType = "melee", armorType = "structure_light",
            cost = CostBlock.Of(150, 40, 20),
            minBuildingLevel = 2,
            abilities = new[] { "Automate Facility" },
        });
        EnsureUnitDefault(new UnitDef
        {
            id = "King Lexor", name = "King Lexor", unitClass = "melee",
            hp = 650f, speed = 7.0f, lineOfSight = 26f, trainingTime = 90f,
            damage = 45f, damageType = "melee", armorType = "cavalry_heavy",
            attackCooldown = 1.4f,
            cost = CostBlock.Of(600, 250, 100),
            minBuildingLevel = 1,
            abilities = new[] { "King's Call", "Liquid Courage" },
        });

        // Sect chapel units for the three LIVE sects (2026-08-11,
        // docs/Design/Sect_Units.md): each adopted sect's chapel trains its
        // unique unit. Stats mirror the entity factories (Judicator.cs /
        // ScarGuard.cs / Warbreaker.cs); costs are the design-doc numbers
        // (owner tunes; an authored SO overrides these).
        EnsureUnitDefault(new UnitDef
        {
            id = "Sect_ScarGuard", name = "Scar Guard", unitClass = "melee",
            hp = 170f, speed = 3.2f, lineOfSight = 10f, trainingTime = 30f,
            damage = 16f, damageType = "melee", armorType = "infantry_heavy",
            attackCooldown = 1.2f,
            cost = CostBlock.Of(140, 50, 20),
            minBuildingLevel = 1,
            abilities = new[] { "Rapid Mend" },
        });
        EnsureUnitDefault(new UnitDef
        {
            id = "Sect_Judicator", name = "Judicator", unitClass = "melee",
            hp = 160f, speed = 3.4f, lineOfSight = 10f, trainingTime = 30f,
            damage = 16f, damageType = "melee", armorType = "infantry_heavy",
            attackCooldown = 1.2f,
            cost = CostBlock.Of(130, 40, 25),
            minBuildingLevel = 1,
            abilities = new[] { "Condemn" },
        });
        EnsureUnitDefault(new UnitDef
        {
            id = "Sect_Warbreaker", name = "Warbreaker", unitClass = "melee",
            hp = 260f, speed = 4.4f, lineOfSight = 10f, trainingTime = 36f,
            damage = 18f, damageType = "melee", armorType = "infantry_heavy",
            attackCooldown = 1.4f,
            cost = CostBlock.Of(180, 70, 30),
            minBuildingLevel = 1,
            abilities = new[] { "War Cry" },
        });

        // Full 12-sect roster (2026-08-11, docs/Design/Sect_Units.md): the
        // remaining chapel units, seeded so adoption + chapel training works
        // for every sect. Stats mirror each entity factory's defaults.
        SeedSectUnit("Sect_Artificer",       "Lorekeeper",         "support",  90, 3.4f,  0, 120, 40,  0);
        SeedSectUnit("Sect_Sallyguard",      "Stone Warden",       "melee",   200, 2.8f, 10, 150, 60, 20);
        SeedSectUnit("Sect_Collector",      "Golem Autark",       "magic",   320, 2.0f, 22, 200, 80, 40);
        SeedSectUnit("Sect_ArchivistAdept",   "Archivist Adept",    "magic",   110, 3.5f, 14, 130, 40, 25);
        SeedSectUnit("Sect_VaultKeeper",      "Vault Keeper",       "melee",   140, 3.5f, 12, 140, 50, 20);
        SeedSectUnit("Sect_GlassmarkArcanist","Glassmark Arcanist", "magic",   100, 3.5f, 18, 150, 40, 30);
        SeedSectUnit("Sect_Ashblade",         "Ashblade",           "melee",   155, 5.0f, 14, 150, 60, 20);
        SeedSectUnit("Sect_Nullblade",        "Nullblade",          "melee",   150, 4.2f, 14, 150, 60, 25);
        SeedSectUnit("Sect_Chaincaster",      "Chaincaster",        "magic",   105, 3.5f, 10, 130, 40, 25);
    }

    /// <summary>Compact seeding helper for the sect chapel units — shared
    /// shape (30 s train, L1 gate, melee/magic damage typing from class).</summary>
    private static void SeedSectUnit(string id, string name, string unitClass,
        float hp, float speed, float damage, int supplies, int iron, int veilstone)
    {
        EnsureUnitDefault(new UnitDef
        {
            id = id, name = name, unitClass = unitClass,
            hp = hp, speed = speed, lineOfSight = 10f, trainingTime = 30f,
            damage = damage,
            damageType = unitClass == "magic" ? "magic" : "melee",
            armorType = "infantry_heavy",
            attackCooldown = 1.2f,
            cost = CostBlock.Of(supplies, iron, veilstone),
            minBuildingLevel = 1,
        });
    }

    private static void EnsureUnitDefault(UnitDef def)
    {
        if (def == null || string.IsNullOrEmpty(def.id)) return;
        if (_unitsById.ContainsKey(def.id)) return; // SO / JSON already provided it
        _unitsById[def.id] = def;
    }

    private static void EnsureBuildingDefault(string id, string name, string role, float hp, float los, float radius, int minEra, string[] trains, string[] research = null)
    {
        if (_buildingsById.ContainsKey(id)) return;
        var raw = BuildCosts.Get(id);
        var cost = CostBlock.Of(raw.Supplies, raw.Iron, raw.Veilstone);
        _buildingsById[id] = new BuildingDef
        {
            id = id, name = name, role = role, hp = hp,
            lineOfSight = los, radius = radius, minEra = minEra,
            trains = trains, cost = cost,
            research = research ?? System.Array.Empty<string>(),
            armorType = "structure_human"
        };
    }

    // ─── culture gating ────────────────────────────────────────────────────

    /// <summary>
    /// Is this technology researchable by the given culture?
    ///
    /// GAME RULE, single-sourced (2026-08-12): this used to exist as two
    /// byte-identical copies — SimpleAISystem.TechCultureAllowed and
    /// EntityExtractors.TechAvailableToCulture. The AI decides what to research
    /// with it and the UI decides what to SHOW with it, so any drift between
    /// them meant the AI researching techs the player cannot see, or the panel
    /// offering techs the AI would never take. One copy, both callers.
    ///
    /// The gate is the tech's own `culture` field (the SO is the truth): an
    /// empty field means every culture. The Gatherer's Hut's Alanthor Guild
    /// line and Feraldis Raider Camp line carry their culture on the SO since
    /// 2026-10-03, so the id switch that used to special-case them is gone.
    /// </summary>
    public static bool CultureAllows(TechnologyDef tech, byte culture)
    {
        if (tech == null) return true;

        if (!string.IsNullOrEmpty(tech.culture))
        {
            switch (tech.culture)
            {
                case "Runai":    return culture == Cultures.Runai;
                case "Alanthor": return culture == Cultures.Alanthor;
                case "Feraldis": return culture == Cultures.Feraldis;
            }
        }
        return true;
    }

}
