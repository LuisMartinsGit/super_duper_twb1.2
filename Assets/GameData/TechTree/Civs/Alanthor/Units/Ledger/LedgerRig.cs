// LedgerRig.cs
// The Ledger hero's motion, all of it procedural: five legs that keep their feet
// planted and step on their own, a lower body that never turns, an upper body
// that does, two arms, the book, the cogs and the counter. Move the root and it
// walks; LedgerHero tells it what the unit is doing.
//
// The walk is simulated in the model's own metres, so a scaled hero walks in
// proportion. Root rotation is ignored: use lookAngle.
//
// The same motion, line for line, exists as rig.js in the art workspace, where
// it was checked for sliding feet and for parts touching each other at 1 to
// 7.5 m/s. Change one and the other has to follow.

using System;
using UnityEngine;
using TheWaningBorder.Core;

namespace TheWaningBorder.Rendering
{
    /// <summary>
    /// Poses the Ledger from how far its root moved since the last frame. After the
    /// view has followed its entity (PresentationSpawnSystem, Update) and after
    /// LedgerHero (190) has set the state.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(200)]
    public sealed class LedgerRig : MonoBehaviour
    {
        // ── state, 0 to 1 ──
        /// <summary>0 open book, 1 folded around the crystal.</summary>
        [Range(0, 1)] public float fold;
        /// <summary>Works the holographic screen: quick taps, fast cogs and counter.</summary>
        [Range(0, 1)] public float operate;
        /// <summary>1 alive. 0 shuts down: the body sinks, the book closes and the glow fades.</summary>
        [Range(0, 1)] public float power = 1;

        // ── facing ──
        /// <summary>Off: the upper body faces the direction of travel. On: it faces <see cref="lookAngle"/>.</summary>
        public bool useLookAngle;
        /// <summary>World heading in degrees, 0 is +Z.</summary>
        public float lookAngle;
        /// <summary>Degrees per second.</summary>
        public float turnSpeed = 480;

        // ── walk ──
        /// <summary>Metres the body travels while a foot is planted, at walking pace.</summary>
        public float stride = .35f;
        public float strideGain = .60f;
        /// <summary>Share of the cycle a foot spends in the air. 0.4 keeps at most two of five feet up.</summary>
        [Range(.2f, .5f)] public float swing = .4f;
        public float lift = .13f, liftGain = .02f, maxLift = .20f;
        /// <summary>How far the feet spread while moving.</summary>
        public float splay = .10f;
        public float splayGain = .035f;

        // ── screen ──
        /// <summary>The hologram tips by up to this many degrees so the player's camera sees more of it. 0 keeps it upright.</summary>
        [Range(0, 30)] public float screenTilt = 22;

        // ── look ──
        /// <summary>Player colour as it reads in the Inspector (sRGB).</summary>
        public Color playerColour = new Color(.180f, .439f, .878f);
        /// <summary>Optional light in the crystal. Its colour follows the player colour.</summary>
        public Light coreLight;
        /// <summary>Raise in the dark, 0 by day.</summary>
        public float coreLightIntensity;

        // ── driving ──
        /// <summary>Off: call <see cref="Tick"/> yourself.</summary>
        public bool autoUpdate = true;

        /// <summary>Ground height under a foot. Leave null for flat ground at the root's height.</summary>
        public Func<Vector3, float> GroundHeight;
        /// <summary>Raised when a foot lands: leg index and world position. Use it for dust and sound.</summary>
        public event Action<int, Vector3> FootLanded;
        public Vector3 Velocity => vel * size;
        public float UpperYaw => yaw * Mathf.Rad2Deg;
        /// <summary>How far it has shut down or woken: 0 dark, 1 alive. <see cref="power"/> is where it is heading.</summary>
        public float PowerNow => powerNow;

        const float MinCycle = .28f, MaxCycle = .90f, MaxReach = .62f, IdleTolerance = .14f, BodySink = .60f, UpperArm = .485f, Forearm = .74f, D = Mathf.Deg2Rad;
        static readonly int TeamColorId = Shader.PropertyToID("_TeamColor"), PowerId = Shader.PropertyToID("_Power"), FadeId = Shader.PropertyToID("_RuneFade");

        struct Leg { public Vector3 H, K, A, F, outward, p, from; public float l1, l2, l3, t, dur; public bool on; public int cycle; public int hip, femur, tibia, tarsus; }
        struct Pose { public Quaternion q; public Vector3 p; }

        [SerializeField, HideInInspector] Transform[] bones = Array.Empty<Transform>();
        [SerializeField, HideInInspector] Vector3[] restPos = Array.Empty<Vector3>();
        [SerializeField, HideInInspector] Quaternion[] restRot = Array.Empty<Quaternion>();
        [SerializeField, HideInInspector] int[] parents = Array.Empty<int>();

        readonly Leg[] legs = new Leg[5];
        Pose[] pose = Array.Empty<Pose>();
        bool[] posed = Array.Empty<bool>();
        Renderer[] renderers = Array.Empty<Renderer>();
        MaterialPropertyBlock block;
        Vector3 pos, vel;
        float yaw, yawRate, phase, time, cog, tick, bob, lean, foldNow, powerNow = 1, operateNow, tap, speed, up, size = 1;
        Vector2 tilt, tiltVel;
        bool moving, awake = true, ready;
        int root, lower, turret, torso, crystal, book, pane, screen = -1, runes = -1;
        readonly int[] wheel = new int[5], ribbon = new int[4], cover = new int[2], cogA = new int[2], cogB = new int[2], cogC = new int[2], upperArm = new int[2], foreArm = new int[2], hand = new int[2];
        readonly int[,] page = new int[2, 4], finger = new int[2, 6];
        Vector3 bookAxis;
        static readonly string[] Side = { "L", "R" }, FingerNames = { "fing0a", "fing0b", "fing1a", "fing1b", "thumba", "thumbb" };

        // Arm poses, written for the side that sits at +X; mirrored for the other. Heights are above the turntable.
        static readonly Vector3 ReachE = new Vector3(1.088989f, 1.120918f, .517247f), ReachW = new Vector3(1.036225f, 1.184553f, 1.252615f), ReachAim = new Vector3(-.01998f, .03996f, .999002f);
        static readonly Vector3 TapE = new Vector3(1.070179f, 1.120854f, .576157f), TapW = new Vector3(.878519f, 1.623886f, 1.083922f), TapAim = new Vector3(-.141885f, .729696f, .668888f);

        // ------------------------------------------------------------------ setup
        /// <summary>Stores the rest pose. The prefab builder calls this while the model is still in its bind pose.</summary>
        public void Capture()
        {
            Transform top = Find(transform, "root");
            if (top == null) { Debug.LogError("LedgerRig: no bone called 'root' under " + name, this); return; }
            bones = top.GetComponentsInChildren<Transform>(true);
            int n = bones.Length; restPos = new Vector3[n]; restRot = new Quaternion[n]; parents = new int[n];
            Quaternion inv = Quaternion.Inverse(transform.rotation);
            for (int i = 0; i < n; i++)
            {
                restPos[i] = transform.InverseTransformPoint(bones[i].position);
                restRot[i] = inv * bones[i].rotation;
                parents[i] = Array.IndexOf(bones, bones[i].parent);
            }
        }

        static Transform Find(Transform t, string bone)
        {
            if (t.name == bone) return t;
            for (int i = 0; i < t.childCount; i++) { Transform r = Find(t.GetChild(i), bone); if (r != null) return r; }
            return null;
        }

        int Bone(string bone)
        {
            for (int i = 0; i < bones.Length; i++) if (bones[i] != null && bones[i].name == bone) return i;
            throw new InvalidOperationException("LedgerRig: bone '" + bone + "' is missing. Re-import LedgerHero.fbx with Optimize Game Objects off.");
        }

        void Setup()
        {
            if (ready) return;
            if (bones.Length == 0) Capture();
            int n = bones.Length; pose = new Pose[n]; posed = new bool[n];
            root = Bone("root"); lower = Bone("lower"); turret = Bone("turret"); torso = Bone("torso"); crystal = Bone("crystal"); book = Bone("book"); pane = Bone("socket_screen"); up = restPos[turret].y;
            for (int i = 0; i < 5; i++)
            {
                wheel[i] = Bone("wheel" + i);
                Leg l = new Leg { hip = Bone("leg" + i + "_hip"), femur = Bone("leg" + i + "_femur"), tibia = Bone("leg" + i + "_tibia"), tarsus = Bone("leg" + i + "_tarsus"), cycle = -9, dur = .2f };
                l.H = restPos[l.hip]; l.K = restPos[l.tibia]; l.A = restPos[l.tarsus]; l.F = restPos[Bone("foot" + i)];
                l.outward = Flat(l.F - l.H).normalized; l.l1 = (l.K - l.H).magnitude; l.l2 = (l.A - l.K).magnitude; l.l3 = (l.F - l.A).magnitude; legs[i] = l;
            }
            for (int k = 0; k < 4; k++) ribbon[k] = Bone("ribbon" + (k + 1));
            for (int g = 0; g < 2; g++)
            {
                string s = "_" + Side[g];
                cover[g] = Bone("cover" + s); cogA[g] = Bone("cog" + s); cogB[g] = Bone("cogb" + s); cogC[g] = Bone("cogc" + s); upperArm[g] = Bone("upperarm" + s); foreArm[g] = Bone("forearm" + s); hand[g] = Bone("hand" + s);
                for (int k = 0; k < 4; k++) page[g, k] = Bone("page" + (k + 1) + s);
                for (int k = 0; k < 6; k++) finger[g, k] = Bone(FingerNames[k] + s);
            }
            bookAxis = restRot[book] * Vector3.up;                                   // the spine: bones point along local Y
            renderers = GetComponentsInChildren<Renderer>(true); block = new MaterialPropertyBlock();
            for (int i = 0; i < renderers.Length; i++) { if (renderers[i].name == "Ledger_Screen") screen = i; else if (renderers[i].name == "Ledger_Runes") runes = i; }
            ready = true;
            ResetPose(transform.position, transform.eulerAngles.y);
        }

        void Awake() => Setup();
        void OnEnable() { if (ready) ResetPose(transform.position, transform.eulerAngles.y); ApplyLook(); }

        /// <summary>Snap to a place without a string of steps, for spawning and teleports.</summary>
        public void ResetPose(Vector3 position, float headingDegrees)
        {
            size = Mathf.Max(1e-4f, transform.lossyScale.x); position /= size; pos = position; vel = Vector3.zero; yaw = headingDegrees * D; lean = yawRate = phase = cog = tick = tap = speed = time = 0; tilt = tiltVel = Vector2.zero; moving = false; awake = power > .5f; foldNow = fold; powerNow = power; operateNow = operate; bob = position.y;
            for (int i = 0; i < 5; i++) { legs[i].p = position + legs[i].F; legs[i].on = false; legs[i].cycle = -9; }
        }

        /// <summary>Takes an sRGB colour, like the ones picked in the Inspector.</summary>
        public void SetPlayerColour(Color srgb) { playerColour = srgb; ApplyLook(); }

        /// <summary>Takes a colour that is already linear, like the values ECS material overrides use.</summary>
        public void SetPlayerColourLinear(Color linear) { playerColour = linear.gamma; ApplyLook(); }

        void ApplyLook()
        {
            if (!ready) return;
            Color c = playerColour.linear; float glow = Mathf.SmoothStep(0, 1, powerNow), fade = Mathf.Clamp01(1 - Mathf.Max(foldNow, 1 - powerNow) * 1.8f);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i]; if (r == null) continue;
                float shown = i == screen ? operateNow * glow : fade; if (i == screen || i == runes) r.enabled = shown > .01f;
                r.GetPropertyBlock(block); block.SetVector(TeamColorId, new Vector4(c.r, c.g, c.b, 1)); block.SetFloat(PowerId, glow); block.SetFloat(FadeId, shown); r.SetPropertyBlock(block);
            }
            if (coreLight == null) return;
            // similar brightness for every player: dim hues are pushed, white and yellow held back
            float m = Mathf.Max(c.r, Mathf.Max(c.g, Mathf.Max(c.b, .02f))), l = (.2126f * c.r + .7152f * c.g + .0722f * c.b) / m;
            coreLight.color = new Color(c.r / m, c.g / m, c.b / m).gamma; coreLight.intensity = coreLightIntensity * glow * Mathf.Pow(m, .25f) / (.35f + l); coreLight.enabled = coreLight.intensity > .001f;
        }

        // ------------------------------------------------------------------ frame
        void LateUpdate() { if (autoUpdate) Tick(Time.deltaTime); }

        public void Tick(float dt)
        {
            Setup(); if (dt <= 0) return;
            size = Mathf.Max(1e-4f, transform.lossyScale.x); Step(dt, transform.position / size); WriteBones(); ApplyLook();          // simulated in model metres, so a scaled hero walks in proportion
        }

        static float Ease(float a, float b, float rate, float dt) => a + (b - a) * (1 - Mathf.Exp(-dt * rate));
        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
        static float Frac(float x) => x - Mathf.Floor(x);
        static float Smooth(float t) => t * t * (3 - 2 * t);
        static float Spread(float n, float k) => Frac(n * k + .37f);
        static Quaternion Turn(Vector3 axis, float degrees) => Quaternion.AngleAxis(degrees, axis);

        void Step(float dt, Vector3 now)
        {
            time += dt; Vector3 raw = Flat(now - pos) / dt; pos = now; vel = Vector3.Lerp(vel, raw, 1 - Mathf.Exp(-dt / .07f)); speed = vel.magnitude;
            foldNow = Ease(foldNow, fold, 6, dt); awake = power > .5f; powerNow = Ease(powerNow, power, 2.2f, dt); operateNow = Ease(operateNow, operate, 7, dt);
            Walk(dt); Body(dt); Camera cam = PresentationState.GameplayCamera; Vector3 view = cam != null ? Flat(cam.transform.forward).normalized : Vector3.zero;
            lean = Ease(lean, screenTilt * (view.x * Mathf.Sin(yaw) + view.z * Mathf.Cos(yaw)), 5, dt); BuildPose();
        }

        void Walk(float dt)
        {
            bool was = moving; moving = speed > .15f && awake;
            float wide = !awake ? .70f : moving ? splay * Mathf.Clamp01(speed) + splayGain * speed : 0, travel = stride + strideGain * Mathf.Clamp01(speed / 5);
            float cycleTime = Mathf.Clamp(travel / (Mathf.Max(speed, .15f) * (1 - swing)), MinCycle, MaxCycle), stance = (1 - swing) * cycleTime;
            if (moving) { if (!was) { phase = 0; for (int i = 0; i < 5; i++) legs[i].cycle = -9; } phase += dt / cycleTime; }
            int air = 0; for (int i = 0; i < 5; i++) if (legs[i].on) air++;
            for (int i = 0; i < 5; i++)
            {
                ref Leg l = ref legs[i]; Vector3 home = Flat(pos + l.F + l.outward * wide); float err = Flat(l.p - home).magnitude, q = phase + i * .4f; int c = Mathf.FloorToInt(q); float f = q - c;
                if (!l.on)
                {
                    float go = 0;
                    if (moving) { if (l.cycle != c && f < swing * .6f) { go = (swing - f) * cycleTime; l.cycle = c; } else if (err > .85f) go = .16f; }
                    else if (err > IdleTolerance && air < 2 && !legs[(i + 1) % 5].on && !legs[(i + 4) % 5].on) go = .24f;
                    if (go > 0) { l.on = true; l.t = 0; l.dur = Mathf.Max(go, .08f); l.from = l.p; air++; }
                }
                if (!l.on) continue;
                l.t = Mathf.Min(1, l.t + dt / l.dur); Vector3 off = moving ? vel * ((1 - l.t) * l.dur + stance * .5f) : Vector3.zero; float reach = MaxReach + speed * (1 - l.t) * l.dur, o = off.magnitude; if (o > reach) off *= reach / o;
                Vector3 to = home + off; to.y = GroundHeight != null ? GroundHeight(to * size) / size : pos.y; float e = Smooth(l.t), h = Mathf.Min(maxLift, lift + liftGain * speed);
                l.p = Vector3.Lerp(l.from, to, e) + Vector3.up * (h * Mathf.Sin(Mathf.PI * l.t));
                if (l.t >= 1) { l.p = to; l.on = false; FootLanded?.Invoke(i, to * size); }
            }
        }

        void Body(float dt)
        {
            float sink = Smooth(Mathf.Clamp01(1 - powerNow)), ground = 0; for (int i = 0; i < 5; i++) ground += (legs[i].on ? legs[i].from.y : legs[i].p.y) / 5;
            float want = (moving ? .016f * Mathf.Sin(phase * 4 * Mathf.PI) - .04f * Mathf.Clamp01(speed / 4) : .008f * Mathf.Sin(time * 1.3f)) - sink * BodySink; bob += (ground + want - bob) * (1 - Mathf.Exp(-dt * 14));
            int n = Mathf.Max(1, Mathf.CeilToInt(dt / .02f)); float h = dt / n;
            for (int k = 0; k < 2; k++) { float lean = Mathf.Clamp((k == 0 ? vel.x : vel.z) * .9f * D, -4 * D, 4 * D); for (int j = 0; j < n; j++) { tiltVel[k] += (81 * (lean - tilt[k]) - 9 * tiltVel[k]) * h; tilt[k] += tiltVel[k] * h; } }
            float goal = useLookAngle ? lookAngle * D : speed > .25f ? Mathf.Atan2(vel.x, vel.z) : yaw, d = Frac((goal - yaw) / (2 * Mathf.PI) + .5f) * 2 * Mathf.PI - Mathf.PI, most = turnSpeed * D * dt, st = Mathf.Clamp(d * (1 - Mathf.Exp(-dt * 9)), -most, most);
            yaw += st * powerNow; yawRate += (st / dt - yawRate) * (1 - Mathf.Exp(-dt * 6));
            cog += dt * powerNow * (.5f + .9f * speed + 3 * operateNow); tick += dt * powerNow * (.9f + 4 * operateNow); tap += dt * operateNow / .46f;
        }

        // ------------------------------------------------------------------ pose: one rotation and pivot per bone, relative to rest
        void Set(int bone, Quaternion q, Vector3 p) { pose[bone].q = q; pose[bone].p = p; posed[bone] = true; }

        void Child(int bone, Quaternion q) { int m = parents[bone]; Set(bone, pose[m].q * q, pose[m].p + pose[m].q * (restPos[bone] - restPos[m])); }

        void BuildPose()
        {
            Array.Clear(posed, 0, posed.Length); float t = time, on = powerNow, go = Mathf.Clamp01(speed / 3); Vector3 x = Vector3.right, pivot = new Vector3(0, up * .85f, 0), origin = new Vector3(pos.x, bob, pos.z);
            Quaternion tq = Turn(x, tilt.y * Mathf.Rad2Deg) * Turn(Vector3.forward, -tilt.x * Mathf.Rad2Deg); Vector3 At(Vector3 p) => origin + pivot + tq * (p - pivot);
            Set(root, Quaternion.identity, pos); Set(lower, tq, At(restPos[lower])); for (int i = 0; i < 5; i++) PoseLeg(i, At(legs[i].H));
            Set(turret, tq * Turn(Vector3.up, yaw * Mathf.Rad2Deg), At(restPos[turret])); Child(torso, Turn(x, 5 + 3.5f * go + .5f * Mathf.Sin(t * 1.3f) + 2 * (1 - on))); Child(crystal, Quaternion.identity); Child(pane, Turn(x, lean));
            for (int k = 0; k < 5; k++) { float u = Mathf.Pow(12, 4 - k), n = tick / u, e = Mathf.Min(1, Frac(n) * u * 4); Child(wheel[k], Turn(x, -Mathf.Max(0, Mathf.Floor(n) - 1 + Smooth(e)) * 30)); }
            float shut = Mathf.Max(foldNow, 1 - on), open = 1 - shut, puff = open * (1.2f * Mathf.Sin(t * 1.7f) + 2.5f * go); Child(book, Turn(x, .8f * Mathf.Sin(t * 1.3f + 1) * open));
            for (int g = 0; g < 2; g++)
            {
                float s = Mathf.Sign(restPos[upperArm[g]].x), role = g == 0 ? 1 : -1;
                Child(cover[g], Turn(bookAxis, -s * (shut * 46 + puff)));
                for (int k = 1; k < 5; k++) { float gap = 5 + 9 * k; Child(page[g, k - 1], Turn(bookAxis, -s * (shut * (46 + 2 * k - gap) + puff * (1 + .12f * k) + open * .8f * Mathf.Sin(t * 2.55f - k * .8f)))); }
                float a = cog * s * Mathf.Rad2Deg; Child(cogA[g], Turn(Vector3.back, a)); Child(cogB[g], Turn(Vector3.back, -a * 13 / 8)); Child(cogC[g], Turn(Vector3.back, -a * 13 / 6)); PoseArm(g, s, role);
            }
            for (int k = 0; k < 4; k++) { float wave = 4 * Mathf.Sin(t * 3.1f - k * .9f) * (.45f + .7f * go), raise = (k > 0 ? 13 : 3) * go, sw = Mathf.Clamp(-yawRate * 3.2f, -16, 16) * (k > 0 ? 1 : .3f); Child(ribbon[k], Turn(Vector3.up, sw) * Turn(x, wave + raise)); }
            for (int i = 0; i < bones.Length; i++) if (!posed[i]) { if (parents[i] >= 0) Child(i, Quaternion.identity); }      // sockets and foot markers follow
        }

        /// Flat three-bone leg: swing the hip toward the foot, place the ankle, then bend the knee between them.
        void PoseLeg(int i, Vector3 h)
        {
            ref Leg l = ref legs[i]; Vector3 f = l.p, o = Flat(f - h), dir = o.magnitude > .05f ? o.normalized : l.outward; float r = o.magnitude - Flat(l.F - l.H).magnitude, lean = Mathf.Clamp(12 + 38 * r, 2, 32) * D;
            Vector3 a = f - dir * (Mathf.Sin(lean) * l.l3) + Vector3.up * (Mathf.Cos(lean) * l.l3), d = a - h; float x = Vector3.Dot(d, dir), y = d.y, full = Mathf.Sqrt(x * x + y * y), len = Mathf.Clamp(full, Mathf.Abs(l.l1 - l.l2) + .02f, (l.l1 + l.l2) * .998f);
            float th = Mathf.Atan2(y, x) + Mathf.Acos(Mathf.Clamp((l.l1 * l.l1 + len * len - l.l2 * l.l2) / (2 * l.l1 * len), -1, 1)); Vector3 k = h + dir * (Mathf.Cos(th) * l.l1) + Vector3.up * (Mathf.Sin(th) * l.l1); if (len < full) a = h + (dir * x + Vector3.up * y) * (len / full);
            Quaternion qh = Quaternion.FromToRotation(l.outward, dir), qf = Quaternion.FromToRotation(qh * (l.K - l.H), k - h) * qh, qt = Quaternion.FromToRotation(qf * (l.A - l.K), a - k) * qf, qs = Quaternion.FromToRotation(qt * (l.F - l.A), f - a) * qt;
            Set(l.hip, qh, h); Set(l.femur, qf, h); Set(l.tibia, qt, k); Set(l.tarsus, qs, a);
        }

        /// s: which side of X this arm sits on. role: +1 left, -1 right.
        void PoseArm(int g, float s, float role)
        {
            float t = time, op = operateNow, on = powerNow, go = Mathf.Clamp01(speed / 2.5f); bool right = role < 0; float mix = right ? 1 - .75f * go : .18f * Mathf.Max(0, Mathf.Sin(t * .55f)), curl = .25f + .2f * Mathf.Sin(t * 1.1f + role), point = 0;
            Vector3 high = Vector3.up * up, w = high + Vector3.LerpUnclamped(ReachW, TapW, mix), e = high + Vector3.LerpUnclamped(ReachE, TapE, mix), aim = Vector3.LerpUnclamped(ReachAim, TapAim, mix);
            w += new Vector3(.020f * Mathf.Sin(t * 1.1f + role), .026f * Mathf.Sin(t * 2.2f + role * 1.3f) + .03f * go * Mathf.Sin(phase * 4 * Mathf.PI + role), .022f * Mathf.Sin(t * 1.1f + 2 + role));
            if (op > .001f)
            {
                float slope = Mathf.Tan(lean * D), swipe = .16f * Mathf.Cos(tap * .455f), n = Mathf.Floor(tap), u = tap - n, m = Smooth(Mathf.Clamp01(u / .55f)), press = right ? Mathf.Sin(Mathf.PI * Mathf.Clamp01((u - .55f) / .4f)) : 0;
                Vector3 c = right ? Vector3.Lerp(TapSpot(n - 1, slope), TapSpot(n, slope), m) : new Vector3(.16f + .30f * Mathf.Sin(tap * .665f), up + 1.22f + swipe, .80f + Mathf.Max(0, slope * (swipe - .185f)));
                w = Vector3.Lerp(w, c + new Vector3(0, 0, .085f * press), op); e = Vector3.Lerp(e, new Vector3(1.06f, up + 1.16f, .50f), op); aim = Vector3.Lerp(aim, new Vector3(-.10f, right ? .05f : .22f, 1), op); curl += (.2f - curl) * op; point = right ? op : 0;
            }
            if (on < .999f) { w = Vector3.Lerp(new Vector3(.50f, up + 1.10f, 1.04f), w, on); e = Vector3.Lerp(new Vector3(1.02f, up + 1.12f, .42f), e, on); aim = Vector3.Lerp(new Vector3(-.25f, -.62f, .74f), aim, on); curl += (.9f - curl) * (1 - on); }

            Vector3 Mirror(Vector3 v) => new Vector3(v.x * s, v.y, v.z);
            Vector3 sh = restPos[upperArm[g]], e0 = restPos[foreArm[g]], w0 = restPos[hand[g]], d = Mirror(w) - sh; float len = Mathf.Clamp(d.magnitude, Mathf.Abs(UpperArm - Forearm) + .02f, (UpperArm + Forearm) * .998f); Vector3 dir = d.normalized, hint = Mirror(e) - sh, side = (hint - dir * Vector3.Dot(hint, dir)).normalized;
            float cos = Mathf.Clamp((UpperArm * UpperArm + len * len - Forearm * Forearm) / (2 * UpperArm * len), -1, 1); Vector3 el = sh + dir * (UpperArm * cos) + side * (UpperArm * Mathf.Sqrt(1 - cos * cos)), we = sh + dir * len;
            Vector3 n0 = Vector3.Cross(e0 - sh, w0 - e0), n1 = Vector3.Cross(el - sh, we - el), aim0 = (restRot[hand[g]] * Vector3.up).normalized; Pose body = pose[torso];
            void Place(int bone, Quaternion r, Vector3 at) => Set(bone, body.q * r, body.p + body.q * (at - restPos[torso]));
            Place(upperArm[g], Quaternion.LookRotation(el - sh, n1) * Quaternion.Inverse(Quaternion.LookRotation(e0 - sh, n0)), sh); Place(foreArm[g], Quaternion.LookRotation(we - el, n1) * Quaternion.Inverse(Quaternion.LookRotation(w0 - e0, n0)), el); Place(hand[g], Quaternion.LookRotation(Mirror(aim), Vector3.up) * Quaternion.Inverse(Quaternion.LookRotation(aim0, Vector3.up)), we);
            Vector3 lat = Vector3.Cross(Vector3.up, aim0).normalized;
            void Bend(int k, float angle) => Child(finger[g, k], Turn(lat, angle));
            Bend(0, -8 * curl * (1 - point)); Bend(1, -26 * curl * (1 - point)); Bend(2, -8 * curl - 14 * point); Bend(3, -26 * curl - 44 * point); Bend(4, 10 * curl + 8 * point); Bend(5, 16 * curl + 14 * point);
        }

        /// Where tap number n lands, on a screen tipped by the given slope.
        Vector3 TapSpot(float n, float slope) { float v = Spread(n, .754878f); return new Vector3(-.10f + .42f * Spread(n, .618034f), up + 1.27f + .40f * v, .84f + slope * (.40f * v - .135f)); }

        void WriteBones()
        {
            for (int i = 0; i < bones.Length; i++) if (posed[i] && bones[i] != null) bones[i].SetPositionAndRotation(pose[i].p * size, pose[i].q * restRot[i]);
        }
    }
}
