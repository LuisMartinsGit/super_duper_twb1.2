// GameSounds.cs
// Every sound effect of the game (docs/Design/Sound_Effects.md): the interface,
// selection and order confirmations, notifications, and the sounds placed in the
// world (weapons, projectiles, spells, building work, hooves, a village).
//
// Presentation only: callers say WHAT happened (a Sfx), this picks the clip and
// decides whether it is heard. Nothing here is read back by the simulation.
// The other half, GameSounds.Scene.cs, listens to the simulation's sound queue
// and to what the camera is over. Clips and tunables are on GameSounds.asset,
// beside this file.

using System;
using TheWaningBorder.Abilities;
using TheWaningBorder.Core.Replay;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.World.FogOfWar;
using Unity.Mathematics;
using UnityEngine;

namespace TheWaningBorder.Audio
{
    /// <summary>The sounds of the game. Each is a cue on GameSounds.asset, by name.</summary>
    public enum Sfx : byte
    {
        // Interface
        UiClick, UiOpen, UiConfirm, UiCancel, UiRefused, Notice, Message,
        // Selection
        SelectInfantry, SelectArcher, SelectCavalry, SelectWorker, SelectCaster, SelectGroup,
        // Orders
        OrderMove, OrderMoveCavalry, OrderAttack, OrderAttackCavalry, OrderHold, OrderPatrol,
        OrderRally, OrderStop, OrderBuild,
        // Things finishing
        ConstructionComplete, UnitReady, ResearchComplete, ResourceDepleted, TerritoryLost, Trade,
        // Weapons
        MeleeHit, ChargeHit, ArrowHit, BoltHit, ArrowShot, BoltShot, StoneShot, StoneImpact,
        CrystalShot, BuildingDestroyed,
        // Abilities
        SpellHeal, SpellShield, SpellBless, SpellCurse, SpellRune, CavalryCharge,
        // The scene under the camera
        BuildWork, Village, Wild, Hooves, CavalryBody, Footsteps,
        // Alarms and territory
        TerritoryGained, UnderAttackBase, UnderAttackTroops,
        // The Litharchs' wards (WardPulseVfx): every pulse, one that is raised, a bounty paid, a Cleanse Pulse, and the
        // curse where the Cleansing Ward's wave or a Cleanse Pulse breaks it
        WardCleanse, WardHeal, WardLook, WardBounty, WardRepair,
        WardCleanseRaised, WardHealRaised, WardLookRaised, WardBountyRaised, WardRepairRaised,
        WardPaid, CleanseBurst, WardPushesCurse,
        // The wards of Feraldis' sects, and a Grudge Ward that has answered a kill
        WardDrum, WardEmber, WardRust, WardGrudge,
        WardDrumRaised, WardEmberRaised, WardRustRaised, WardGrudgeRaised, WardAnswers,
        // The curse's creatures (CurseCreatures): one breaks out of the ground, cuts, falls to pieces; a dart, the shot of
        // a linked group and its leaps; the Godsplinter gathers, lobs, the ball lands; its horn and then its weight
        CreatureRises, CreatureSlash, CreatureShatters, CreatureDart, CreaturePoint, CreatureLeap,
        CreatureGathers, CreatureGreat, CreatureGreatLands, CreatureHorn, CreatureWeight,
        CreatureWings, CreatureFlies, CreatureSmash,
        // The Guildmaster (GuildmasterGold): his coins come down, his vault hands out, he buys soldiers
        GuildCoins, GuildRestocks, GuildBuys,
    }

    public partial class GameSounds : MonoBehaviour
    {
        private static GameSounds _instance;

        private GameSoundsConfig _cfg;
        /// <summary>Sfx value → index into the asset's cues, -1 = none.</summary>
        private int[] _cueOf;
        private float[] _nextAllowed;
        private int[] _lastClip;

        /// <summary>The player's effects volume, 0-1 (the settings slider).</summary>
        private float _userVolume;

        private AudioSource _flat;
        private AudioSource[] _voices;
        private Transform _listener;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (_instance != null) return;
            // A headless run has nobody to hear it.
            if (Application.isBatchMode) return;

            var go = new GameObject("[GameSounds]");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<GameSounds>();
        }

        private void Awake()
        {
            _cfg = ComponentConfig.Require<GameSoundsConfig>();
            if (_cfg == null) { enabled = false; return; }

            _userVolume = Mathf.Clamp01(TheWaningBorder.Core.Config.PlayerProfile.EffectsVolume / 100f);

            int kinds = Enum.GetValues(typeof(Sfx)).Length;
            _cueOf = new int[kinds];
            _nextAllowed = new float[kinds];
            _lastClip = new int[kinds];
            for (int i = 0; i < kinds; i++) { _cueOf[i] = -1; _lastClip[i] = -1; }
            var cues = _cfg.cues ?? Array.Empty<GameSoundsConfig.Cue>();
            for (int i = 0; i < cues.Length; i++)
            {
                if (Enum.TryParse(cues[i].id, out Sfx kind)) _cueOf[(int)kind] = i;
                else Debug.LogError($"[Sound] GameSounds.asset: no sound is called '{cues[i].id}'");
            }
            for (int i = 0; i < kinds; i++)
                if (_cueOf[i] < 0) Debug.LogError($"[Sound] GameSounds.asset has no cue for {(Sfx)i}");

            _flat = gameObject.AddComponent<AudioSource>();
            _flat.playOnAwake = false;
            _flat.spatialBlend = 0f;
            _flat.ignoreListenerPause = true;   // a click in the pause menu is still a click

            _voices = new AudioSource[Mathf.Max(1, _cfg.worldVoices)];
            for (int i = 0; i < _voices.Length; i++)
            {
                var voice = new GameObject("[Voice]");
                voice.transform.SetParent(transform, false);
                var src = voice.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = Mathf.Clamp01(_cfg.worldSpatialBlend);
                src.rolloffMode = AudioRolloffMode.Linear;
                src.minDistance = _cfg.worldMinDistance;
                src.maxDistance = Mathf.Max(_cfg.worldMinDistance + 1f, _cfg.worldMaxDistance);
                src.dopplerLevel = 0f;
                _voices[i] = src;
            }
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        // ═══════════════════════════════════════════════════════════════
        // PLAYING
        // ═══════════════════════════════════════════════════════════════

        /// <summary>Set the effects volume (0-1). Called from the settings UI.</summary>
        public static void SetVolume(float volume)
        {
            if (_instance != null) _instance._userVolume = Mathf.Clamp01(volume);
        }

        /// <summary>Play a sound flat, heard wherever the camera is: the interface,
        /// confirmations, notifications.</summary>
        public static void Play(Sfx kind)
        {
            if (_instance != null && _instance.enabled) _instance.PlayFlat(kind);
        }

        /// <summary>Play a sound at a place in the world. Dropped when the place is
        /// out of earshot of the camera, under fog for the player, or every voice
        /// is busy. <paramref name="seen"/> skips the fog test for a caller that
        /// already knows the player sees it.</summary>
        public static void PlayAt(Sfx kind, Vector3 position, bool seen = false)
        {
            if (_instance != null && _instance.enabled) _instance.PlayInWorld(kind, position, seen);
        }

        /// <summary>True when the cue may play now. For a caller whose own work to
        /// find the place is worth skipping.</summary>
        public static bool Ready(Sfx kind)
        {
            return _instance != null && _instance.enabled
                && Time.unscaledTime >= _instance._nextAllowed[(int)kind];
        }

        private bool TryPick(Sfx kind, out AudioClip clip, out float volume)
        {
            clip = null; volume = 0f;
            // A replay seek re-runs the match in an instant.
            if (ReplaySession.FastForwarding) return false;
            int k = (int)kind;
            int c = _cueOf[k];
            if (c < 0 || Time.unscaledTime < _nextAllowed[k]) return false;
            var cue = _cfg.cues[c];
            if (cue.clips == null || cue.clips.Length == 0) return false;

            int pick = UnityEngine.Random.Range(0, cue.clips.Length);
            if (cue.clips.Length > 1 && pick == _lastClip[k]) pick = (pick + 1) % cue.clips.Length;
            _lastClip[k] = pick;
            clip = cue.clips[pick];
            if (clip == null) return false;
            volume = cue.volume;
            _nextAllowed[k] = Time.unscaledTime + cue.minGapSeconds;
            return true;
        }

        private void PlayFlat(Sfx kind)
        {
            if (TryPick(kind, out var clip, out float volume))
                _flat.PlayOneShot(clip, volume * _cfg.interfaceVolume * _userVolume);
        }

        private void PlayInWorld(Sfx kind, Vector3 position, bool seen)
        {
            if (Time.unscaledTime < _nextAllowed[(int)kind]) return;

            if (_listener == null)
            {
                var cam = Camera.main;
                if (cam == null) return;
                _listener = cam.transform;
            }
            float max = _cfg.worldMaxDistance;
            if ((position - _listener.position).sqrMagnitude > max * max) return;

            if (!seen && !GameSettings.IsSpectating
                && !FogOfWarSystem.IsVisibleToFaction(GameSettings.LocalPlayerFaction, (float3)position)) return;

            AudioSource voice = null;
            for (int i = 0; i < _voices.Length; i++)
                if (!_voices[i].isPlaying) { voice = _voices[i]; break; }
            if (voice == null) return;

            if (!TryPick(kind, out var clip, out float volume)) return;
            voice.transform.position = position;
            voice.clip = clip;
            voice.volume = volume * _cfg.worldVolume * _userVolume;
            voice.pitch = 1f + UnityEngine.Random.Range(-_cfg.pitchJitter, _cfg.pitchJitter);
            voice.Play();
        }

        // ═══════════════════════════════════════════════════════════════
        // WHICH SOUND
        // ═══════════════════════════════════════════════════════════════

        /// <summary>The sound an ability makes when it lands, from what it does.
        /// False for a passive, which has no moment to sound, and for one that
        /// plants a ward or cleanses: that is heard where it lands (WardPulseVfx).</summary>
        public static bool ForAbility(AbilityCard card, out Sfx kind)
        {
            kind = Sfx.SpellRune;
            if (card == null || card.IsPassive) return false;
            var effects = card.Effects;
            for (int i = 0; effects != null && i < effects.Length; i++)
            {
                switch (effects[i].Kind)
                {
                    case AbilityEffectKind.DeployHealingWard:
                    case AbilityEffectKind.DeploySectWard:
                    case AbilityEffectKind.CleanseGround:
                    case AbilityEffectKind.CleansePulse:
                        return false;
                    case AbilityEffectKind.ArmorPct:
                    case AbilityEffectKind.ArmorFlat:
                    case AbilityEffectKind.HpFloor:
                        kind = Sfx.SpellShield; return true;
                    case AbilityEffectKind.DamageTakenPct:
                        kind = effects[i].Value <= 0f ? Sfx.SpellShield : Sfx.SpellCurse; return true;
                    case AbilityEffectKind.AttackPct:
                    case AbilityEffectKind.FireRatePct:
                    case AbilityEffectKind.ChargeBonusFlat:
                        kind = Sfx.SpellBless; return true;
                    case AbilityEffectKind.ChargeDamagePct:
                    case AbilityEffectKind.DisarmWhileBuffed:
                        kind = Sfx.CavalryCharge; return true;
                    case AbilityEffectKind.MoveSpeedPct:
                        kind = effects[i].Value < 0f ? Sfx.SpellCurse : Sfx.SpellBless; return true;
                }
            }
            return true;
        }
    }
}
