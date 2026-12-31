// GuildmasterHero.cs
// What the Guildmaster's body does in a match beyond the clips every unit plays
// (UnitAnimationSync: stand, run, strike, die):
//   player colour   the owner's, and the new owner's if that changes
//   the gold        grows on his vault with his hero level, one cube out of another,
//                   and breaks off when he falls
//   his gestures    one for each of his skills, when it begins or pays: with all of him
//                   while he stands, with his left arm and the vault alone while he runs
//                   or fights. Standing he turns to where he throws
//   his trade       standing about, he counts coins now and then
//   what is hidden  the coins in his palm and the gold behind the vault's round door
//                   lie in the model all the time and are shown when a clip needs them
//
// The gold that flies about him is GuildmasterGold's.
// Presentation only: it reads the simulation and writes nothing back.
// Drawn by tools/blender/heroes/guildmaster, put together by GuildmasterHeroAuthor.
// docs/Art/Heroes/Guildmaster, docs/Design/Sects.md § Sect of Prosperity

using Unity.Entities;
using UnityEngine;
using TheWaningBorder.Abilities;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Multiplayer;

namespace TheWaningBorder.Rendering
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(190)]   // after the Animator has posed the bones
    public sealed class GuildmasterHero : MonoBehaviour, IBarHeight
    {
        // ── his size ──────────────────────────────────────────────────────

        // The model at scale 1, in metres: the man, his staff and the vault, not the reach of his gestures.
        private static readonly Vector3 ClickCentre = new Vector3(-0.05f, 1.45f, -0.25f);
        private static readonly Vector3 ClickSize = new Vector3(1.35f, 2.9f, 1.5f);

        // How the gold grows (tools/blender/heroes/guildmaster/gear.py, STAGES): the hero levels it was drawn at,
        // the side of the first cube there, how many smaller ones have grown out of it, and how high it reaches.
        private static readonly int[] StageLevel = { 1, 3, 6, 10 };
        private static readonly float[] StageSide = { 0.19f, 0.28f, 0.35f, 0.39f };
        private static readonly float[] StageCubes = { 0f, 2f, 5f, 8f };
        private static readonly float[] StageTop = { 2.67f, 2.92f, 3.09f, 3.24f };
        private const float Largest = 0.39f;
        /// <summary>How far the first cube's middle climbs for each metre its side gains: it stands on its corner, and the model is drawn 1.18 times a man.</summary>
        private const float Climb = 0.82f * 1.18f;
        /// <summary>Hero levels a second the gold grows by when he has won some.</summary>
        private const float GrowPace = 1.6f;
        /// <summary>Metres between the top of the gold and his bar, and from the middle of the man back to the top of the gold.</summary>
        private const float BarGap = 0.38f, GoldBehind = 0.44f;

        // ── his clips (tools/blender/heroes/guildmaster/motion.py), in pictures of a thirtieth of a second ──

        private const float Picture = 1f / 30f;
        /// <summary>The picture of Death in which his Treasury strikes the ground.</summary>
        private const float GoldBreaks = 37f;
        private const float TradeCoinsFrom = 13f, TradeCoinsTo = 115f;

        public enum Gesture { Throw, Bounty, Restock, Seize }

        /// <summary>One gesture: its clip, while which of its pictures coins lie in his palm, and whether the vault opens.</summary>
        private struct Act
        {
            public string clip;
            public float coinsFrom, coinsTo;
            public bool vault;
            [System.NonSerialized] public int state;
            [System.NonSerialized] public float seconds;
        }

        private readonly Act[] _acts =
        {
            new Act { clip = "Throw", coinsFrom = 3f, coinsTo = 11f },
            new Act { clip = "Bounty", coinsFrom = 11f, coinsTo = 24f },
            new Act { clip = "Restock", coinsFrom = 1f, coinsTo = 0f, vault = true },
            new Act { clip = "Seize", coinsFrom = 1f, coinsTo = 0f, vault = true },
        };

        /// <summary>The Animator's layers after the first, as GuildmasterHeroAuthor names them.</summary>
        public const string CloakLayer = "Cloak", ArmLayer = "Left arm", VaultLayer = "Vault";
        /// <summary>The playing speed of every clip that must not hurry when he does (UnitAnimationSync speeds the whole Animator up with his run).</summary>
        public const string SteadyParameter = "Steady";

        private const float BodyBlend = 0.12f, CloakBlend = 0.25f, ArmIn = 0.1f, ArmOut = 0.17f;
        /// <summary>He shows that a death has paid him no more often than this, in seconds: in a battle one dies every moment.</summary>
        private const float ThanksEvery = 5f;
        /// <summary>A handful goes this far to the left of his front, in degrees; he turns so that it goes to the place, and back when his arm has swung out.</summary>
        private const float ThrowsAside = 35f, SwungOut = 19f;
        /// <summary>Seconds he takes to turn there, and back.</summary>
        private const float TurnThere = 0.07f, TurnBack = 0.16f;
        /// <summary>Seconds he stands about before he counts his coins, from and to.</summary>
        private const float TradeAfter = 9f, TradeAtLatest = 16f;

        // ── what the author script fills in ───────────────────────────────

        /// <summary>A cube of gold in the space of its bone.</summary>
        [System.Serializable]
        public struct Die { public Vector3 centre; public Quaternion turn; public float side; }

        [HideInInspector] public Transform[] gold = System.Array.Empty<Transform>();   // the first cube, then the eight that grow out of it
        [HideInInspector] public Die[] dice = System.Array.Empty<Die>();               // the same cubes, measured
        [HideInInspector] public Transform hoard, palm, door;
        [HideInInspector] public Renderer[] skins = System.Array.Empty<Renderer>();

        private static readonly int TeamColorId = Shader.PropertyToID("_TeamColor");
        private static readonly int IsMovingId = Animator.StringToHash("IsMoving"), IsAttackingId = Animator.StringToHash("IsAttacking"), SteadyId = Animator.StringToHash(SteadyParameter);
        private static readonly int IdleState = Animator.StringToHash("Idle"), TradeState = Animator.StringToHash("Trade"), DeathState = Animator.StringToHash("Death");

        private EntityReference _link;
        private Faction _owner;
        private bool _coloured;
        private MaterialPropertyBlock _block;
        private Vector3[] _place;        // of every cube when all of it is there, in the vault's own space
        private float _level = -1f, _shown = -1f;

        private Animator _animator;
        private int _cloak = -1, _arm = -1, _vault = -1;
        private Quaternion _doorShut;
        private int _act = -1;           // the gesture he is making, -1 for none
        private float _actTime, _untilTrade = TradeAfter;
        private bool _dying;
        private int _cast = -1;          // the card he is casting, -1 for none
        private float _castLeft, _thanks;
        private float _turn, _turnTo, _turnPace;      // his body against the unit's own direction, in degrees
        private GameObject _spill;       // the gold on the ground
        private Transform[] _loose;      // and its cubes: the bones follow them

        /// <summary>World height of its health bar: over the gold. The common one, set for a man, would cross his vault.
        /// The bar is put over the man and the gold stands behind him, so on the screen the gold reaches higher while he
        /// faces the player, and less high while he turns his back: the height makes up for that.</summary>
        public float BarHeight
        {
            get
            {
                float size = transform.lossyScale.y, over = Stage(StageTop, Mathf.Max(1f, _shown)) + BarGap;
                var cam = PresentationState.GameplayCamera;
                if (cam != null)
                {
                    Vector3 look = cam.transform.forward, back = -transform.forward * GoldBehind;
                    float flat = look.x * look.x + look.z * look.z;
                    if (flat > 0.05f) over -= (back.x * look.x + back.z * look.z) * look.y / flat;
                }
                return transform.position.y + over * size;
            }
        }

        /// <summary>Where gold leaves him and comes to him: his open hand, the middle of the first cube, behind the round door of the vault.</summary>
        public Vector3 Hand => palm != null ? palm.position : transform.position + Vector3.up * 1.6f;
        public Vector3 Gold => gold.Length > 0 && gold[0] != null ? gold[0].position : transform.position + Vector3.up * 2.4f;
        public Vector3 Vault => hoard != null ? hoard.position : Gold;

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            _place = new Vector3[gold.Length];
            for (int i = 0; i < gold.Length; i++) _place[i] = gold[i].localPosition;
            if (door != null) _doorShut = door.localRotation;
        }

        private void Start()
        {
            // The spawn system wraps the click box round the renderers, whose bounds leave room for every gesture.
            if (TryGetComponent<BoxCollider>(out var box)) { box.center = ClickCentre; box.size = ClickSize; }

            _animator = GetComponentInChildren<Animator>();
            if (_animator == null || _animator.runtimeAnimatorController == null) { _animator = null; return; }
            _cloak = _animator.GetLayerIndex(CloakLayer);
            _arm = _animator.GetLayerIndex(ArmLayer);
            _vault = _animator.GetLayerIndex(VaultLayer);
            for (int i = 0; i < _acts.Length; i++)
            {
                _acts[i].state = Animator.StringToHash(_acts[i].clip);
                foreach (var c in _animator.runtimeAnimatorController.animationClips)
                    if (c != null && c.name == _acts[i].clip) _acts[i].seconds = c.length;
            }
        }

        private void OnDestroy()
        {
            if (_spill != null) Destroy(_spill);
        }

        private void LateUpdate()
        {
            ReadEntity();
            if (_level < 0f) _level = 1f;
            _shown = _shown < 0f ? _level : Mathf.MoveTowards(_shown, _level, GrowPace * Time.deltaTime);
            Grow(_shown);
            bool coins = _animator != null && Move(Time.deltaTime);
            Turn();
            Show(palm, coins ? 1f : 0f);
            Show(hoard, door != null && Quaternion.Angle(door.localRotation, _doorShut) > 0.5f ? 1f : 0f);
            if (_loose != null) Follow();
        }

        private void ReadEntity()
        {
            // Linked by the spawn system after this component woke.
            if (_link == null && !TryGetComponent(out _link)) return;
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return;
            var em = world.EntityManager;
            var e = _link.Entity;
            if (e == Entity.Null || !em.Exists(e)) return;

            if (em.HasComponent<FactionTag>(e))
            {
                var owner = em.GetComponentData<FactionTag>(e).Value;
                if (!_coloured || owner != _owner)
                {
                    _coloured = true;
                    _owner = owner;
                    Wear(FactionColors.Get(owner));
                }
            }
            if (em.HasComponent<HeroLevel>(e)) _level = em.GetComponentData<HeroLevel>(e).Value;
            Watch(em, e);
        }

        /// <summary>The cloak, the lid of the vault and its round door in this colour.</summary>
        public void Wear(Color srgb)
        {
            Color c = srgb.linear;
            foreach (var r in skins)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_block);
                _block.SetVector(TeamColorId, new Vector4(c.r, c.g, c.b, 1f));
                r.SetPropertyBlock(_block);
            }
        }

        // ── gestures ──────────────────────────────────────────────────────

        /// <summary>A skill of his begins: he makes its gesture. If he is torn away from it before it is done, he drops that too.</summary>
        private void Watch(EntityManager em, Entity e)
        {
            var cast = TransientState.Active<AbilityCastState>(em, e) ? em.GetComponentData<AbilityCastState>(e) : new AbilityCastState { AbilityIndex = -1 };
            bool begins = cast.AbilityIndex >= 0 && (cast.AbilityIndex != _cast || cast.CastRemaining > _castLeft);
            bool torn = _cast >= 0 && cast.AbilityIndex < 0 && _castLeft > 1.5f * LockstepTiming.TickDuration;
            _cast = cast.AbilityIndex;
            _castLeft = cast.CastRemaining;
            if (torn && _act >= 0) _actTime = Mathf.Max(_actTime, _acts[_act].seconds - ArmOut);
            if (!begins) return;
            var card = AbilityCatalog.Get(cast.AbilityIndex);
            if (card == null) return;
            if (card.HasEffect(AbilityEffectKind.GuildRestock)) Play(Gesture.Restock);
            else if (card.HasEffect(AbilityEffectKind.GuildSeize)) Play(Gesture.Seize);
            else if (card.HasEffect(AbilityEffectKind.GuildLargesse))
            {
                Play(Gesture.Throw);
                if (_act != (int)Gesture.Throw || !em.HasComponent<AbilityAimPoint>(e)) return;
                Vector3 way = (Vector3)em.GetComponentData<AbilityAimPoint>(e).Position - transform.position;
                way.y = 0f;
                _turnTo = way.sqrMagnitude > 0.01f ? Mathf.DeltaAngle(0f, Vector3.SignedAngle(transform.forward, way, Vector3.up) + ThrowsAside) : 0f;
            }
        }

        /// <summary>A death has paid him (GuildmasterGold): now and then he shows it.</summary>
        public void Thank()
        {
            if (_act >= 0 || Time.time < _thanks) return;
            _thanks = Time.time + ThanksEvery;
            Play(Gesture.Bounty);
        }

        /// <summary>Standing he turns to where he throws; on his way he goes on, and throws past himself.</summary>
        private void Turn()
        {
            if (_animator == null) return;
            bool throws = !_dying && _act == (int)Gesture.Throw && _actTime < SwungOut * Picture && !_animator.GetBool(IsMovingId) && !_animator.GetBool(IsAttackingId);
            if (!throws && _turn == 0f) return;
            _turn = Mathf.SmoothDamp(_turn, throws ? _turnTo : 0f, ref _turnPace, throws ? TurnThere : TurnBack);
            if (!throws && Mathf.Abs(_turn) < 0.05f) _turn = _turnPace = 0f;
            _animator.transform.localRotation = Quaternion.Euler(0f, _turn, 0f);
        }

        /// <summary>
        /// Plays one of his gestures. His left arm always makes it, on a layer of its own, and the vault with it
        /// if it opens; the rest of him joins in while he stands. So he goes on throwing if he is sent off halfway.
        /// </summary>
        public void Play(Gesture gesture)
        {
            int i = (int)gesture;
            if (_animator == null || _dying || _arm < 0 || _acts[i].seconds <= 0f) return;
            if (_act >= 0 && _acts[_act].vault && _vault >= 0) _animator.SetLayerWeight(_vault, 0f);
            _act = i;
            _actTime = 0f;
            _animator.Play(_acts[i].state, _arm, 0f);
            if (_acts[i].vault && _vault >= 0) _animator.Play(_acts[i].state, _vault, 0f);
            if (!_animator.GetBool(IsMovingId) && !_animator.GetBool(IsAttackingId)) WholeBody(_acts[i].state);
        }

        private void WholeBody(int state)
        {
            _animator.CrossFadeInFixedTime(state, BodyBlend, 0, 0f);
            if (_cloak >= 0) _animator.CrossFadeInFixedTime(state, CloakBlend, _cloak, 0f);
        }

        /// <summary>One frame of everything that is not in UnitAnimationSync's hands. True while coins lie in his palm.</summary>
        private bool Move(float dt)
        {
            _animator.SetFloat(SteadyId, 1f / Mathf.Max(0.1f, _animator.speed));
            bool blending = _animator.IsInTransition(0);
            var body = blending ? _animator.GetNextAnimatorStateInfo(0) : _animator.GetCurrentAnimatorStateInfo(0);

            if (!_dying && body.shortNameHash == DeathState)
            {
                _dying = true;
                if (_act >= 0) _actTime = Mathf.Max(_actTime, _acts[_act].seconds - ArmOut);    // whatever he was doing ends here
            }
            if (_dying && _loose == null && body.normalizedTime * body.length >= GoldBreaks * Picture) Break();

            bool coins = body.shortNameHash == TradeState && Between(body.normalizedTime * body.length, TradeCoinsFrom, TradeCoinsTo);
            if (_act >= 0)
            {
                var act = _acts[_act];
                _actTime += dt;
                float weight = Mathf.Clamp01(Mathf.Min(_actTime / ArmIn, (act.seconds - _actTime) / ArmOut));
                _animator.SetLayerWeight(_arm, weight);
                if (act.vault && _vault >= 0) _animator.SetLayerWeight(_vault, weight);
                coins = !_dying && Between(_actTime, act.coinsFrom, act.coinsTo);
                if (_actTime >= act.seconds) _act = -1;
            }

            if (blending || _act >= 0 || body.shortNameHash != IdleState) _untilTrade = Random.Range(TradeAfter, TradeAtLatest);
            else if ((_untilTrade -= dt) <= 0f) WholeBody(TradeState);
            return coins;
        }

        private static bool Between(float seconds, float from, float to) => seconds >= from * Picture && seconds <= to * Picture;

        // ── the gold ──────────────────────────────────────────────────────

        /// <summary>The gold as it is at a hero level: the first cube grows and climbs with it, the others come out one after another.</summary>
        private void Grow(float level)
        {
            if (gold.Length == 0) return;
            float side = Stage(StageSide, level), cubes = Stage(StageCubes, level), size = side / Largest;
            Vector3 first = _place[0] - Vector3.up * (Climb * (Largest - side));      // the vault's own up
            Show(gold[0], size);
            gold[0].localPosition = first;
            for (int i = 1; i < gold.Length; i++)
            {
                Show(gold[i], size * Mathf.Clamp01(cubes - (i - 1)));
                gold[i].localPosition = first + (_place[i] - _place[0]) * size;
            }
        }

        // The cubes as things that fall. Each is one bone of the model, so the skin follows them as it follows him;
        // no second mesh. They meet the ground and nothing else: not each other, because they start inside one
        // another and would burst, and not the click boxes of living units. As LedgerDisassembly does it.
        private const float SettleSeconds = 4f, SmallestLoose = 0.15f, GoldMass = 900f;
        private const float ThrownAhead = 3.2f, ThrownAside = 2.6f, ThrownUp = 2.6f, Tumble = 9f, SpillReach = 7f;

        private void Break()
        {
            _loose = new Transform[gold.Length];
            int ground = LayerMask.GetMask("Ground");
            var terrain = Terrain.activeTerrain;
            if (terrain != null) ground |= 1 << terrain.gameObject.layer;
            _spill = new GameObject("Guildmaster's gold");
            Vector3 ahead = transform.forward, aside = transform.right;
            for (int i = 0; i < gold.Length && i < dice.Length; i++)
            {
                if (gold[i].localScale.x < SmallestLoose) continue;      // it never grew
                float side = dice[i].side * gold[i].lossyScale.x;
                var cube = new GameObject("Cube") { layer = LayerMask.NameToLayer("Ignore Raycast") };
                cube.transform.SetParent(_spill.transform, false);
                cube.transform.SetPositionAndRotation(gold[i].TransformPoint(dice[i].centre), gold[i].rotation * dice[i].turn);
                var box = cube.AddComponent<BoxCollider>();
                box.size = Vector3.one * side;
                box.excludeLayers = ~ground;
                box.includeLayers = ground;
                var body = cube.AddComponent<Rigidbody>();
                body.mass = GoldMass * side * side * side;
                body.interpolation = RigidbodyInterpolation.Interpolate;
                body.angularDamping = 0.6f;
                float light = 1f - 0.6f * side / Largest;                // the big one hardly leaves its place
                body.AddForce(ahead * (ThrownAhead * Random.Range(0.1f, 1f) * light) + aside * (ThrownAside * Random.Range(-1f, 1f) * light)
                            + Vector3.up * (ThrownUp * Random.Range(0.3f, 1f) * light), ForceMode.VelocityChange);
                body.AddTorque(Random.insideUnitSphere * (Tumble * light), ForceMode.VelocityChange);
                Destroy(body, SettleSeconds);                             // then it lies, and costs nothing any more
                _loose[i] = cube.transform;
            }
            foreach (var r in skins)                                      // they roll out of the box round him
                if (r is SkinnedMeshRenderer s) s.localBounds = new Bounds(s.localBounds.center, Vector3.one * (2f * SpillReach));
        }

        private void Follow()
        {
            for (int i = 0; i < _loose.Length; i++)
            {
                if (_loose[i] == null) continue;
                Quaternion turn = _loose[i].rotation * Quaternion.Inverse(dice[i].turn);
                gold[i].SetPositionAndRotation(_loose[i].position - turn * (dice[i].centre * gold[i].lossyScale.x), turn);
            }
        }

        private static void Show(Transform bone, float size)
        {
            if (bone != null) bone.localScale = Vector3.one * Mathf.Max(size, 1e-4f);
        }

        /// <summary>A value of the four stages at any hero level, straight between them.</summary>
        private static float Stage(float[] of, float level)
        {
            int last = StageLevel.Length - 1;
            for (int i = 0; i < last; i++)
                if (level < StageLevel[i + 1]) return Mathf.Lerp(of[i], of[i + 1], Mathf.InverseLerp(StageLevel[i], StageLevel[i + 1], level));
            return of[last];
        }
    }
}
