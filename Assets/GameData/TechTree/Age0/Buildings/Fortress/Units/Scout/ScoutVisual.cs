// ScoutVisual.cs
// What the Scout's clips do not decide (2026-12-24): the light he carries, the ring round
// his telescope, and how he holds his left arm.
//
//   the light   the ragged Scout's torch or the Alanthor's lamp. Fire always rises: it
//               stays upright whatever his arm does, leans away from where he runs, and
//               flickers. The crystal only breathes. Both go out when he dies, as the
//               light hits the ground, and when his faction ages up: the torch of the
//               old view dies down while the lamp of the new one brightens.
//   the ring    floats round the barrel and turns, whatever he does.
//   the arm     hangs and swings empty, until Armed Scouts gives him a sword. From then on
//               the controller's sword layer holds it.
//
// His scarf is NOT here. It is in the clips: it flies in "Run" and hangs in every other one
// (developer, 2026-12-24: "Make sure that the scarf only flows when running").
//
// Presentation only: it reads the Animator and writes transforms and a light.

using UnityEngine;

namespace TheWaningBorder.Rendering
{
    [DisallowMultipleComponent]
    public sealed class ScoutVisual : MonoBehaviour
    {
        public Animator animator;
        /// <summary>The light he throws on the ground and on himself.</summary>
        public Light carried;
        /// <summary>The soft glow round it: one particle that always faces the camera.</summary>
        public Transform glow;
        /// <summary>The torch's fire. None on the lamp.</summary>
        public Transform flame;
        /// <summary>The ring round the telescope. None on the ragged Scout.</summary>
        public Transform ring;
        /// <summary>The sword UnitAgeKit shows. None on the ragged Scout.</summary>
        public GameObject sword;
        /// <summary>Share of the light that comes and goes, and how many times a second.</summary>
        public float flicker;
        public float flickerRate;

        /// <summary>The controller's layer for the left arm that carries it.</summary>
        public const string SwordLayer = "Sword arm";

        private const float RingDegreesPerSecond = 40f;
        private const float DrawSeconds = 0.4f;
        private const float LeanPerSpeed = 7.4f, MaxLean = 38f, LeanSettle = 7f;    // degrees per m/s, degrees, per second
        // Seconds into the Death clip: the light leaves his hand at 0.7 and hits the ground at 1.
        private const float GoesOutAt = 0.85f, OutBy = 1.35f;
        private const float KindleSeconds = 0.7f;
        // Where the light is measured from: off his chest, where it would drown the player's colour,
        // and never near the ground, where it would burn a white hole (metres).
        private const float Outwards = 0.35f, LeastHeight = 0.75f;
        private const float OffscreenPad = 4f;
        // The click box every soldier has. The spawn system wraps it round the renderers, whose
        // bounds here leave room for the flying scarf and for a man lying on his face.
        private static readonly Vector3 ClickCentre = new Vector3(0f, 0.94f, 0f);
        private static readonly Vector3 ClickSize = new Vector3(2.2f, 1.88f, 2.2f);
        private static readonly int DeathState = Animator.StringToHash("Death"), Size = Shader.PropertyToID("_Size");

        private BoxCollider _click;
        private float _intensity, _seed, _lit;
        private int _swordLayer = -1;
        private Quaternion _ringRest;
        private Vector3 _lightAt, _flameWas, _drift;
        private bool _flameSeen;
        private Renderer _fire;
        private MaterialPropertyBlock _block;
        private float _size = 1f;

        private void Awake()
        {
            if (carried != null) { _intensity = carried.intensity; _lightAt = carried.transform.localPosition; }
            if (ring != null) _ringRest = ring.localRotation;
            if (flame != null) { _fire = flame.GetComponent<Renderer>(); _block = new MaterialPropertyBlock(); }
            _seed = (GetInstanceID() & 0x3ff) * 0.37f;                              // no two of them flicker together
        }

        private void Start()
        {
            if (TryGetComponent(out _click)) { _click.center = ClickCentre; _click.size = ClickSize; }
        }

        private void OnEnable() => _flameSeen = false;

        // After the Animator has written the pose.
        private void LateUpdate()
        {
            if (!ProceduralRigCulling.Visible(transform.position, OffscreenPad)) { _flameSeen = false; return; }

            if (sword != null) HoldSword();
            float t = Time.time, burning = Burning();
            float beat = 1f - flicker * Mathf.PerlinNoise(t * flickerRate, _seed);
            if (flame != null) Burn(burning);                                       // first: the light hangs from it
            if (carried != null)
            {
                Vector3 at = carried.transform.parent.TransformPoint(_lightAt);
                Vector3 from = at - transform.position;
                at += new Vector3(from.x, 0f, from.z).normalized * Outwards;
                at.y = Mathf.Max(at.y, transform.position.y + LeastHeight);
                carried.transform.position = at;
                carried.intensity = _intensity * burning * beat;
            }
            if (glow != null) glow.localScale = Vector3.one * (burning * Mathf.Lerp(1f, beat, 0.5f));
            if (ring != null) ring.localRotation = _ringRest * Quaternion.Euler(0f, t * RingDegreesPerSecond % 360f, 0f);
        }

        /// <summary>The layer's own weight is asked for every frame: an Animator forgets it when it is given its
        /// controller or comes back from being hidden, and has no layers before its first frame.</summary>
        private void HoldSword()
        {
            if (_swordLayer < 0) _swordLayer = animator.GetLayerIndex(SwordLayer);
            if (_swordLayer < 0) return;
            float has = animator.GetLayerWeight(_swordLayer), want = sword.activeSelf ? 1f : 0f;
            if (has != want) animator.SetLayerWeight(_swordLayer, Mathf.MoveTowards(has, want, Time.deltaTime / DrawSeconds));
        }

        private void Burn(float burning)
        {
            float dt = Time.deltaTime;
            Vector3 at = flame.position;
            Vector3 speed = _flameSeen && dt > 1e-4f ? (at - _flameWas) / dt : Vector3.zero;
            _flameWas = at;
            _drift = _flameSeen ? Vector3.Lerp(_drift, speed, 1f - Mathf.Exp(-LeanSettle * dt)) : Vector3.zero;
            _flameSeen = true;

            var away = new Vector3(-_drift.x, 0f, -_drift.z);
            float lean = Mathf.Min(away.magnitude * LeanPerSpeed, MaxLean);
            Vector3 up = Vector3.up + away.normalized * Mathf.Tan(lean * Mathf.Deg2Rad);
            flame.rotation = Quaternion.FromToRotation(Vector3.up, up);
            flame.localScale = Vector3.one * burning;
            if (_size == burning) return;
            _size = burning;                                                        // it wavers less as it shrinks
            _block.SetFloat(Size, burning);
            _fire.SetPropertyBlock(_block);
        }

        /// <summary>How brightly it burns, 0 to 1.</summary>
        private float Burning()
        {
            if (animator != null && animator.isActiveAndEnabled)
            {
                var s = animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0) : animator.GetCurrentAnimatorStateInfo(0);
                if (s.shortNameHash == DeathState)
                    return _lit * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(GoesOutAt, OutBy, s.normalizedTime * s.length)));
            }
            // A view that no longer answers clicks has been replaced (PresentationSpawnSystem, at age-up).
            bool replaced = _click != null && !_click.enabled;
            _lit = Mathf.MoveTowards(_lit, replaced ? 0f : 1f, Time.deltaTime / KindleSeconds);
            return _lit;
        }
    }
}
