import React, { useState, useEffect } from "react";

/**
 * Tech Tree viewer — GENERATED from the game's SO assets by
 * tools/gen_calculator.py (the DEFAULT_SCHEMA / DEFAULT / DEFAULT_ABILITIES
 * blocks below are rewritten on every run; do not hand-edit them).
 * The editing UI still works but is scratch only: nothing is persisted.
 *
 *  - Buildings, units, research and upgrades; add / edit / delete everything.
 *  - Units carry classification tags: type / race / size.
 *  - Research is toggleable and its EFFECTS mutate the target's stats. A target
 *    can be: the building, a specific unit, or ALL units of a type / race / size
 *    (e.g. "+20% HP to all Melee", "+10 damage to all Machine").
 *  - Effect stats are picked from editable STAT-DEFINITION tables (building stats
 *    and unit stats), shown on the right. Those tables feed the dropdowns.
 *  - Cost scope per upgrade: faction-wide (paid once) or per-building. Costs use
 *    🌾 supplies · ⛏️ iron · 💎 veilstone (crystal) · 🔷 veilsteel.
 *  - Side calculator: effective stats with researched upgrades, plus one-time
 *    and per-building cost rollups. Export / Import JSON; Reset reloads the SO data.
 *
 * Drop <TechTree /> into a React 18 app. Styles are scoped under `.ttc`.
 */

const AGES = ["Age 0", "Age 1", "Age 2", "Age 3"];
const RES = [["s", "🌾", "Supplies"], ["i", "⛏️", "Iron"], ["v", "💎", "Veilstone"]];
const KINDS = [["lvl", "Base level"], ["eco", "Economy"], ["tech", "Technology / research"], ["mil", "Military unit"]];
const OUTLINES = [["", "None"], ["mil", "Military (red)"], ["eco", "Economy (green)"]];
const MODS = [["+", "+/− flat"], ["+%", "+/− percent"]];
const BUILDING_TYPES = ["Basic", "Alanthor", "Runaii", "Feraldis", "Curse"];
const CULTURES = ["Alanthor", "Runaii", "Feraldis"];
const UNIT_TYPES = ["Economic", "Melee", "Ranged", "Cavalry", "Siege", "Magic", "Curse"];
const UNIT_RACES = ["Human", "Crystal", "Soulless", "Machine", "Automaton"];
const UNIT_SIZES = ["Small", "Medium", "Large", "Colossal"];
const ABILITY_ACTIVATIONS = ["Active", "Passive", "OnDeath"];
const ABILITY_TYPES = ["self", "single target", "area", "aura", "global"];
const emptyCost = () => ({ s: 0, i: 0, v: 0 });
const addCost = (a, b) => ({ s: a.s + b.s, i: a.i + b.i, v: a.v + b.v });
const scaleCost = (c, n) => ({ s: c.s * n, i: c.i * n, v: c.v * n });
let _uid = 0;
const uid = () => "n" + Date.now().toString(36) + (_uid++).toString(36);
const fmt = (n) => (Math.round(n * 100) / 100).toString();
function applyEffect(val, op, value) {
  const s = String(val), m = s.match(/-?\d+(\.\d+)?/);
  if (op === "set") return String(value);
  if (!m) return s;
  const num = parseFloat(m[0]); let r = num;
  if (op === "+") r = num + value; else if (op === "-") r = num - value;
  else if (op === "*") r = num * value; else if (op === "+%") r = num * (1 + value / 100);
  else if (op === "-%") r = num * (1 - value / 100);
  return s.replace(m[0], fmt(r));
}

const DEFAULT_SCHEMA = {
  "buildingStats": [
    ["id", "SO id"],
    ["Building Type", "enum: Basic, Alanthor"],
    ["HP", "hp"],
    ["Armor type", "text"],
    ["Melee defense", "number"],
    ["Ranged defense", "number"],
    ["Siege defense", "number"],
    ["Magic defense", "number"],
    ["Line of sight", "units"],
    ["Building radius", "units"],
    ["Footprint (cells)", "2 m cells"],
    ["Build time", "seconds"],
    ["Population", "pop"],
    ["Supplies per tick", "supplies"],
    ["Supplies interval", "seconds"],
    ["Slot income per min (L1/L2/L3)", "per minute"],
    ["Vault bar capacity", "resource"],
    ["Vault sub-bars per bar", "count"],
    ["Max per faction", "count"],
    ["Min wall level", "level"],
    ["Garrison slots", "units"],
    ["Garrison arrows per occupant", "arrows"],
    ["Max iron", "iron"],
    ["Max veilstone", "veilstone"],
    ["Segment HP", "hp"],
    ["Segment line of sight", "units"],
    ["Min era", "era"],
    ["Can attack", "boolean"],
    ["Attack damage", "number"],
    ["Attack damage type", "text"],
    ["Attack range", "units"],
    ["Attack cooldown", "seconds"],
    ["Auto-fire max targets", "number"],
    ["Train speed bonus", "percent"],
    ["Trains", "text"],
    ["Research", "text"],
    ["Tags", "text"],
    ["PresentationId", "id"]
  ],
  "unitStats": [
    ["Id", "SO id"],
    ["Class", "text"],
    ["HP", "hp"],
    ["Speed", "units/s"],
    ["Training time", "seconds"],
    ["Population cost", "pop"],
    ["Damage", "number"],
    ["Damage type", "text"],
    ["Armor type", "text"],
    ["Melee defense", "number"],
    ["Ranged defense", "number"],
    ["Siege defense", "number"],
    ["Magic defense", "number"],
    ["Attack cooldown", "seconds"],
    ["Min attack range", "units"],
    ["Attack range", "units"],
    ["Line of sight", "units"],
    ["Aim time", "seconds"],
    ["Fire cone", "degrees"],
    ["Radius", "units"],
    ["Trajectory", "text"],
    ["Projectile speed", "units/s"],
    ["Min building level", "level"],
    ["Build speed", "/s"],
    ["Gathering speed", "/s"],
    ["Heals per second", "hp/s"],
    ["Heal range", "units"],
    ["Siege range", "units"],
    ["Siege cooldown", "seconds"],
    ["AoE radius", "units"],
    ["Bonus vs tags", "text"],
    ["Tags", "text"],
    ["Abilities", "text"],
    ["PresentationId", "id"]
  ]
};

const DEFAULT = [
  {
    "id": "so_b_Fortress",
    "banner": "Shelter -> Fortress (Alanthor) - Your capital: trains Workers and Scouts, earns supplies",
    "mil": true,
    "cost": {"s": 1200, "i": 1200, "v": 300},
    "stats": [["id", "Fortress"], ["Building Type", "Basic"], ["HP", "5000"], ["Armor type", "structure_human"], ["Melee defense", "0"], ["Ranged defense", "50"], ["Siege defense", "2"], ["Magic defense", "8"], ["Line of sight", "30"], ["Building radius", "2"], ["Footprint (cells)", "5 x 5"], ["Build time", "120"], ["Population", "10"], ["Supplies per tick", "75"], ["Supplies interval", "15"], ["Slot income per min (L1/L2/L3)", "0"], ["Vault bar capacity", "0"], ["Vault sub-bars per bar", "0"], ["Max per faction", "1"], ["Min wall level", "0"], ["Garrison slots", "0"], ["Garrison arrows per occupant", "0"], ["Max iron", "0"], ["Max veilstone", "0"], ["Segment HP", "0"], ["Segment line of sight", "0"], ["Min era", "0"], ["Can attack", "yes"], ["Attack damage", "20"], ["Attack damage type", "ranged"], ["Attack range", "34"], ["Attack cooldown", "2"], ["Auto-fire max targets", "1"], ["Train speed bonus", "0"], ["Trains", "Worker, Worker, Scout, Scout, Ledger, King Lexor"], ["Research", "Armed Scouts, Mason Guild, Scouting Celestarii, Stone Tools, Field Intelligence"], ["Tags", "Building"], ["PresentationId", "105"]],
    "nodes": [
      {"id": "so_lvl_Fortress_0", "a": 0, "r": 1, "t": "Shelter - Lv 0", "k": "lvl", "o": "mil", "arw": true, "type": "", "race": "", "size": "", "d": ["Your capital: trains Workers and Scouts, earns supplies", "The Shelter in Age 0, the Fortress from age-up - you only ever have one. It earns supplies, holds its territory while it stands and falls only to siege. If it falls, rebuild it from its rubble."], "req": [], "stats": [], "cost": {"s": 0, "i": 0, "v": 0}, "up": false, "researchTime": 0, "culture": "", "scope": "per", "on": false, "effects": [], "abilities": []},
      {"id": "so_lvl_Fortress_1", "a": 1, "r": 1, "t": "Fortress - Lv 1", "k": "lvl", "o": "mil", "arw": true, "type": "", "race": "", "size": "", "d": ["HP x1.1", "Train time x0.87", "Attack cooldown x0.909", "Auto-fire max targets 1"], "req": ["Age 1"], "stats": [], "cost": {"s": 0, "i": 0, "v": 0}, "up": true, "researchTime": 20.0, "culture": "Alanthor", "scope": "per", "on": false, "effects": [], "abilities": []},
      {"id": "so_lvl_Fortress_2", "a": 2, "r": 1, "t": "Fortress - Lv 2", "k": "lvl", "o": "mil", "arw": true, "type": "", "race": "", "size": "", "d": ["HP x1.15", "Train time x0.8", "Attack cooldown x0.87", "Auto-fire max targets 2", "Grants: Iron Tools"], "req": ["Fortress - Lv 1"], "stats": [], "cost": {"s": 1075, "i": 550, "v": 0}, "up": true, "researchTime": 65.0, "culture": "Alanthor", "scope": "per", "on": false, "effects": [], "abilities": []},
      {"id": "so_lvl_Fortress_3", "a": 3, "r": 1, "t": "Fortress - Lv 3", "k": "lvl", "o": "mil", "arw": false, "type": "", "race": "", "size": "", "d": ["HP x1.2", "Train time x0.714", "Attack cooldown x0.833", "Auto-fire max targets 3", "Grants: Veilstone Tools, Shard Tools"], "req": ["Fortress - Lv 2"], "stats": [], "cost": {"s": 2225, "i": 1050, "v": 0}, "up": true, "researchTime": 90.0, "culture": "Alanthor", "scope": "per", "on": false, "effects": [], "abilities": []},
      {"id": "so_unit_Fortress_Worker", "a": 0, "r": 2, "t": "Worker", "k": "eco", "o": "", "arw": false, "type": "Economic", "race": "", "size": "", "d": ["Trained at Shelter"], "req": [], "stats": [["Id", "Worker"], ["Class", "human_support"], ["HP", "70"], ["Speed", "3.2"], ["Training time", "22.4"], ["Population cost", "1"], ["Damage", "2"], ["Damage type", "melee"], ["Armor type", "infantry_light"], ["Melee defense", "0"], ["Ranged defense", "0"], ["Siege defense", "0"], ["Magic defense", "0"], ["Attack cooldown", "0"], ["Min attack range", "0"], ["Attack range", "1"], ["Line of sight", "14"], ["Aim time", "0"], ["Fire cone", "0"], ["Radius", "0.5"], ["Trajectory", "none"], ["Projectile speed", "0"], ["Min building level", "0"], ["Build speed", "1"], ["Gathering speed", "1"], ["Heals per second", "0"], ["Heal range", "0"], ["Siege range", "0"], ["Siege cooldown", "0"], ["AoE radius", "0"], ["Bonus vs tags", "none"], ["Tags", "Infantry, Light"], ["Abilities", "none"], ["PresentationId", "200"]], "cost": {"s": 60, "i": 0, "v": 0}, "up": false, "researchTime": 0, "culture": "", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_unit_Fortress_Alanthor_Worker", "a": 1, "r": 2, "t": "Worker", "k": "eco", "o": "", "arw": false, "type": "Economic", "race": "", "size": "", "d": ["Trained at Shelter"], "req": [], "stats": [["Id", "Alanthor_Worker"], ["Class", "human_support"], ["HP", "70"], ["Speed", "3.2"], ["Training time", "22.4"], ["Population cost", "1"], ["Damage", "2"], ["Damage type", "melee"], ["Armor type", "infantry_light"], ["Melee defense", "0"], ["Ranged defense", "0"], ["Siege defense", "0"], ["Magic defense", "0"], ["Attack cooldown", "0"], ["Min attack range", "0"], ["Attack range", "1"], ["Line of sight", "14"], ["Aim time", "0"], ["Fire cone", "0"], ["Radius", "0.5"], ["Trajectory", "none"], ["Projectile speed", "0"], ["Min building level", "0"], ["Build speed", "1"], ["Gathering speed", "1"], ["Heals per second", "0"], ["Heal range", "0"], ["Siege range", "0"], ["Siege cooldown", "0"], ["AoE radius", "0"], ["Bonus vs tags", "none"], ["Tags", "Infantry, Light"], ["Abilities", "none"], ["PresentationId", "600"]], "cost": {"s": 60, "i": 0, "v": 0}, "up": false, "researchTime": 0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_unit_Fortress_Scout", "a": 0, "r": 3, "t": "Scout", "k": "mil", "o": "", "arw": false, "type": "Melee", "race": "", "size": "", "d": ["Trained at Shelter"], "req": [], "stats": [["Id", "Scout"], ["Class", "human_scout"], ["HP", "60"], ["Speed", "5"], ["Training time", "18.2"], ["Population cost", "1"], ["Damage", "0"], ["Damage type", "melee"], ["Armor type", "infantry_light"], ["Melee defense", "0"], ["Ranged defense", "1"], ["Siege defense", "0"], ["Magic defense", "0"], ["Attack cooldown", "1"], ["Min attack range", "0"], ["Attack range", "1"], ["Line of sight", "40"], ["Aim time", "0"], ["Fire cone", "0"], ["Radius", "0.5"], ["Trajectory", "none"], ["Projectile speed", "0"], ["Min building level", "0"], ["Build speed", "0"], ["Gathering speed", "0"], ["Heals per second", "0"], ["Heal range", "0"], ["Siege range", "0"], ["Siege cooldown", "0"], ["AoE radius", "0"], ["Bonus vs tags", "none"], ["Tags", "Infantry, Light"], ["Abilities", "Scout Sight"], ["PresentationId", "206"]], "cost": {"s": 30, "i": 0, "v": 0}, "up": false, "researchTime": 0, "culture": "", "scope": "global", "on": false, "effects": [], "abilities": ["Scout Sight"]},
      {"id": "so_unit_Fortress_Alanthor_Scout", "a": 1, "r": 3, "t": "Scout", "k": "mil", "o": "", "arw": false, "type": "Melee", "race": "", "size": "", "d": ["Trained at Shelter"], "req": [], "stats": [["Id", "Alanthor_Scout"], ["Class", "human_scout"], ["HP", "60"], ["Speed", "5"], ["Training time", "18.2"], ["Population cost", "1"], ["Damage", "0"], ["Damage type", "melee"], ["Armor type", "infantry_light"], ["Melee defense", "0"], ["Ranged defense", "1"], ["Siege defense", "0"], ["Magic defense", "0"], ["Attack cooldown", "1"], ["Min attack range", "0"], ["Attack range", "1"], ["Line of sight", "40"], ["Aim time", "0"], ["Fire cone", "0"], ["Radius", "0.5"], ["Trajectory", "none"], ["Projectile speed", "0"], ["Min building level", "0"], ["Build speed", "0"], ["Gathering speed", "0"], ["Heals per second", "0"], ["Heal range", "0"], ["Siege range", "0"], ["Siege cooldown", "0"], ["AoE radius", "0"], ["Bonus vs tags", "none"], ["Tags", "Infantry, Light"], ["Abilities", "Scout Sight"], ["PresentationId", "601"]], "cost": {"s": 30, "i": 0, "v": 0}, "up": false, "researchTime": 0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": ["Scout Sight"]},
      {"id": "so_unit_Fortress_Ledger", "a": 2, "r": 2, "t": "Ledger", "k": "mil", "o": "", "arw": false, "type": "Melee", "race": "", "size": "", "d": ["Trained at Shelter"], "req": ["Fortress - Lv 2"], "stats": [["Id", "Ledger"], ["Class", "melee"], ["HP", "760"], ["Speed", "5.6"], ["Training time", "45"], ["Population cost", "3"], ["Damage", "38"], ["Damage type", "melee"], ["Armor type", "infantry_heavy"], ["Melee defense", "7"], ["Ranged defense", "6"], ["Siege defense", "1"], ["Magic defense", "3"], ["Attack cooldown", "1.4"], ["Min attack range", "0"], ["Attack range", "1"], ["Line of sight", "26"], ["Aim time", "0"], ["Fire cone", "0"], ["Radius", "1.4"], ["Trajectory", "none"], ["Projectile speed", "0"], ["Min building level", "2"], ["Build speed", "0"], ["Gathering speed", "0"], ["Heals per second", "0"], ["Heal range", "0"], ["Siege range", "0"], ["Siege cooldown", "0"], ["AoE radius", "0"], ["Bonus vs tags", "none"], ["Tags", "Infantry, Heavy"], ["Abilities", "Automate Facility, Iron Frame, Accounts Settled, Foreclosure"], ["PresentationId", "250"]], "cost": {"s": 300, "i": 200, "v": 150}, "up": false, "researchTime": 0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": ["Automate Facility", "Iron Frame", "Accounts Settled", "Foreclosure"]},
      {"id": "so_unit_Fortress_King_Lexor", "a": 3, "r": 2, "t": "King Lexor", "k": "mil", "o": "", "arw": false, "type": "Cavalry", "race": "", "size": "", "d": ["Trained at Shelter"], "req": ["Fortress - Lv 3"], "stats": [["Id", "King Lexor"], ["Class", "melee"], ["HP", "720"], ["Speed", "7"], ["Training time", "45"], ["Population cost", "3"], ["Damage", "46"], ["Damage type", "melee"], ["Armor type", "cavalry"], ["Melee defense", "5"], ["Ranged defense", "5"], ["Siege defense", "0"], ["Magic defense", "3"], ["Attack cooldown", "1.4"], ["Min attack range", "0"], ["Attack range", "1"], ["Line of sight", "28"], ["Aim time", "0"], ["Fire cone", "0"], ["Radius", "0.6"], ["Trajectory", "none"], ["Projectile speed", "0"], ["Min building level", "3"], ["Build speed", "0"], ["Gathering speed", "0"], ["Heals per second", "0"], ["Heal range", "0"], ["Siege range", "0"], ["Siege cooldown", "0"], ["AoE radius", "0"], ["Bonus vs tags", "none"], ["Tags", "Cavalry, Heavy"], ["Abilities", "King's Call, Liquid Courage, Honour thy Pledge, Call to the Banners"], ["PresentationId", "251"]], "cost": {"s": 300, "i": 200, "v": 150}, "up": false, "researchTime": 0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": ["King's Call", "Liquid Courage", "Honour thy Pledge", "Call to the Banners"]},
      {"id": "so_tech_ArmedScouts", "a": 0, "r": 4, "t": "Armed Scouts", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Gives your Scouts a blade so they can fight. Until then they only watch."], "req": [], "stats": [], "cost": {"s": 90, "i": 30, "v": 0}, "up": true, "researchTime": 30.0, "culture": "", "scope": "global", "on": false, "effects": [{"target": "unit:Scout", "stat": "Damage", "op": "set", "value": 2.0}], "abilities": []},
      {"id": "so_tech_MasonGuild", "a": 2, "r": 3, "t": "Mason Guild", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["+30% health for all your buildings.", "building:*: BuildingHp Pct 30"], "req": ["Fortress - Lv 2"], "stats": [], "cost": {"s": 180, "i": 40, "v": 0}, "up": true, "researchTime": 35.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_ScoutingCelestarii", "a": 1, "r": 4, "t": "Scouting Celestarii", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Every Scout gains the Celestar: while idle, it now and then reveals a random patch of the map."], "req": [], "stats": [], "cost": {"s": 120, "i": 30, "v": 0}, "up": true, "researchTime": 30.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_StoneTools", "a": 0, "r": 5, "t": "Stone Tools", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Workers build 15% faster.", "faction: BuildSpeed Pct 15"], "req": [], "stats": [], "cost": {"s": 80, "i": 40, "v": 0}, "up": true, "researchTime": 30.0, "culture": "", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_FieldIntelligence", "a": 3, "r": 3, "t": "Field Intelligence", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Marks every hostile soldier, building and worker in each territory your soldiers stand in, on ground you have explored. Ends the hunt for hidden survivors."], "req": ["Shelter Lv 3"], "stats": [], "cost": {"s": 400, "i": 200, "v": 50}, "up": true, "researchTime": 60.0, "culture": "", "scope": "global", "on": false, "effects": [], "abilities": []}
    ]
  },
  {
    "id": "so_b_Barracks",
    "banner": "Barracks -> Garrison (Alanthor) - Trains infantry; becomes the Garrison at age-up",
    "mil": true,
    "cost": {"s": 160, "i": 60, "v": 0},
    "stats": [["id", "Barracks"], ["Building Type", "Basic"], ["HP", "1600"], ["Armor type", "structure_human"], ["Melee defense", "0"], ["Ranged defense", "50"], ["Siege defense", "0"], ["Magic defense", "2"], ["Line of sight", "18"], ["Building radius", "1.6"], ["Footprint (cells)", "4 x 4"], ["Build time", "30"], ["Population", "0"], ["Supplies per tick", "0"], ["Supplies interval", "0"], ["Slot income per min (L1/L2/L3)", "0"], ["Vault bar capacity", "0"], ["Vault sub-bars per bar", "0"], ["Max per faction", "0"], ["Min wall level", "0"], ["Garrison slots", "0"], ["Garrison arrows per occupant", "0"], ["Max iron", "0"], ["Max veilstone", "0"], ["Segment HP", "0"], ["Segment line of sight", "0"], ["Min era", "0"], ["Can attack", "no"], ["Train speed bonus", "0"], ["Trains", "Militia, Spearman, Swordsman"], ["Research", "Charge, Parry, Reckless Attack, Conscription, Iron Weapons, Shield Wall, Stone Weapons, Veilstone Weapons, Padded Gambeson, Drill, Mail Hauberk, Forced March, Plate Harness, Veteran Stride, Brace"], ["Tags", "Building"], ["PresentationId", "510"]],
    "nodes": [
      {"id": "so_lvl_Barracks_0", "a": 0, "r": 1, "t": "Barracks - Lv 0", "k": "lvl", "o": "mil", "arw": true, "type": "", "race": "", "size": "", "d": ["Trains infantry; becomes the Garrison at age-up", "Trains the Militia in Age 0. At age-up it becomes your culture's infantry hall, whose levels unlock stronger infantry, and it researches the infantry upgrades."], "req": [], "stats": [], "cost": {"s": 0, "i": 0, "v": 0}, "up": false, "researchTime": 0, "culture": "", "scope": "per", "on": false, "effects": [], "abilities": []},
      {"id": "so_lvl_Barracks_1", "a": 1, "r": 1, "t": "Garrison - Lv 1", "k": "lvl", "o": "mil", "arw": true, "type": "", "race": "", "size": "", "d": ["HP x1.1", "Train time x0.8", "Attack cooldown x0.909"], "req": ["Age 1"], "stats": [], "cost": {"s": 0, "i": 0, "v": 0}, "up": true, "researchTime": 20.0, "culture": "Alanthor", "scope": "per", "on": false, "effects": [], "abilities": []},
      {"id": "so_lvl_Barracks_2", "a": 2, "r": 1, "t": "Garrison - Lv 2", "k": "lvl", "o": "mil", "arw": true, "type": "", "race": "", "size": "", "d": ["HP x1.15", "Train time x0.64", "Attack cooldown x0.87", "Grants: Garrison Level 2"], "req": ["Garrison - Lv 1"], "stats": [], "cost": {"s": 650, "i": 600, "v": 500}, "up": true, "researchTime": 30.0, "culture": "Alanthor", "scope": "per", "on": false, "effects": [{"target": "unit:Militia", "stat": "HP", "op": "+", "value": 10.0}, {"target": "unit:Swordsman", "stat": "HP", "op": "+", "value": 10.0}, {"target": "unit:Militia", "stat": "Bonus vs tags", "op": "+", "value": 2.0}, {"target": "unit:Swordsman", "stat": "Bonus vs tags", "op": "+", "value": 2.0}], "abilities": []},
      {"id": "so_lvl_Barracks_3", "a": 3, "r": 1, "t": "Garrison - Lv 3", "k": "lvl", "o": "mil", "arw": false, "type": "", "race": "", "size": "", "d": ["HP x1.2", "Train time x0.512", "Attack cooldown x0.833", "Attack 8 ranged, range 18, every 2.083 s, 1 target(s)", "Grants: Garrison Level 3"], "req": ["Garrison - Lv 2"], "stats": [], "cost": {"s": 1200, "i": 600, "v": 500}, "up": true, "researchTime": 45.0, "culture": "Alanthor", "scope": "per", "on": false, "effects": [{"target": "unit:Militia", "stat": "HP", "op": "+", "value": 15.0}, {"target": "unit:Swordsman", "stat": "HP", "op": "+", "value": 15.0}, {"target": "unit:Militia", "stat": "Bonus vs tags", "op": "+", "value": 3.0}, {"target": "unit:Swordsman", "stat": "Bonus vs tags", "op": "+", "value": 3.0}], "abilities": []},
      {"id": "so_unit_Barracks_Spearman", "a": 0, "r": 2, "t": "Militia", "k": "mil", "o": "", "arw": false, "type": "Melee", "race": "", "size": "", "d": ["Trained at Barracks"], "req": [], "stats": [["Id", "Spearman"], ["Class", "human_melee"], ["HP", "90"], ["Speed", "4"], ["Training time", "15.4"], ["Population cost", "1"], ["Damage", "8"], ["Damage type", "melee"], ["Armor type", "infantry_light"], ["Melee defense", "0"], ["Ranged defense", "0"], ["Siege defense", "0"], ["Magic defense", "0"], ["Attack cooldown", "1.9"], ["Min attack range", "0"], ["Attack range", "1.5"], ["Line of sight", "16"], ["Aim time", "0"], ["Fire cone", "0"], ["Radius", "0.5"], ["Trajectory", "none"], ["Projectile speed", "0"], ["Min building level", "0"], ["Build speed", "0"], ["Gathering speed", "0"], ["Heals per second", "0"], ["Heal range", "0"], ["Siege range", "0"], ["Siege cooldown", "0"], ["AoE radius", "0"], ["Bonus vs tags", "+16 vs Cavalry"], ["Tags", "Infantry, Light"], ["Abilities", "none"], ["PresentationId", "368"]], "cost": {"s": 60, "i": 20, "v": 0}, "up": false, "researchTime": 0, "culture": "", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_unit_Barracks_Alanthor_Spearman", "a": 1, "r": 2, "t": "Spearman", "k": "mil", "o": "", "arw": false, "type": "Melee", "race": "", "size": "", "d": ["Trained at Barracks"], "req": [], "stats": [["Id", "Alanthor_Spearman"], ["Class", "human_melee"], ["HP", "90"], ["Speed", "4"], ["Training time", "15.4"], ["Population cost", "1"], ["Damage", "8"], ["Damage type", "melee"], ["Armor type", "infantry_light"], ["Melee defense", "0"], ["Ranged defense", "0"], ["Siege defense", "0"], ["Magic defense", "0"], ["Attack cooldown", "1.9"], ["Min attack range", "0"], ["Attack range", "1.5"], ["Line of sight", "16"], ["Aim time", "0"], ["Fire cone", "0"], ["Radius", "0.5"], ["Trajectory", "none"], ["Projectile speed", "0"], ["Min building level", "0"], ["Build speed", "0"], ["Gathering speed", "0"], ["Heals per second", "0"], ["Heal range", "0"], ["Siege range", "0"], ["Siege cooldown", "0"], ["AoE radius", "0"], ["Bonus vs tags", "+16 vs Cavalry"], ["Tags", "Infantry, Light"], ["Abilities", "none"], ["PresentationId", "603"]], "cost": {"s": 60, "i": 20, "v": 0}, "up": false, "researchTime": 0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_unit_Barracks_Alanthor_Swordsman", "a": 2, "r": 2, "t": "Swordsman", "k": "mil", "o": "", "arw": false, "type": "Melee", "race": "", "size": "", "d": ["Trained at Barracks"], "req": ["Garrison - Lv 2"], "stats": [["Id", "Alanthor_Swordsman"], ["Class", "human_melee"], ["HP", "150"], ["Speed", "3.6"], ["Training time", "16.8"], ["Population cost", "1"], ["Damage", "9"], ["Damage type", "melee"], ["Armor type", "infantry_heavy"], ["Melee defense", "3"], ["Ranged defense", "3"], ["Siege defense", "0"], ["Magic defense", "1"], ["Attack cooldown", "1.4"], ["Min attack range", "0"], ["Attack range", "1"], ["Line of sight", "16"], ["Aim time", "0"], ["Fire cone", "0"], ["Radius", "0.5"], ["Trajectory", "none"], ["Projectile speed", "0"], ["Min building level", "2"], ["Build speed", "0"], ["Gathering speed", "0"], ["Heals per second", "0"], ["Heal range", "0"], ["Siege range", "0"], ["Siege cooldown", "0"], ["AoE radius", "0"], ["Bonus vs tags", "none"], ["Tags", "Infantry, Heavy"], ["Abilities", "none"], ["PresentationId", "201"]], "cost": {"s": 100, "i": 0, "v": 20}, "up": false, "researchTime": 0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_Charge", "a": 2, "r": 3, "t": "Charge", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Spearman skill: after 5 s out of combat he closes at +50% speed for 2 s, and his first blow in that window deals +30%. Miss the window and it resets.", "passive: FirstStrikePct Set 30", "passive: ChargeSpeedPct Set 50", "passive: ChargeWindowSeconds Set 2", "passive: ChargeRearmSeconds Set 5", "passive: ChargeReachPct Set 70"], "req": ["Shield Wall", "Garrison - Lv 2"], "stats": [], "cost": {"s": 220, "i": 140, "v": 0}, "up": true, "researchTime": 40.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_Parry", "a": 2, "r": 4, "t": "Parry", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Swordsman skill: turns one melee attack aside completely, then needs 8 s before he can parry again.", "passive: ParryCooldownSeconds Set 8"], "req": ["Garrison - Lv 2"], "stats": [], "cost": {"s": 220, "i": 140, "v": 0}, "up": true, "researchTime": 40.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_RecklessAttack", "a": 3, "r": 2, "t": "Reckless Attack", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Swordsman skill: every fourth swing also hits all enemies within 2 m of him, and for 1 s afterwards he takes 30% more damage.", "passive: RecklessEverySwings Set 4", "passive: RecklessRadius Set 2", "passive: RecklessVulnerablePct Set 30", "passive: RecklessVulnerableSeconds Set 1"], "req": ["Parry", "Garrison - Lv 3"], "stats": [], "cost": {"s": 300, "i": 200, "v": 150}, "up": true, "researchTime": 50.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_Conscription", "a": 0, "r": 3, "t": "Conscription", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Every military building trains 15% faster.", "building:*: TrainSpeed Pct 15"], "req": [], "stats": [], "cost": {"s": 100, "i": 40, "v": 0}, "up": true, "researchTime": 35.0, "culture": "", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_IronWeapons", "a": 2, "r": 5, "t": "Iron Weapons", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["+1 damage for your Militia, Spearmen and Swordsmen."], "req": ["Stone Weapons", "Garrison - Lv 2"], "stats": [], "cost": {"s": 150, "i": 100, "v": 0}, "up": true, "researchTime": 40.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [{"target": "unit:Militia", "stat": "Damage", "op": "+", "value": 1.0}, {"target": "unit:Swordsman", "stat": "Damage", "op": "+", "value": 1.0}], "abilities": []},
      {"id": "so_tech_ShieldWall", "a": 1, "r": 3, "t": "Shield Wall", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Spearman skill: the first blow he takes while standing still is cut by 30%. It rearms after a moment standing still."], "req": ["Garrison - Lv 1"], "stats": [], "cost": {"s": 120, "i": 60, "v": 0}, "up": true, "researchTime": 30.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_StoneWeapons", "a": 0, "r": 4, "t": "Stone Weapons", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["+1 damage for your Militia, Spearmen and Swordsmen."], "req": [], "stats": [], "cost": {"s": 75, "i": 30, "v": 0}, "up": true, "researchTime": 30.0, "culture": "", "scope": "global", "on": false, "effects": [{"target": "unit:Militia", "stat": "Damage", "op": "+", "value": 1.0}, {"target": "unit:Swordsman", "stat": "Damage", "op": "+", "value": 1.0}], "abilities": []},
      {"id": "so_tech_VeilstoneWeapons", "a": 3, "r": 3, "t": "Veilstone Weapons", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["+1 damage for your Militia, Spearmen and Swordsmen."], "req": ["Iron Weapons", "Garrison - Lv 3"], "stats": [], "cost": {"s": 250, "i": 150, "v": 100}, "up": true, "researchTime": 50.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [{"target": "unit:Militia", "stat": "Damage", "op": "+", "value": 1.0}, {"target": "unit:Swordsman", "stat": "Damage", "op": "+", "value": 1.0}], "abilities": []},
      {"id": "so_tech_PaddedGambeson", "a": 1, "r": 4, "t": "Padded Gambeson", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["+1 melee armour for every unit."], "req": ["Garrison - Lv 1"], "stats": [], "cost": {"s": 75, "i": 30, "v": 0}, "up": true, "researchTime": 30.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [{"target": "type:All", "stat": "Melee defense", "op": "+", "value": 1.0}], "abilities": []},
      {"id": "so_tech_Drill", "a": 1, "r": 5, "t": "Drill", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["+0.2 m/s speed for your Militia, Spearmen and Swordsmen."], "req": ["Garrison - Lv 1"], "stats": [], "cost": {"s": 75, "i": 30, "v": 0}, "up": true, "researchTime": 30.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [{"target": "unit:Militia", "stat": "Speed", "op": "+", "value": 0.2}, {"target": "unit:Swordsman", "stat": "Speed", "op": "+", "value": 0.2}], "abilities": []},
      {"id": "so_tech_MailHauberk", "a": 2, "r": 6, "t": "Mail Hauberk", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["+1 melee armour for every unit."], "req": ["Padded Gambeson", "Garrison - Lv 2"], "stats": [], "cost": {"s": 150, "i": 100, "v": 0}, "up": true, "researchTime": 40.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [{"target": "type:All", "stat": "Melee defense", "op": "+", "value": 1.0}], "abilities": []},
      {"id": "so_tech_ForcedMarch", "a": 2, "r": 7, "t": "Forced March", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["+0.2 m/s speed for your Militia, Spearmen and Swordsmen."], "req": ["Drill", "Garrison - Lv 2"], "stats": [], "cost": {"s": 150, "i": 100, "v": 0}, "up": true, "researchTime": 40.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [{"target": "unit:Militia", "stat": "Speed", "op": "+", "value": 0.2}, {"target": "unit:Swordsman", "stat": "Speed", "op": "+", "value": 0.2}], "abilities": []},
      {"id": "so_tech_PlateHarness", "a": 3, "r": 4, "t": "Plate Harness", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["+1 melee armour for every unit."], "req": ["Mail Hauberk", "Garrison - Lv 3"], "stats": [], "cost": {"s": 250, "i": 150, "v": 100}, "up": true, "researchTime": 50.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [{"target": "type:All", "stat": "Melee defense", "op": "+", "value": 1.0}], "abilities": []},
      {"id": "so_tech_VeteranStride", "a": 3, "r": 5, "t": "Veteran Stride", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["+0.2 m/s speed for your Militia, Spearmen and Swordsmen."], "req": ["Forced March", "Garrison - Lv 3"], "stats": [], "cost": {"s": 250, "i": 150, "v": 100}, "up": true, "researchTime": 50.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [{"target": "unit:Militia", "stat": "Speed", "op": "+", "value": 0.2}, {"target": "unit:Swordsman", "stat": "Speed", "op": "+", "value": 0.2}], "abilities": []},
      {"id": "so_tech_Brace", "a": 3, "r": 6, "t": "Brace", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Spearman skill: cavalry that charges a Spearman standing his ground takes his bonus damage twice. Not active in this build."], "req": ["Charge", "Garrison - Lv 3"], "stats": [], "cost": {"s": 300, "i": 200, "v": 150}, "up": true, "researchTime": 50.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": []}
    ]
  },
  {
    "id": "so_b_GatherersHut",
    "banner": "Gatherer's Hut -> Guild (Alanthor) - Supply extractor - built on a supply node",
    "mil": false,
    "cost": {"s": 120, "i": 10, "v": 0},
    "stats": [["id", "GatherersHut"], ["Building Type", "Basic"], ["HP", "800"], ["Armor type", "structure_human"], ["Melee defense", "0"], ["Ranged defense", "50"], ["Siege defense", "0"], ["Magic defense", "1"], ["Line of sight", "16"], ["Building radius", "0.5"], ["Footprint (cells)", "2 x 2"], ["Build time", "20"], ["Population", "0"], ["Supplies per tick", "0"], ["Supplies interval", "0"], ["Slot income per min (L1/L2/L3)", "140 / 150 / 165"], ["Vault bar capacity", "0"], ["Vault sub-bars per bar", "0"], ["Max per faction", "0"], ["Min wall level", "0"], ["Garrison slots", "0"], ["Garrison arrows per occupant", "0"], ["Max iron", "0"], ["Max veilstone", "0"], ["Segment HP", "0"], ["Segment line of sight", "0"], ["Min era", "0"], ["Can attack", "no"], ["Train speed bonus", "0"], ["Trains", "none"], ["Research", "Iron reinforcements"], ["Tags", "Building"], ["PresentationId", "101"]],
    "nodes": [
      {"id": "so_lvl_GatherersHut_0", "a": 0, "r": 1, "t": "Gatherer's Hut - Lv 0", "k": "lvl", "o": "eco", "arw": true, "type": "", "race": "", "size": "", "d": ["Supply extractor - built on a supply node", "Built on a supply node in your territory; pays supplies until the node runs dry, then stands on as Depleted. For Alanthor it becomes the Guild, which researches the Surveys."], "req": [], "stats": [], "cost": {"s": 0, "i": 0, "v": 0}, "up": false, "researchTime": 0, "culture": "", "scope": "per", "on": false, "effects": [], "abilities": []},
      {"id": "so_lvl_GatherersHut_1", "a": 1, "r": 1, "t": "Guild - Lv 1", "k": "lvl", "o": "eco", "arw": true, "type": "", "race": "", "size": "", "d": ["HP x1.1", "Train time x0.87", "Attack cooldown x0.909", "Slot income 160 / min"], "req": ["Age 1"], "stats": [], "cost": {"s": 0, "i": 0, "v": 0}, "up": true, "researchTime": 20.0, "culture": "Alanthor", "scope": "per", "on": false, "effects": [], "abilities": []},
      {"id": "so_lvl_GatherersHut_2", "a": 2, "r": 1, "t": "Guild - Lv 2", "k": "lvl", "o": "eco", "arw": true, "type": "", "race": "", "size": "", "d": ["HP x1.15", "Train time x0.8", "Attack cooldown x0.87", "Slot income 180 / min"], "req": ["Guild - Lv 1"], "stats": [], "cost": {"s": 600, "i": 200, "v": 0}, "up": true, "researchTime": 30.0, "culture": "Alanthor", "scope": "per", "on": false, "effects": [], "abilities": []},
      {"id": "so_lvl_GatherersHut_3", "a": 3, "r": 1, "t": "Guild - Lv 3", "k": "lvl", "o": "eco", "arw": false, "type": "", "race": "", "size": "", "d": ["HP x1.2", "Train time x0.714", "Attack cooldown x0.833", "Slot income 200 / min"], "req": ["Guild - Lv 2"], "stats": [], "cost": {"s": 1100, "i": 400, "v": 0}, "up": true, "researchTime": 45.0, "culture": "Alanthor", "scope": "per", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_IronReinforcements", "a": 1, "r": 2, "t": "Iron reinforcements", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Your Guilds repair themselves once they have gone 10 s without taking damage."], "req": [], "stats": [], "cost": {"s": 150, "i": 80, "v": 0}, "up": true, "researchTime": 30.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": []}
    ]
  },
  {
    "id": "so_b_Hut",
    "banner": "Hut -> House (Alanthor) - Housing - raises your population cap",
    "mil": false,
    "cost": {"s": 60, "i": 7, "v": 0},
    "stats": [["id", "Hut"], ["Building Type", "Basic"], ["HP", "1000"], ["Armor type", "structure_human"], ["Melee defense", "0"], ["Ranged defense", "50"], ["Siege defense", "0"], ["Magic defense", "2"], ["Line of sight", "6"], ["Building radius", "1.6"], ["Footprint (cells)", "2 x 2"], ["Build time", "15"], ["Population", "5"], ["Supplies per tick", "0"], ["Supplies interval", "0"], ["Slot income per min (L1/L2/L3)", "0"], ["Vault bar capacity", "0"], ["Vault sub-bars per bar", "0"], ["Max per faction", "20"], ["Min wall level", "0"], ["Garrison slots", "0"], ["Garrison arrows per occupant", "0"], ["Max iron", "0"], ["Max veilstone", "0"], ["Segment HP", "0"], ["Segment line of sight", "0"], ["Min era", "0"], ["Can attack", "no"], ["Train speed bonus", "0"], ["Trains", "none"], ["Research", "none"], ["Tags", "Building"], ["PresentationId", "102"]],
    "nodes": [
      {"id": "so_lvl_Hut_0", "a": 0, "r": 1, "t": "Hut - Lv 0", "k": "lvl", "o": "eco", "arw": true, "type": "", "race": "", "size": "", "d": ["Housing - raises your population cap", "Each one raises your population cap. For Alanthor it becomes the House, whose levels house more."], "req": [], "stats": [], "cost": {"s": 0, "i": 0, "v": 0}, "up": false, "researchTime": 0, "culture": "", "scope": "per", "on": false, "effects": [], "abilities": []},
      {"id": "so_lvl_Hut_1", "a": 1, "r": 1, "t": "House - Lv 1", "k": "lvl", "o": "eco", "arw": true, "type": "", "race": "", "size": "", "d": ["HP x1.1", "Train time x0.87", "Attack cooldown x0.909", "Population 5"], "req": ["Age 1"], "stats": [], "cost": {"s": 0, "i": 0, "v": 0}, "up": true, "researchTime": 20.0, "culture": "Alanthor", "scope": "per", "on": false, "effects": [], "abilities": []},
      {"id": "so_lvl_Hut_2", "a": 2, "r": 1, "t": "House - Lv 2", "k": "lvl", "o": "eco", "arw": true, "type": "", "race": "", "size": "", "d": ["HP x1.15", "Train time x0.8", "Attack cooldown x0.87", "Population 10"], "req": ["House - Lv 1"], "stats": [], "cost": {"s": 700, "i": 0, "v": 0}, "up": true, "researchTime": 45.0, "culture": "Alanthor", "scope": "per", "on": false, "effects": [], "abilities": []},
      {"id": "so_lvl_Hut_3", "a": 3, "r": 1, "t": "House - Lv 3", "k": "lvl", "o": "eco", "arw": false, "type": "", "race": "", "size": "", "d": ["HP x1.2", "Train time x0.714", "Attack cooldown x0.833", "Population 15"], "req": ["House - Lv 2"], "stats": [], "cost": {"s": 1400, "i": 0, "v": 0}, "up": true, "researchTime": 60.0, "culture": "Alanthor", "scope": "per", "on": false, "effects": [], "abilities": []}
    ]
  },
  {
    "id": "so_b_VaultOfAlmierra",
    "banner": "Vault of Almiérra - Alanthor landmark - a bank of income bars",
    "mil": false,
    "cost": {"s": 600, "i": 300, "v": 200},
    "stats": [["id", "VaultOfAlmierra"], ["Building Type", "Basic"], ["HP", "3000"], ["Armor type", "structure_human"], ["Melee defense", "0"], ["Ranged defense", "50"], ["Siege defense", "0"], ["Magic defense", "3"], ["Line of sight", "14"], ["Building radius", "2"], ["Footprint (cells)", "4 x 4"], ["Build time", "90"], ["Population", "0"], ["Supplies per tick", "0"], ["Supplies interval", "0"], ["Slot income per min (L1/L2/L3)", "0"], ["Vault bar capacity", "d / c / 0 / 5 / 0 / 0 / 0 / 0 / 8 / 0 / 0 / c / 0 / 0 / 0 / 0 / 7 / 0 / 1 / 7 / 0 / 0 / 0 / 0 / 1 / 0 / 2 / 7 / 0 / 0 / 0 / 0"], ["Vault sub-bars per bar", "5"], ["Max per faction", "1"], ["Min wall level", "0"], ["Garrison slots", "0"], ["Garrison arrows per occupant", "0"], ["Max iron", "0"], ["Max veilstone", "0"], ["Segment HP", "0"], ["Segment line of sight", "0"], ["Min era", "0"], ["Can attack", "no"], ["Train speed bonus", "0"], ["Trains", "none"], ["Research", "Second Coffer, Third Coffer, Fourth Coffer"], ["Tags", "Building"], ["PresentationId", "530"]],
    "nodes": [
      {"id": "so_lvl_VaultOfAlmierra_0", "a": 0, "r": 1, "t": "Vault of Almiérra - Lv 0", "k": "lvl", "o": "eco", "arw": true, "type": "", "race": "", "size": "", "d": ["Alanthor landmark - a bank of income bars", "The Alanthor age-up landmark, one per player and one of your keystones. Pay resources into its bars; every fifth of a bar you fill pays income each minute. The Coffers open more bars."], "req": [], "stats": [], "cost": {"s": 0, "i": 0, "v": 0}, "up": false, "researchTime": 0, "culture": "", "scope": "per", "on": false, "effects": [], "abilities": []},
      {"id": "so_lvl_VaultOfAlmierra_1", "a": 1, "r": 1, "t": "Vault of Almiérra - Lv 1", "k": "lvl", "o": "eco", "arw": true, "type": "", "race": "", "size": "", "d": ["HP x1.1", "Train time x0.87", "Attack cooldown x0.909"], "req": ["Age 1"], "stats": [], "cost": {"s": 0, "i": 0, "v": 0}, "up": true, "researchTime": 20.0, "culture": "Alanthor", "scope": "per", "on": false, "effects": [], "abilities": []},
      {"id": "so_lvl_VaultOfAlmierra_2", "a": 2, "r": 1, "t": "Vault of Almiérra - Lv 2", "k": "lvl", "o": "eco", "arw": true, "type": "", "race": "", "size": "", "d": ["HP x1.15", "Train time x0.8", "Attack cooldown x0.87"], "req": ["Vault of Almiérra - Lv 1"], "stats": [], "cost": {"s": 500, "i": 200, "v": 0}, "up": true, "researchTime": 30.0, "culture": "Alanthor", "scope": "per", "on": false, "effects": [], "abilities": []},
      {"id": "so_lvl_VaultOfAlmierra_3", "a": 3, "r": 1, "t": "Vault of Almiérra - Lv 3", "k": "lvl", "o": "eco", "arw": false, "type": "", "race": "", "size": "", "d": ["HP x1.2", "Train time x0.714", "Attack cooldown x0.833"], "req": ["Vault of Almiérra - Lv 2"], "stats": [], "cost": {"s": 1000, "i": 400, "v": 0}, "up": true, "researchTime": 45.0, "culture": "Alanthor", "scope": "per", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_SecondCoffer", "a": 0, "r": 2, "t": "Second Coffer", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Opens the Vault's second bar."], "req": [], "stats": [], "cost": {"s": 500, "i": 200, "v": 0}, "up": true, "researchTime": 90.0, "culture": "", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_ThirdCoffer", "a": 0, "r": 3, "t": "Third Coffer", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Opens the Vault's third bar."], "req": ["Second Coffer"], "stats": [], "cost": {"s": 900, "i": 400, "v": 100}, "up": true, "researchTime": 120.0, "culture": "", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_FourthCoffer", "a": 0, "r": 4, "t": "Fourth Coffer", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Opens the Vault's fourth bar."], "req": ["Third Coffer"], "stats": [], "cost": {"s": 1500, "i": 600, "v": 200}, "up": true, "researchTime": 150.0, "culture": "", "scope": "global", "on": false, "effects": [], "abilities": []}
    ]
  },
  {
    "id": "so_b_Palisade",
    "banner": "Palisade - Timber wall every culture can draw from Age 0",
    "mil": false,
    "cost": {"s": 100, "i": 0, "v": 0},
    "stats": [["id", "Palisade"], ["Building Type", "Basic"], ["HP", "600"], ["Armor type", "structure_human"], ["Melee defense", "8"], ["Ranged defense", "14"], ["Siege defense", "0"], ["Magic defense", "4"], ["Line of sight", "10"], ["Building radius", "1.6"], ["Footprint (cells)", "2 x 2"], ["Build time", "30"], ["Population", "0"], ["Supplies per tick", "0"], ["Supplies interval", "0"], ["Slot income per min (L1/L2/L3)", "0"], ["Vault bar capacity", "0"], ["Vault sub-bars per bar", "0"], ["Max per faction", "0"], ["Min wall level", "0"], ["Garrison slots", "0"], ["Garrison arrows per occupant", "0"], ["Max iron", "0"], ["Max veilstone", "0"], ["Segment HP", "0"], ["Segment line of sight", "0"], ["Min era", "0"], ["Can attack", "no"], ["Train speed bonus", "0"], ["Trains", "none"], ["Research", "none"], ["Tags", "Building"], ["PresentationId", "550"]],
    "nodes": [
      {"id": "so_lvl_Palisade_0", "a": 0, "r": 1, "t": "Palisade - Lv 0", "k": "lvl", "o": "eco", "arw": false, "type": "", "race": "", "size": "", "d": ["Timber wall every culture can draw from Age 0", "Drawn hub to hub; you pay per hub and per 3 m section. Sections can become gates. Only siege engines can break it."], "req": [], "stats": [], "cost": {"s": 0, "i": 0, "v": 0}, "up": false, "researchTime": 0, "culture": "", "scope": "per", "on": false, "effects": [], "abilities": []}
    ]
  },
  {
    "id": "so_b_PalisadeSegment",
    "banner": "Palisade Section - One 3 m palisade module. Paid per module when the fence is laid, never placed directly",
    "mil": false,
    "cost": {"s": 12, "i": 0, "v": 0},
    "stats": [["id", "PalisadeSegment"], ["Building Type", "Basic"], ["HP", "200"], ["Armor type", "structure_human"], ["Melee defense", "8"], ["Ranged defense", "14"], ["Siege defense", "0"], ["Magic defense", "4"], ["Line of sight", "5"], ["Building radius", "1.5"], ["Footprint (cells)", "4 x 4"], ["Build time", "30"], ["Population", "0"], ["Supplies per tick", "0"], ["Supplies interval", "0"], ["Slot income per min (L1/L2/L3)", "0"], ["Vault bar capacity", "0"], ["Vault sub-bars per bar", "0"], ["Max per faction", "0"], ["Min wall level", "0"], ["Garrison slots", "0"], ["Garrison arrows per occupant", "0"], ["Max iron", "0"], ["Max veilstone", "0"], ["Segment HP", "0"], ["Segment line of sight", "0"], ["Min era", "0"], ["Can attack", "no"], ["Train speed bonus", "0"], ["Trains", "none"], ["Research", "none"], ["Tags", "Building"], ["PresentationId", "552"]],
    "nodes": [
      {"id": "so_lvl_PalisadeSegment_0", "a": 0, "r": 1, "t": "Palisade Section - Lv 0", "k": "lvl", "o": "eco", "arw": false, "type": "", "race": "", "size": "", "d": ["One 3 m palisade module. Paid per module when the fence is laid, never placed directly"], "req": [], "stats": [], "cost": {"s": 0, "i": 0, "v": 0}, "up": false, "researchTime": 0, "culture": "", "scope": "per", "on": false, "effects": [], "abilities": []}
    ]
  },
  {
    "id": "so_b_Alanthor_WallGate",
    "banner": "Wall Gate - Gatehouse — one structure three modules wide, converted from a wall module",
    "mil": false,
    "cost": {"s": 80, "i": 30, "v": 0},
    "stats": [["id", "Alanthor_WallGate"], ["Building Type", "Basic"], ["HP", "500"], ["Armor type", "structure_human"], ["Melee defense", "7"], ["Ranged defense", "13"], ["Siege defense", "0"], ["Magic defense", "4"], ["Line of sight", "8"], ["Building radius", "1.6"], ["Footprint (cells)", "4 x 4"], ["Build time", "30"], ["Population", "0"], ["Supplies per tick", "0"], ["Supplies interval", "0"], ["Slot income per min (L1/L2/L3)", "0"], ["Vault bar capacity", "0"], ["Vault sub-bars per bar", "0"], ["Max per faction", "0"], ["Min wall level", "0"], ["Garrison slots", "0"], ["Garrison arrows per occupant", "0"], ["Max iron", "0"], ["Max veilstone", "0"], ["Segment HP", "0"], ["Segment line of sight", "0"], ["Min era", "0"], ["Can attack", "no"], ["Train speed bonus", "0"], ["Trains", "none"], ["Research", "none"], ["Tags", "Building"], ["PresentationId", "554"]],
    "nodes": [
      {"id": "so_lvl_Alanthor_WallGate_0", "a": 0, "r": 1, "t": "Wall Gate - Lv 0", "k": "lvl", "o": "eco", "arw": false, "type": "", "race": "", "size": "", "d": ["Gatehouse — one structure three modules wide, converted from a wall module", "Cut into a wall, three sections wide. It opens for your own and allied units and stays shut to enemies."], "req": [], "stats": [], "cost": {"s": 0, "i": 0, "v": 0}, "up": false, "researchTime": 0, "culture": "", "scope": "per", "on": false, "effects": [], "abilities": []}
    ]
  },
  {
    "id": "so_b_Mine",
    "banner": "Mine - Iron extractor - built on an iron node",
    "mil": false,
    "cost": {"s": 100, "i": 0, "v": 10},
    "stats": [["id", "Mine"], ["Building Type", "Basic"], ["HP", "1200"], ["Armor type", "structure_human"], ["Melee defense", "0"], ["Ranged defense", "50"], ["Siege defense", "0"], ["Magic defense", "0"], ["Line of sight", "12"], ["Building radius", "1.5"], ["Footprint (cells)", "2 x 2"], ["Build time", "25"], ["Population", "0"], ["Supplies per tick", "0"], ["Supplies interval", "0"], ["Slot income per min (L1/L2/L3)", "100 / 150 / 250"], ["Vault bar capacity", "0"], ["Vault sub-bars per bar", "0"], ["Max per faction", "0"], ["Min wall level", "0"], ["Garrison slots", "0"], ["Garrison arrows per occupant", "0"], ["Max iron", "0"], ["Max veilstone", "0"], ["Segment HP", "0"], ["Segment line of sight", "0"], ["Min era", "1"], ["Can attack", "no"], ["Train speed bonus", "0"], ["Trains", "none"], ["Research", "Deep Shafts, Rich Seams"], ["Tags", "Building"], ["PresentationId", "364"]],
    "nodes": [
      {"id": "so_lvl_Mine_0", "a": 0, "r": 1, "t": "Mine - Lv 0", "k": "lvl", "o": "eco", "arw": true, "type": "", "race": "", "size": "", "d": ["Iron extractor - built on an iron node", "Built on an iron node in your territory; pays iron until the node runs dry, then keeps paying a small share. Its levels raise the yield. Researches Deep Shafts and Rich Seams."], "req": [], "stats": [], "cost": {"s": 0, "i": 0, "v": 0}, "up": false, "researchTime": 0, "culture": "", "scope": "per", "on": false, "effects": [], "abilities": []},
      {"id": "so_lvl_Mine_1", "a": 1, "r": 1, "t": "Mine - Lv 1", "k": "lvl", "o": "eco", "arw": true, "type": "", "race": "", "size": "", "d": ["HP x1.1", "Train time x0.87", "Attack cooldown x0.909", "Slot income 130 / min"], "req": ["Age 1"], "stats": [], "cost": {"s": 0, "i": 0, "v": 0}, "up": true, "researchTime": 20.0, "culture": "Alanthor", "scope": "per", "on": false, "effects": [], "abilities": []},
      {"id": "so_lvl_Mine_2", "a": 2, "r": 1, "t": "Mine - Lv 2", "k": "lvl", "o": "eco", "arw": true, "type": "", "race": "", "size": "", "d": ["HP x1.15", "Train time x0.8", "Attack cooldown x0.87", "Slot income 140 / min"], "req": ["Mine - Lv 1"], "stats": [], "cost": {"s": 600, "i": 250, "v": 0}, "up": true, "researchTime": 30.0, "culture": "Alanthor", "scope": "per", "on": false, "effects": [], "abilities": []},
      {"id": "so_lvl_Mine_3", "a": 3, "r": 1, "t": "Mine - Lv 3", "k": "lvl", "o": "eco", "arw": false, "type": "", "race": "", "size": "", "d": ["HP x1.2", "Train time x0.714", "Attack cooldown x0.833", "Slot income 150 / min"], "req": ["Mine - Lv 2"], "stats": [], "cost": {"s": 1100, "i": 450, "v": 0}, "up": true, "researchTime": 45.0, "culture": "Alanthor", "scope": "per", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_DeepShafts", "a": 0, "r": 2, "t": "Deep Shafts", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Your Mines and Veilstone Mines pay 20% more."], "req": [], "stats": [], "cost": {"s": 150, "i": 0, "v": 20}, "up": true, "researchTime": 40.0, "culture": "", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_RichSeams", "a": 0, "r": 3, "t": "Rich Seams", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Your Mines and Veilstone Mines pay 30% more, in place of Deep Shafts' 20%."], "req": ["Deep Shafts"], "stats": [], "cost": {"s": 300, "i": 0, "v": 60}, "up": true, "researchTime": 60.0, "culture": "", "scope": "global", "on": false, "effects": [], "abilities": []}
    ]
  },
  {
    "id": "so_b_TempleOfRidan",
    "banner": "Temple of Ridan - Religion: trains Litharchs, heals allies around it",
    "mil": false,
    "cost": {"s": 200, "i": 100, "v": 0},
    "stats": [["id", "TempleOfRidan"], ["Building Type", "Basic"], ["HP", "3000"], ["Armor type", "structure_human"], ["Melee defense", "0"], ["Ranged defense", "50"], ["Siege defense", "0"], ["Magic defense", "6"], ["Line of sight", "18"], ["Building radius", "2.5"], ["Footprint (cells)", "4 x 4"], ["Build time", "40"], ["Population", "0"], ["Supplies per tick", "0"], ["Supplies interval", "0"], ["Slot income per min (L1/L2/L3)", "0"], ["Vault bar capacity", "0"], ["Vault sub-bars per bar", "0"], ["Max per faction", "1"], ["Min wall level", "0"], ["Garrison slots", "0"], ["Garrison arrows per occupant", "0"], ["Max iron", "0"], ["Max veilstone", "0"], ["Segment HP", "0"], ["Segment line of sight", "0"], ["Min era", "0"], ["Can attack", "no"], ["Train speed bonus", "0"], ["Trains", "Litharch, Litharch"], ["Research", "Fervored Masses, Heightened Masses, Pious Masses, Warrior Priests, Prayer Beads, Linen Vestments, Litany, Wool Vestments, Veteran Litharchs, Swift Rites, Long Reach, Psalter, Blessed Vestments, Elite Litharchs, Twin Blessing"], ["Tags", "Building"], ["PresentationId", "521"]],
    "nodes": [
      {"id": "so_lvl_TempleOfRidan_0", "a": 0, "r": 1, "t": "Temple of Ridan - Lv 0", "k": "lvl", "o": "eco", "arw": false, "type": "", "race": "", "size": "", "d": ["Religion: trains Litharchs, heals allies around it", "One per player and one of your keystones. Trains Litharchs, slowly heals allied units around it, and researches the Litharch upgrades as your sects grow."], "req": [], "stats": [], "cost": {"s": 0, "i": 0, "v": 0}, "up": false, "researchTime": 0, "culture": "", "scope": "per", "on": false, "effects": [], "abilities": []},
      {"id": "so_unit_TempleOfRidan_Litharch", "a": 0, "r": 2, "t": "Litharch", "k": "mil", "o": "", "arw": false, "type": "Magic", "race": "", "size": "", "d": ["Trained at Temple of Ridan"], "req": [], "stats": [["Id", "Litharch"], ["Class", "human_support"], ["HP", "70"], ["Speed", "3.6"], ["Training time", "16.8"], ["Population cost", "1"], ["Damage", "0"], ["Damage type", "magic"], ["Armor type", "ranged"], ["Melee defense", "0"], ["Ranged defense", "0"], ["Siege defense", "0"], ["Magic defense", "3"], ["Attack cooldown", "1.5"], ["Min attack range", "0"], ["Attack range", "10"], ["Line of sight", "20"], ["Aim time", "0"], ["Fire cone", "0"], ["Radius", "0.5"], ["Trajectory", "none"], ["Projectile speed", "0"], ["Min building level", "0"], ["Build speed", "0"], ["Gathering speed", "0"], ["Heals per second", "3"], ["Heal range", "10"], ["Siege range", "0"], ["Siege cooldown", "0"], ["AoE radius", "0"], ["Bonus vs tags", "none"], ["Tags", "Ranged"], ["Abilities", "Cleanse, Cleanse Pulse"], ["PresentationId", "207"]], "cost": {"s": 80, "i": 30, "v": 0}, "up": false, "researchTime": 0, "culture": "", "scope": "global", "on": false, "effects": [], "abilities": ["Cleanse", "Cleanse Pulse"]},
      {"id": "so_unit_TempleOfRidan_Alanthor_Litharch", "a": 1, "r": 2, "t": "Litharch", "k": "mil", "o": "", "arw": false, "type": "Magic", "race": "", "size": "", "d": ["Trained at Temple of Ridan"], "req": [], "stats": [["Id", "Alanthor_Litharch"], ["Class", "human_support"], ["HP", "70"], ["Speed", "3.6"], ["Training time", "16.8"], ["Population cost", "1"], ["Damage", "0"], ["Damage type", "magic"], ["Armor type", "ranged"], ["Melee defense", "0"], ["Ranged defense", "0"], ["Siege defense", "0"], ["Magic defense", "3"], ["Attack cooldown", "1.5"], ["Min attack range", "0"], ["Attack range", "10"], ["Line of sight", "20"], ["Aim time", "0"], ["Fire cone", "0"], ["Radius", "0.5"], ["Trajectory", "none"], ["Projectile speed", "0"], ["Min building level", "0"], ["Build speed", "0"], ["Gathering speed", "0"], ["Heals per second", "3"], ["Heal range", "10"], ["Siege range", "0"], ["Siege cooldown", "0"], ["AoE radius", "0"], ["Bonus vs tags", "none"], ["Tags", "Ranged"], ["Abilities", "Cleanse, Cleanse Pulse"], ["PresentationId", "602"]], "cost": {"s": 80, "i": 30, "v": 0}, "up": false, "researchTime": 0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": ["Cleanse", "Cleanse Pulse"]},
      {"id": "so_tech_FervoredMasses", "a": 0, "r": 3, "t": "Fervored Masses", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["The Temple's healing aura rises from 6% to 15% of health per second."], "req": ["Pious Masses"], "stats": [], "cost": {"s": 0, "i": 0, "v": 678}, "up": true, "researchTime": 50.0, "culture": "", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_HeightenedMasses", "a": 0, "r": 4, "t": "Heightened Masses", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["The Temple's healing aura rises from 1% to 3% of health per second."], "req": [], "stats": [], "cost": {"s": 177, "i": 0, "v": 0}, "up": true, "researchTime": 30.0, "culture": "", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_PiousMasses", "a": 0, "r": 5, "t": "Pious Masses", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["The Temple's healing aura rises from 3% to 6% of health per second."], "req": ["Heightened Masses"], "stats": [], "cost": {"s": 0, "i": 0, "v": 410}, "up": true, "researchTime": 40.0, "culture": "", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_WarriorPriests", "a": 0, "r": 6, "t": "Warrior Priests", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Litharchs take up arms: a melee attack of 6 damage every 1.5 s."], "req": [], "stats": [], "cost": {"s": 193, "i": 50, "v": 0}, "up": true, "researchTime": 35.0, "culture": "", "scope": "global", "on": false, "effects": [{"target": "unit:Litharch", "stat": "Damage", "op": "set", "value": 6.0}, {"target": "unit:Litharch", "stat": "Attack cooldown", "op": "set", "value": 1.5}], "abilities": []},
      {"id": "so_tech_PrayerBeads", "a": 1, "r": 3, "t": "Prayer Beads", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Litharchs heal faster.", "unit:Litharch: HealRate Add 1"], "req": ["Temple of Ridan Lv 1"], "stats": [], "cost": {"s": 75, "i": 30, "v": 0}, "up": true, "researchTime": 30.0, "culture": "", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_LinenVestments", "a": 1, "r": 4, "t": "Linen Vestments", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Litharchs: +1 melee and +1 ranged armour."], "req": ["Temple of Ridan Lv 1"], "stats": [], "cost": {"s": 75, "i": 30, "v": 0}, "up": true, "researchTime": 30.0, "culture": "", "scope": "global", "on": false, "effects": [{"target": "unit:Litharch", "stat": "Melee defense", "op": "+", "value": 1.0}, {"target": "unit:Litharch", "stat": "Ranged defense", "op": "+", "value": 1.0}], "abilities": []},
      {"id": "so_tech_Litany", "a": 2, "r": 2, "t": "Litany", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Litharchs heal faster.", "unit:Litharch: HealRate Add 1"], "req": ["Prayer Beads", "Temple of Ridan Lv 2"], "stats": [], "cost": {"s": 150, "i": 100, "v": 0}, "up": true, "researchTime": 40.0, "culture": "", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_WoolVestments", "a": 2, "r": 3, "t": "Wool Vestments", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Litharchs: +1 melee and +1 ranged armour."], "req": ["Linen Vestments", "Temple of Ridan Lv 2"], "stats": [], "cost": {"s": 150, "i": 100, "v": 0}, "up": true, "researchTime": 40.0, "culture": "", "scope": "global", "on": false, "effects": [{"target": "unit:Litharch", "stat": "Melee defense", "op": "+", "value": 1.0}, {"target": "unit:Litharch", "stat": "Ranged defense", "op": "+", "value": 1.0}], "abilities": []},
      {"id": "so_tech_VeteranLitharchs", "a": 2, "r": 4, "t": "Veteran Litharchs", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Litharchs: +10 health."], "req": ["Temple of Ridan Lv 2"], "stats": [], "cost": {"s": 120, "i": 60, "v": 0}, "up": true, "researchTime": 40.0, "culture": "", "scope": "global", "on": false, "effects": [{"target": "unit:Litharch", "stat": "HP", "op": "+", "value": 10.0}], "abilities": []},
      {"id": "so_tech_SwiftRites", "a": 2, "r": 5, "t": "Swift Rites", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Litharch abilities recharge 25% faster.", "unit:Litharch: AbilityCooldown Pct -25"], "req": ["Temple of Ridan Lv 2"], "stats": [], "cost": {"s": 120, "i": 60, "v": 0}, "up": true, "researchTime": 40.0, "culture": "", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_LongReach", "a": 2, "r": 6, "t": "Long Reach", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Litharchs heal from 2 m farther away.", "unit:Litharch: HealRange Add 2"], "req": ["Temple of Ridan Lv 2"], "stats": [], "cost": {"s": 120, "i": 60, "v": 0}, "up": true, "researchTime": 40.0, "culture": "", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_Psalter", "a": 3, "r": 2, "t": "Psalter", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Litharchs heal faster.", "unit:Litharch: HealRate Add 1"], "req": ["Litany", "Temple of Ridan Lv 3"], "stats": [], "cost": {"s": 250, "i": 150, "v": 100}, "up": true, "researchTime": 50.0, "culture": "", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_BlessedVestments", "a": 3, "r": 3, "t": "Blessed Vestments", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Litharchs: +1 melee and +1 ranged armour."], "req": ["Wool Vestments", "Temple of Ridan Lv 3"], "stats": [], "cost": {"s": 250, "i": 150, "v": 100}, "up": true, "researchTime": 50.0, "culture": "", "scope": "global", "on": false, "effects": [{"target": "unit:Litharch", "stat": "Melee defense", "op": "+", "value": 1.0}, {"target": "unit:Litharch", "stat": "Ranged defense", "op": "+", "value": 1.0}], "abilities": []},
      {"id": "so_tech_EliteLitharchs", "a": 3, "r": 4, "t": "Elite Litharchs", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Litharchs: +15 health."], "req": ["Veteran Litharchs", "Temple of Ridan Lv 3"], "stats": [], "cost": {"s": 200, "i": 100, "v": 50}, "up": true, "researchTime": 50.0, "culture": "", "scope": "global", "on": false, "effects": [{"target": "unit:Litharch", "stat": "HP", "op": "+", "value": 15.0}], "abilities": []},
      {"id": "so_tech_TwinBlessing", "a": 3, "r": 5, "t": "Twin Blessing", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Each heal also mends the most wounded other ally in reach."], "req": ["Temple of Ridan Lv 3"], "stats": [], "cost": {"s": 300, "i": 200, "v": 150}, "up": true, "researchTime": 50.0, "culture": "", "scope": "global", "on": false, "effects": [], "abilities": []}
    ]
  },
  {
    "id": "so_b_VeilstoneMine",
    "banner": "Veilstone Mine - Veilstone extractor - built on a veilstone outcrop",
    "mil": false,
    "cost": {"s": 100, "i": 0, "v": 10},
    "stats": [["id", "VeilstoneMine"], ["Building Type", "Basic"], ["HP", "1200"], ["Armor type", "structure_human"], ["Melee defense", "0"], ["Ranged defense", "50"], ["Siege defense", "0"], ["Magic defense", "0"], ["Line of sight", "12"], ["Building radius", "1.5"], ["Footprint (cells)", "2 x 2"], ["Build time", "30"], ["Population", "0"], ["Supplies per tick", "0"], ["Supplies interval", "0"], ["Slot income per min (L1/L2/L3)", "100 / 150 / 250"], ["Vault bar capacity", "0"], ["Vault sub-bars per bar", "0"], ["Max per faction", "0"], ["Min wall level", "0"], ["Garrison slots", "0"], ["Garrison arrows per occupant", "0"], ["Max iron", "0"], ["Max veilstone", "0"], ["Segment HP", "0"], ["Segment line of sight", "0"], ["Min era", "1"], ["Can attack", "no"], ["Train speed bonus", "0"], ["Trains", "none"], ["Research", "none"], ["Tags", "Building"], ["PresentationId", "566"]],
    "nodes": [
      {"id": "so_lvl_VeilstoneMine_0", "a": 0, "r": 1, "t": "Veilstone Mine - Lv 0", "k": "lvl", "o": "eco", "arw": true, "type": "", "race": "", "size": "", "d": ["Veilstone extractor - built on a veilstone outcrop", "Built on a veilstone outcrop in your territory; pays veilstone until the seam runs dry. Its levels raise the yield steeply."], "req": [], "stats": [], "cost": {"s": 0, "i": 0, "v": 0}, "up": false, "researchTime": 0, "culture": "", "scope": "per", "on": false, "effects": [], "abilities": []},
      {"id": "so_lvl_VeilstoneMine_1", "a": 1, "r": 1, "t": "Veilstone Mine - Lv 1", "k": "lvl", "o": "eco", "arw": true, "type": "", "race": "", "size": "", "d": ["HP x1.1", "Train time x0.87", "Attack cooldown x0.909", "Slot income 120 / min"], "req": ["Age 1"], "stats": [], "cost": {"s": 0, "i": 0, "v": 0}, "up": true, "researchTime": 20.0, "culture": "Alanthor", "scope": "per", "on": false, "effects": [], "abilities": []},
      {"id": "so_lvl_VeilstoneMine_2", "a": 2, "r": 1, "t": "Veilstone Mine - Lv 2", "k": "lvl", "o": "eco", "arw": true, "type": "", "race": "", "size": "", "d": ["HP x1.15", "Train time x0.8", "Attack cooldown x0.87", "Slot income 180 / min"], "req": ["Veilstone Mine - Lv 1"], "stats": [], "cost": {"s": 600, "i": 250, "v": 0}, "up": true, "researchTime": 30.0, "culture": "Alanthor", "scope": "per", "on": false, "effects": [], "abilities": []},
      {"id": "so_lvl_VeilstoneMine_3", "a": 3, "r": 1, "t": "Veilstone Mine - Lv 3", "k": "lvl", "o": "eco", "arw": false, "type": "", "race": "", "size": "", "d": ["HP x1.2", "Train time x0.714", "Attack cooldown x0.833", "Slot income 260 / min"], "req": ["Veilstone Mine - Lv 2"], "stats": [], "cost": {"s": 1100, "i": 450, "v": 0}, "up": true, "researchTime": 45.0, "culture": "Alanthor", "scope": "per", "on": false, "effects": [], "abilities": []}
    ]
  },
  {
    "id": "so_b_Lookout",
    "banner": "Watch Tower - Sees far, does not fight",
    "mil": false,
    "cost": {"s": 40, "i": 0, "v": 0},
    "stats": [["id", "Lookout"], ["Building Type", "Basic"], ["HP", "600"], ["Armor type", "structure_human"], ["Melee defense", "0"], ["Ranged defense", "50"], ["Siege defense", "0"], ["Magic defense", "1"], ["Line of sight", "32"], ["Building radius", "1.6"], ["Footprint (cells)", "2 x 2"], ["Build time", "12"], ["Population", "0"], ["Supplies per tick", "0"], ["Supplies interval", "0"], ["Slot income per min (L1/L2/L3)", "0"], ["Vault bar capacity", "0"], ["Vault sub-bars per bar", "0"], ["Max per faction", "0"], ["Min wall level", "0"], ["Garrison slots", "0"], ["Garrison arrows per occupant", "0"], ["Max iron", "0"], ["Max veilstone", "0"], ["Segment HP", "0"], ["Segment line of sight", "0"], ["Min era", "0"], ["Can attack", "no"], ["Train speed bonus", "0"], ["Trains", "none"], ["Research", "none"], ["Tags", "Building"], ["PresentationId", "545"]],
    "nodes": [
      {"id": "so_lvl_Lookout_0", "a": 0, "r": 1, "t": "Watch Tower - Lv 0", "k": "lvl", "o": "eco", "arw": false, "type": "", "race": "", "size": "", "d": ["Sees far, does not fight", "A cheap timber lookout every culture can raise in any age. It sees far and does nothing else. Alanthor can upgrade it into a Battle Tower in territory they own."], "req": [], "stats": [], "cost": {"s": 0, "i": 0, "v": 0}, "up": false, "researchTime": 0, "culture": "", "scope": "per", "on": false, "effects": [], "abilities": []}
    ]
  },
  {
    "id": "so_b_FiendstoneKeep",
    "banner": "Fiendstone Keep - Feraldis landmark: ages you up, draws the Crowned",
    "mil": false,
    "cost": {"s": 600, "i": 300, "v": 200},
    "stats": [["id", "FiendstoneKeep"], ["Building Type", "Basic"], ["HP", "3000"], ["Armor type", "structure_human"], ["Melee defense", "0"], ["Ranged defense", "50"], ["Siege defense", "0"], ["Magic defense", "3"], ["Line of sight", "18"], ["Building radius", "2.4"], ["Footprint (cells)", "6 x 6"], ["Build time", "90"], ["Population", "0"], ["Supplies per tick", "0"], ["Supplies interval", "0"], ["Slot income per min (L1/L2/L3)", "0"], ["Vault bar capacity", "0"], ["Vault sub-bars per bar", "0"], ["Max per faction", "0"], ["Min wall level", "0"], ["Garrison slots", "0"], ["Garrison arrows per occupant", "0"], ["Max iron", "0"], ["Max veilstone", "0"], ["Segment HP", "0"], ["Segment line of sight", "0"], ["Min era", "0"], ["Can attack", "no"], ["Train speed bonus", "0"], ["Trains", "none"], ["Research", "Additional Towers, Ballista Emplacement, Reinforced Walls, Trebuchet Emplacement"], ["Tags", "Building"], ["PresentationId", "540"]],
    "nodes": [
      {"id": "so_lvl_FiendstoneKeep_0", "a": 0, "r": 1, "t": "Fiendstone Keep - Lv 0", "k": "lvl", "o": "eco", "arw": false, "type": "", "race": "", "size": "", "d": ["Feraldis landmark: ages you up, draws the Crowned", "The Feraldis age-up landmark, one per player and one of your keystones. It shoots volleys at attackers, researches upgrades for every great unit, and draws the Crowned for lives. The Crowned falls if the Keep does."], "req": [], "stats": [], "cost": {"s": 0, "i": 0, "v": 0}, "up": false, "researchTime": 0, "culture": "", "scope": "per", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_AdditionalTowers", "a": 0, "r": 2, "t": "Additional Towers", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["The Keep's auto-fire strikes two additional targets per volley."], "req": [], "stats": [], "cost": {"s": 240, "i": 80, "v": 0}, "up": true, "researchTime": 35.0, "culture": "", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_BallistaEmplacement", "a": 0, "r": 3, "t": "Ballista Emplacement", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["The Keep's auto-fire gains an extra single-target ballista bolt (18 siege damage) each volley."], "req": [], "stats": [], "cost": {"s": 200, "i": 80, "v": 0}, "up": true, "researchTime": 35.0, "culture": "", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_ReinforcedWalls", "a": 0, "r": 4, "t": "Reinforced Walls", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["The Keep's hull is reinforced: +20 percent Max HP."], "req": [], "stats": [], "cost": {"s": 180, "i": 60, "v": 0}, "up": true, "researchTime": 30.0, "culture": "", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_TrebuchetEmplacement", "a": 0, "r": 5, "t": "Trebuchet Emplacement", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["The Keep's auto-fire gains an arcing trebuchet shot (36 siege damage, splash) each volley."], "req": ["Ballista Emplacement"], "stats": [], "cost": {"s": 0, "i": 140, "v": 500}, "up": true, "researchTime": 45.0, "culture": "", "scope": "global", "on": false, "effects": [], "abilities": []}
    ]
  },
  {
    "id": "so_b_ThessarasCrossing",
    "banner": "Thessara's Crossing - Runai landmark - ages you into the Runai; the home of the caravans",
    "mil": false,
    "cost": {"s": 600, "i": 300, "v": 200},
    "stats": [["id", "ThessarasCrossing"], ["Building Type", "Basic"], ["HP", "3000"], ["Armor type", "structure_human"], ["Melee defense", "0"], ["Ranged defense", "50"], ["Siege defense", "0"], ["Magic defense", "2"], ["Line of sight", "22"], ["Building radius", "1.8"], ["Footprint (cells)", "4 x 4"], ["Build time", "120"], ["Population", "0"], ["Supplies per tick", "0"], ["Supplies interval", "0"], ["Slot income per min (L1/L2/L3)", "0"], ["Vault bar capacity", "0"], ["Vault sub-bars per bar", "0"], ["Max per faction", "1"], ["Min wall level", "0"], ["Garrison slots", "0"], ["Garrison arrows per occupant", "0"], ["Max iron", "0"], ["Max veilstone", "0"], ["Segment HP", "0"], ["Segment line of sight", "0"], ["Min era", "0"], ["Can attack", "no"], ["Train speed bonus", "0"], ["Trains", "none"], ["Research", "none"], ["Tags", "Building"], ["PresentationId", "590"]],
    "nodes": [
      {"id": "so_lvl_ThessarasCrossing_0", "a": 0, "r": 1, "t": "Thessara's Crossing - Lv 0", "k": "lvl", "o": "eco", "arw": false, "type": "", "race": "", "size": "", "d": ["Runai landmark - ages you into the Runai; the home of the caravans", "Building it ages you into the Runai. Your caravans, free, drive between it and your Trading Posts, Mines and Sanctuaries, and everything about them is researched here."], "req": [], "stats": [], "cost": {"s": 0, "i": 0, "v": 0}, "up": false, "researchTime": 0, "culture": "", "scope": "per", "on": false, "effects": [], "abilities": []}
    ]
  },
  {
    "id": "so_b_Alanthor_WallSegment",
    "banner": "Wall Segment - One 3 m stone curtain module. Paid per module when the wall is laid, never placed directly",
    "mil": false,
    "cost": {"s": 20, "i": 10, "v": 0},
    "stats": [["id", "Alanthor_WallSegment"], ["Building Type", "Alanthor"], ["HP", "200"], ["Armor type", "structure_human"], ["Melee defense", "8"], ["Ranged defense", "14"], ["Siege defense", "0"], ["Magic defense", "4"], ["Line of sight", "5"], ["Building radius", "1.5"], ["Footprint (cells)", "4 x 4"], ["Build time", "30"], ["Population", "0"], ["Supplies per tick", "0"], ["Supplies interval", "0"], ["Slot income per min (L1/L2/L3)", "0"], ["Vault bar capacity", "0"], ["Vault sub-bars per bar", "0"], ["Max per faction", "0"], ["Min wall level", "0"], ["Garrison slots", "0"], ["Garrison arrows per occupant", "0"], ["Max iron", "0"], ["Max veilstone", "0"], ["Segment HP", "0"], ["Segment line of sight", "0"], ["Min era", "0"], ["Can attack", "no"], ["Train speed bonus", "0"], ["Trains", "none"], ["Research", "none"], ["Tags", "Building"], ["PresentationId", "552"]],
    "nodes": [
      {"id": "so_lvl_Alanthor_WallSegment_0", "a": 1, "r": 1, "t": "Wall Segment", "k": "lvl", "o": "eco", "arw": false, "type": "", "race": "", "size": "", "d": ["One 3 m stone curtain module. Paid per module when the wall is laid, never placed directly"], "req": [], "stats": [], "cost": {"s": 0, "i": 0, "v": 0}, "up": false, "researchTime": 0, "culture": "", "scope": "per", "on": false, "effects": [], "abilities": []}
    ]
  },
  {
    "id": "so_b_Alanthor_BallistaEmplacement",
    "banner": "Ballista Emplacement - Wall-mounted bolt thrower - needs a Battlemented wall",
    "mil": false,
    "cost": {"s": 280, "i": 160, "v": 0},
    "stats": [["id", "Alanthor_BallistaEmplacement"], ["Building Type", "Alanthor"], ["HP", "1000"], ["Armor type", "structure_human"], ["Melee defense", "0"], ["Ranged defense", "50"], ["Siege defense", "0"], ["Magic defense", "4"], ["Line of sight", "22"], ["Building radius", "2"], ["Footprint (cells)", "2 x 2"], ["Build time", "30"], ["Population", "0"], ["Supplies per tick", "0"], ["Supplies interval", "0"], ["Slot income per min (L1/L2/L3)", "0"], ["Vault bar capacity", "0"], ["Vault sub-bars per bar", "0"], ["Max per faction", "0"], ["Min wall level", "2"], ["Garrison slots", "0"], ["Garrison arrows per occupant", "0"], ["Max iron", "0"], ["Max veilstone", "0"], ["Segment HP", "0"], ["Segment line of sight", "0"], ["Min era", "1"], ["Can attack", "no"], ["Train speed bonus", "0"], ["Trains", "none"], ["Research", "none"], ["Tags", "Building"], ["PresentationId", "570"]],
    "nodes": [
      {"id": "so_lvl_Alanthor_BallistaEmplacement_0", "a": 1, "r": 1, "t": "Ballista Emplacement", "k": "lvl", "o": "eco", "arw": false, "type": "", "race": "", "size": "", "d": ["Wall-mounted bolt thrower - needs a Battlemented wall", "Converted from a wall section. Its Emplaced Ballista shoots far and hits hard but slowly, and cannot hit what stands right below the wall."], "req": [], "stats": [], "cost": {"s": 0, "i": 0, "v": 0}, "up": false, "researchTime": 0, "culture": "", "scope": "per", "on": false, "effects": [], "abilities": []},
      {"id": "so_unit_Alanthor_BallistaEmplacement_Alanthor_EmplacedBallista", "a": 1, "r": 2, "t": "Emplaced Ballista", "k": "mil", "o": "", "arw": false, "type": "Siege", "race": "", "size": "", "d": ["Spawned by Ballista Emplacement (not trained)"], "req": ["Ballista Emplacement Lv 1"], "stats": [["Id", "Alanthor_EmplacedBallista"], ["Class", "machinery_siege"], ["HP", "260"], ["Speed", "0"], ["Training time", "10.5"], ["Population cost", "0"], ["Damage", "46"], ["Damage type", "siege"], ["Armor type", "ranged"], ["Melee defense", "0"], ["Ranged defense", "4"], ["Siege defense", "0"], ["Magic defense", "0"], ["Attack cooldown", "3.5"], ["Min attack range", "8"], ["Attack range", "26"], ["Line of sight", "30"], ["Aim time", "1"], ["Fire cone", "0"], ["Radius", "1"], ["Trajectory", "flat"], ["Projectile speed", "42"], ["Min building level", "1"], ["Build speed", "0"], ["Gathering speed", "0"], ["Heals per second", "0"], ["Heal range", "0"], ["Siege range", "0"], ["Siege cooldown", "0"], ["AoE radius", "0"], ["Bonus vs tags", "+30 vs Building"], ["Tags", "Ranged, Siege, Heavy"], ["Abilities", "none"], ["PresentationId", "385"]], "cost": {"s": 70, "i": 40, "v": 0}, "up": false, "researchTime": 0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": []}
    ]
  },
  {
    "id": "so_b_Alanthor_TrebuchetEmplacement",
    "banner": "Cannon Emplacement - Wall-mounted cannon - needs a Shielded wall",
    "mil": false,
    "cost": {"s": 520, "i": 280, "v": 80},
    "stats": [["id", "Alanthor_TrebuchetEmplacement"], ["Building Type", "Alanthor"], ["HP", "1400"], ["Armor type", "structure_human"], ["Melee defense", "0"], ["Ranged defense", "50"], ["Siege defense", "0"], ["Magic defense", "4"], ["Line of sight", "26"], ["Building radius", "3"], ["Footprint (cells)", "3 x 3"], ["Build time", "30"], ["Population", "0"], ["Supplies per tick", "0"], ["Supplies interval", "0"], ["Slot income per min (L1/L2/L3)", "0"], ["Vault bar capacity", "0"], ["Vault sub-bars per bar", "0"], ["Max per faction", "0"], ["Min wall level", "3"], ["Garrison slots", "0"], ["Garrison arrows per occupant", "0"], ["Max iron", "0"], ["Max veilstone", "0"], ["Segment HP", "0"], ["Segment line of sight", "0"], ["Min era", "1"], ["Can attack", "no"], ["Train speed bonus", "0"], ["Trains", "none"], ["Research", "none"], ["Tags", "Building"], ["PresentationId", "571"]],
    "nodes": [
      {"id": "so_lvl_Alanthor_TrebuchetEmplacement_0", "a": 1, "r": 1, "t": "Cannon Emplacement", "k": "lvl", "o": "eco", "arw": false, "type": "", "race": "", "size": "", "d": ["Wall-mounted cannon - needs a Shielded wall", "Converted from a wall section. Its Emplaced Cannon hits an area very far away, but cannot hit what is close."], "req": [], "stats": [], "cost": {"s": 0, "i": 0, "v": 0}, "up": false, "researchTime": 0, "culture": "", "scope": "per", "on": false, "effects": [], "abilities": []},
      {"id": "so_unit_Alanthor_TrebuchetEmplacement_Alanthor_EmplacedTrebuchet", "a": 1, "r": 2, "t": "Emplaced Cannon", "k": "mil", "o": "", "arw": false, "type": "Siege", "race": "", "size": "", "d": ["Spawned by Cannon Emplacement (not trained)"], "req": ["Cannon Emplacement Lv 1"], "stats": [["Id", "Alanthor_EmplacedTrebuchet"], ["Class", "machinery_siege"], ["HP", "320"], ["Speed", "0"], ["Training time", "14"], ["Population cost", "0"], ["Damage", "84"], ["Damage type", "siege"], ["Armor type", "ranged"], ["Melee defense", "0"], ["Ranged defense", "4"], ["Siege defense", "0"], ["Magic defense", "0"], ["Attack cooldown", "8"], ["Min attack range", "14"], ["Attack range", "38.4"], ["Line of sight", "52"], ["Aim time", "0"], ["Fire cone", "15"], ["Radius", "1"], ["Trajectory", "flat"], ["Projectile speed", "60"], ["Min building level", "1"], ["Build speed", "0"], ["Gathering speed", "0"], ["Heals per second", "0"], ["Heal range", "0"], ["Siege range", "0"], ["Siege cooldown", "0"], ["AoE radius", "4"], ["Bonus vs tags", "+32 vs Building"], ["Tags", "Ranged, Siege, Heavy"], ["Abilities", "none"], ["PresentationId", "434"]], "cost": {"s": 130, "i": 70, "v": 20}, "up": false, "researchTime": 0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": []}
    ]
  },
  {
    "id": "so_b_ArcheryRange",
    "banner": "Archery Range - Trains archers - Crossbowman at L2, Longbowman at L3",
    "mil": true,
    "cost": {"s": 162, "i": 50, "v": 0},
    "stats": [["id", "ArcheryRange"], ["Building Type", "Alanthor"], ["HP", "1600"], ["Armor type", "structure_human"], ["Melee defense", "0"], ["Ranged defense", "50"], ["Siege defense", "0"], ["Magic defense", "2"], ["Line of sight", "18"], ["Building radius", "1.6"], ["Footprint (cells)", "4 x 4"], ["Build time", "30"], ["Population", "0"], ["Supplies per tick", "0"], ["Supplies interval", "0"], ["Slot income per min (L1/L2/L3)", "0"], ["Vault bar capacity", "0"], ["Vault sub-bars per bar", "0"], ["Max per faction", "0"], ["Min wall level", "0"], ["Garrison slots", "0"], ["Garrison arrows per occupant", "0"], ["Max iron", "0"], ["Max veilstone", "0"], ["Segment HP", "0"], ["Segment line of sight", "0"], ["Min era", "2"], ["Can attack", "no"], ["Train speed bonus", "0"], ["Trains", "Archer, Crossbowman, Longbowman"], ["Research", "Choreographed Volleys, Deploy Stakes, Fletching, Iron Arrows, Stone Arrows, Veilstone Arrows, Cured Leather Brigandine, Steel-Plated Brigandine, Chainmail Brigandine, Double Shot, Recurve Bows, Arrow Shower, Compound Bows, Pavise, Charged Shot, Fire Arrows"], ["Tags", "Building"], ["PresentationId", "511"]],
    "nodes": [
      {"id": "so_lvl_ArcheryRange_1", "a": 1, "r": 1, "t": "Archery Range - Lv 1", "k": "lvl", "o": "mil", "arw": true, "type": "", "race": "", "size": "", "d": ["HP x1.1", "Train time x0.8", "Attack cooldown x0.909"], "req": ["Age 1"], "stats": [], "cost": {"s": 0, "i": 0, "v": 0}, "up": true, "researchTime": 20.0, "culture": "Alanthor", "scope": "per", "on": false, "effects": [], "abilities": []},
      {"id": "so_lvl_ArcheryRange_2", "a": 2, "r": 1, "t": "Archery Range - Lv 2", "k": "lvl", "o": "mil", "arw": true, "type": "", "race": "", "size": "", "d": ["HP x1.15", "Train time x0.64", "Attack cooldown x0.87", "Grants: Archery Range Level 2"], "req": ["Archery Range - Lv 1"], "stats": [], "cost": {"s": 650, "i": 575, "v": 450}, "up": true, "researchTime": 30.0, "culture": "Alanthor", "scope": "per", "on": false, "effects": [{"target": "unit:Archer", "stat": "HP", "op": "+", "value": 10.0}, {"target": "unit:Crossbowman", "stat": "HP", "op": "+", "value": 10.0}, {"target": "unit:Longbowman", "stat": "HP", "op": "+", "value": 10.0}, {"target": "unit:Archer", "stat": "Bonus vs tags", "op": "+", "value": 2.0}, {"target": "unit:Crossbowman", "stat": "Bonus vs tags", "op": "+", "value": 2.0}, {"target": "unit:Longbowman", "stat": "Bonus vs tags", "op": "+", "value": 2.0}], "abilities": []},
      {"id": "so_lvl_ArcheryRange_3", "a": 3, "r": 1, "t": "Archery Range - Lv 3", "k": "lvl", "o": "mil", "arw": false, "type": "", "race": "", "size": "", "d": ["HP x1.2", "Train time x0.512", "Attack cooldown x0.833", "Grants: Archery Range Level 3"], "req": ["Archery Range - Lv 2"], "stats": [], "cost": {"s": 1200, "i": 600, "v": 450}, "up": true, "researchTime": 45.0, "culture": "Alanthor", "scope": "per", "on": false, "effects": [{"target": "unit:Archer", "stat": "HP", "op": "+", "value": 15.0}, {"target": "unit:Crossbowman", "stat": "HP", "op": "+", "value": 15.0}, {"target": "unit:Longbowman", "stat": "HP", "op": "+", "value": 15.0}, {"target": "unit:Archer", "stat": "Bonus vs tags", "op": "+", "value": 3.0}, {"target": "unit:Crossbowman", "stat": "Bonus vs tags", "op": "+", "value": 3.0}, {"target": "unit:Longbowman", "stat": "Bonus vs tags", "op": "+", "value": 3.0}], "abilities": []},
      {"id": "so_unit_ArcheryRange_Alanthor_Archer", "a": 1, "r": 2, "t": "Archer", "k": "mil", "o": "", "arw": false, "type": "Ranged", "race": "", "size": "", "d": ["Trained at Archery Range"], "req": [], "stats": [["Id", "Alanthor_Archer"], ["Class", "human_ranged"], ["HP", "80"], ["Speed", "4"], ["Training time", "14"], ["Population cost", "1"], ["Damage", "6"], ["Damage type", "ranged"], ["Armor type", "ranged"], ["Melee defense", "0"], ["Ranged defense", "0"], ["Siege defense", "0"], ["Magic defense", "0"], ["Attack cooldown", "1.6"], ["Min attack range", "0"], ["Attack range", "10"], ["Line of sight", "16"], ["Aim time", "0.5"], ["Fire cone", "0"], ["Radius", "0.5"], ["Trajectory", "low"], ["Projectile speed", "0"], ["Min building level", "0"], ["Build speed", "0"], ["Gathering speed", "0"], ["Heals per second", "0"], ["Heal range", "0"], ["Siege range", "0"], ["Siege cooldown", "0"], ["AoE radius", "0"], ["Bonus vs tags", "+6 vs Light+Infantry"], ["Tags", "Ranged, Light"], ["Abilities", "none"], ["PresentationId", "202"]], "cost": {"s": 35, "i": 45, "v": 0}, "up": false, "researchTime": 0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_unit_ArcheryRange_Alanthor_Crossbowman", "a": 2, "r": 2, "t": "Crossbowman", "k": "mil", "o": "", "arw": false, "type": "Ranged", "race": "", "size": "", "d": ["Trained at Archery Range"], "req": ["Archery Range - Lv 2"], "stats": [["Id", "Alanthor_Crossbowman"], ["Class", "human_ranged"], ["HP", "85"], ["Speed", "3.6"], ["Training time", "15.4"], ["Population cost", "1"], ["Damage", "12"], ["Damage type", "ranged"], ["Armor type", "ranged"], ["Melee defense", "0"], ["Ranged defense", "1"], ["Siege defense", "0"], ["Magic defense", "0"], ["Attack cooldown", "2.1"], ["Min attack range", "0"], ["Attack range", "10"], ["Line of sight", "16"], ["Aim time", "0.35"], ["Fire cone", "0"], ["Radius", "0.5"], ["Trajectory", "flat"], ["Projectile speed", "38.5"], ["Min building level", "2"], ["Build speed", "0"], ["Gathering speed", "0"], ["Heals per second", "0"], ["Heal range", "0"], ["Siege range", "0"], ["Siege cooldown", "0"], ["AoE radius", "0"], ["Bonus vs tags", "+10 vs Heavy"], ["Tags", "Ranged, Light"], ["Abilities", "none"], ["PresentationId", "335"]], "cost": {"s": 80, "i": 0, "v": 40}, "up": false, "researchTime": 0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_unit_ArcheryRange_Alanthor_Longbowman", "a": 3, "r": 2, "t": "Longbowman", "k": "mil", "o": "", "arw": false, "type": "Ranged", "race": "", "size": "", "d": ["Trained at Archery Range"], "req": ["Archery Range - Lv 3"], "stats": [["Id", "Alanthor_Longbowman"], ["Class", "human_ranged"], ["HP", "80"], ["Speed", "4"], ["Training time", "15.4"], ["Population cost", "1"], ["Damage", "9"], ["Damage type", "ranged"], ["Armor type", "ranged"], ["Melee defense", "0"], ["Ranged defense", "0"], ["Siege defense", "0"], ["Magic defense", "0"], ["Attack cooldown", "2"], ["Min attack range", "0"], ["Attack range", "14"], ["Line of sight", "18"], ["Aim time", "0.5"], ["Fire cone", "0"], ["Radius", "0.5"], ["Trajectory", "high"], ["Projectile speed", "0"], ["Min building level", "3"], ["Build speed", "0"], ["Gathering speed", "0"], ["Heals per second", "0"], ["Heal range", "0"], ["Siege range", "0"], ["Siege cooldown", "0"], ["AoE radius", "0"], ["Bonus vs tags", "+6 vs Light+Infantry"], ["Tags", "Ranged, Light"], ["Abilities", "none"], ["PresentationId", "205"]], "cost": {"s": 40, "i": 50, "v": 0}, "up": false, "researchTime": 0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_ChoreographedVolleys", "a": 3, "r": 3, "t": "Choreographed Volleys", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Longbowman skill, cast by itself: for 5 s he and the longbowmen around him shoot much faster; then they all share a 60 s cooldown."], "req": ["Deploy Stakes", "Archery Range Lv 3"], "stats": [], "cost": {"s": 300, "i": 200, "v": 150}, "up": true, "researchTime": 50.0, "culture": "", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_DeployStakes", "a": 2, "r": 3, "t": "Deploy Stakes", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Longbowman skill: after 2 s standing still he plants a stake in front of him. Enemies that walk onto it are hurt, more the faster they move. He pulls it up when he moves on.", "passive: StakesStillSeconds Set 2", "passive: StakesDamagePerSpeed Set 3", "passive: StakesRadius Set 1.2", "passive: StakesForward Set 1.5"], "req": ["Archery Range - Lv 2"], "stats": [], "cost": {"s": 220, "i": 140, "v": 0}, "up": true, "researchTime": 40.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_Fletching", "a": 1, "r": 3, "t": "Fletching", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["+2 m range for every ranged unit."], "req": ["Archery Range Lv 1"], "stats": [], "cost": {"s": 75, "i": 30, "v": 0}, "up": true, "researchTime": 30.0, "culture": "", "scope": "global", "on": false, "effects": [{"target": "type:Ranged", "stat": "Attack range", "op": "+", "value": 2.0}], "abilities": []},
      {"id": "so_tech_IronTippedArrows", "a": 2, "r": 4, "t": "Iron Arrows", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["+1 damage for every ranged unit."], "req": ["Stone Arrows", "Archery Range - Lv 2"], "stats": [], "cost": {"s": 150, "i": 100, "v": 0}, "up": true, "researchTime": 40.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [{"target": "type:Ranged", "stat": "Damage", "op": "+", "value": 1.0}], "abilities": []},
      {"id": "so_tech_StoneTippedArrows", "a": 1, "r": 4, "t": "Stone Arrows", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["+1 damage for every ranged unit."], "req": ["Archery Range Lv 1"], "stats": [], "cost": {"s": 75, "i": 30, "v": 0}, "up": true, "researchTime": 30.0, "culture": "", "scope": "global", "on": false, "effects": [{"target": "type:Ranged", "stat": "Damage", "op": "+", "value": 1.0}], "abilities": []},
      {"id": "so_tech_VeilstoneTippedArrows", "a": 3, "r": 4, "t": "Veilstone Arrows", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["+1 damage for every ranged unit."], "req": ["Iron Arrows", "Archery Range - Lv 3"], "stats": [], "cost": {"s": 250, "i": 150, "v": 100}, "up": true, "researchTime": 50.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [{"target": "type:Ranged", "stat": "Damage", "op": "+", "value": 1.0}], "abilities": []},
      {"id": "so_tech_IronBrigandine", "a": 1, "r": 5, "t": "Cured Leather Brigandine", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["+1 ranged armour for every unit."], "req": ["Archery Range - Lv 1"], "stats": [], "cost": {"s": 75, "i": 30, "v": 0}, "up": true, "researchTime": 30.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [{"target": "type:All", "stat": "Ranged defense", "op": "+", "value": 1.0}], "abilities": []},
      {"id": "so_tech_SteelPlatedBrigandine", "a": 3, "r": 5, "t": "Steel-Plated Brigandine", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["+1 ranged armour for every unit."], "req": ["Chainmail Brigandine", "Archery Range - Lv 3"], "stats": [], "cost": {"s": 250, "i": 150, "v": 100}, "up": true, "researchTime": 50.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [{"target": "type:All", "stat": "Ranged defense", "op": "+", "value": 1.0}], "abilities": []},
      {"id": "so_tech_VeilstoneBrigandine", "a": 2, "r": 5, "t": "Chainmail Brigandine", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["+1 ranged armour for every unit."], "req": ["Cured Leather Brigandine", "Archery Range - Lv 2"], "stats": [], "cost": {"s": 150, "i": 100, "v": 0}, "up": true, "researchTime": 40.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [{"target": "type:All", "stat": "Ranged defense", "op": "+", "value": 1.0}], "abilities": []},
      {"id": "so_tech_DoubleShot", "a": 1, "r": 6, "t": "Double Shot", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Archer skill: every fifth shot looses a second arrow at another enemy in range. With only one enemy in range the count waits.", "passive: DoubleShotEveryShots Set 5"], "req": ["Archery Range - Lv 1"], "stats": [], "cost": {"s": 120, "i": 60, "v": 0}, "up": true, "researchTime": 30.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_RecurveBows", "a": 2, "r": 6, "t": "Recurve Bows", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["+2 m range for every ranged unit."], "req": ["Fletching", "Archery Range - Lv 2"], "stats": [], "cost": {"s": 150, "i": 100, "v": 0}, "up": true, "researchTime": 40.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [{"target": "type:Ranged", "stat": "Attack range", "op": "+", "value": 2.0}], "abilities": []},
      {"id": "so_tech_ArrowShower", "a": 2, "r": 7, "t": "Arrow Shower", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Archer skill, cast by itself: a circle marks the area round his target for 1 s, then 10 arrows fall on it over 5 s, each past armour. 50 s cooldown.", "passive: ArrowShowerArrows Set 10", "passive: ArrowShowerSeconds Set 5", "passive: ArrowShowerRadius Set 5", "passive: ArrowShowerCooldownSeconds Set 50", "passive: ArrowShowerTelegraphSeconds Set 1"], "req": ["Double Shot", "Archery Range - Lv 2"], "stats": [], "cost": {"s": 220, "i": 140, "v": 0}, "up": true, "researchTime": 40.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_CompoundBows", "a": 3, "r": 6, "t": "Compound Bows", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["+2 m range for every ranged unit."], "req": ["Recurve Bows", "Archery Range - Lv 3"], "stats": [], "cost": {"s": 250, "i": 150, "v": 100}, "up": true, "researchTime": 50.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [{"target": "type:Ranged", "stat": "Attack range", "op": "+", "value": 2.0}], "abilities": []},
      {"id": "so_tech_Pavise", "a": 3, "r": 7, "t": "Pavise", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Crossbowman skill: after 3 s standing still he is behind his pavise: +3 armour against ranged attacks until he moves.", "passive: PaviseStillSeconds Set 3", "passive: PaviseRangedArmor Set 3"], "req": ["Charged Shot", "Archery Range - Lv 3"], "stats": [], "cost": {"s": 300, "i": 200, "v": 150}, "up": true, "researchTime": 50.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_ChargedShot", "a": 2, "r": 8, "t": "Charged Shot", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Crossbowman skill, used by itself: every 15 s one shot takes twice as long to loose, hits 30% harder and passes through up to 3 enemies in a line.", "passive: ChargedShotDamagePct Set 30", "passive: ChargedShotPierce Set 3", "passive: ChargedShotCooldownSeconds Set 15", "passive: ChargedShotCorridor Set 1.5", "passive: ChargedShotDepth Set 8"], "req": ["Archery Range - Lv 2"], "stats": [], "cost": {"s": 220, "i": 140, "v": 0}, "up": true, "researchTime": 40.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_FireArrows", "a": 3, "r": 8, "t": "Fire Arrows", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Archers and Longbowmen shoot fire arrows: their arrows hit buildings as siege damage, past the building's arrow armour. Walls are not affected."], "req": ["Archery Range - Lv 3"], "stats": [], "cost": {"s": 300, "i": 200, "v": 150}, "up": true, "researchTime": 50.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": []}
    ]
  },
  {
    "id": "so_b_Alanthor_RoyalStable",
    "banner": "Royal Stable - Trains cavalry - Cataphract at L3",
    "mil": true,
    "cost": {"s": 220, "i": 80, "v": 0},
    "stats": [["id", "Alanthor_RoyalStable"], ["Building Type", "Alanthor"], ["HP", "1600"], ["Armor type", "structure_human"], ["Melee defense", "0"], ["Ranged defense", "50"], ["Siege defense", "0"], ["Magic defense", "2"], ["Line of sight", "18"], ["Building radius", "1.6"], ["Footprint (cells)", "4 x 4"], ["Build time", "30"], ["Population", "0"], ["Supplies per tick", "0"], ["Supplies interval", "0"], ["Slot income per min (L1/L2/L3)", "0"], ["Vault bar capacity", "0"], ["Vault sub-bars per bar", "0"], ["Max per faction", "0"], ["Min wall level", "0"], ["Garrison slots", "0"], ["Garrison arrows per occupant", "0"], ["Max iron", "0"], ["Max veilstone", "0"], ["Segment HP", "0"], ["Segment line of sight", "0"], ["Min era", "0"], ["Can attack", "no"], ["Train speed bonus", "0"], ["Trains", "Outrider, Cataphract"], ["Research", "Stone Lances, Iron Lances, Veilstone Lances, Cavalry Charge, Full Gallop, War Horn, Iron Barding, Plate Barding, Chain Barding, Horseshoes, Bred Destriers, Warhorse Line, Couched Lance"], ["Tags", "Building"], ["PresentationId", "356"]],
    "nodes": [
      {"id": "so_lvl_Alanthor_RoyalStable_1", "a": 1, "r": 1, "t": "Royal Stable - Lv 1", "k": "lvl", "o": "mil", "arw": true, "type": "", "race": "", "size": "", "d": ["HP x1.1", "Train time x0.8", "Attack cooldown x0.909"], "req": ["Age 1"], "stats": [], "cost": {"s": 0, "i": 0, "v": 0}, "up": true, "researchTime": 20.0, "culture": "Alanthor", "scope": "per", "on": false, "effects": [], "abilities": []},
      {"id": "so_lvl_Alanthor_RoyalStable_2", "a": 2, "r": 1, "t": "Royal Stable - Lv 2", "k": "lvl", "o": "mil", "arw": true, "type": "", "race": "", "size": "", "d": ["HP x1.15", "Train time x0.64", "Attack cooldown x0.87", "Grants: Royal Stable Level 2"], "req": ["Royal Stable - Lv 1"], "stats": [], "cost": {"s": 750, "i": 650, "v": 525}, "up": true, "researchTime": 30.0, "culture": "Alanthor", "scope": "per", "on": false, "effects": [{"target": "unit:Outrider", "stat": "HP", "op": "+", "value": 10.0}, {"target": "unit:Cataphract", "stat": "HP", "op": "+", "value": 10.0}, {"target": "unit:Outrider", "stat": "Bonus vs tags", "op": "+", "value": 2.0}, {"target": "unit:Cataphract", "stat": "Bonus vs tags", "op": "+", "value": 2.0}], "abilities": []},
      {"id": "so_lvl_Alanthor_RoyalStable_3", "a": 3, "r": 1, "t": "Royal Stable - Lv 3", "k": "lvl", "o": "mil", "arw": false, "type": "", "race": "", "size": "", "d": ["HP x1.2", "Train time x0.512", "Attack cooldown x0.833", "Grants: Royal Stable Level 3"], "req": ["Royal Stable - Lv 2"], "stats": [], "cost": {"s": 1400, "i": 700, "v": 550}, "up": true, "researchTime": 45.0, "culture": "Alanthor", "scope": "per", "on": false, "effects": [{"target": "unit:Outrider", "stat": "HP", "op": "+", "value": 15.0}, {"target": "unit:Cataphract", "stat": "HP", "op": "+", "value": 15.0}, {"target": "unit:Outrider", "stat": "Bonus vs tags", "op": "+", "value": 3.0}, {"target": "unit:Cataphract", "stat": "Bonus vs tags", "op": "+", "value": 3.0}], "abilities": []},
      {"id": "so_unit_Alanthor_RoyalStable_Alanthor_Outrider", "a": 1, "r": 2, "t": "Outrider", "k": "mil", "o": "", "arw": false, "type": "Cavalry", "race": "", "size": "", "d": ["Trained at Royal Stable"], "req": [], "stats": [["Id", "Alanthor_Outrider"], ["Class", "human_cavalry"], ["HP", "130"], ["Speed", "6"], ["Training time", "15.4"], ["Population cost", "1"], ["Damage", "9"], ["Damage type", "melee"], ["Armor type", "cavalry"], ["Melee defense", "1"], ["Ranged defense", "2"], ["Siege defense", "0"], ["Magic defense", "0"], ["Attack cooldown", "1.75"], ["Min attack range", "0"], ["Attack range", "1.6"], ["Line of sight", "34"], ["Aim time", "0"], ["Fire cone", "0"], ["Radius", "0.55"], ["Trajectory", "none"], ["Projectile speed", "0"], ["Min building level", "0"], ["Build speed", "0"], ["Gathering speed", "0"], ["Heals per second", "0"], ["Heal range", "0"], ["Siege range", "0"], ["Siege cooldown", "0"], ["AoE radius", "0"], ["Bonus vs tags", "+9 vs Ranged"], ["Tags", "Cavalry, Light"], ["Abilities", "none"], ["PresentationId", "349"]], "cost": {"s": 100, "i": 20, "v": 0}, "up": false, "researchTime": 0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_unit_Alanthor_RoyalStable_Alanthor_Cataphract", "a": 3, "r": 2, "t": "Cataphract", "k": "mil", "o": "", "arw": false, "type": "Cavalry", "race": "", "size": "", "d": ["Trained at Royal Stable"], "req": ["Royal Stable - Lv 3"], "stats": [["Id", "Alanthor_Cataphract"], ["Class", "human_cavalry"], ["HP", "230"], ["Speed", "5.6"], ["Training time", "28"], ["Population cost", "2"], ["Damage", "22"], ["Damage type", "melee"], ["Armor type", "cavalry"], ["Melee defense", "4"], ["Ranged defense", "4"], ["Siege defense", "0"], ["Magic defense", "1"], ["Attack cooldown", "1.5"], ["Min attack range", "0"], ["Attack range", "1.6"], ["Line of sight", "20"], ["Aim time", "0"], ["Fire cone", "0"], ["Radius", "0.6"], ["Trajectory", "none"], ["Projectile speed", "0"], ["Min building level", "3"], ["Build speed", "0"], ["Gathering speed", "0"], ["Heals per second", "0"], ["Heal range", "0"], ["Siege range", "0"], ["Siege cooldown", "0"], ["AoE radius", "0"], ["Bonus vs tags", "none"], ["Tags", "Cavalry, Heavy"], ["Abilities", "none"], ["PresentationId", "336"]], "cost": {"s": 140, "i": 0, "v": 100}, "up": false, "researchTime": 0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_StoneBardedLances", "a": 1, "r": 3, "t": "Stone Lances", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["+1 damage for every rider."], "req": ["Royal Stable - Lv 1"], "stats": [], "cost": {"s": 75, "i": 30, "v": 0}, "up": true, "researchTime": 30.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [{"target": "type:Cavalry", "stat": "Damage", "op": "+", "value": 1.0}], "abilities": []},
      {"id": "so_tech_IronBardedLances", "a": 2, "r": 2, "t": "Iron Lances", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["+1 damage for every rider."], "req": ["Stone Lances", "Royal Stable - Lv 2"], "stats": [], "cost": {"s": 150, "i": 100, "v": 0}, "up": true, "researchTime": 40.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [{"target": "type:Cavalry", "stat": "Damage", "op": "+", "value": 1.0}], "abilities": []},
      {"id": "so_tech_VeilstoneLances", "a": 3, "r": 3, "t": "Veilstone Lances", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["+1 damage for every rider."], "req": ["Iron Lances", "Royal Stable - Lv 3"], "stats": [], "cost": {"s": 250, "i": 150, "v": 100}, "up": true, "researchTime": 50.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [{"target": "type:Cavalry", "stat": "Damage", "op": "+", "value": 1.0}], "abilities": []},
      {"id": "so_tech_CavalryCharge", "a": 2, "r": 3, "t": "Cavalry Charge", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Rider skill: after 5 s out of combat he closes at +50% speed for 2 s, and his first blow in that window deals +30%. Miss the window and it resets.", "passive: FirstStrikePct Set 30", "passive: ChargeSpeedPct Set 50", "passive: ChargeWindowSeconds Set 2", "passive: ChargeRearmSeconds Set 5", "passive: ChargeReachPct Set 70"], "req": ["War Horn", "Royal Stable - Lv 2"], "stats": [], "cost": {"s": 220, "i": 140, "v": 0}, "up": true, "researchTime": 40.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_FullGallop", "a": 3, "r": 4, "t": "Full Gallop", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Cavalry that keep moving for 4 s gallop for up to 3 s: 30% less damage taken, 20% more dealt, trampling through up to 3 enemies. Spearmen stop a gallop and hurt the rider badly. Also gives the Full Gallop sprint.", "passive: GallopAfterSeconds Set 4", "passive: GallopMinSpeedPct Set 60", "passive: GallopGraceSeconds Set 0.5", "passive: GallopDamageTakenPct Set 30", "passive: GallopDamageDealtPct Set 20", "passive: TrampleDamagePct Set 50", "passive: TrampleReach Set 0.5", "passive: GallopMaxSeconds Set 3", "passive: TrampleMaxUnits Set 3", "passive: TrampleSpearReflectPct Set 1000"], "req": ["Cavalry Charge", "Royal Stable - Lv 3"], "stats": [], "cost": {"s": 300, "i": 200, "v": 150}, "up": true, "researchTime": 50.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_WarHorn", "a": 1, "r": 4, "t": "War Horn", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Gives your cavalry the War Horn: riders within 15 m hit harder on their next charge in the following 20 s. 60 s cooldown."], "req": ["Royal Stable - Lv 1"], "stats": [], "cost": {"s": 120, "i": 60, "v": 0}, "up": true, "researchTime": 30.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_IronBarding", "a": 1, "r": 5, "t": "Iron Barding", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["+1 melee and +1 ranged armour for every rider."], "req": ["Royal Stable - Lv 1"], "stats": [], "cost": {"s": 75, "i": 30, "v": 0}, "up": true, "researchTime": 30.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [{"target": "type:Cavalry", "stat": "Melee defense", "op": "+", "value": 1.0}, {"target": "type:Cavalry", "stat": "Ranged defense", "op": "+", "value": 1.0}], "abilities": []},
      {"id": "so_tech_PlateBarding", "a": 3, "r": 5, "t": "Plate Barding", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["+1 melee and +1 ranged armour for every rider."], "req": ["Chain Barding", "Royal Stable - Lv 3"], "stats": [], "cost": {"s": 250, "i": 150, "v": 100}, "up": true, "researchTime": 50.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [{"target": "type:Cavalry", "stat": "Melee defense", "op": "+", "value": 1.0}, {"target": "type:Cavalry", "stat": "Ranged defense", "op": "+", "value": 1.0}], "abilities": []},
      {"id": "so_tech_VeilstoneBarding", "a": 2, "r": 4, "t": "Chain Barding", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["+1 melee and +1 ranged armour for every rider."], "req": ["Iron Barding", "Royal Stable - Lv 2"], "stats": [], "cost": {"s": 150, "i": 100, "v": 0}, "up": true, "researchTime": 40.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [{"target": "type:Cavalry", "stat": "Melee defense", "op": "+", "value": 1.0}, {"target": "type:Cavalry", "stat": "Ranged defense", "op": "+", "value": 1.0}], "abilities": []},
      {"id": "so_tech_Horseshoes", "a": 1, "r": 6, "t": "Horseshoes", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["+0.24 m/s speed for every rider."], "req": ["Royal Stable - Lv 1"], "stats": [], "cost": {"s": 75, "i": 30, "v": 0}, "up": true, "researchTime": 30.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [{"target": "type:Cavalry", "stat": "Speed", "op": "+", "value": 0.24}], "abilities": []},
      {"id": "so_tech_BredDestriers", "a": 2, "r": 5, "t": "Bred Destriers", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["+0.24 m/s speed for every rider."], "req": ["Horseshoes", "Royal Stable - Lv 2"], "stats": [], "cost": {"s": 150, "i": 100, "v": 0}, "up": true, "researchTime": 40.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [{"target": "type:Cavalry", "stat": "Speed", "op": "+", "value": 0.24}], "abilities": []},
      {"id": "so_tech_WarhorseLine", "a": 3, "r": 6, "t": "Warhorse Line", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["+0.24 m/s speed for every rider."], "req": ["Bred Destriers", "Royal Stable - Lv 3"], "stats": [], "cost": {"s": 250, "i": 150, "v": 100}, "up": true, "researchTime": 50.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [{"target": "type:Cavalry", "stat": "Speed", "op": "+", "value": 0.24}], "abilities": []},
      {"id": "so_tech_CouchedLance", "a": 3, "r": 7, "t": "Couched Lance", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Cataphract skill: the first blow of a charge deals double damage. Not active in this build."], "req": ["Royal Stable - Lv 3"], "stats": [], "cost": {"s": 300, "i": 200, "v": 150}, "up": true, "researchTime": 50.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": []}
    ]
  },
  {
    "id": "so_b_Alanthor_SiegeYard",
    "banner": "Siege Yard - Trains siege engines",
    "mil": true,
    "cost": {"s": 300, "i": 100, "v": 0},
    "stats": [["id", "Alanthor_SiegeYard"], ["Building Type", "Alanthor"], ["HP", "1600"], ["Armor type", "structure_human"], ["Melee defense", "0"], ["Ranged defense", "50"], ["Siege defense", "0"], ["Magic defense", "2"], ["Line of sight", "20"], ["Building radius", "1.6"], ["Footprint (cells)", "4 x 4"], ["Build time", "35"], ["Population", "0"], ["Supplies per tick", "0"], ["Supplies interval", "0"], ["Slot income per min (L1/L2/L3)", "0"], ["Vault bar capacity", "0"], ["Vault sub-bars per bar", "0"], ["Max per faction", "0"], ["Min wall level", "0"], ["Garrison slots", "0"], ["Garrison arrows per occupant", "0"], ["Max iron", "0"], ["Max veilstone", "0"], ["Segment HP", "0"], ["Segment line of sight", "0"], ["Min era", "0"], ["Can attack", "no"], ["Train speed bonus", "0"], ["Trains", "Battering Ram, Catapult, Cannon"], ["Research", "Stone Shot, Iron Shot, Veilstone Shot, Focusing Rings, Iron-Shod Ram, Ranging Shot, Siege Screens, Iron Plating, Reinforced Plating, Veilstone Plating, Ranging Marks, Torsion Arms, Field Repair, Incendiary Shot, Shrapnel, Rapid Fire"], ["Tags", "Building"], ["PresentationId", "357"]],
    "nodes": [
      {"id": "so_lvl_Alanthor_SiegeYard_1", "a": 1, "r": 1, "t": "Siege Yard - Lv 1", "k": "lvl", "o": "mil", "arw": true, "type": "", "race": "", "size": "", "d": ["HP x1.1", "Train time x0.8", "Attack cooldown x0.909"], "req": ["Age 1"], "stats": [], "cost": {"s": 0, "i": 0, "v": 0}, "up": true, "researchTime": 20.0, "culture": "Alanthor", "scope": "per", "on": false, "effects": [], "abilities": []},
      {"id": "so_lvl_Alanthor_SiegeYard_2", "a": 2, "r": 1, "t": "Siege Yard - Lv 2", "k": "lvl", "o": "mil", "arw": true, "type": "", "race": "", "size": "", "d": ["HP x1.15", "Train time x0.64", "Attack cooldown x0.87", "Grants: Siege Yard Level 2"], "req": ["Siege Yard - Lv 1"], "stats": [], "cost": {"s": 750, "i": 650, "v": 525}, "up": true, "researchTime": 35.0, "culture": "Alanthor", "scope": "per", "on": false, "effects": [{"target": "unit:Battering Ram", "stat": "HP", "op": "+", "value": 10.0}, {"target": "unit:Catapult", "stat": "HP", "op": "+", "value": 10.0}, {"target": "unit:Cannon", "stat": "HP", "op": "+", "value": 10.0}, {"target": "unit:Battering Ram", "stat": "Bonus vs tags", "op": "+", "value": 2.0}, {"target": "unit:Catapult", "stat": "Bonus vs tags", "op": "+", "value": 2.0}, {"target": "unit:Cannon", "stat": "Bonus vs tags", "op": "+", "value": 2.0}], "abilities": []},
      {"id": "so_lvl_Alanthor_SiegeYard_3", "a": 3, "r": 1, "t": "Siege Yard - Lv 3", "k": "lvl", "o": "mil", "arw": false, "type": "", "race": "", "size": "", "d": ["HP x1.2", "Train time x0.512", "Attack cooldown x0.833", "Grants: Siege Yard Level 3"], "req": ["Siege Yard - Lv 2"], "stats": [], "cost": {"s": 1400, "i": 700, "v": 600}, "up": true, "researchTime": 50.0, "culture": "Alanthor", "scope": "per", "on": false, "effects": [{"target": "unit:Battering Ram", "stat": "HP", "op": "+", "value": 15.0}, {"target": "unit:Catapult", "stat": "HP", "op": "+", "value": 15.0}, {"target": "unit:Cannon", "stat": "HP", "op": "+", "value": 15.0}, {"target": "unit:Battering Ram", "stat": "Bonus vs tags", "op": "+", "value": 3.0}, {"target": "unit:Catapult", "stat": "Bonus vs tags", "op": "+", "value": 3.0}, {"target": "unit:Cannon", "stat": "Bonus vs tags", "op": "+", "value": 3.0}], "abilities": []},
      {"id": "so_unit_Alanthor_SiegeYard_Alanthor_BatteringRam", "a": 1, "r": 2, "t": "Battering Ram", "k": "mil", "o": "", "arw": false, "type": "Siege", "race": "", "size": "", "d": ["Trained at Siege Yard"], "req": [], "stats": [["Id", "Alanthor_BatteringRam"], ["Class", "machinery_siege"], ["HP", "320"], ["Speed", "2.8"], ["Training time", "25.2"], ["Population cost", "2"], ["Damage", "60"], ["Damage type", "siege"], ["Armor type", "ranged"], ["Melee defense", "0"], ["Ranged defense", "10"], ["Siege defense", "0"], ["Magic defense", "0"], ["Attack cooldown", "3"], ["Min attack range", "0"], ["Attack range", "1"], ["Line of sight", "18"], ["Aim time", "0"], ["Fire cone", "0"], ["Radius", "1"], ["Trajectory", "none"], ["Projectile speed", "0"], ["Min building level", "0"], ["Build speed", "0"], ["Gathering speed", "0"], ["Heals per second", "0"], ["Heal range", "0"], ["Siege range", "0"], ["Siege cooldown", "0"], ["AoE radius", "0"], ["Bonus vs tags", "none"], ["Tags", "Siege, Heavy"], ["Abilities", "none"], ["PresentationId", "347"]], "cost": {"s": 100, "i": 200, "v": 0}, "up": false, "researchTime": 0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_unit_Alanthor_SiegeYard_Alanthor_Catapult", "a": 2, "r": 2, "t": "Catapult", "k": "mil", "o": "", "arw": false, "type": "Siege", "race": "", "size": "", "d": ["Trained at Siege Yard"], "req": ["Siege Yard - Lv 2"], "stats": [["Id", "Alanthor_Catapult"], ["Class", "machinery_siege"], ["HP", "250"], ["Speed", "2.4"], ["Training time", "90"], ["Population cost", "5"], ["Damage", "30"], ["Damage type", "siege"], ["Armor type", "ranged"], ["Melee defense", "0"], ["Ranged defense", "4"], ["Siege defense", "0"], ["Magic defense", "0"], ["Attack cooldown", "6"], ["Min attack range", "4"], ["Attack range", "20"], ["Line of sight", "24"], ["Aim time", "1.2"], ["Fire cone", "0"], ["Radius", "0.8"], ["Trajectory", "high"], ["Projectile speed", "18.2"], ["Min building level", "2"], ["Build speed", "0"], ["Gathering speed", "0"], ["Heals per second", "0"], ["Heal range", "0"], ["Siege range", "0"], ["Siege cooldown", "0"], ["AoE radius", "3"], ["Bonus vs tags", "+10 vs Building"], ["Tags", "Siege, Heavy"], ["Abilities", "none"], ["PresentationId", "420"]], "cost": {"s": 0, "i": 400, "v": 150}, "up": false, "researchTime": 0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_unit_Alanthor_SiegeYard_Alanthor_Trebuchet", "a": 3, "r": 2, "t": "Cannon", "k": "mil", "o": "", "arw": false, "type": "Siege", "race": "", "size": "", "d": ["Trained at Siege Yard"], "req": ["Siege Yard - Lv 3"], "stats": [["Id", "Alanthor_Trebuchet"], ["Class", "machinery_siege"], ["HP", "300"], ["Speed", "2.4"], ["Training time", "120"], ["Population cost", "5"], ["Damage", "42"], ["Damage type", "siege"], ["Armor type", "ranged"], ["Melee defense", "0"], ["Ranged defense", "4"], ["Siege defense", "0"], ["Magic defense", "0"], ["Attack cooldown", "10"], ["Min attack range", "12"], ["Attack range", "36"], ["Line of sight", "30"], ["Aim time", "0"], ["Fire cone", "15"], ["Radius", "1"], ["Trajectory", "flat"], ["Projectile speed", "60"], ["Min building level", "3"], ["Build speed", "0"], ["Gathering speed", "0"], ["Heals per second", "0"], ["Heal range", "0"], ["Siege range", "0"], ["Siege cooldown", "0"], ["AoE radius", "2"], ["Bonus vs tags", "+210 vs Building"], ["Tags", "Ranged, Siege, Heavy"], ["Abilities", "none"], ["PresentationId", "433"]], "cost": {"s": 0, "i": 400, "v": 300}, "up": false, "researchTime": 0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_StoneShotEngines", "a": 1, "r": 3, "t": "Stone Shot", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["+5 damage for every siege engine."], "req": ["Siege Yard - Lv 1"], "stats": [], "cost": {"s": 75, "i": 30, "v": 0}, "up": true, "researchTime": 30.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [{"target": "type:Siege", "stat": "Damage", "op": "+", "value": 5.0}], "abilities": []},
      {"id": "so_tech_IronShotEngines", "a": 2, "r": 3, "t": "Iron Shot", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["+5 damage for every siege engine."], "req": ["Stone Shot", "Siege Yard - Lv 2"], "stats": [], "cost": {"s": 150, "i": 100, "v": 0}, "up": true, "researchTime": 40.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [{"target": "type:Siege", "stat": "Damage", "op": "+", "value": 5.0}], "abilities": []},
      {"id": "so_tech_VeilstoneShot", "a": 3, "r": 3, "t": "Veilstone Shot", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["+5 damage for every siege engine."], "req": ["Iron Shot", "Siege Yard - Lv 3"], "stats": [], "cost": {"s": 250, "i": 150, "v": 100}, "up": true, "researchTime": 50.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [{"target": "type:Siege", "stat": "Damage", "op": "+", "value": 5.0}], "abilities": []},
      {"id": "so_tech_CounterweightTuning", "a": 3, "r": 4, "t": "Focusing Rings", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["+2 m range for the Catapult and the Cannon."], "req": ["Torsion Arms", "Siege Yard - Lv 3"], "stats": [], "cost": {"s": 250, "i": 150, "v": 100}, "up": true, "researchTime": 50.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [{"target": "unit:Catapult", "stat": "Attack range", "op": "+", "value": 2.0}, {"target": "unit:Cannon", "stat": "Attack range", "op": "+", "value": 2.0}], "abilities": []},
      {"id": "so_tech_IronShodRam", "a": 2, "r": 4, "t": "Iron-Shod Ram", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Battering Ram skill: it rolls the last stretch up to a building at +50% speed, and that first blow deals double damage. Ready again after 5 s without a target.", "passive: FirstStrikePct Set 100", "passive: ChargeSpeedPct Set 50", "passive: ChargeWindowSeconds Set 4", "passive: ChargeRearmSeconds Set 5", "passive: ChargeReachPct Set 60"], "req": ["Siege Screens", "Siege Yard - Lv 2"], "stats": [], "cost": {"s": 220, "i": 140, "v": 0}, "up": true, "researchTime": 40.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_RangingShot", "a": 2, "r": 5, "t": "Ranging Shot", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Catapult skill: the next shot deals double damage. Cast by itself; one cast puts every Catapult on a 60 s cooldown."], "req": ["Siege Yard - Lv 2"], "stats": [], "cost": {"s": 220, "i": 140, "v": 0}, "up": true, "researchTime": 40.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_SiegeScreens", "a": 1, "r": 4, "t": "Siege Screens", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Battering Ram skill: standing still, it takes 50% less from ranged attacks; lost as soon as it moves."], "req": ["Siege Yard - Lv 1"], "stats": [], "cost": {"s": 120, "i": 60, "v": 0}, "up": true, "researchTime": 30.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_IronPlating", "a": 1, "r": 5, "t": "Iron Plating", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Siege engines: +1 ranged armour, and +1 melee armour for all but the Battering Ram."], "req": ["Siege Yard - Lv 1"], "stats": [], "cost": {"s": 75, "i": 30, "v": 0}, "up": true, "researchTime": 30.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [{"target": "unit:Catapult", "stat": "Melee defense", "op": "+", "value": 1.0}, {"target": "unit:Cannon", "stat": "Melee defense", "op": "+", "value": 1.0}, {"target": "unit:Emplaced Ballista", "stat": "Melee defense", "op": "+", "value": 1.0}, {"target": "unit:Emplaced Cannon", "stat": "Melee defense", "op": "+", "value": 1.0}, {"target": "type:Siege", "stat": "Ranged defense", "op": "+", "value": 1.0}], "abilities": []},
      {"id": "so_tech_ReinforcedPlating", "a": 3, "r": 5, "t": "Reinforced Plating", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Siege engines: +1 ranged armour, and +1 melee armour for all but the Battering Ram."], "req": ["Veilstone Plating", "Siege Yard - Lv 3"], "stats": [], "cost": {"s": 250, "i": 150, "v": 100}, "up": true, "researchTime": 50.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [{"target": "unit:Catapult", "stat": "Melee defense", "op": "+", "value": 1.0}, {"target": "unit:Cannon", "stat": "Melee defense", "op": "+", "value": 1.0}, {"target": "unit:Emplaced Ballista", "stat": "Melee defense", "op": "+", "value": 1.0}, {"target": "unit:Emplaced Cannon", "stat": "Melee defense", "op": "+", "value": 1.0}, {"target": "type:Siege", "stat": "Ranged defense", "op": "+", "value": 1.0}], "abilities": []},
      {"id": "so_tech_VeilstonePlating", "a": 2, "r": 6, "t": "Veilstone Plating", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Siege engines: +1 ranged armour, and +1 melee armour for all but the Battering Ram."], "req": ["Iron Plating", "Siege Yard - Lv 2"], "stats": [], "cost": {"s": 150, "i": 100, "v": 0}, "up": true, "researchTime": 40.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [{"target": "unit:Catapult", "stat": "Melee defense", "op": "+", "value": 1.0}, {"target": "unit:Cannon", "stat": "Melee defense", "op": "+", "value": 1.0}, {"target": "unit:Emplaced Ballista", "stat": "Melee defense", "op": "+", "value": 1.0}, {"target": "unit:Emplaced Cannon", "stat": "Melee defense", "op": "+", "value": 1.0}, {"target": "type:Siege", "stat": "Ranged defense", "op": "+", "value": 1.0}], "abilities": []},
      {"id": "so_tech_RangingMarks", "a": 1, "r": 6, "t": "Ranging Marks", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["+2 m range for the Catapult and the Cannon."], "req": ["Siege Yard - Lv 1"], "stats": [], "cost": {"s": 75, "i": 30, "v": 0}, "up": true, "researchTime": 30.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [{"target": "unit:Catapult", "stat": "Attack range", "op": "+", "value": 2.0}, {"target": "unit:Cannon", "stat": "Attack range", "op": "+", "value": 2.0}], "abilities": []},
      {"id": "so_tech_TorsionArms", "a": 2, "r": 7, "t": "Torsion Arms", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["+2 m range for the Catapult and the Cannon."], "req": ["Ranging Marks", "Siege Yard - Lv 2"], "stats": [], "cost": {"s": 150, "i": 100, "v": 0}, "up": true, "researchTime": 40.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [{"target": "unit:Catapult", "stat": "Attack range", "op": "+", "value": 2.0}, {"target": "unit:Cannon", "stat": "Attack range", "op": "+", "value": 2.0}], "abilities": []},
      {"id": "so_tech_FieldRepair", "a": 3, "r": 6, "t": "Field Repair", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Your siege engines repair themselves, 2 health a second.", "passive: RepairHpPerSecond Set 2"], "req": ["Siege Yard - Lv 3"], "stats": [], "cost": {"s": 300, "i": 200, "v": 150}, "up": true, "researchTime": 50.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_IncendiaryShot", "a": 3, "r": 7, "t": "Incendiary Shot", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Catapult skill: its stones leave the ground burning for 5 s. The fire burns everybody who stands in it, your own soldiers too.", "passive: BurnDamagePerSecond Set 6", "passive: BurnSeconds Set 5", "passive: BurnRadius Set 3"], "req": ["Ranging Shot", "Siege Yard - Lv 3"], "stats": [], "cost": {"s": 300, "i": 200, "v": 150}, "up": true, "researchTime": 50.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_CannonShrapnel", "a": 3, "r": 8, "t": "Shrapnel", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Cannon skill: it fires a cone of splinters into a formation that has come close. Very high damage to every enemy unit in it, none to buildings."], "req": ["Siege Yard - Lv 3"], "stats": [], "cost": {"s": 220, "i": 140, "v": 0}, "up": true, "researchTime": 40.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_CannonRapidFire", "a": 3, "r": 9, "t": "Rapid Fire", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Cannon skill: while it reloads it gathers its light where everybody can see it, then fires three balls one right after the other instead of one."], "req": ["Siege Yard - Lv 3"], "stats": [], "cost": {"s": 300, "i": 200, "v": 150}, "up": true, "researchTime": 50.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": []}
    ]
  },
  {
    "id": "so_b_Alanthor_Tower",
    "banner": "Battle Tower - Defensive tower with long range",
    "mil": false,
    "cost": {"s": 280, "i": 140, "v": 0},
    "stats": [["id", "Alanthor_Tower"], ["Building Type", "Alanthor"], ["HP", "1050"], ["Armor type", "structure_human"], ["Melee defense", "0"], ["Ranged defense", "50"], ["Siege defense", "0"], ["Magic defense", "3"], ["Line of sight", "28"], ["Building radius", "1.6"], ["Footprint (cells)", "2 x 2"], ["Build time", "25"], ["Population", "0"], ["Supplies per tick", "0"], ["Supplies interval", "0"], ["Slot income per min (L1/L2/L3)", "0"], ["Vault bar capacity", "0"], ["Vault sub-bars per bar", "0"], ["Max per faction", "0"], ["Min wall level", "0"], ["Garrison slots", "4"], ["Garrison arrows per occupant", "1"], ["Max iron", "0"], ["Max veilstone", "0"], ["Segment HP", "0"], ["Segment line of sight", "0"], ["Min era", "0"], ["Can attack", "yes"], ["Attack damage", "10"], ["Attack damage type", "ranged"], ["Attack range", "24"], ["Attack cooldown", "1.8"], ["Auto-fire max targets", "1"], ["Train speed bonus", "0"], ["Trains", "none"], ["Research", "none"], ["Tags", "Building"], ["PresentationId", "354"]],
    "nodes": [
      {"id": "so_lvl_Alanthor_Tower_1", "a": 1, "r": 1, "t": "Battle Tower - Lv 1", "k": "lvl", "o": "eco", "arw": true, "type": "", "race": "", "size": "", "d": ["HP x1.1", "Train time x0.87", "Attack cooldown x0.909", "Line of sight 28", "Attack 10 ranged, range 24, every 1.8 s, 1 target(s)"], "req": ["Age 1"], "stats": [], "cost": {"s": 0, "i": 0, "v": 0}, "up": true, "researchTime": 20.0, "culture": "Alanthor", "scope": "per", "on": false, "effects": [], "abilities": []},
      {"id": "so_lvl_Alanthor_Tower_2", "a": 2, "r": 1, "t": "Battle Tower - Lv 2", "k": "lvl", "o": "eco", "arw": true, "type": "", "race": "", "size": "", "d": ["HP x1.15", "Train time x0.8", "Attack cooldown x0.87", "Line of sight 32", "Attack 10 ranged, range 28, every 1.5 s, 1 target(s)"], "req": ["Battle Tower - Lv 1"], "stats": [], "cost": {"s": 500, "i": 250, "v": 0}, "up": true, "researchTime": 25.0, "culture": "Alanthor", "scope": "per", "on": false, "effects": [], "abilities": []},
      {"id": "so_lvl_Alanthor_Tower_3", "a": 3, "r": 1, "t": "Battle Tower - Lv 3", "k": "lvl", "o": "eco", "arw": false, "type": "", "race": "", "size": "", "d": ["HP x1.2", "Train time x0.714", "Attack cooldown x0.833", "Line of sight 36", "Attack 10 ranged, range 32, every 1.2 s, 2 target(s), siege shot 20"], "req": ["Battle Tower - Lv 2"], "stats": [], "cost": {"s": 1000, "i": 500, "v": 0}, "up": true, "researchTime": 40.0, "culture": "Alanthor", "scope": "per", "on": false, "effects": [], "abilities": []}
    ]
  },
  {
    "id": "so_b_Alanthor_Wall",
    "banner": "Stone Wall -> Battlemented Wall / Shielded Wall (Alanthor) - Alanthor's stone wall - upgraded at its hubs, walkable at its last level",
    "mil": false,
    "cost": {"s": 100, "i": 40, "v": 0},
    "stats": [["id", "Alanthor_Wall"], ["Building Type", "Alanthor"], ["HP", "600"], ["Armor type", "structure_human"], ["Melee defense", "8"], ["Ranged defense", "14"], ["Siege defense", "0"], ["Magic defense", "4"], ["Line of sight", "10"], ["Building radius", "1.6"], ["Footprint (cells)", "2 x 2"], ["Build time", "30"], ["Population", "0"], ["Supplies per tick", "0"], ["Supplies interval", "0"], ["Slot income per min (L1/L2/L3)", "0"], ["Vault bar capacity", "0"], ["Vault sub-bars per bar", "0"], ["Max per faction", "0"], ["Min wall level", "0"], ["Garrison slots", "0"], ["Garrison arrows per occupant", "0"], ["Max iron", "0"], ["Max veilstone", "0"], ["Segment HP", "0"], ["Segment line of sight", "0"], ["Min era", "0"], ["Can attack", "no"], ["Train speed bonus", "0"], ["Trains", "none"], ["Research", "Shielded Ramparts, Battlements"], ["Tags", "Building"], ["PresentationId", "550"]],
    "nodes": [
      {"id": "so_lvl_Alanthor_Wall_1", "a": 1, "r": 1, "t": "Stone Wall - Lv 1", "k": "lvl", "o": "eco", "arw": true, "type": "", "race": "", "size": "", "d": ["HP x1.6"], "req": ["Age 1"], "stats": [], "cost": {"s": 0, "i": 0, "v": 0}, "up": true, "researchTime": 0.0, "culture": "Alanthor", "scope": "per", "on": false, "effects": [], "abilities": []},
      {"id": "so_lvl_Alanthor_Wall_2", "a": 2, "r": 1, "t": "Battlemented Wall - Lv 2", "k": "lvl", "o": "eco", "arw": true, "type": "", "race": "", "size": "", "d": ["HP x2.3"], "req": ["Stone Wall - Lv 1"], "stats": [], "cost": {"s": 0, "i": 0, "v": 0}, "up": true, "researchTime": 0.0, "culture": "Alanthor", "scope": "per", "on": false, "effects": [], "abilities": []},
      {"id": "so_lvl_Alanthor_Wall_3", "a": 3, "r": 1, "t": "Shielded Wall - Lv 3", "k": "lvl", "o": "eco", "arw": false, "type": "", "race": "", "size": "", "d": ["HP x3"], "req": ["Battlemented Wall - Lv 2"], "stats": [], "cost": {"s": 0, "i": 0, "v": 0}, "up": true, "researchTime": 0.0, "culture": "Alanthor", "scope": "per", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_ShieldedRamparts", "a": 1, "r": 2, "t": "Shielded Ramparts", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Raises every wall you own to the Shielded Wall at once: the toughest wall. Your troops can walk on it, its hubs shoot, and it can carry Cannon Emplacements."], "req": ["Battlements"], "stats": [], "cost": {"s": 400, "i": 250, "v": 60}, "up": true, "researchTime": 60.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": []},
      {"id": "so_tech_Battlements", "a": 1, "r": 3, "t": "Battlements", "k": "tech", "o": "", "arw": false, "type": "", "race": "", "size": "", "d": ["Raises every Stone Wall you own to the Battlemented Wall at once: much tougher, and able to carry Ballista Emplacements."], "req": [], "stats": [], "cost": {"s": 300, "i": 180, "v": 20}, "up": true, "researchTime": 45.0, "culture": "Alanthor", "scope": "global", "on": false, "effects": [], "abilities": []}
    ]
  },
  {
    "id": "so_b_Alanthor_WallTower",
    "banner": "Wall Tower - A wall section turned into a tower that shoots",
    "mil": false,
    "cost": {"s": 120, "i": 60, "v": 0},
    "stats": [["id", "Alanthor_WallTower"], ["Building Type", "Alanthor"], ["HP", "900"], ["Armor type", "structure_human"], ["Melee defense", "8"], ["Ranged defense", "14"], ["Siege defense", "0"], ["Magic defense", "4"], ["Line of sight", "16"], ["Building radius", "1.6"], ["Footprint (cells)", "4 x 4"], ["Build time", "30"], ["Population", "0"], ["Supplies per tick", "0"], ["Supplies interval", "0"], ["Slot income per min (L1/L2/L3)", "0"], ["Vault bar capacity", "0"], ["Vault sub-bars per bar", "0"], ["Max per faction", "0"], ["Min wall level", "0"], ["Garrison slots", "0"], ["Garrison arrows per occupant", "0"], ["Max iron", "0"], ["Max veilstone", "0"], ["Segment HP", "0"], ["Segment line of sight", "0"], ["Min era", "0"], ["Can attack", "no"], ["Train speed bonus", "0"], ["Trains", "none"], ["Research", "none"], ["Tags", "Building"], ["PresentationId", "553"]],
    "nodes": [
      {"id": "so_lvl_Alanthor_WallTower_0", "a": 1, "r": 1, "t": "Wall Tower", "k": "lvl", "o": "eco", "arw": false, "type": "", "race": "", "size": "", "d": ["A wall section turned into a tower that shoots"], "req": [], "stats": [], "cost": {"s": 0, "i": 0, "v": 0}, "up": false, "researchTime": 0, "culture": "", "scope": "per", "on": false, "effects": [], "abilities": []}
    ]
  },
  {
    "id": "so_b_Alanthor_Farm",
    "banner": "Farm - Supplies from the Workers inside it",
    "mil": false,
    "cost": {"s": 150, "i": 50, "v": 0},
    "stats": [["id", "Alanthor_Farm"], ["Building Type", "Alanthor"], ["HP", "800"], ["Armor type", "structure_human"], ["Melee defense", "0"], ["Ranged defense", "50"], ["Siege defense", "0"], ["Magic defense", "1"], ["Line of sight", "12"], ["Building radius", "1.5"], ["Footprint (cells)", "2 x 2"], ["Build time", "30"], ["Population", "0"], ["Supplies per tick", "0"], ["Supplies interval", "0"], ["Slot income per min (L1/L2/L3)", "0"], ["Vault bar capacity", "0"], ["Vault sub-bars per bar", "0"], ["Max per faction", "6"], ["Min wall level", "0"], ["Garrison slots", "5"], ["Garrison arrows per occupant", "0"], ["Max iron", "0"], ["Max veilstone", "0"], ["Segment HP", "0"], ["Segment line of sight", "0"], ["Min era", "2"], ["Can attack", "no"], ["Train speed bonus", "0"], ["Trains", "none"], ["Research", "none"], ["Tags", "Building"], ["PresentationId", "512"]],
    "nodes": [
      {"id": "so_lvl_Alanthor_Farm_1", "a": 1, "r": 1, "t": "Farm - Lv 1", "k": "lvl", "o": "eco", "arw": true, "type": "", "race": "", "size": "", "d": ["HP x1.1"], "req": ["Age 1"], "stats": [], "cost": {"s": 0, "i": 0, "v": 0}, "up": true, "researchTime": 20.0, "culture": "Alanthor", "scope": "per", "on": false, "effects": [], "abilities": []},
      {"id": "so_lvl_Alanthor_Farm_2", "a": 2, "r": 1, "t": "Farm - Lv 2", "k": "lvl", "o": "eco", "arw": true, "type": "", "race": "", "size": "", "d": ["HP x1.15"], "req": ["Farm - Lv 1"], "stats": [], "cost": {"s": 500, "i": 150, "v": 0}, "up": true, "researchTime": 30.0, "culture": "Alanthor", "scope": "per", "on": false, "effects": [], "abilities": []},
      {"id": "so_lvl_Alanthor_Farm_3", "a": 3, "r": 1, "t": "Farm - Lv 3", "k": "lvl", "o": "eco", "arw": false, "type": "", "race": "", "size": "", "d": ["HP x1.2"], "req": ["Farm - Lv 2"], "stats": [], "cost": {"s": 900, "i": 300, "v": 0}, "up": true, "researchTime": 45.0, "culture": "Alanthor", "scope": "per", "on": false, "effects": [], "abilities": []}
    ]
  },
  {
    "id": "so_b_Alanthor_Market",
    "banner": "Market - Buys and sells supplies and iron for veilstone, at prices every player shares",
    "mil": false,
    "cost": {"s": 250, "i": 100, "v": 0},
    "stats": [["id", "Alanthor_Market"], ["Building Type", "Alanthor"], ["HP", "1200"], ["Armor type", "structure_human"], ["Melee defense", "0"], ["Ranged defense", "50"], ["Siege defense", "0"], ["Magic defense", "2"], ["Line of sight", "14"], ["Building radius", "1.5"], ["Footprint (cells)", "3 x 3"], ["Build time", "40"], ["Population", "0"], ["Supplies per tick", "0"], ["Supplies interval", "0"], ["Slot income per min (L1/L2/L3)", "0"], ["Vault bar capacity", "0"], ["Vault sub-bars per bar", "0"], ["Max per faction", "1"], ["Min wall level", "0"], ["Garrison slots", "0"], ["Garrison arrows per occupant", "0"], ["Max iron", "0"], ["Max veilstone", "0"], ["Segment HP", "0"], ["Segment line of sight", "0"], ["Min era", "2"], ["Can attack", "no"], ["Train speed bonus", "0"], ["Trains", "none"], ["Research", "none"], ["Tags", "Building"], ["PresentationId", "513"]],
    "nodes": [
      {"id": "so_lvl_Alanthor_Market_0", "a": 1, "r": 1, "t": "Market", "k": "lvl", "o": "eco", "arw": false, "type": "", "race": "", "size": "", "d": ["Buys and sells supplies and iron for veilstone, at prices every player shares", "One per player. Buy or sell supplies and iron by the lot, for veilstone. Buying raises a price and selling lowers it, and every player trades at the same prices. Prices drift back to where they started."], "req": [], "stats": [], "cost": {"s": 0, "i": 0, "v": 0}, "up": false, "researchTime": 0, "culture": "", "scope": "per", "on": false, "effects": [], "abilities": []}
    ]
  }
];

function defaultUp(n) { return n.up !== undefined ? !!n.up : (n.k === "tech" || (n.k === "eco" && !(n.stats && n.stats.length))); }
function normalize(list) {
  return list.map((b) => ({
    id: b.id || uid(), banner: b.banner || "New building", mil: !!b.mil,
    cost: Object.assign(emptyCost(), b.cost || {}),
    stats: (b.stats || []).map((s) => [s[0], s[1]]),
    nodes: (b.nodes || []).map((n) => ({
      id: n.id || uid(), a: n.a || 0, r: n.r || 1, t: n.t || "New", k: n.k || "tech", o: n.o || "", arw: !!n.arw,
      type: n.type || "", race: n.race || "", size: n.size || "",
      d: n.d ? n.d.slice() : [], req: Array.isArray(n.req) ? n.req.slice() : (n.req ? [n.req] : []),
      stats: (n.stats || []).map((s) => [s[0], s[1]]),
      cost: Object.assign(emptyCost(), n.cost || {}),
      up: defaultUp(n),
      researchTime: Number(n.researchTime) || 0,
      culture: n.culture || "",
      scope: n.scope || (/Upgrade to Lv/i.test(n.t || "") ? "per" : "global"),
      on: !!n.on,
      effects: (n.effects || []).map((e) => ({ target: e.target || "building", stat: e.stat || "", op: e.op || "+%", value: Number(e.value) || 0 })),
      abilities: Array.isArray(n.abilities) ? n.abilities.slice() : [],
    })),
  }));
}
function normSchema(s) {
  s = s || {};
  const norm = (arr, def) => {
    const rows = (arr && arr.length ? arr : def).map((r) => [r[0], r[1]]);
    const have = new Set(rows.map((r) => r[0]));
    def.forEach((r) => { if (!have.has(r[0])) rows.push([r[0], r[1]]); });
    return rows;
  };
  return { buildingStats: norm(s.buildingStats, DEFAULT_SCHEMA.buildingStats), unitStats: norm(s.unitStats, DEFAULT_SCHEMA.unitStats) };
}
function normAbilities(list) {
  return (list || []).map((a) => ({
    id: a.id || uid(),
    name: a.name || "New ability",
    activation: a.activation || "Active",
    type: a.type || "self",
    castingTime: Number(a.castingTime) || 0,
    castingDuration: Number.isFinite(Number(a.castingDuration)) ? Number(a.castingDuration) : -1,
    radius: Number(a.radius) || 0,
    range: Number(a.range) || 0,
    effects: Array.isArray(a.effects) ? a.effects.slice() : [],
    aftermath: Array.isArray(a.aftermath) ? a.aftermath.slice() : (a.aftermath ? [a.aftermath] : []),
  }));
}
const DEFAULT_ABILITIES = [
  {"id": "ab_king_s_call", "name": "King's Call", "activation": "Passive", "type": "aura", "castingTime": 0.0, "castingDuration": -1.0, "radius": 15.0, "range": 0.0, "effects": ["+15% attack", "+15% armor", "+20 charge damage", "affects allied units of the caster's culture"], "aftermath": []},
  {"id": "ab_liquid_courage", "name": "Liquid Courage", "activation": "Active", "type": "self", "castingTime": 0.0, "castingDuration": 10.0, "radius": 0.0, "range": 0.0, "effects": ["-90% damage taken", "+30% attack"], "aftermath": ["Veilshift Withdrawal", "Life Cling", "45 s cooldown"]},
  {"id": "ab_veilshift_withdrawal", "name": "Veilshift Withdrawal", "activation": "Active", "type": "self", "castingTime": 0.0, "castingDuration": 5.0, "radius": 0.0, "range": 0.0, "effects": ["-50% move speed", "self damage 50% of max HP over the duration"], "aftermath": []},
  {"id": "ab_life_cling", "name": "Life Cling", "activation": "Active", "type": "self", "castingTime": 0.0, "castingDuration": 5.0, "radius": 0.0, "range": 0.0, "effects": ["HP never drops below 1"], "aftermath": []},
  {"id": "ab_automate_facility", "name": "Automate Facility", "activation": "Active", "type": "single target", "castingTime": 6.0, "castingDuration": 30.0, "radius": 0.0, "range": 0.0, "effects": ["+30% resource yield", "affects allied economy buildings"], "aftermath": ["Under Automation"]},
  {"id": "ab_under_automation", "name": "Under Automation", "activation": "Active", "type": "self", "castingTime": 0.0, "castingDuration": 60.0, "radius": 0.0, "range": 0.0, "effects": ["cannot be automated"], "aftermath": []},
  {"id": "ab_use_celestar", "name": "Use Celestar", "activation": "Passive", "type": "global", "castingTime": 0.0, "castingDuration": 5.0, "radius": 10.0, "range": 0.0, "effects": ["reveals fog (radius 10)"], "aftermath": ["30 s cooldown"]},
  {"id": "ab_scout_sight", "name": "Scout Sight", "activation": "Passive", "type": "self", "castingTime": 0.0, "castingDuration": -1.0, "radius": 0.0, "range": 0.0, "effects": ["line of sight ramps while still"], "aftermath": []},
  {"id": "ab_war_horn", "name": "War Horn", "activation": "Active", "type": "area", "castingTime": 0.0, "castingDuration": 20.0, "radius": 15.0, "range": 0.0, "effects": ["+50% damage on the next charge", "affects allied cavalry"], "aftermath": ["60 s cooldown"]},
  {"id": "ab_full_gallop", "name": "Full Gallop", "activation": "Active", "type": "area", "castingTime": 0.0, "castingDuration": 8.0, "radius": 15.0, "range": 0.0, "effects": ["40% move speed", "cannot attack while buffed", "affects allied cavalry"], "aftermath": ["60 s cooldown"]},
  {"id": "ab_honour_thy_pledge", "name": "Honour thy Pledge", "activation": "Active", "type": "area", "castingTime": 0.0, "castingDuration": 0.0, "radius": 6.0, "range": 0.0, "effects": ["summons the pledge army (level-scaled)", "unlocks at hero level 4"], "aftermath": ["120 s cooldown"]},
  {"id": "ab_choreographed_volleys", "name": "Choreographed Volleys", "activation": "Active", "type": "area", "castingTime": 0.0, "castingDuration": 5.0, "radius": 15.0, "range": 0.0, "effects": ["+100% fire rate", "affects allied ranged units"], "aftermath": ["60 s cooldown"]},
  {"id": "ab_cleanse", "name": "Cleanse", "activation": "Active", "type": "area", "castingTime": 0.0, "castingDuration": 0.0, "radius": 7.5, "range": 12.0, "effects": ["affects all allied units"], "aftermath": ["120 s cooldown"]},
  {"id": "ab_cleanse_pulse", "name": "Cleanse Pulse", "activation": "Active", "type": "area", "castingTime": 0.0, "castingDuration": 0.0, "radius": 15.0, "range": 20.0, "effects": ["affects all allied units"], "aftermath": ["120 s cooldown"]},
  {"id": "ab_call_to_the_banners", "name": "Call to the Banners", "activation": "Active", "type": "self", "castingTime": 0.0, "castingDuration": 90.0, "radius": 0.0, "range": 0.0, "effects": ["unlocks at hero level 10"], "aftermath": ["600 s cooldown"]},
  {"id": "ab_iron_frame", "name": "Iron Frame", "activation": "Active", "type": "self", "castingTime": 0.0, "castingDuration": 8.0, "radius": 0.0, "range": 0.0, "effects": ["-50% damage taken", "unlocks at hero level 3"], "aftermath": ["45 s cooldown"]},
  {"id": "ab_accounts_settled", "name": "Accounts Settled", "activation": "Passive", "type": "aura", "castingTime": 0.0, "castingDuration": -1.0, "radius": 15.0, "range": 0.0, "effects": ["+20% armor", "affects allied units of the caster's culture", "unlocks at hero level 6"], "aftermath": []},
  {"id": "ab_foreclosure", "name": "Foreclosure", "activation": "Active", "type": "self", "castingTime": 0.0, "castingDuration": 0.0, "radius": 0.0, "range": 0.0, "effects": ["unlocks at hero level 10"], "aftermath": ["600 s cooldown"]}
];

// GENERATED VIEW: always start from the SO data baked in below. Nothing is
// persisted - edits are scratch and vanish on reload (tools/gen_calculator.py).
function load() {
  return { schema: normSchema(DEFAULT_SCHEMA), buildings: normalize(DEFAULT), abilities: normAbilities(DEFAULT_ABILITIES) };
}

function bName(b) { const id = (b.stats.find((s) => s[0] === "id") || [])[1]; return id || (b.banner || "").split(" — ")[0]; }
function entitiesOf(b) {
  const ents = [{ key: "building", name: bName(b), stats: b.stats, cost: b.cost, isB: true, node: null }];
  b.nodes.forEach((n) => { if (n.stats && n.stats.length) ents.push({ key: "unit:" + n.t, name: n.t, stats: n.stats, cost: n.cost, isB: false, node: n }); });
  return ents;
}
function bTypeOf(b) { return (b.stats.find((s) => s[0] === "Building Type") || [])[1] || ""; }
function statOptions(schema, target) { const k = target.split(":")[0]; const bldg = target === "building" || k === "bname" || k === "btype"; return (bldg ? schema.buildingStats : schema.unitStats).map((s) => s[0]); }
function targetLabel(t) { if (t === "building") return "Building"; const p = t.split(":"), v = p.slice(1).join(":"); if (p[0] === "unit") return v; if (p[0] === "bname") return v + " (building)"; if (p[0] === "btype") return "all " + v + " buildings"; return "all " + v + " (" + p[0] + ")"; }
function effLabel(e) { const pct = e.op.indexOf("%") > -1; const v = e.op[0] === "-" ? -e.value : e.value; return (v >= 0 ? "+" : "") + v + (pct ? "%" : ""); }
function effectApplies(e, effB, ent, entB) {
  if (e.target === "building") return ent.isB && effB.id === entB.id;
  const p = e.target.split(":"), k = p[0], val = p.slice(1).join(":");
  if (k === "bname") return ent.isB && ent.name === val;
  if (k === "btype") return ent.isB && bTypeOf(entB) === val;
  if (k === "unit") return !ent.isB && ent.name === val && effB.id === entB.id;
  if (!ent.isB && ent.node && (k === "type" || k === "race" || k === "size")) { const map = { type: ent.node.type, race: ent.node.race, size: ent.node.size }; return (map[k] || "") === val; }
  return false;
}
function schemaNames(schema, isB) { return (isB ? schema.buildingStats : schema.unitStats).map((s) => s[0]); }
function effectiveStats(all, schema, building, key) {
  const ent = entitiesOf(building).find((e) => e.key === key);
  if (!ent) return [];
  const own = {}; ent.stats.forEach(([k, v]) => { own[k] = v; });
  const names = schemaNames(schema, ent.isB);
  const extra = ent.stats.map((s) => s[0]).filter((n) => names.indexOf(n) < 0);
  const rows = names.concat(extra).map((n) => ({ k: n, base: (n in own) ? own[n] : "—", eff: (n in own) ? own[n] : "—", has: n in own, orig: n in own }));
  all.forEach((bb) => bb.nodes.forEach((n) => { if (n.up && n.on) n.effects.forEach((e) => { if (effectApplies(e, bb, ent, building)) { const row = rows.find((r) => r.k === e.stat); if (row) { if (row.has) row.eff = applyEffect(row.eff, e.op, e.value); else { row.eff = e.op === "set" ? String(e.value) : applyEffect("0", e.op, e.value); row.has = true; } } } }); }));
  rows.forEach((r) => (r.changed = r.orig && String(r.base) !== String(r.eff)));
  return rows.filter((r) => r.has);
}
function improvers(all, entB, ent) { const res = []; all.forEach((bb) => bb.nodes.forEach((n) => { if (n.up && n.on && n.effects.some((e) => effectApplies(e, bb, ent, entB))) res.push(n); })); return res; }
function buildingCostCalc(all, b) {
  const ent = entitiesOf(b)[0];
  let g = emptyCost(), p = emptyCost();
  b.nodes.forEach((n) => { if (n.up && n.on) { if (n.scope === "global") g = addCost(g, n.cost); else p = addCost(p, n.cost); } });
  all.forEach((bb) => { if (bb.id !== b.id) bb.nodes.forEach((n) => { if (n.up && n.on && n.effects.some((e) => effectApplies(e, bb, ent, b))) { if (n.scope === "global") g = addCost(g, n.cost); else p = addCost(p, n.cost); } }); });
  return { global: g, per: addCost(b.cost, p) };
}
function unitCostCalc(all, entB, ent) { let research = emptyCost(); improvers(all, entB, ent).forEach((n) => (research = addCost(research, n.cost))); return { research, production: ent.cost || emptyCost() }; }

function Chips({ cost, cls }) {
  return <div className={cls || "cost"}>{RES.map(([key, emo, label]) => { const val = (cost && cost[key]) || 0; return <span key={key} className={"chip" + (val ? "" : " zero")} title={label}>{emo} {fmt(val)}</span>; })}</div>;
}

function Node({ node, onEdit, onToggle, noAges, dragging, onDragStart, onDragEnd }) {
  const [open, setOpen] = useState(false);
  const cls = "node k-" + node.k + (node.o ? " o-" + node.o : "") + (node.up ? (node.on ? " on" : " off") : "") + (open ? " open" : "") + (dragging ? " dragging" : "");
  const tags = [node.type, node.race, node.size].filter(Boolean);
  return (
    <div className={cls} style={noAges ? { gridRow: node.r } : { gridColumn: node.a + 1, gridRow: node.r }}
      draggable
      onDragStart={(e) => { e.dataTransfer.setData("text/plain", node.id); e.dataTransfer.effectAllowed = "move"; setOpen(false); onDragStart(node.id); }}
      onDragEnd={onDragEnd}>
      {node.up && <input className="chk" type="checkbox" checked={node.on} title="Researched" onChange={() => onToggle(node.id)} />}
      <button className="edit" title="Edit" onClick={() => onEdit(node.id)}>✎</button>
      <div className="ttl" onClick={() => setOpen((o) => !o)} onMouseEnter={() => setOpen(true)} onMouseLeave={() => setOpen(false)}>{node.t}</div>
      <Chips cost={node.cost} />
      {(node.d.length > 0 || (node.stats && node.stats.length) || node.req.length > 0 || node.effects.length > 0 || tags.length > 0 || node.researchTime > 0 || (node.abilities && node.abilities.length > 0)) && (
        <div className="det">
          {node.d.map((line, i) => <div key={i}>{line}</div>)}
          {tags.length > 0 && <div className="cls">{tags.join(" · ")}</div>}
          {node.stats && node.stats.map(([k, v], i) => <div className="st" key={"s" + i}><span className="k">{k}</span><span className="v">{v}</span></div>)}
          {node.effects.map((e, i) => <div className="eff" key={"e" + i}>{targetLabel(e.target)}: {e.stat} {effLabel(e)}</div>)}
          {node.researchTime > 0 && <div className="st"><span className="k">Research time</span><span className="v">{node.researchTime}s</span></div>}
          {node.abilities && node.abilities.length > 0 && <div className="cls">Abilities: {node.abilities.join(", ")}</div>}
          {node.req.length > 0 && <div className="req">Requires: {node.req.join(", ")}</div>}
        </div>
      )}
      {node.arw && <span className="arw">→</span>}
    </div>
  );
}

function Banner({ b, selected, collapsed, onToggleCollapse, onEdit, onSelect }) {
  const [open, setOpen] = useState(false);
  return (
    <div className={"bwrap" + (open ? " open" : "")}>
      <div className={"banner" + (b.mil ? " mil" : "") + (selected ? " sel" : "")}>
        <button className="mini" onClick={onToggleCollapse} title="Collapse / expand section">{collapsed ? "▸" : "▾"}</button>
        <button className="mini" onClick={() => onEdit(b.id)}>✎</button>
        <button className="mini" onClick={() => onSelect(b.id)}>◧ calc</button>
        <span className="btxt" onClick={onToggleCollapse}>{b.banner}</span>
        <button className="mini" onClick={() => setOpen((o) => !o)}>stats ▾</button>
      </div>
      <Chips cost={b.cost} cls="bcost" />
      <div className="stats">{b.stats.map(([k, v], i) => <div className="st" key={i}><span className="k">{k}</span><span className="v">{v}</span></div>)}</div>
    </div>
  );
}

function CostBox({ label, cost, total }) {
  return <div className={"costbox" + (total ? " total" : "")}><div className="lbl">{label}</div><div className="costline">{RES.map(([key, emo, l]) => { const val = (cost && cost[key]) || 0; return <span key={key} className={"chip" + (val ? "" : " zero")} title={l}>{emo} {fmt(val)}</span>; })}</div></div>;
}

function Calc({ data, schema, calc, setCalc, onToggleAll }) {
  const building = data.find((b) => b.id === calc.buildingId) || data[0];
  if (!building) return <div className="card"><h2>Calculator</h2><div className="lbl">Add a building to begin.</div></div>;
  const ents = entitiesOf(building);
  const allEnts = [];
  data.forEach((b) => entitiesOf(b).forEach((e) => allEnts.push({ bId: b.id, key: e.key, isB: e.isB, name: e.name, bname: bName(b) })));
  const previewKey = ents.find((e) => e.key === calc.previewKey) ? calc.previewKey : "building";
  const ent = ents.find((e) => e.key === previewKey) || ents[0];
  const isB = !ent || ent.isB;
  const rows = effectiveStats(data, schema, building, previewKey);
  const qty = Math.max(1, Number(calc.qty) || 1);
  const anyChange = rows.some((r) => r.changed);
  return (
    <div className="card">
      <h2>Calculator</h2>
      <div className="lbl" style={{ marginBottom: "4px" }}>Find any building or unit by name</div>
      <select value={building.id + "|" + previewKey} onChange={(e) => { const idx = e.target.value.indexOf("|"); setCalc({ ...calc, buildingId: e.target.value.slice(0, idx), previewKey: e.target.value.slice(idx + 1) }); }}>
        <optgroup label="Buildings">{allEnts.filter((x) => x.isB).map((x) => <option key={x.bId + x.key} value={x.bId + "|" + x.key}>{x.name}</option>)}</optgroup>
        <optgroup label="Units">{allEnts.filter((x) => !x.isB).map((x) => <option key={x.bId + x.key} value={x.bId + "|" + x.key}>{x.name} — {x.bname}</option>)}</optgroup>
      </select>
      <select value={previewKey} onChange={(e) => setCalc({ ...calc, previewKey: e.target.value })}>{ents.map((e) => <option key={e.key} value={e.key}>{e.isB ? "🏛 " : "› "}{e.name}</option>)}</select>
      <div style={{ display: "flex", gap: "8px", marginBottom: "6px" }}>
        <button className="mini" onClick={() => onToggleAll(building.id, true)}>Research all</button>
        <button className="mini" onClick={() => onToggleAll(building.id, false)}>Clear</button>
      </div>
      <h3>Effective stats {anyChange ? "(with researched)" : ""} · {isB ? "building" : "unit"}</h3>
      {rows.length === 0 && <div className="lbl">No stats defined for this type.</div>}
      {rows.map((r, i) => <div className="crow" key={i}><span className="ck">{r.k}</span><span>{r.changed ? <><s>{r.base}</s> {r.eff}</> : r.eff}</span></div>)}
      <h3>Cost — {isB ? "build a " + bName(building) : "produce " + ent.name}</h3>
      {isB ? (() => {
        const c = buildingCostCalc(data, building); const total = addCost(c.global, scaleCost(c.per, qty));
        return (<>
          <CostBox label="Faction-wide research — paid once" cost={c.global} />
          <CostBox label="Per new building (base + per-building upgrades)" cost={c.per} />
          <div className="qrow"><label>How many buildings?</label><input type="number" min="1" value={qty} onChange={(e) => setCalc({ ...calc, qty: e.target.value })} /></div>
          <CostBox label={"Total for " + qty + " × " + bName(building)} cost={total} total />
        </>);
      })() : (() => {
        const u = unitCostCalc(data, building, ent); const total = addCost(u.research, scaleCost(u.production, qty));
        return (<>
          <CostBox label="Upgrade research affecting this unit — paid once" cost={u.research} />
          <CostBox label="Production cost — per unit" cost={u.production} />
          <div className="qrow"><label>How many units?</label><input type="number" min="1" value={qty} onChange={(e) => setCalc({ ...calc, qty: e.target.value })} /></div>
          <CostBox label={"Total for " + qty + " × " + ent.name + " (upgrades once + production)"} cost={total} total />
        </>);
      })()}
    </div>
  );
}

function SchemaTable({ title, note, rows, onChange }) {
  const set = (i, j, val) => { const r = rows.map((x) => x.slice()); r[i][j] = val; onChange(r); };
  const add = () => onChange([...rows, ["", ""]]);
  const rm = (i) => onChange(rows.filter((_, k) => k !== i));
  return (
    <div className="card">
      <h2>{title}</h2>
      {note && <div className="lbl" style={{ marginBottom: "8px" }}>{note}</div>}
      <div className="schemascroll">
        {rows.map((r, i) => (
          <div className="srow" key={i}>
            <input value={r[0]} placeholder="stat name" onChange={(e) => set(i, 0, e.target.value)} />
            <input className="sty" value={r[1]} placeholder="type" onChange={(e) => set(i, 1, e.target.value)} />
            <button className="mini" onClick={() => rm(i)}>✕</button>
          </div>
        ))}
      </div>
      <button className="mini" onClick={add}>+ stat</button>
    </div>
  );
}

function EnumSel({ label, value, options, onChange }) {
  return <div className="fld"><label>{label}</label><select value={value} onChange={(e) => onChange(e.target.value)}><option value="">—</option>{options.map((o) => <option key={o} value={o}>{o}</option>)}</select></div>;
}

function NodeEditor({ node, building, schema, data, abilities, onSave, onDelete, onClose }) {
  const unitList = building.nodes.filter((n) => n.stats && n.stats.length);
  const techList = Array.from(new Set([].concat(...data.map((b) => b.nodes.filter((n) => n.up).map((n) => n.t))))).filter((t) => t !== node.t).sort();
  const [f, setF] = useState({ ...node, d: node.d.join("\n"), req: (node.req || []).slice(), cost: { ...node.cost }, stats: (node.stats || []).map((s) => s.slice()), effects: node.effects.map((e) => { const pct = e.op.indexOf("%") > -1; const v = e.op[0] === "-" ? -e.value : e.value; return { target: e.target, stat: e.stat, op: pct ? "+%" : "+", value: v }; }) });
  const reqAdd = (val) => setF((prev) => prev.req.indexOf(val) > -1 ? prev : ({ ...prev, req: [...prev.req, val] }));
  const reqRemove = (i) => setF((prev) => ({ ...prev, req: prev.req.filter((_, k) => k !== i) }));
  const abAdd = (val) => setF((prev) => (prev.abilities || []).indexOf(val) > -1 ? prev : ({ ...prev, abilities: [...(prev.abilities || []), val] }));
  const abRemove = (i) => setF((prev) => ({ ...prev, abilities: (prev.abilities || []).filter((_, k) => k !== i) }));
  const set = (p) => setF((prev) => ({ ...prev, ...p }));
  const setCost = (k, val) => setF((prev) => ({ ...prev, cost: { ...prev.cost, [k]: val } }));
  const setStat = (i, j, val) => setF((prev) => { const st = prev.stats.map((r) => r.slice()); st[i][j] = val; return { ...prev, stats: st }; });
  const addStat = () => setF((prev) => ({ ...prev, stats: [...prev.stats, ["", ""]] }));
  const rmStat = (i) => setF((prev) => ({ ...prev, stats: prev.stats.filter((_, k) => k !== i) }));
  const setEff = (i, key, val) => setF((prev) => { const ef = prev.effects.map((e) => ({ ...e })); ef[i][key] = val; return { ...prev, effects: ef }; });
  const setEffTarget = (i, val) => setF((prev) => { const ef = prev.effects.map((e) => ({ ...e })); ef[i].target = val; const opts = statOptions(schema, val); if (opts.indexOf(ef[i].stat) < 0) ef[i].stat = opts[0] || ""; return { ...prev, effects: ef }; });
  const addEff = () => setF((prev) => ({ ...prev, effects: [...prev.effects, { target: "building", stat: statOptions(schema, "building")[0] || "", op: "+", value: 0 }] }));
  const rmEff = (i) => setF((prev) => ({ ...prev, effects: prev.effects.filter((_, k) => k !== i) }));
  const save = () => onSave({
    ...node, t: f.t, k: f.k, o: f.o, a: Number(f.a), r: Number(f.r), arw: !!f.arw, req: f.req,
    type: f.type, race: f.race, size: f.size,
    d: f.d.split("\n").map((s) => s.trim()).filter(Boolean),
    stats: f.stats.filter((r) => r[0] || r[1]),
    up: !!f.up, scope: f.scope, on: !!f.on, researchTime: Number(f.researchTime) || 0, culture: f.culture || "", abilities: (f.abilities || []).slice(),
    effects: f.effects.filter((e) => e.stat).map((e) => ({ target: e.target, stat: e.stat, op: e.op, value: Number(e.value) || 0 })),
    cost: { s: Number(f.cost.s) || 0, i: Number(f.cost.i) || 0, v: Number(f.cost.v) || 0 },
  });
  useEffect(() => { save(); }, [f]);
  return (
    <div className="overlay">
      <div className="modal" onClick={(e) => e.stopPropagation()}>
        <h2>Edit node</h2>
        <div className="fld"><label>Name</label><input value={f.t} onChange={(e) => set({ t: e.target.value })} /></div>
        <div className="row">
          <div className="fld"><label>Type</label><select value={f.k} onChange={(e) => set({ k: e.target.value })}>{KINDS.map(([v, l]) => <option key={v} value={v}>{l}</option>)}</select></div>
          <div className="fld"><label>Branch outline</label><select value={f.o} onChange={(e) => set({ o: e.target.value })}>{OUTLINES.map(([v, l]) => <option key={v} value={v}>{l}</option>)}</select></div>
        </div>
        <div className="row">
          <div className="fld"><label>Age</label><select value={f.a} onChange={(e) => set({ a: e.target.value })}>{AGES.map((l, i) => <option key={i} value={i}>{l}</option>)}</select></div>
          <div className="fld"><label>Row</label><input type="number" min="1" value={f.r} onChange={(e) => set({ r: e.target.value })} /></div>
          <div className="fld"><label>Arrow →</label><select value={f.arw ? "1" : ""} onChange={(e) => set({ arw: !!e.target.value })}><option value="">No</option><option value="1">Yes</option></select></div>
        </div>
        <div className="row">
          <EnumSel label="Unit type" value={f.type} options={UNIT_TYPES} onChange={(v) => set({ type: v })} />
          <EnumSel label="Unit race" value={f.race} options={UNIT_RACES} onChange={(v) => set({ race: v })} />
          <EnumSel label="Unit size" value={f.size} options={UNIT_SIZES} onChange={(v) => set({ size: v })} />
        </div>
        <div className="row">
          <div className="fld"><label>Toggleable research</label><select value={f.up ? "1" : ""} onChange={(e) => set({ up: !!e.target.value })}><option value="">No</option><option value="1">Yes</option></select></div>
          <div className="fld"><label>Cost scope</label><select value={f.scope} onChange={(e) => set({ scope: e.target.value })}><option value="global">Faction-wide (once)</option><option value="per">Per building</option></select></div>
          <div className="fld"><label>Research time (s)</label><input type="number" min="0" value={f.researchTime || 0} onChange={(e) => set({ researchTime: e.target.value })} /></div>
          <div className="fld"><label>Start researched</label><select value={f.on ? "1" : ""} onChange={(e) => set({ on: !!e.target.value })}><option value="">No</option><option value="1">Yes</option></select></div>
        </div>
        <div className="fld"><label>Culture (blank = cultureless / Age 0 — shows under every culture)</label><select value={f.culture || ""} onChange={(e) => set({ culture: e.target.value })}><option value="">— cultureless / all —</option>{CULTURES.map((c) => <option key={c} value={c}>{c}</option>)}</select></div>
        <div className="fld"><label>Effects (applied when researched)</label>
          {f.effects.map((e, i) => {
            const opts = statOptions(schema, e.target);
            const statList = e.stat && opts.indexOf(e.stat) < 0 ? [e.stat, ...opts] : opts;
            return (
              <div className="effrow" key={i}>
                <select className="e-t" value={e.target} onChange={(ev) => setEffTarget(i, ev.target.value)}>
                  <option value="building">This building</option>
                  <optgroup label="Specific building">{data.map((b) => <option key={b.id} value={"bname:" + bName(b)}>{bName(b)}</option>)}</optgroup>
                  <optgroup label="All buildings — type">{BUILDING_TYPES.map((t) => <option key={t} value={"btype:" + t}>All {t}</option>)}</optgroup>
                  <optgroup label="Specific unit">{unitList.map((n) => <option key={n.id} value={"unit:" + n.t}>{n.t}</option>)}</optgroup>
                  <optgroup label="All units — type">{UNIT_TYPES.map((t) => <option key={t} value={"type:" + t}>All {t}</option>)}</optgroup>
                  <optgroup label="All units — race">{UNIT_RACES.map((t) => <option key={t} value={"race:" + t}>All {t}</option>)}</optgroup>
                  <optgroup label="All units — size">{UNIT_SIZES.map((t) => <option key={t} value={"size:" + t}>All {t}</option>)}</optgroup>
                </select>
                <select className="e-s" value={e.stat} onChange={(ev) => setEff(i, "stat", ev.target.value)}>
                  <option value="">— stat —</option>{statList.map((s) => <option key={s} value={s}>{s}</option>)}
                </select>
                <select className="e-o" value={e.op} onChange={(ev) => setEff(i, "op", ev.target.value)}>{MODS.map(([v, l]) => <option key={v} value={v}>{l}</option>)}</select>
                <input className="e-v" type="number" value={e.value} onChange={(ev) => setEff(i, "value", ev.target.value)} />
                <button className="mini" onClick={() => rmEff(i)}>✕</button>
              </div>
            );
          })}
          <button className="mini" onClick={addEff}>+ effect</button>
          <div className="lbl" style={{ marginTop: "4px" }}>Stat options come from the stat tables → building stats for “This building”, unit stats for unit/type/race/size targets.</div>
        </div>
        <div className="fld"><label>Details (one line each)</label><textarea value={f.d} onChange={(e) => set({ d: e.target.value })} /></div>
        <div className="fld"><label>Requirements (techs / ages)</label>
          <div style={{ marginBottom: "6px" }}>
            {f.req.map((r, i) => <span className="reqchip" key={i}>{r}<button onClick={() => reqRemove(i)}>✕</button></span>)}
            {f.req.length === 0 && <span className="lbl">None</span>}
          </div>
          <select value="" onChange={(e) => { if (e.target.value) reqAdd(e.target.value); }}>
            <option value="">+ add requirement…</option>
            <optgroup label="Ages">{AGES.map((a) => <option key={a} value={a}>{a}</option>)}</optgroup>
            <optgroup label="Techs">{techList.map((t) => <option key={t} value={t}>{t}</option>)}</optgroup>
          </select>
        </div>
        <div className="fld"><label>Abilities (assigned cards)</label>
          <div style={{ marginBottom: "6px" }}>
            {(f.abilities || []).map((a, i) => <span className="reqchip" key={i}>{a}<button onClick={() => abRemove(i)}>✕</button></span>)}
            {(!f.abilities || f.abilities.length === 0) && <span className="lbl">None</span>}
          </div>
          <select value="" onChange={(e) => { if (e.target.value) abAdd(e.target.value); }}>
            <option value="">+ assign ability…</option>
            {(abilities || []).map((a) => <option key={a.id} value={a.name}>{a.name}</option>)}
          </select>
        </div>
        <div className="fld"><label>Stat block</label>
          {f.stats.map((r, i) => <div className="statrow" key={i}><input value={r[0]} placeholder="label" onChange={(e) => setStat(i, 0, e.target.value)} /><input value={r[1]} placeholder="value" onChange={(e) => setStat(i, 1, e.target.value)} /><button className="mini" onClick={() => rmStat(i)}>✕</button></div>)}
          <button className="mini" onClick={addStat}>+ stat row</button>
        </div>
        <div className="fld"><label>Cost</label><div className="costgrid">{RES.map(([key, emo, label]) => <label key={key}>{emo} {label}<input type="number" min="0" value={f.cost[key]} onChange={(e) => setCost(key, e.target.value)} /></label>)}</div></div>
        <div className="mact"><button className="dng" onClick={() => onDelete(node.id)}>Delete</button><button className="pri" onClick={onClose}>Close</button></div>
      </div>
    </div>
  );
}

function BuildingEditor({ b, onSave, onDelete, onClose }) {
  const [f, setF] = useState({ banner: b.banner, mil: b.mil, cost: { ...b.cost }, stats: b.stats.map((s) => [s[0], s[1]]) });
  const set = (p) => setF((prev) => ({ ...prev, ...p }));
  const setCost = (k, val) => setF((prev) => ({ ...prev, cost: { ...prev.cost, [k]: val } }));
  const setStat = (i, j, val) => setF((prev) => { const st = prev.stats.map((r) => r.slice()); st[i][j] = val; return { ...prev, stats: st }; });
  const addStat = () => setF((prev) => ({ ...prev, stats: [...prev.stats, ["", ""]] }));
  const rmStat = (i) => setF((prev) => ({ ...prev, stats: prev.stats.filter((_, k) => k !== i) }));
  const save = () => onSave({ ...b, banner: f.banner, mil: !!f.mil, stats: f.stats.filter((r) => r[0] || r[1]), cost: { s: Number(f.cost.s) || 0, i: Number(f.cost.i) || 0, v: Number(f.cost.v) || 0 } });
  useEffect(() => { save(); }, [f]);
  return (
    <div className="overlay">
      <div className="modal" onClick={(e) => e.stopPropagation()}>
        <h2>Edit building</h2>
        <div className="fld"><label>Banner text</label><input value={f.banner} onChange={(e) => set({ banner: e.target.value })} /></div>
        <div className="fld"><label>Building branch</label><select value={f.mil ? "1" : ""} onChange={(e) => set({ mil: !!e.target.value })}><option value="">Economy (green outline)</option><option value="1">Military (red outline)</option></select></div>
        <div className="fld"><label>Build cost</label><div className="costgrid">{RES.map(([key, emo, label]) => <label key={key}>{emo} {label}<input type="number" min="0" value={f.cost[key]} onChange={(e) => setCost(key, e.target.value)} /></label>)}</div></div>
        <div className="fld"><label>Stats</label>
          {f.stats.map((r, i) => <div className="statrow" key={i}><input value={r[0]} placeholder="label" onChange={(e) => setStat(i, 0, e.target.value)} /><input value={r[1]} placeholder="value" onChange={(e) => setStat(i, 1, e.target.value)} /><button className="mini" onClick={() => rmStat(i)}>✕</button></div>)}
          <button className="mini" onClick={addStat}>+ stat row</button>
        </div>
        <div className="mact"><button className="dng" onClick={() => onDelete(b.id)}>Delete building</button><button className="pri" onClick={onClose}>Close</button></div>
      </div>
    </div>
  );
}

function AbilityEditor({ ability, all, onSave, onDelete, onClose }) {
  const [f, setF] = useState({ ...ability, effects: (ability.effects || []).slice(), aftermath: (ability.aftermath || []).slice() });
  const set = (p) => setF((prev) => ({ ...prev, ...p }));
  const save = () => onSave({
    ...ability, name: f.name, activation: f.activation, type: f.type,
    castingTime: Number(f.castingTime) || 0,
    castingDuration: Number.isFinite(Number(f.castingDuration)) ? Number(f.castingDuration) : -1,
    radius: Number(f.radius) || 0, range: Number(f.range) || 0,
    effects: f.effects.filter((e) => e.trim()), aftermath: f.aftermath.slice(),
  });
  useEffect(() => { save(); }, [f]);
  const setEff = (i, val) => setF((prev) => { const e = prev.effects.slice(); e[i] = val; return { ...prev, effects: e }; });
  const addEff = () => setF((prev) => ({ ...prev, effects: [...prev.effects, ""] }));
  const rmEff = (i) => setF((prev) => ({ ...prev, effects: prev.effects.filter((_, k) => k !== i) }));
  const aftAdd = (val) => setF((prev) => prev.aftermath.indexOf(val) > -1 ? prev : ({ ...prev, aftermath: [...prev.aftermath, val] }));
  const aftRm = (i) => setF((prev) => ({ ...prev, aftermath: prev.aftermath.filter((_, k) => k !== i) }));
  const others = all.filter((a) => a.id !== ability.id);
  return (
    <div className="overlay">
      <div className="modal" onClick={(e) => e.stopPropagation()}>
        <h2>Edit ability card</h2>
        <div className="fld"><label>Name</label><input value={f.name} onChange={(e) => set({ name: e.target.value })} /></div>
        <div className="row">
          <div className="fld"><label>Activation</label><select value={f.activation} onChange={(e) => set({ activation: e.target.value })}>{ABILITY_ACTIVATIONS.map((a) => <option key={a} value={a}>{a}</option>)}</select></div>
          <div className="fld"><label>Type</label><select value={f.type} onChange={(e) => set({ type: e.target.value })}>{ABILITY_TYPES.map((t) => <option key={t} value={t}>{t}</option>)}</select></div>
        </div>
        <div className="row">
          <div className="fld"><label>Casting time (s)</label><input type="number" value={f.castingTime} onChange={(e) => set({ castingTime: e.target.value })} /></div>
          <div className="fld"><label>Casting duration (s, -1 = passive/always-on)</label><input type="number" value={f.castingDuration} onChange={(e) => set({ castingDuration: e.target.value })} /></div>
        </div>
        <div className="row">
          <div className="fld"><label>Radius (units)</label><input type="number" value={f.radius} onChange={(e) => set({ radius: e.target.value })} /></div>
          <div className="fld"><label>Range (units)</label><input type="number" value={f.range} onChange={(e) => set({ range: e.target.value })} /></div>
        </div>
        <div className="fld"><label>Effects (one per line)</label>
          {f.effects.map((e, i) => <div className="srow" key={i}><input value={e} placeholder="effect line" onChange={(ev) => setEff(i, ev.target.value)} /><button className="mini" onClick={() => rmEff(i)}>✕</button></div>)}
          <button className="mini" onClick={addEff}>+ effect</button>
        </div>
        <div className="fld"><label>Aftermath (abilities cast afterward)</label>
          <div style={{ marginBottom: "6px" }}>
            {f.aftermath.map((a, i) => <span className="reqchip" key={i}>{a}<button onClick={() => aftRm(i)}>✕</button></span>)}
            {f.aftermath.length === 0 && <span className="lbl">None</span>}
          </div>
          <select value="" onChange={(e) => { if (e.target.value) aftAdd(e.target.value); }}>
            <option value="">+ add aftermath ability…</option>
            {others.map((a) => <option key={a.id} value={a.name}>{a.name}</option>)}
          </select>
        </div>
        <div className="mact"><button className="dng" onClick={() => onDelete(ability.id)}>Delete</button><button className="pri" onClick={onClose}>Close</button></div>
      </div>
    </div>
  );
}
function AbilitiesPanel({ abilities, onEdit, onAdd }) {
  return (
    <div className="card">
      <h2>Ability cards</h2>
      <div className="lbl" style={{ marginBottom: "8px" }}>Create cards, then assign them to units in the node editor (Abilities field).</div>
      {abilities.length === 0 && <div className="lbl">No abilities yet.</div>}
      {abilities.map((a) => (
        <div className="crow" key={a.id}>
          <span className="ck">{a.name}</span>
          <span><span className="lbl">{a.activation} · {a.type} · {a.castingDuration < 0 ? "passive" : a.castingDuration + "s"}</span> <button className="mini" onClick={() => onEdit(a.id)}>✎</button></span>
        </div>
      ))}
      <button className="mini" onClick={onAdd} style={{ marginTop: "8px" }}>+ Ability</button>
    </div>
  );
}
export default function TechTree() {
  const init = load();
  const [data, setData] = useState(init.buildings);
  const [abilities, setAbilities] = useState(init.abilities);
  const [schema, setSchema] = useState(init.schema);
  const [edit, setEdit] = useState(null);
  const [calc, setCalc] = useState({ buildingId: null, previewKey: "building", qty: 1 });
  const [tab, setTab] = useState("Alanthor");
  const [collapsed, setCollapsed] = useState({});
  const [drag, setDrag] = useState(null);

  const findB = (id) => data.find((b) => b.id === id);
  const nodeUnder = (bId, nId) => findB(bId).nodes.find((n) => n.id === nId);
  const saveNode = (bId, nn) => setData((d) => d.map((b) => (b.id !== bId ? b : { ...b, nodes: b.nodes.map((n) => (n.id === nn.id ? nn : n)) })));
  const deleteNode = (bId, nId) => setData((d) => d.map((b) => (b.id !== bId ? b : { ...b, nodes: b.nodes.filter((n) => n.id !== nId) })));
  const toggleNode = (bId, nId) => setData((d) => d.map((b) => (b.id !== bId ? b : { ...b, nodes: b.nodes.map((n) => (n.id === nId ? { ...n, on: !n.on } : n)) })));
  const toggleAll = (bId, on) => setData((d) => d.map((b) => (b.id !== bId ? b : { ...b, nodes: b.nodes.map((n) => (n.up ? { ...n, on } : n)) })));
  const moveNode = (bId, nId, a, r, culture) => setData((d) => d.map((b) => {
    if (b.id !== bId) return b;
    const src = b.nodes.find((n) => n.id === nId);
    if (!src || (src.a === a && src.r === r)) return b;
    const occ = b.nodes.find((n) => n.id !== nId && n.a === a && n.r === r && (!n.culture || n.culture === culture));
    return { ...b, nodes: b.nodes.map((n) => {
      if (n.id === nId) return { ...n, a, r };
      if (occ && n.id === occ.id) return { ...n, a: src.a, r: src.r };
      return n;
    }) };
  }));
  const addNode = (bId) => {
    const b = findB(bId); const r = b.nodes.reduce((m, n) => Math.max(m, n.r), 0) + 1;
    const node = { id: uid(), a: 0, r, t: "New node", k: "tech", o: "", arw: false, type: "", race: "", size: "", d: [], req: [], stats: [], cost: emptyCost(), up: true, researchTime: 0, culture: "", scope: "global", on: false, effects: [], abilities: [] };
    setData((d) => d.map((x) => (x.id !== bId ? x : { ...x, nodes: [...x.nodes, node] })));
    setEdit({ type: "node", bId, nId: node.id });
  };
  const saveBuilding = (nb) => setData((d) => d.map((b) => (b.id === nb.id ? nb : b)));
  const deleteBuilding = (bId) => { setData((d) => d.filter((b) => b.id !== bId)); setEdit(null); };
  const addBuilding = () => {
    const b = { id: uid(), banner: "New building — description", mil: false, cost: emptyCost(), stats: [["id", "NewBuilding"], ["Building Type", tab === "Other" ? "" : tab], ["HP", "100"]], nodes: [{ id: uid(), a: 0, r: 1, t: "Lv 1", k: "lvl", o: "eco", arw: false, type: "", race: "", size: "", d: [], req: [], stats: [], cost: emptyCost(), up: false, scope: "per", on: false, effects: [] }] };
    setData((d) => [...d, b]); setEdit({ type: "building", bId: b.id });
  };
  const saveAbility = (na) => setAbilities((a) => a.map((x) => x.id === na.id ? na : x));
  const deleteAbility = (id) => { setAbilities((a) => a.filter((x) => x.id !== id)); setEdit(null); };
  const addAbility = () => { const na = { id: uid(), name: "New ability", activation: "Active", type: "self", castingTime: 0, castingDuration: -1, radius: 0, range: 0, effects: [], aftermath: [] }; setAbilities((a) => [...a, na]); setEdit({ type: "ability", abId: na.id }); };
  const exportJSON = () => { const blob = new Blob([JSON.stringify({ schema, buildings: data, abilities }, null, 2)], { type: "application/json" }); const a = document.createElement("a"); a.href = URL.createObjectURL(blob); a.download = "techtree.json"; a.click(); URL.revokeObjectURL(a.href); };
  const importJSON = (e) => { const file = e.target.files[0]; if (!file) return; const rd = new FileReader(); rd.onload = () => { try { const o = JSON.parse(rd.result); const arr = Array.isArray(o) ? o : o.buildings; setData(normalize(arr || [])); if (o.schema) setSchema(normSchema(o.schema)); if (o.abilities) setAbilities(normAbilities(o.abilities)); } catch (err) { alert("Invalid JSON"); } }; rd.readAsText(file); e.target.value = ""; };
  const reset = () => { if (window.confirm("Discard your scratch edits and reload the SO data?")) { setData(normalize(DEFAULT)); setSchema(normSchema(DEFAULT_SCHEMA)); setAbilities(normAbilities(DEFAULT_ABILITIES)); } };
  const calcBId = findB(calc.buildingId) ? calc.buildingId : (data[0] && data[0].id);

  const CULTURE_ORDER = CULTURES;
  const CULTURE_LABEL = { Runaii: "Runai" };
  const typeOf = (b) => bTypeOf(b) || "Other";
  const typeCounts = {}; data.forEach((b) => { const t = typeOf(b); typeCounts[t] = (typeCounts[t] || 0) + 1; });
  const cultures = [...CULTURE_ORDER.filter((t) => typeCounts[t]), ...Object.keys(typeCounts).filter((t) => t !== "Basic" && !CULTURE_ORDER.includes(t)).sort()];
  const activeCulture = cultures.includes(tab) ? tab : (cultures[0] || "");
  const shown = data.filter((b) => typeOf(b) === "Basic" || typeOf(b) === activeCulture);
  const noAges = false;
  const allCollapsed = shown.length > 0 && shown.every((b) => collapsed[b.id]);

  return (
    <div className="ttc">
      <style>{css}</style>
      <div className="bar">
        <h1>Tech Tree (generated from SOs - read-only)</h1>
        <button className="pri" onClick={addBuilding}>+ Building</button>
        <button onClick={exportJSON}>Export JSON</button>
        <button onClick={(e) => e.currentTarget.nextSibling.click()}>Import JSON</button>
        <input type="file" accept="application/json" style={{ display: "none" }} onChange={importJSON} />
        <button onClick={() => { const next = {}; shown.forEach((b) => (next[b.id] = !allCollapsed)); setCollapsed((c) => ({ ...c, ...next })); }}>{allCollapsed ? "⊞ Expand all" : "⊟ Collapse all"}</button>
        <button className="dng" onClick={reset}>Reset to SO data</button>
      </div>
        <div className="gennote">Generated from the game's ScriptableObject assets by <code>python tools/gen_calculator.py</code> (Age 0 + Alanthor). Read-only view: research toggles, edits and imports are local scratch only - never saved, gone on reload. To change the game, edit the SO in Unity and re-run the generator.</div>
      <div className="wrap">
        <div className="tree tt">
          <div className="legend">
            <span><i style={{ background: "#4c6a92" }} />Base level</span>
            <span><i style={{ background: "#2f7d34" }} />Economy</span>
            <span><i style={{ background: "#2d5aa0" }} />Technology</span>
            <span><i style={{ background: "#a13c3c" }} />Military unit</span>
            <span><i style={{ background: "#4a3c18", border: "1px solid #6bbf59" }} />Economy building</span>
            <span><i style={{ background: "#4a3c18", border: "1px solid #d15a5a" }} />Military building</span>
            <span>☑ = researched</span>
            <span style={{ marginLeft: "auto" }}>🌾 supplies · ⛏️ iron · 💎 veilstone · 🔷 veilsteel</span>
          </div>
          <div className="tabs"><span style={{ fontSize: "12px", color: "#8f97a3", alignSelf: "center", marginRight: "4px" }}>Base ({typeCounts.Basic || 0}) always shown · Culture:</span>{cultures.map((t) => <button key={t} className={"tab" + (t === activeCulture ? " on" : "")} onClick={() => setTab(t)}>{(CULTURE_LABEL[t] || t)} · {typeCounts[t]}</button>)}</div>
          {!noAges && <div className="hdr">{AGES.map((a) => <div key={a}>{a}</div>)}</div>}
          <div className="body">
            {!noAges && <React.Fragment><span className="vline" style={{ left: "25%" }} /><span className="vline" style={{ left: "50%" }} /><span className="vline" style={{ left: "75%" }} /></React.Fragment>}
            {shown.map((b) => (
              <React.Fragment key={b.id}>
                <Banner b={b} selected={b.id === calcBId} collapsed={!!collapsed[b.id]} onToggleCollapse={() => setCollapsed((c) => ({ ...c, [b.id]: !c[b.id] }))} onEdit={(bId) => setEdit({ type: "building", bId })} onSelect={(bId) => setCalc({ ...calc, buildingId: bId, previewKey: "building" })} />
                {!collapsed[b.id] && <React.Fragment>
                <div className={"grid" + (noAges ? " noages" : "")}>
                {b.nodes.filter((n) => !n.culture || n.culture === activeCulture).map((n) => <Node key={n.id} node={n} noAges={noAges} dragging={!!drag && drag.nId === n.id} onDragStart={(nId) => setDrag({ bId: b.id, nId })} onDragEnd={() => setDrag(null)} onEdit={(nId) => setEdit({ type: "node", bId: b.id, nId })} onToggle={(nId) => toggleNode(b.id, nId)} />)}
                {drag && drag.bId === b.id && (() => {
                  const vis = b.nodes.filter((n) => !n.culture || n.culture === activeCulture);
                  const dragged = b.nodes.find((n) => n.id === drag.nId);
                  const maxR = vis.reduce((m, n) => Math.max(m, n.r), 0) + 1;
                  const cols = noAges ? [null] : [0, 1, 2, 3];
                  const cells = [];
                  for (let r = 1; r <= maxR; r++) cols.forEach((a) => {
                    if (dragged && dragged.r === r && (a === null || dragged.a === a)) return;
                    cells.push(<div key={a + "-" + r} className="dropcell" title={(a === null ? "" : AGES[a] + " · ") + "row " + r}
                      style={a === null ? { gridRow: r } : { gridColumn: a + 1, gridRow: r }}
                      onDragOver={(e) => { e.preventDefault(); e.dataTransfer.dropEffect = "move"; }}
                      onDragEnter={(e) => e.currentTarget.classList.add("over")}
                      onDragLeave={(e) => e.currentTarget.classList.remove("over")}
                      onDrop={(e) => { e.preventDefault(); moveNode(b.id, drag.nId, a === null ? (dragged ? dragged.a : 0) : a, r, activeCulture); setDrag(null); }} />);
                  });
                  return cells;
                })()}
                </div>
                <button className="addnode" onClick={() => addNode(b.id)}>+ Add node to this building</button>
                </React.Fragment>}
              </React.Fragment>
            ))}
          </div>
          <div className="hint">☑ toggles research · research can target one unit or all units of a type/race/size · ✎ edits everything · drag a card onto a dashed cell to move it to another age/row (drop on an occupied spot to swap) · edits are scratch only (not saved; the game reads the SOs)</div>
        </div>
        <div className="side">
          <Calc data={data} schema={schema} calc={{ ...calc, buildingId: calcBId }} setCalc={setCalc} onToggleAll={toggleAll} />
          <SchemaTable title="Building stats" note="Feeds the effect stat dropdown for building targets." rows={schema.buildingStats} onChange={(rows) => setSchema((s) => ({ ...s, buildingStats: rows }))} />
          <SchemaTable title="Unit stats" note="Feeds the effect stat dropdown for unit / type / race / size targets." rows={schema.unitStats} onChange={(rows) => setSchema((s) => ({ ...s, unitStats: rows }))} />
          <AbilitiesPanel abilities={abilities} onEdit={(id) => setEdit({ type: "ability", abId: id })} onAdd={addAbility} />
        </div>
      </div>
      {edit && edit.type === "node" && <NodeEditor node={nodeUnder(edit.bId, edit.nId)} building={findB(edit.bId)} schema={schema} data={data} abilities={abilities} onSave={(nn) => saveNode(edit.bId, nn)} onDelete={(nId) => { deleteNode(edit.bId, nId); setEdit(null); }} onClose={() => setEdit(null)} />}
      {edit && edit.type === "building" && <BuildingEditor b={findB(edit.bId)} onSave={(nb) => saveBuilding(nb)} onDelete={deleteBuilding} onClose={() => setEdit(null)} />}
      {edit && edit.type === "ability" && <AbilityEditor ability={abilities.find((a) => a.id === edit.abId)} all={abilities} onSave={saveAbility} onDelete={deleteAbility} onClose={() => setEdit(null)} />}
    </div>
  );
}

const css = `
.ttc{--panel:#0d0e12;--ink:#e9ecf5;--muted:#8f97a3;--line:#262a31;color:var(--ink);font-family:ui-sans-serif,system-ui,"Segoe UI",Roboto,sans-serif}
.ttc *{box-sizing:border-box}
.ttc .bar{display:flex;flex-wrap:wrap;gap:8px;align-items:center;margin-bottom:14px}
.ttc .bar h1{font-size:18px;font-weight:500;margin:0 auto 0 0}
.ttc button{font:inherit;color:var(--ink);background:#20232c;border:1px solid #333846;border-radius:7px;padding:6px 11px;cursor:pointer}
.ttc button:hover{background:#2a2e3a}
.ttc button.pri{background:#2d5aa0;border-color:#3f6fb8}
.ttc button.dng{background:#7a2b2b;border-color:#9e3a3a}
.ttc button.mini{padding:2px 7px;font-size:12px;border-radius:6px}
.ttc .wrap{display:flex;gap:16px;align-items:flex-start}
.ttc .tree{flex:1;min-width:0}
.ttc .side{width:322px;flex-shrink:0}
.ttc .tt{background:var(--panel);border-radius:12px;padding:14px}
.ttc .legend{display:flex;flex-wrap:wrap;gap:8px 14px;font-size:11.5px;color:#c7ccd6;margin-bottom:12px;align-items:center}
.ttc .legend i{display:inline-block;width:12px;height:12px;border-radius:3px;margin-right:5px;vertical-align:-1px}
.ttc .tabs{display:flex;flex-wrap:wrap;gap:6px;margin-bottom:12px}
.ttc .tab{font:inherit;font-size:12.5px;padding:5px 12px;border-radius:7px;background:#20232c;border:1px solid #333846;color:#c7ccd6;cursor:pointer}
.ttc .tab:hover{background:#2a2e3a}
.ttc .tab.on{background:#2d5aa0;border-color:#3f6fb8;color:#fff}
.ttc .grid.noages{row-gap:16px}
.ttc .hdr{display:grid;grid-template-columns:repeat(4,1fr);margin-bottom:6px}
.ttc .hdr div{color:#c7ccd6;text-align:center;font-size:13px;padding:8px 0;border:1px solid var(--line);border-left:none}
.ttc .hdr div:first-child{border-left:1px solid var(--line)}
.ttc .body{position:relative}
.ttc .vline{position:absolute;top:0;bottom:0;width:1px;background:#1c1f26;z-index:0}
.ttc .bwrap{position:relative;z-index:1}
.ttc .banner{display:flex;align-items:center;gap:8px;background:#4a3c18;border:2px solid #6bbf59;color:#f0ecd8;font-size:13px;padding:6px 10px;border-radius:5px;margin:14px 0 6px}
.ttc .banner.mil{border-color:#d15a5a}
.ttc .banner.sel{outline:2px solid #e2b53f}
.ttc .banner .btxt{flex:1;text-align:center;cursor:pointer}
.ttc .bcost{display:flex;flex-wrap:wrap;gap:8px;justify-content:center;margin-bottom:6px}
.ttc .stats{max-height:0;opacity:0;overflow:hidden;background:#05060d;border:0 solid #34517d;border-radius:5px;display:grid;grid-template-columns:repeat(auto-fit,minmax(200px,1fr));gap:0 18px;transition:max-height .2s,opacity .2s,padding .2s;margin-bottom:6px}
.ttc .bwrap.open .stats{max-height:760px;opacity:1;padding:8px 12px;border-width:1px}
.ttc .st{display:flex;justify-content:space-between;gap:10px;font-size:11.5px;padding:3px 0;border-bottom:1px solid #161822}
.ttc .st .k{color:var(--muted)}
.ttc .st .v{color:var(--ink);text-align:right;word-break:break-word}
.ttc .grid{position:relative;z-index:1;display:grid;grid-template-columns:repeat(4,1fr);column-gap:0;row-gap:14px;align-items:start;padding-bottom:6px}
.ttc .node{position:relative;align-self:start;margin:0 15px}
.ttc .node.dragging{opacity:.3}
.ttc .node .ttl{cursor:grab}
.ttc .dropcell{position:relative;z-index:6;align-self:stretch;min-height:40px;margin:0 15px;border:1px dashed #3a4150;border-radius:6px;opacity:.45}
.ttc .dropcell.over{background:rgba(45,90,160,.4);border-color:#6fa3e8;opacity:1}
.ttc .node.off{opacity:.5}
.ttc .chk{position:absolute;top:-7px;left:-7px;z-index:4;width:15px;height:15px;accent-color:#6bbf59;cursor:pointer}
.ttc .edit{position:absolute;top:-8px;right:-8px;z-index:4;width:20px;height:20px;line-height:1;padding:0;border-radius:50%;font-size:11px;background:#20232c;border:1px solid #3a4150;opacity:0;transition:opacity .12s}
.ttc .node:hover .edit{opacity:1}
.ttc .ttl{border-radius:5px 5px 0 0;text-align:center;color:#fff;font-size:12px;font-weight:500;padding:6px;border:1px solid rgba(255,255,255,.22);border-bottom:none;cursor:pointer}
.ttc .node.on .ttl{box-shadow:0 0 0 2px #6bbf59}
.ttc .k-lvl .ttl{background:#4c6a92}.ttc .k-eco .ttl{background:#2f7d34}.ttc .k-tech .ttl{background:#2d5aa0}.ttc .k-mil .ttl{background:#a13c3c}
.ttc .o-mil .ttl{border:2px solid #d15a5a;border-bottom:none}.ttc .o-eco .ttl{border:2px solid #6bbf59;border-bottom:none}
.ttc .cost{display:flex;flex-wrap:wrap;gap:6px;justify-content:center;background:#0a0c12;border:1px solid rgba(255,255,255,.14);border-top:none;border-radius:0 0 5px 5px;padding:4px 5px;font-size:11px}
.ttc .chip{white-space:nowrap}.ttc .chip.zero{opacity:.3}
.ttc .det{max-height:0;opacity:0;overflow:hidden;background:#05060d;border:0 solid #34517d;border-radius:5px;color:var(--ink);font-size:11.5px;line-height:1.4;text-align:center;transition:max-height .18s,opacity .18s,padding .18s}
.ttc .node:hover .det,.ttc .node.open .det{max-height:660px;opacity:1;padding:7px 8px;border-width:1px;margin-top:5px}
.ttc .det .st .k{color:var(--muted);text-align:left;white-space:normal}
.ttc .det .req{color:#f0c674;margin-top:4px}.ttc .det .eff{color:#7fd08a;margin-top:4px;font-size:11px}.ttc .det .cls{color:#c9a0e0;margin-top:4px;font-size:11px}
.ttc .arw{position:absolute;right:-19px;top:8px;color:#9aa0aa;font-size:18px;z-index:3}
.ttc .addnode{margin:2px 15px 0;font-size:12px;color:var(--muted);background:transparent;border:1px dashed #3a4150}
.ttc .hint{color:var(--muted);font-size:11.5px;text-align:center;margin-top:14px}
.ttc .card{background:var(--panel);border-radius:12px;padding:14px;margin-bottom:12px}
.ttc .card h2{margin:0 0 10px;font-size:15px;font-weight:500}
.ttc .card h3{margin:12px 0 6px;font-size:12px;font-weight:500;color:var(--muted);text-transform:uppercase;letter-spacing:.4px}
.ttc .card>select,.ttc .card>input{width:100%;font:inherit;color:var(--ink);background:#0e1015;border:1px solid #2c313c;border-radius:7px;padding:6px 8px;margin-bottom:8px}
.ttc .crow{display:flex;justify-content:space-between;gap:8px;font-size:12px;padding:3px 0;border-bottom:1px solid #171922}
.ttc .crow .ck{color:var(--muted)}.ttc .crow s{color:#c97b7b}
.ttc .lbl{font-size:11px;color:var(--muted)}
.ttc .costline{display:flex;flex-wrap:wrap;gap:10px;font-size:13px;margin:4px 0}
.ttc .costbox{background:#12141b;border:1px solid #262a31;border-radius:8px;padding:8px 10px;margin-bottom:8px}
.ttc .costbox .lbl{margin-bottom:3px}.ttc .costbox.total{border-color:#3f6fb8}
.ttc .qrow{display:flex;gap:8px;align-items:center;margin-bottom:8px}
.ttc .qrow label{font-size:12px;color:var(--muted);white-space:nowrap}.ttc .qrow input{width:70px;margin:0;font:inherit;color:var(--ink);background:#0e1015;border:1px solid #2c313c;border-radius:7px;padding:6px 8px}
.ttc .schemascroll{max-height:250px;overflow:auto;margin-bottom:6px;padding-right:2px}
.ttc .srow{display:flex;gap:6px;margin-bottom:5px}
.ttc .srow input{flex:1;min-width:0;font:inherit;color:var(--ink);background:#0e1015;border:1px solid #2c313c;border-radius:6px;padding:5px 7px;font-size:12px}
.ttc .srow .sty{flex:none;width:104px}
.ttc .overlay{position:fixed;inset:0;background:rgba(0,0,0,.55);display:flex;align-items:flex-start;justify-content:center;padding:32px 16px;overflow:auto;z-index:50}
.ttc .modal{background:#15171d;border:1px solid #2c313c;border-radius:12px;width:100%;max-width:520px;padding:18px}
.ttc .modal h2{margin:0 0 12px;font-size:16px;font-weight:500}
.ttc .fld{margin-bottom:11px}.ttc .fld label{display:block;font-size:12px;color:var(--muted);margin-bottom:4px}
.ttc .modal input,.ttc .modal select,.ttc .modal textarea{width:100%;font:inherit;color:var(--ink);background:#0e1015;border:1px solid #2c313c;border-radius:7px;padding:7px 9px}
.ttc .modal textarea{min-height:52px;resize:vertical}
.ttc .row{display:flex;gap:8px}.ttc .row>*{flex:1}
.ttc .costgrid{display:grid;grid-template-columns:repeat(2,1fr);gap:8px}.ttc .costgrid label{font-size:12px;color:var(--muted)}
.ttc .reqchip{display:inline-flex;align-items:center;gap:3px;background:#20232c;border:1px solid #333846;border-radius:20px;padding:2px 4px 2px 9px;font-size:12px;margin:0 5px 5px 0}
.ttc .reqchip button{padding:0 4px;font-size:11px;border-radius:50%;border:none;background:transparent}
.ttc .statrow,.ttc .effrow{display:flex;gap:6px;margin-bottom:6px;align-items:center}
.ttc .statrow input{flex:1}
.ttc .effrow select,.ttc .effrow input{margin:0;min-width:0}
.ttc .effrow .e-t{flex:2}.ttc .effrow .e-s{flex:3}.ttc .effrow .e-o{flex:2}.ttc .effrow .e-v{width:56px;flex:none}
.ttc .gennote{font-size:12.5px;color:#e8c872;background:#2a2516;border:1px solid #5a4a20;border-radius:8px;padding:8px 11px;margin-bottom:12px}
.ttc .mact{display:flex;gap:8px;justify-content:space-between;margin-top:16px}
`;
