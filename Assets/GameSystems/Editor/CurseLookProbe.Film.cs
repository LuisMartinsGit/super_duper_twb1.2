// CurseLookProbe.Film.cs
// The orders of the curse look probe (CurseLookProbe.cs) that make a film of the running match, with
// its sound, by Unity's own encoder:
//
//         hud <on|off>                       the interface; the bars and numbers over the units stay
//         numbers <size>                     the damage numbers over the units in that size, or a film does not show them
//         loud <effects 0..1> <music 0..1>   until the run ends
//         film <name> [frames a second]      from now on every frame goes into Temp/curse-look/<name>.mp4 (1920 x 1080, the
//                                            middle of the game view), however long it takes to draw, until "cut". The game's
//                                            time runs by the frames of the film; timescale makes slow motion
//         roll <seconds>                     the film goes on for that long, by its own clock
//         till <group> <other> <metres> <at most>    ... until one of these is that near to one of the others
//         till <group> hurt <at most>        ... until one of them was hurt
//         till <group> gathered <0..1> <at most>     ... until the point of these Veilstingers has gathered that much
//         slow <speed> <seconds>             the game's time glides to that speed within so many seconds of the film
//         cut
//         cam <seconds> <x> <z> <distance> <yaw> <tilt> [height] [fov]
//                                            the camera glides there in so many seconds of the film (0: it stands there): it looks
//                                            at a point so high over the ground from so far away. Goes on while other orders run
//         raise <group> <faction> <unit> <count> <x> <z> <facing> [apart]    they stand there and are told nothing
//         ring <group> <faction> <unit> <count> <x> <z> <radius>             the same, round a place, looking at it
//         send <group> <x> <z> [attack]      they walk there; attack: and fight whoever they meet
//         strike <group> <victims> <nth>     they all go for that one of the others (-1: for the nearest)
//         halt <group>                       they stay where they are and strike nobody
//         tough <group> <health>
//         fell <group> <nth>                 that one dies
//         gone <group>                       all of them do
//         clean <x> <z> <radius>             no cursed ground there any more, and no blood
//         says <group>                       where they are and how they do, for the next take
//         over <group>                       creatures of the curse: how high they are, and what a click on them finds
//         select <group> <nth>               as if one had clicked on that one
//         trace <group> <seconds>            what drives the first of them, ten times a second
//
// Nothing here is part of the game.

using System.Collections;
using System.Collections.Generic;
using System.IO;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;
using TheWaningBorder.Audio;
using TheWaningBorder.CameraRig;
using TheWaningBorder.Core.Commands.Types;
using TheWaningBorder.Entities;

namespace TheWaningBorder.EditorTools
{
    public static partial class CurseLookProbe
    {
        static bool IsFilm(string order) => order == "hud" || order == "numbers" || order == "loud" || order == "film" || order == "roll" || order == "cut" || order == "cam" || order == "till" || order == "slow" || order == "strike"
            || order == "raise" || order == "ring" || order == "send" || order == "halt" || order == "tough" || order == "fell" || order == "gone" || order == "says" || order == "clean" || order == "trace" || order == "over" || order == "select";

        static IEnumerator Film(string[] p)
        {
            switch (p[0])
            {
                case "hud": Hud(p[1] == "on"); break;
                case "numbers": Numbers((int)F(p, 1)); break;
                case "loud": Loud(F(p, 1), F(p, 2)); break;
                case "film": Roll(p[1], p.Length > 2 ? (int)F(p, 2) : 60); break;
                case "roll":
                    for (int until = _frames + Mathf.RoundToInt(F(p, 1) * _rate); _encoder != null && _frames < until;) yield return null;
                    break;
                case "till":
                {
                    int until = _frames + Mathf.RoundToInt(F(p, p.Length - 1) * _rate), had = Left(p[1]);
                    while (_encoder != null && _frames < until
                        && !(p[2] == "hurt" ? Left(p[1]) < had : p[2] == "gathered" ? Gathered(p[1]) >= F(p, 3) : Apart(p[1], p[2]) <= F(p, 3))) yield return null;
                    _log.AppendLine($"{string.Join(" ", p)}: at {_frames / (float)_rate:F1} s{(_frames >= until ? ", did not happen" : "")}");
                    break;
                }
                case "slow":
                    _speedFrom = Time.timeScale;
                    _speedTo = F(p, 1);
                    _speedFor = Mathf.Max(0.001f, F(p, 2));
                    _speeding = 0f;
                    break;
                case "cut": yield return Cut(); break;
                case "cam":
                    Point(F(p, 1), new Pose
                    {
                        At = Ground(F(p, 2), F(p, 3)) + Vector3.up * (p.Length > 7 ? F(p, 7) : 0f),
                        Far = F(p, 4), Yaw = F(p, 5), Tilt = F(p, 6), Fov = p.Length > 8 ? F(p, 8) : GameCamera.fieldOfView,
                    });
                    break;
                case "raise": Stand(p, false); break;
                case "ring": Stand(p, true); break;
                case "send":
                {
                    float3 there = Ground(F(p, 2), F(p, 3));
                    foreach (var e in Of(p[1]))
                    {
                        if (Health(e) <= 0) continue;
                        TransientState.Clear<HoldPositionTag>(Em, e);
                        if (p.Length > 4) AttackMoveCommandHelper.Execute(Em, e, there);
                        else MoveCommandHelper.Execute(Em, e, there);
                    }
                    break;
                }
                case "strike":
                {
                    var of = Of(p[2]);
                    int nth = (int)F(p, 3);
                    if (nth < 0) nth = Nearest(Of(p[1]), of);
                    if (nth < 0 || nth >= of.Count || Health(of[nth]) <= 0) break;
                    foreach (var e in Of(p[1]))
                    {
                        if (Health(e) <= 0) continue;
                        TransientState.Clear<HoldPositionTag>(Em, e);
                        AttackCommandHelper.Execute(Em, e, of[nth]);
                    }
                    break;
                }
                case "over":
                {
                    Vector3 right = GameCamera.transform.right;
                    foreach (var e in Of(p[1]))
                    {
                        if (Health(e) <= 0 || !TheWaningBorder.Rendering.CurseCreatureView.TryTop(e, out float high)) continue;
                        Vector3 at = Em.GetComponentData<LocalTransform>(e).Position;
                        float wide = Em.GetComponentData<Radius>(e).Value;
                        int it = 0, other = 0, all = 0;
                        var others = new HashSet<string>();
                        for (float up = 0.15f; up < 0.8f; up += 0.15f)
                            for (float side = -1f; side <= 1f; side += 0.5f)
                            {
                                var found = Under(at + Vector3.up * (up * high) + right * (side * wide));
                                all++;
                                if (found == e) it++;
                                else if (found != Entity.Null)
                                {
                                    other++;
                                    others.Add($"{(Em.HasComponent<UnitTypeId>(found) ? Em.GetComponentData<UnitTypeId>(found).Value.ToString() : Em.HasComponent<BuildingTag>(found) ? "a building" : "something")} at {Em.GetComponentData<LocalTransform>(found).Position.xz}");
                                }
                            }
                        string box = TheWaningBorder.Rendering.EntityViewManager.Instance.TryGetView(e, out var view) && view.TryGetComponent<BoxCollider>(out var b) ? $"box {b.size.x:F1} x {b.size.y:F1} x {b.size.z:F1}" : "NO BOX";
                        _log.AppendLine($"{p[1]}: {high:F2} m high, {wide:F2} m wide to each side, {box}; of {all} clicks on it {it} find it, {other} another, {all - it - other} the ground {string.Join("; ", others)}");
                    }
                    break;
                }
                case "select":
                {
                    var of = Of(p[1]);
                    int nth = (int)F(p, 2);
                    TheWaningBorder.Input.SelectionSystem.ClearSelection();
                    if (nth < of.Count) TheWaningBorder.Input.SelectionSystem.AddToSelection(of[nth]);
                    break;
                }
                case "halt": foreach (var e in Of(p[1])) if (Health(e) > 0) Hold(e); break;
                case "tough": foreach (var e in Of(p[1])) if (Health(e) > 0) Em.SetComponentData(e, new Health { Value = (int)F(p, 2), Max = (int)F(p, 2) }); break;
                case "fell":
                {
                    var of = Of(p[1]);
                    int nth = (int)F(p, 2);
                    if (nth < of.Count && Health(of[nth]) > 0) Em.SetComponentData(of[nth], new Health { Value = 0, Max = Em.GetComponentData<Health>(of[nth]).Max });
                    break;
                }
                case "gone": Clear(Of(p[1])); break;
                case "clean":
                    TheWaningBorder.Border.CurseGroundSystem.ClearDisk(Ground(F(p, 1), F(p, 2)), F(p, 3));
                    TheWaningBorder.Influence.BloodMap.Drain(F(p, 1), F(p, 2), F(p, 3));
                    break;
                case "trace":
                {
                    for (float until = Time.time + F(p, 2); Time.time < until;)
                    {
                        var of = Of(p[1]);
                        if (of.Count > 0 && Health(of[0]) > 0) _log.AppendLine(State(of[0]));
                        yield return new WaitForSeconds(0.1f);
                    }
                    break;
                }
                case "says":
                {
                    int alive = 0, hp = 0;
                    float3 mid = float3.zero;
                    foreach (var e in Of(p[1]))
                    {
                        if (Health(e) <= 0) continue;
                        alive++;
                        hp += Health(e);
                        mid += Em.GetComponentData<LocalTransform>(e).Position;
                    }
                    if (alive > 0) mid /= alive;
                    _log.AppendLine($"{p[1]}: {alive} of {Of(p[1]).Count}, {hp} hp, round ({mid.x:F1}, {mid.z:F1}), film at {(_rate > 0 ? _frames / (float)_rate : 0f):F1} s");
                    break;
                }
            }
        }

        // ─── Who is in it ─────────────────────────────────────────────────

        static readonly Dictionary<string, List<Entity>> _cast = new Dictionary<string, List<Entity>>();

        static List<Entity> Of(string group) => _cast.TryGetValue(group, out var of) ? of : _cast[group] = new List<Entity>();

        static int Left(string group)
        {
            int hp = 0;
            foreach (var e in Of(group)) hp += Health(e);
            return hp;
        }

        static float Gathered(string group)
        {
            float most = 0f;
            foreach (var e in Of(group))
                if (Health(e) > 0 && Em.HasComponent<VeilstingerLink>(e)) most = Mathf.Max(most, Em.GetComponentData<VeilstingerLink>(e).Charge);
            return most;
        }

        /// <summary>How far the nearest two of the groups are from each other.</summary>
        static float Apart(string a, string b)
        {
            float least = float.MaxValue;
            foreach (var one in Of(a))
            {
                if (Health(one) <= 0) continue;
                float2 at = Em.GetComponentData<LocalTransform>(one).Position.xz;
                foreach (var other in Of(b))
                    if (Health(other) > 0) least = Mathf.Min(least, math.distance(at, Em.GetComponentData<LocalTransform>(other).Position.xz));
            }
            return least;
        }

        /// <summary>Which of the others is nearest to the first of these.</summary>
        static int Nearest(List<Entity> to, List<Entity> of)
        {
            int best = -1;
            if (to.Count == 0 || Health(to[0]) <= 0) return best;
            float2 at = Em.GetComponentData<LocalTransform>(to[0]).Position.xz;
            float least = float.MaxValue;
            for (int i = 0; i < of.Count; i++)
            {
                if (Health(of[i]) <= 0) continue;
                float d = math.distance(at, Em.GetComponentData<LocalTransform>(of[i]).Position.xz);
                if (d < least) { least = d; best = i; }
            }
            return best;
        }

        /// <summary>What drives a unit just now, in one line.</summary>
        static string State(Entity e)
        {
            var at = Em.GetComponentData<LocalTransform>(e).Position;
            var target = Em.HasComponent<Target>(e) ? Em.GetComponentData<Target>(e).Value : Entity.Null;
            var dest = Em.HasComponent<DesiredDestination>(e) ? Em.GetComponentData<DesiredDestination>(e) : default;
            var t = $"  {Time.time:F2}: at ({at.x:F1}, {at.y:F1}, {at.z:F1})";
            t += target == Entity.Null || !Em.Exists(target) ? ", no target" : $", target {math.distance(at.xz, Em.GetComponentData<LocalTransform>(target).Position.xz):F1} m off";
            t += dest.Has == 0 ? ", goes nowhere" : $", goes to ({dest.Position.x:F1}, {dest.Position.z:F1})";
            if (TransientState.Active<HoldPositionTag>(Em, e)) t += ", holds";
            if (TransientState.Active<Fortified>(Em, e)) t += $", held {Em.GetComponentData<Fortified>(e).TimeRemaining:F1} s";
            if (Em.HasComponent<CurseRising>(e)) t += $", rising {Em.GetComponentData<CurseRising>(e).Left:F1} s";
            if (TransientState.Active<AttackMoveTag>(Em, e)) t += ", attack-moves";
            if (TransientState.Active<UserMoveOrder>(Em, e)) t += ", ordered";
            if (TransientState.Active<AttackCommand>(Em, e)) t += ", attack order";
            if (TransientState.Active<UnitStance>(Em, e)) t += $", {Em.GetComponentData<UnitStance>(e).Value}";
            if (TransientState.Active<GuardPoint>(Em, e)) { var g = Em.GetComponentData<GuardPoint>(e); t += $", guards ({g.Position.x:F1}, {g.Position.z:F1}) {g.Has}"; }
            if (Em.HasComponent<VeilstingerState>(e)) { var v = Em.GetComponentData<VeilstingerState>(e); t += $", reach {v.MinRange:F0} to {v.MaxRange:F0}, ready in {v.CooldownTimer:F1}, aims {v.AimTimer:F1}"; }
            return t;
        }

        static void Stand(string[] p, bool ring)
        {
            var side = (Faction)System.Enum.Parse(typeof(Faction), p[2]);
            int count = (int)F(p, 4);
            float2 at = new float2(F(p, 5), F(p, 6));
            float by = F(p, 7);
            if (!ring)
            {
                float turn = by * Mathf.Deg2Rad;
                Of(p[1]).AddRange(Raise(p[3], count, at, new float2(Mathf.Sin(turn), Mathf.Cos(turn)), side, p.Length > 8 ? F(p, 8) : 1.7f));
                return;
            }
            for (int i = 0; i < count; i++)
            {
                float turn = i * Mathf.PI * 2f / count;
                float2 way = new float2(Mathf.Sin(turn), Mathf.Cos(turn));
                Of(p[1]).AddRange(Raise(p[3], 1, at + way * by, -way, side));
            }
        }

        // ─── The interface and the sound ──────────────────────────────────

        static readonly List<Behaviour> _off = new List<Behaviour>();
        static float _effects = -1f, _music;

        static void Hud(bool on)
        {
            foreach (var b in _off) if (b != null) b.enabled = true;
            _off.Clear();
            if (on) return;
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (c.isRootCanvas && c.enabled && c.renderMode != RenderMode.WorldSpace && c.name != "DamageNumbers-Canvas" && c.name != "FloatingHealthBars-Canvas") _off.Add(c);
            foreach (var b in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                if (b.enabled && b.GetType().Name == "DebugLogOverlay") _off.Add(b);
            foreach (var b in _off) b.enabled = false;
        }

        static readonly System.Reflection.FieldInfo NumberSize = typeof(TheWaningBorder.UI.Ingame.DamageNumbersUI).GetField("fontSize", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        static int _numbers;

        /// <summary>0: as it was.</summary>
        static void Numbers(int size)
        {
            var shown = Object.FindFirstObjectByType<TheWaningBorder.UI.Ingame.DamageNumbersUI>();
            if (shown == null || size == 0 && _numbers == 0) return;
            if (_numbers == 0) _numbers = (int)NumberSize.GetValue(shown);
            NumberSize.SetValue(shown, size > 0 ? size : _numbers);
            // Those it has made already.
            foreach (var text in shown.GetComponentsInChildren<TMPro.TMP_Text>(true)) text.fontSize = size > 0 ? size : _numbers;
            if (size == 0) _numbers = 0;
        }

        static void Loud(float effects, float music)
        {
            if (_effects < 0f)
            {
                _effects = TheWaningBorder.Core.Config.PlayerProfile.EffectsVolume / 100f;
                _music = MusicManager.GetVolume();
            }
            GameSounds.SetVolume(effects);
            MusicManager.SetVolume(music);
        }

        // ─── The camera ───────────────────────────────────────────────────

        struct Pose
        {
            public Vector3 At;
            public float Far, Yaw, Tilt, Fov;

            public static Pose Between(in Pose a, in Pose b, float t) => new Pose
            {
                At = Vector3.Lerp(a.At, b.At, t), Far = Mathf.Lerp(a.Far, b.Far, t), Yaw = Mathf.Lerp(a.Yaw, b.Yaw, t), Tilt = Mathf.Lerp(a.Tilt, b.Tilt, t), Fov = Mathf.Lerp(a.Fov, b.Fov, t),
            };
        }

        static Pose _pose, _fromPose, _toPose;
        static float _glide, _glided;
        static float _fovBefore = -1f;
        static float _speedFrom, _speedTo, _speedFor, _speeding = 1f;

        static void Point(float seconds, Pose to)
        {
            if (_fovBefore < 0f) _fovBefore = GameCamera.fieldOfView;
            foreach (var rig in Object.FindObjectsByType<CameraController>(FindObjectsSortMode.None)) rig.enabled = false;
            _fromPose = _pose;
            _toPose = to;
            _glide = seconds;
            _glided = 0f;
            if (seconds <= 0f) { _pose = to; Aim(); }
        }

        /// <summary>One frame of the film on: after it was taken, so that everything that looks at the camera in the next one finds it in its place.</summary>
        static void Glide(float dt)
        {
            if (_glide <= 0f || _glided >= _glide) return;
            _glided = Mathf.Min(_glide, _glided + dt);
            float t = _glided / _glide;
            _pose = Pose.Between(in _fromPose, in _toPose, t * t * t * (t * (t * 6f - 15f) + 10f));
            Aim();
        }

        static void Speed(float dt)
        {
            if (_speedFor <= 0f) return;
            _speeding = Mathf.Min(_speedFor, _speeding + dt);
            float t = _speeding / _speedFor;
            Time.timeScale = Mathf.Lerp(_speedFrom, _speedTo, t * t * (3f - 2f * t));
            if (_speeding >= _speedFor) _speedFor = 0f;
        }

        static void Aim()
        {
            var way = Quaternion.Euler(_pose.Tilt, _pose.Yaw, 0f);
            Vector3 eye = _pose.At - way * Vector3.forward * _pose.Far;
            eye.y = Mathf.Max(eye.y, Ground(eye.x, eye.z).y + 0.5f);
            GameCamera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(_pose.At - eye));
            GameCamera.fieldOfView = _pose.Fov;
        }

        // ─── The film ─────────────────────────────────────────────────────

        const int Wide = 1920, High = 1080;
        static MediaEncoder _encoder;
        static RenderTexture _screen, _frame;
        static Texture2D _read;
        static int _frames, _rate, _channels;
        static bool _muted, _stopFilm;
        static string _film;
        static float _filmBegan;
        static double _loudest;

        static void Roll(string name, int rate)
        {
            if (_encoder != null) { _log.AppendLine("film: one is running"); return; }
            _film = Path.GetFullPath($"{Dir}/{name}.mp4");
            File.Delete(_film);
            _rate = rate;
            _frames = 0;
            _stopFilm = false;
            _loudest = 0;
            _filmBegan = Time.realtimeSinceStartup;
            _channels = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2;
            _muted = EditorUtility.audioMasterMute;
            EditorUtility.audioMasterMute = false;
            var video = new VideoTrackEncoderAttributes(new H264EncoderAttributes { gopSize = 30, numConsecutiveBFrames = 2, profile = VideoEncodingProfile.H264High })
            {
                frameRate = new MediaRational(rate), width = Wide, height = High, includeAlpha = false, targetBitRate = 50000000,
            };
            var audio = new AudioTrackAttributes { sampleRate = new MediaRational(AudioSettings.outputSampleRate), channelCount = (ushort)_channels, language = "" };
            _encoder = new MediaEncoder(_film, video, audio);
            // What is on the screen is ready to be seen: it goes through as it is.
            _screen = new RenderTexture(Screen.width, Screen.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            _frame = new RenderTexture(Wide, High, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            _read = new Texture2D(Wide, High, TextureFormat.RGBA32, false, true);
            Time.captureDeltaTime = 1f / rate;
            Record(true);
            EditorApplication.playModeStateChanged += Leave;
            Object.FindFirstObjectByType<CameraController>(FindObjectsInactive.Include).StartCoroutine(Take());
        }

        static IEnumerator Take()
        {
            var end = new WaitForEndOfFrame();
            while (!_stopFilm)
            {
                yield return end;
                // Out of memory, for one: then this film is over, and the run goes on.
                try { Frame(); }
                catch (System.Exception x) { _log.AppendLine($"film {_film} broke off after {_frames} frames: {x.Message}"); break; }
                Glide(1f / _rate);
                Speed(1f / _rate);
            }
            Close();
            _screen.Release();
            _frame.Release();
            Object.Destroy(_screen);
            Object.Destroy(_frame);
            Object.Destroy(_read);
            EditorUtility.audioMasterMute = _muted;
        }

        static void Close()
        {
            EditorApplication.playModeStateChanged -= Leave;
            Record(false);
            Time.captureDeltaTime = 0f;
            try { _encoder?.Dispose(); }
            catch (System.Exception x) { _log.AppendLine($"film {_film} could not be closed: {x.Message}"); }
            _encoder = null;
        }

        /// <summary>The match is left in the middle of a film.</summary>
        static void Leave(PlayModeStateChange to)
        {
            if (to == PlayModeStateChange.ExitingPlayMode) Close();
        }

        /// <summary>Unity goes on recording over the end of a match and over a reload of the scripts, and a second start is an error.
        /// Not known (the first time): then it may be on.</summary>
        static void Record(bool on)
        {
            const string key = "TWB.CurseLookProbe.Recording";
            int was = SessionState.GetInt(key, -1);
            if (was != 0) AudioRenderer.Stop();
            if (on) AudioRenderer.Start();
            SessionState.SetInt(key, on ? 1 : 0);
        }

        static void Frame()
        {
            ScreenCapture.CaptureScreenshotIntoRenderTexture(_screen);
            float want = (float)Wide / High, have = (float)_screen.width / _screen.height;
            var scale = have > want ? new Vector2(want / have, 1f) : new Vector2(1f, have / want);
            var from = (Vector2.one - scale) * 0.5f;
            // It stands on its head there.
            Graphics.Blit(_screen, _frame, new Vector2(scale.x, -scale.y), new Vector2(from.x, 1f - from.y));
            var was = RenderTexture.active;
            RenderTexture.active = _frame;
            _read.ReadPixels(new Rect(0, 0, Wide, High), 0, 0, false);
            RenderTexture.active = was;
            if (!_encoder.AddFrame(_read)) throw new System.InvalidOperationException("no more pictures go in");

            int n = AudioRenderer.GetSampleCountForCaptureFrame();
            using (var heard = new NativeArray<float>(n * _channels, Allocator.Temp))
            {
                AudioRenderer.Render(heard);
                for (int i = 0; i < heard.Length; i += 7) _loudest = System.Math.Max(_loudest, System.Math.Abs(heard[i]));
                _encoder.AddSamples(heard);
            }
            _frames++;
        }

        static IEnumerator Cut()
        {
            if (_encoder == null) yield break;
            _stopFilm = true;
            while (_encoder != null) yield return null;
            _log.AppendLine($"film {Path.GetFileName(_film)}: {_frames / (float)_rate:F1} s, {new FileInfo(_film).Length / 1048576f:F0} MB, made in {Time.realtimeSinceStartup - _filmBegan:F0} s, loudest {_loudest:F2}");
        }

        /// <summary>The run is over: everything as it was.</summary>
        static void EndFilm()
        {
            _stopFilm = true;
            Hud(true);
            Numbers(0);
            if (_effects >= 0f) { GameSounds.SetVolume(_effects); MusicManager.SetVolume(_music); _effects = -1f; }
            if (_fovBefore >= 0f && GameCamera != null) { GameCamera.fieldOfView = _fovBefore; _fovBefore = -1f; }
            _glide = 0f;
            _speedFor = 0f;
        }
    }
}
