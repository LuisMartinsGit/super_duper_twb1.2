// SkillPanelProbe.cs
// Editor probe for the units' automatic-skill buttons (2026-11-29,
// ActionsPanelPrefabBinder.Skills.cs). Run in play mode after
// "Panel Audit: Launch (human Blue, Age 1 Alanthor vs 1 AI)":
//   Setup        - researches every skill for the local faction, spawns a
//                  mixed Alanthor squad beside its capital and selects it;
//   Enemy        - drops a hostile squad in front of it, so the skills fire;
//   Right-Click  - sends a real right-click to the Nth skill cell;
//   Select ...   - narrows the selection to one line;
//   Log          - prints what each selected unit's skills are doing.

using System.Collections.Generic;
using TheWaningBorder.Abilities;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TheWaningBorder.EditorTools
{
    public static class SkillPanelProbe
    {
        static readonly List<Entity> _squad = new();
        static float3 _at, _dir;

        static readonly string[] Roster =
        {
            "Alanthor_Spearman", "Alanthor_Swordsman", "Alanthor_Archer", "Alanthor_Crossbowman",
            "Alanthor_Longbowman", "Alanthor_Outrider", "Alanthor_Cataphract", "Alanthor_BatteringRam",
            "Alanthor_Catapult", "Alanthor_Trebuchet",
        };

        [MenuItem("Waning Border/Debug/Skill Panel: Select Type 01")] public static void T1() => SelectType(0);
        [MenuItem("Waning Border/Debug/Skill Panel: Select Type 02")] public static void T2() => SelectType(1);
        [MenuItem("Waning Border/Debug/Skill Panel: Select Type 03")] public static void T3() => SelectType(2);
        [MenuItem("Waning Border/Debug/Skill Panel: Select Type 04")] public static void T4() => SelectType(3);
        [MenuItem("Waning Border/Debug/Skill Panel: Select Type 05")] public static void T5() => SelectType(4);
        [MenuItem("Waning Border/Debug/Skill Panel: Select Type 06")] public static void T6() => SelectType(5);
        [MenuItem("Waning Border/Debug/Skill Panel: Select Type 07")] public static void T7() => SelectType(6);
        [MenuItem("Waning Border/Debug/Skill Panel: Select Type 08")] public static void T8() => SelectType(7);
        [MenuItem("Waning Border/Debug/Skill Panel: Select Type 09")] public static void T9() => SelectType(8);
        [MenuItem("Waning Border/Debug/Skill Panel: Select Type 10")] public static void T10() => SelectType(9);

        [MenuItem("Waning Border/Debug/Skill Panel: Highlight Type 01")] public static void H1() => Highlight(0);
        [MenuItem("Waning Border/Debug/Skill Panel: Highlight Type 02")] public static void H2() => Highlight(1);
        [MenuItem("Waning Border/Debug/Skill Panel: Highlight Type 03")] public static void H3() => Highlight(2);
        [MenuItem("Waning Border/Debug/Skill Panel: Highlight Type 04")] public static void H4() => Highlight(3);
        [MenuItem("Waning Border/Debug/Skill Panel: Highlight Type 05")] public static void H5() => Highlight(4);
        [MenuItem("Waning Border/Debug/Skill Panel: Highlight Type 06")] public static void H6() => Highlight(5);
        [MenuItem("Waning Border/Debug/Skill Panel: Highlight Type 07")] public static void H7() => Highlight(6);
        [MenuItem("Waning Border/Debug/Skill Panel: Highlight Type 08")] public static void H8() => Highlight(7);
        [MenuItem("Waning Border/Debug/Skill Panel: Highlight Type 09")] public static void H9() => Highlight(8);
        [MenuItem("Waning Border/Debug/Skill Panel: Highlight Type 10")] public static void H10() => Highlight(9);
        [MenuItem("Waning Border/Debug/Skill Panel: Highlight None")] public static void H0() => Highlight(-1);

        // What a click on that type's roster portrait does.
        static void Highlight(int i)
        {
            if (!World(out var em)) return;
            string name = null;
            if (i >= 0)
                foreach (var e in _squad)
                    if (em.Exists(e) && em.GetComponentData<UnitTypeId>(e).Value.ToString() == Roster[i])
                    { name = TheWaningBorder.UI.Data.EntityInfoExtractor.GetSelectionDisplayName(e, em); break; }
            TheWaningBorder.UI.Ingame.UnitRosterFocus.FocusedName = name;
            Debug.Log("[SkillProbe] highlight " + (name ?? "none"));
        }

        static void SelectType(int i)
        {
            if (!World(out var em)) return;
            string id = Roster[i];
            SelectWhere(em, x => x == id);
        }

        static readonly string[] Techs =
        {
            "Charge", "ShieldWall", "Parry", "RecklessAttack", "DeployStakes", "ChoreographedVolleys", "DoubleShot", "ArrowShower", "ChargedShot", "Pavise",
            "CavalryCharge", "WarHorn", "FullGallop", "RangingShot", "SiegeScreens",
        };

        static bool World(out EntityManager em)
        {
            em = default;
            if (!EditorApplication.isPlaying) { Debug.LogWarning("[SkillProbe] enter play mode first"); return false; }
            var w = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (w == null || !w.IsCreated) return false;
            em = w.EntityManager;
            return true;
        }

        static bool Capital(EntityManager em, bool own, out float3 pos, out Faction faction)
        {
            pos = default; faction = default;
            var q = em.CreateEntityQuery(ComponentType.ReadOnly<HallTag>(), ComponentType.ReadOnly<FactionTag>(),
                ComponentType.ReadOnly<LocalTransform>());
            using var ents = q.ToEntityArray(Allocator.Temp);
            bool found = false;
            for (int i = 0; i < ents.Length && !found; i++)
            {
                var f = em.GetComponentData<FactionTag>(ents[i]).Value;
                if ((f == GameSettings.LocalPlayerFaction) != own) continue;
                pos = em.GetComponentData<LocalTransform>(ents[i]).Position;
                faction = f;
                found = true;
            }
            q.Dispose();
            return found;
        }

        [MenuItem("Waning Border/Debug/Skill Panel: Setup (research, squad, select)")]
        public static void Setup()
        {
            if (!World(out var em)) return;
            var faction = GameSettings.LocalPlayerFaction;
            if (!Capital(em, true, out var cap, out _)) { Debug.LogWarning("[SkillProbe] no capital"); return; }
            // Toward the middle of the map, clear of the capital.
            _dir = math.normalizesafe(new float3(-cap.x, 0f, -cap.z), new float3(1f, 0f, 0f));
            _at = cap + _dir * 38f;

            _squad.Clear();
            for (int i = 0; i < Roster.Length; i++) Spawn(em, Roster[i], 3, i, faction);

            // After the units exist, so the research event stamps them as a
            // finished research does in a match.
            var research = TheWaningBorder.Economy.FactionResearchState.Instance;
            foreach (var t in Techs) research?.CompleteResearch(faction, t);

            SelectWhere(em, _ => true);
            Debug.Log($"[SkillProbe] squad of {_squad.Count} at {_at}");
        }

        static void Spawn(EntityManager em, string id, int n, int row, Faction faction)
        {
            for (int i = 0; i < n; i++)
            {
                var side = new float3(-_dir.z, 0f, _dir.x);
                var p = _at + side * (-4f + 4f * i) - _dir * (3.5f * row);
                p = TheWaningBorder.World.Terrain.TerrainUtility.SnapToTerrain(p);
                var e = TheWaningBorder.Entities.UnitFactory.Create(em, id, p, faction);
                if (e == Entity.Null) { Debug.LogWarning("[SkillProbe] could not spawn " + id); continue; }
                TheWaningBorder.Abilities.AlanthorActiveHelper.ApplySpawnPassives(em, e, faction, id);
                if (faction == GameSettings.LocalPlayerFaction) _squad.Add(e);
            }
        }

        [MenuItem("Waning Border/Debug/Skill Panel: Enemy Squad In Front")]
        public static void Enemy()
        {
            if (!World(out var em)) return;
            if (!Capital(em, false, out _, out var hostile)) { Debug.LogWarning("[SkillProbe] no hostile capital"); return; }
            for (int i = 0; i < 10; i++)
            {
                var side = new float3(-_dir.z, 0f, _dir.x);
                var p = _at + side * (-10f + 2.2f * i) + _dir * 30f;
                p = TheWaningBorder.World.Terrain.TerrainUtility.SnapToTerrain(p);
                TheWaningBorder.Entities.UnitFactory.Create(em, "Alanthor_Spearman", p, hostile);
            }
            Debug.Log($"[SkillProbe] 10 hostile ({hostile}) spearmen dropped");
        }

        /// <summary>Every squad unit steps two metres forward and stops, so the
        /// stand-still skills (Shield Wall, Pavise, Siege Screens, Deploy
        /// Stakes) come up again - for looking at their effects.</summary>
        [MenuItem("Waning Border/Debug/Skill Panel: Nudge Squad")]
        public static void Nudge()
        {
            if (!World(out var em)) return;
            foreach (var e in _squad)
            {
                if (!em.Exists(e)) continue;
                var p = em.GetComponentData<LocalTransform>(e).Position + _dir * 2f;
                TheWaningBorder.Core.Commands.CommandRouter.IssueMove(em, e, p,
                    TheWaningBorder.Core.Commands.CommandSource.LocalPlayer);
            }
        }

        /// <summary>Ten hostile spearmen close in front, walking onto the squad.</summary>
        [MenuItem("Waning Border/Debug/Skill Panel: Enemy Attack")]
        public static void EnemyAttack()
        {
            if (!World(out var em)) return;
            if (!Capital(em, false, out _, out var hostile)) return;
            float3 sum = default; int n = 0;
            foreach (var e in _squad)
                if (em.Exists(e)) { sum += em.GetComponentData<LocalTransform>(e).Position; n++; }
            if (n == 0) return;
            float3 mid = sum / n;
            var side = new float3(-_dir.z, 0f, _dir.x);
            for (int i = 0; i < 10; i++)
            {
                var p = mid + side * (-9f + 2f * i) + _dir * 16f;
                p = TheWaningBorder.World.Terrain.TerrainUtility.SnapToTerrain(p);
                var e = TheWaningBorder.Entities.UnitFactory.Create(em, i % 2 == 0 ? "Alanthor_Spearman" : "Alanthor_Swordsman", p, hostile);
                if (e == Entity.Null) continue;
                TheWaningBorder.Core.Commands.CommandRouter.IssueMove(em, e, mid,
                    TheWaningBorder.Core.Commands.CommandSource.AI);
            }
            TheWaningBorder.CameraRig.CameraController.FocusOn(mid, instant: true);
        }

        /// <summary>One of each skill effect in open ground beside the squad.</summary>
        [MenuItem("Waning Border/Debug/Skill Panel: Vfx Demo")]
        public static void VfxDemo()
        {
            if (!World(out var em)) return;
            var at = TheWaningBorder.World.Terrain.TerrainUtility.SnapToTerrain(_at + _dir * 10f);
            TheWaningBorder.Rendering.UnitSkillVfx.DebugDemoAt = at;
            TheWaningBorder.CameraRig.CameraController.FocusOn(at, instant: true);
        }

        static double _shotAt;
        static Vector3 _shotPoint;
        static int _shotLeft;

        /// <summary>Plays one of each skill effect in open ground and saves
        /// pictures of it from a camera of its own (Temp/agent-bridge/
        /// skillvfx_N.png), so the look can be judged without the game camera.</summary>
        [MenuItem("Waning Border/Debug/Skill Panel: Vfx Shot")]
        public static void VfxShot()
        {
            if (!World(out var em)) return;
            _shotPoint = TheWaningBorder.World.Terrain.TerrainUtility.SnapToTerrain(_at - _dir * 4f + new float3(-_dir.z, 0f, _dir.x) * 16f);
            TheWaningBorder.Rendering.UnitSkillVfx.DebugDemoAt = _shotPoint;
            _shotAt = EditorApplication.timeSinceStartup + 1.3;
            _shotLeft = 2;
            EditorApplication.update -= ShotTick;
            EditorApplication.update += ShotTick;
        }

        static void ShotTick()
        {
            if (EditorApplication.timeSinceStartup < _shotAt) return;
            if (!EditorApplication.isPlaying || _shotLeft <= 0) { EditorApplication.update -= ShotTick; return; }
            int index = 3 - _shotLeft;
            _shotLeft--;
            _shotAt = EditorApplication.timeSinceStartup + 1.5;

            var go = new GameObject("SkillVfxShotCam");
            var cam = go.AddComponent<Camera>();
            var main = Camera.main;
            if (main != null) cam.CopyFrom(main);
            cam.transform.position = _shotPoint + new Vector3(0f, 13f, -11f);
            cam.transform.LookAt(_shotPoint + new Vector3(1f, 0f, 0f));
            cam.fieldOfView = 40f;
            var rt = new RenderTexture(1600, 900, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            System.IO.Directory.CreateDirectory("Temp/agent-bridge");
            System.IO.File.WriteAllBytes("Temp/agent-bridge/skillvfx_" + index + ".png", tex.EncodeToPNG());
            cam.targetTexture = null;
            Object.Destroy(go);
            Object.Destroy(rt);
            Object.Destroy(tex);
            Debug.Log("[SkillVfx] shot " + index + " saved");
        }

        // The follow camera (CameraController.Following): held on the
        // selection, no edge scroll - what the screenshots are taken with.
        [MenuItem("Waning Border/Debug/Camera: Follow Selection On")]
        public static void FollowOn() { if (EditorApplication.isPlaying) TheWaningBorder.CameraRig.CameraController.SetFollow(true); }
        [MenuItem("Waning Border/Debug/Camera: Follow Selection Off")]
        public static void FollowOff() { if (EditorApplication.isPlaying) TheWaningBorder.CameraRig.CameraController.SetFollow(false); }

        /// <summary>The selection shortcuts and the tenth control group, through
        /// the same calls the keys make; the counts go to the log.</summary>
        [MenuItem("Waning Border/Debug/Selection: Shortcut Self-Test")]
        public static void SelectionSelfTest()
        {
            if (!World(out var em)) return;
            var sb = new System.Text.StringBuilder("[SelTest] ");
            TheWaningBorder.Input.SelectionSystem.SelectAllMilitary();
            var sel = TheWaningBorder.Input.SelectionSystem.CurrentSelection;
            int workers = 0, lith = 0;
            foreach (var e in sel)
            {
                if (em.HasComponent<WorkerTag>(e)) workers++;
                if (em.GetComponentData<UnitTypeId>(e).Value.ToString().Contains("Litharch")) lith++;
            }
            sb.Append("all military: ").Append(sel.Count).Append(" (workers ").Append(workers).Append(", litharchs ").Append(lith).Append(") | ");
            TheWaningBorder.Input.ControlGroupSystem.AssignGroup(9);
            TheWaningBorder.Input.SelectionSystem.SelectNearestLitharch();
            sb.Append("nearest litharch: ").Append(sel.Count).Append(sel.Count > 0 ? " " + em.GetComponentData<UnitTypeId>(sel[0]).Value : "").Append(" | ");
            TheWaningBorder.Input.ControlGroupSystem.HandleRecallOrCenter(9);
            sb.Append("group 10 recalled: ").Append(sel.Count).Append(" | key of group 10: ")
              .Append(TheWaningBorder.Input.KeyBindings.ControlGroupKey(
                  TheWaningBorder.Core.Settings.ComponentConfig.Require<TheWaningBorder.Input.HotkeyInputConfig>(), 9));
            Debug.Log(sb.ToString());
        }

        /// <summary>Main menu: open Settings on its Key Bindings page.</summary>
        [MenuItem("Waning Border/Debug/Settings: Show Key Bindings Page")]
        public static void ShowKeyBindingsPage()
        {
            if (!EditorApplication.isPlaying) return;
            var tab = Object.FindFirstObjectByType<TheWaningBorder.UI.Menus.KeyBindingsTab>(FindObjectsInactive.Include);
            if (tab == null)
            {
                // The Settings screen is a scene of its own: load it, then run this again.
                UnityEngine.SceneManagement.SceneManager.LoadScene("SettingsMenu");
                Debug.Log("[SelTest] loading the Settings scene - run again");
                return;
            }
            for (var t = tab.transform; t != null; t = t.parent) t.gameObject.SetActive(true);
            typeof(TheWaningBorder.UI.Menus.KeyBindingsTab)
                .GetMethod("Show", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(tab, new object[] { true });
            Debug.Log("[SelTest] key bindings page shown");
        }

        [MenuItem("Waning Border/Debug/Skill Panel: Vfx Stats")]
        public static void VfxStats()
        {
            var root = GameObject.Find("UnitSkillVfx");
            if (root == null) { Debug.Log("[SkillVfx] no root object"); return; }
            var sb = new System.Text.StringBuilder("[SkillVfx] demo point " + _at + " dir " + _dir + " | ");
            foreach (var ps in root.GetComponentsInChildren<ParticleSystem>())
            {
                var arr = new ParticleSystem.Particle[8];
                int n = ps.GetParticles(arr);
                var r = ps.GetComponent<ParticleSystemRenderer>();
                sb.Append(ps.name).Append(": count ").Append(ps.particleCount).Append(" playing ").Append(ps.isPlaying)
                  .Append(" shader ").Append(r.sharedMaterial != null ? r.sharedMaterial.shader.name : "none")
                  .Append(" queue ").Append(r.sharedMaterial != null ? r.sharedMaterial.renderQueue : 0);
                if (n > 0) sb.Append(" first at ").Append(arr[0].position).Append(" size ").Append(arr[0].GetCurrentSize(ps))
                             .Append(" color ").Append(arr[0].GetCurrentColor(ps)).Append(" life ").Append(arr[0].remainingLifetime);
                sb.Append(" | ");
            }
            Debug.Log(sb.ToString());
        }

        [MenuItem("Waning Border/Debug/Skill Panel: Select All")]
        public static void SelectAll() { if (World(out var em)) SelectWhere(em, _ => true); }

        [MenuItem("Waning Border/Debug/Skill Panel: Select Swordsmen")]
        public static void SelectSwordsmen() { if (World(out var em)) SelectWhere(em, id => id.Contains("Swordsman")); }

        [MenuItem("Waning Border/Debug/Skill Panel: Select Archers")]
        public static void SelectArchers() { if (World(out var em)) SelectWhere(em, id => id.Contains("Archer")); }

        [MenuItem("Waning Border/Debug/Skill Panel: Select Cavalry")]
        public static void SelectCavalry() { if (World(out var em)) SelectWhere(em, id => id.Contains("Outrider")); }

        static void SelectWhere(EntityManager em, System.Func<string, bool> keep)
        {
            TheWaningBorder.Input.SelectionSystem.ClearSelection();
            float3 sum = default; int n = 0;
            foreach (var e in _squad)
            {
                if (!em.Exists(e) || !em.HasComponent<UnitTypeId>(e)) continue;
                if (!keep(em.GetComponentData<UnitTypeId>(e).Value.ToString())) continue;
                TheWaningBorder.Input.SelectionSystem.AddToSelection(e);
                sum += em.GetComponentData<LocalTransform>(e).Position; n++;
            }
            if (n > 0) TheWaningBorder.CameraRig.CameraController.FocusOn(sum / n, instant: true);
            Debug.Log($"[SkillProbe] selected {n}");
        }

        // A real right-click on the Nth skill cell (cells in hierarchy order).
        [MenuItem("Waning Border/Debug/Skill Panel: Right-Click Skill 1")] public static void Right1() => RightClick(0);
        [MenuItem("Waning Border/Debug/Skill Panel: Right-Click Skill 2")] public static void Right2() => RightClick(1);
        [MenuItem("Waning Border/Debug/Skill Panel: Right-Click Skill 3")] public static void Right3() => RightClick(2);
        [MenuItem("Waning Border/Debug/Skill Panel: Right-Click Skill 4")] public static void Right4() => RightClick(3);
        [MenuItem("Waning Border/Debug/Skill Panel: Right-Click Skill 5")] public static void Right5() => RightClick(4);
        [MenuItem("Waning Border/Debug/Skill Panel: Left-Click Skill 1")] public static void Left1() => Click(0, PointerEventData.InputButton.Left);
        [MenuItem("Waning Border/Debug/Skill Panel: Left-Click Skill 2")] public static void Left2() => Click(1, PointerEventData.InputButton.Left);

        static void RightClick(int n) => Click(n, PointerEventData.InputButton.Right);

        static void Click(int n, PointerEventData.InputButton button)
        {
            if (!EditorApplication.isPlaying) return;
            var cells = new List<MonoBehaviour>();
            foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if (mb.GetType().Name != "ActionSlotRightClick" || !mb.gameObject.activeInHierarchy) continue;
                // Only cells showing a skill: their frame's tag is active.
                var cell = mb.transform;
                while (cell != null && cell.Find("autoTag") == null) cell = cell.parent;
                if (cell == null || !cell.Find("autoTag").gameObject.activeSelf) continue;
                cells.Add(mb);
            }
            cells.Sort((a, b) => Order(a.transform).CompareTo(Order(b.transform)));
            if (n >= cells.Count) { Debug.LogWarning($"[SkillProbe] only {cells.Count} skill cells"); return; }
            var ped = new PointerEventData(EventSystem.current) { button = button };
            ExecuteEvents.Execute(cells[n].gameObject, ped, ExecuteEvents.pointerClickHandler);
            Debug.Log($"[SkillProbe] {button} click on skill cell {n + 1} of {cells.Count} ({cells[n].transform.parent?.name})");
        }

        static int Order(Transform t)
        {
            while (t.parent != null && t.parent.name != "SkillCells") t = t.parent;
            return t.GetSiblingIndex();
        }

        [MenuItem("Waning Border/Debug/Skill Panel: Log Skills")]
        public static void Log()
        {
            if (!World(out var em)) return;
            var sb = new System.Text.StringBuilder("[SkillProbe] skills\n");
            var list = new List<UnitSkillInfo>();
            foreach (var e in _squad)
            {
                if (!em.Exists(e)) continue;
                list.Clear();
                UnitSkills.Collect(em, e, list);
                sb.Append(em.GetComponentData<UnitTypeId>(e).Value.ToString()).Append(' ').Append(e.Index).Append(':');
                foreach (var s in list)
                    sb.Append("  ").Append(s.Id).Append(s.On ? "[on " : "[OFF ").Append(s.Phase)
                      .Append(s.Total > 0f ? $" {s.Remaining:F1}/{s.Total:F0}" : "").Append(']');
                sb.Append('\n');
            }
            Debug.Log(sb.ToString());
        }
    }
}
