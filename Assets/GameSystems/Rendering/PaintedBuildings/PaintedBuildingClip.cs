// PaintedBuildingClip.cs
// How a painted building falls, or how it is built (docs/Design/Art_Direction.md
// § 6.8): Resources/PaintedBuildings/<id>_fall and <id>_build, a few MB each.
// Read when the first building of the kind needs it, unpacked beside the game,
// shared by all that need it, and let go when nobody has for a while.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TheWaningBorder.Rendering
{
    public sealed class PaintedBuildingClip
    {
        public const string Folder = "PaintedBuildings/";
        private const float Forgotten = 45f;                    // seconds nobody has needed it

        public enum State { Loading, Ready, Missing }

        public string Name { get; private set; }
        public State Now { get; private set; }
        public Mesh Body { get; private set; }
        public Mesh Cloth { get; private set; }
        public Texture2D Pieces { get; private set; }
        /// <summary>Rising: how every piece comes.</summary>
        public Texture2D Plan { get; private set; }
        /// <summary>The ground round the foot (red) and in the shade of the building in each of its states (green).</summary>
        public Texture2D[] Ground { get; private set; }
        public PaintedFallData Fall { get; private set; }
        public PaintedRiseData Rise { get; private set; }

        private static readonly Dictionary<string, PaintedBuildingClip> _all = new Dictionary<string, PaintedBuildingClip>();
        private static readonly List<PaintedBuildingClip> _drop = new List<PaintedBuildingClip>();

        private int _users;
        private float _last;
        private ResourceRequest _request;
        private Task<Unpacked> _task;

        /// <summary>Everything that can be made away from the main thread.</summary>
        private sealed class Unpacked
        {
            public PaintedBuildingMesh.Raw Body, Cloth;
            public Color[] Table, Plan;
            public int TableHeight, PlanHeight;
            public int[] Ring, Shades;
            public PaintedFallData Fall;
            public PaintedRiseData Rise;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Begin()
        {
            _all.Clear();
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
        }

        private static void OnSceneUnloaded(Scene _) => LetGo(0f);

        /// <summary>The clip, loading if need be. Every Take needs its Drop.</summary>
        public static PaintedBuildingClip Take(string name)
        {
            LetGo(Forgotten);
            if (!_all.TryGetValue(name, out var clip))
            {
                clip = new PaintedBuildingClip { Name = name, _request = Resources.LoadAsync<TextAsset>(Folder + name) };
                _all[name] = clip;
            }
            clip._users++;
            clip._last = Time.unscaledTime;
            return clip;
        }

        public void Drop()
        {
            _users = Mathf.Max(0, _users - 1);
            _last = Time.unscaledTime;
        }

        private static void LetGo(float after)
        {
            _drop.Clear();
            foreach (var clip in _all.Values)
                if (clip._users == 0 && clip.Now != State.Loading && Time.unscaledTime - clip._last >= after) _drop.Add(clip);
            foreach (var clip in _drop)
            {
                _all.Remove(clip.Name);
                clip.Free();
            }
        }

        private void Free()
        {
            if (Body != null) Object.Destroy(Body);
            if (Cloth != null) Object.Destroy(Cloth);
            if (Pieces != null) Object.Destroy(Pieces);
            if (Plan != null) Object.Destroy(Plan);
            if (Ground != null) foreach (var g in Ground) if (g != null) Object.Destroy(g);
            Now = State.Missing;
        }

        /// <summary>Called by whoever waits for it, every frame. True once it is there.</summary>
        public bool Poll()
        {
            if (Now == State.Ready) return true;
            if (Now == State.Missing) return false;
            if (_request != null)
            {
                if (!_request.isDone) return false;
                var file = _request.asset as TextAsset;
                _request = null;
                if (file == null)
                {
                    Debug.LogError($"[PaintedBuildingClip] Resources/{Folder}{Name}.bytes is missing - its buildings neither fall nor rise in the painted way.");
                    Now = State.Missing;
                    return false;
                }
                byte[] bytes = file.bytes;
                Resources.UnloadAsset(file);
                _task = Task.Run(() => Unpack(bytes));
                return false;
            }
            if (!_task.IsCompleted) return false;
            if (_task.IsFaulted)
            {
                Debug.LogError($"[PaintedBuildingClip] {Name} could not be read: {_task.Exception?.GetBaseException().Message}");
                Now = State.Missing;
                _task = null;
                return false;
            }
            Finish(_task.Result);
            _task = null;
            Now = State.Ready;
            return true;
        }

        private static Unpacked Unpack(byte[] bytes)
        {
            var file = PaintedBuildingFile.Read(bytes);
            var made = new Unpacked { Ring = file.Whole("ring"), Shades = file.Whole("shades") };
            made.Table = PaintedBuildingMesh.Table(file, null, out made.TableHeight);
            if (file.Has("plan"))
            {
                made.Body = PaintedBuildingMesh.Assemble(file, "", PaintedBuildingMesh.Use.Rising);
                made.Plan = PaintedRiseData.PlanTable(file.Numbers("plan"), out made.PlanHeight);
                made.Rise = new PaintedRiseData(file);
            }
            else
            {
                made.Body = PaintedBuildingMesh.Assemble(file, "", PaintedBuildingMesh.Use.Falling);
                if (file.Has("cloth.id")) made.Cloth = PaintedBuildingMesh.Assemble(file, "cloth.", PaintedBuildingMesh.Use.Cloth);
                made.Fall = new PaintedFallData(file);
            }
            return made;
        }

        private void Finish(Unpacked made)
        {
            // What falls or flies leaves its place; it stays within a few metres of the plot.
            Body = PaintedBuildingMesh.Make(made.Body, Name, 7f, false);
            if (made.Cloth != null) Cloth = PaintedBuildingMesh.Make(made.Cloth, Name + " cloth", 7f, false);
            Pieces = PaintedBuildingMesh.Texels(Name + " pieces", PaintedBuildingMesh.TableWidth, made.TableHeight, made.Table, true);
            if (made.Plan != null) Plan = PaintedBuildingMesh.Texels(Name + " plan", PaintedRiseData.PlanWidth, made.PlanHeight, made.Plan, true);
            int one = made.Ring.Length;
            Ground = new Texture2D[made.Shades.Length / one];
            for (int i = 0; i < Ground.Length; i++) Ground[i] = PaintedBuildingMesh.GroundPicture($"{Name} ground {i}", made.Ring, made.Shades, i * one, true);
            Fall = made.Fall;
            Rise = made.Rise;
        }
    }
}
