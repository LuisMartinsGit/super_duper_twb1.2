// CurseField.cs
// Where the curse is, for everything that draws it (docs/Design/Art_Direction.md
// § 6.6). CurseGroundSystem's triangles are the truth - the same ones that
// hurt - and this turns them into one smooth field on the GPU:
//   _TWBCurseField  metres to the curse's edge (+ inside, - outside), before
//                   and after the last change, and whether it waits here for a
//                   wall of light
//   _TWBCurseInfo   how far it has climbed ground nobody can walk on (cliffs,
//                   outcrops, deep water) before / after, how much open clean
//                   ground lies about, and where one can walk at all
// Every shader reads them through Shaders/Curse/TWBCurseField.hlsl. The colours
// are Resources/Curse.mat's, published as globals from here, so ground, water,
// rock and standing crystal are tuned in one place (live in the Editor).
//
// THE DRAWN EDGE IS THE DAMAGE EDGE: the very sides of the triangles, at any
// angle. Near them a texel holds its true distance to the nearest one, and so
// the line between the texels is that side; only its corners come out a little
// rounded (a hand's breadth on average, never half a metre). The one exception is
// a hole of one or two clean triangles: it is drawn sealed, because there is no
// room in it to stand clear.
//
// The front glides to its new place, from wherever it is at that moment. Where a
// ward's pulse took the ground, its wave runs over it, and drives a wall of light
// before it (Push): the crystal stands until that has come and ends right up
// against it, and what is before the wall is shoved on and heaped up (TWBC_PushAt,
// for the crystal's shaders).
//
// Worked out by one Burst job, off the main thread, when the cells change (at
// most every creep step). Presentation only: the simulation never reads it.

using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.SceneManagement;
using TheWaningBorder.Border;
using TheWaningBorder.Core.Maps;
using TheWaningBorder.World.Terrain;

namespace TheWaningBorder.Rendering
{
    [DefaultExecutionOrder(2001)]
    public sealed class CurseField : MonoBehaviour
    {
        /// <summary>A shard on the edge: where it stands, how big, which of the kinds.</summary>
        public struct Tooth
        {
            public float2 At;
            public float Size;
            public int Pick;
        }

        /// <summary>Side of the squares CurseGrowth plants and draws by, metres.</summary>
        public const float ChunkSize = 48f;
        /// <summary>Side of one tile of the crystal layer as it lies in the world, metres: how coarse
        /// the crystal is. Tiles lie on whole multiples of it, for the shaders to find them by.</summary>
        public const float TileSize = 16f;

        /// <summary>What the pulses of a ward, or a Cleanse Pulse, drive over the ground, from its middle outward: the wave, which takes
        /// what has grown inside its circle, and from where that finds it standing, the wall of light, which pushes the curse before
        /// it. Drive says where to, Push hands it over; it sets out as soon as what it takes is drawn.</summary>
        public sealed class Wall
        {
            /// <summary>Seconds from where it comes to rest until the crystal before it has settled again.</summary>
            public const float Settles = 0.4f;
            /// <summary>Metres that a triangle its pulse took may reach beyond where it ends.</summary>
            public const float Beyond = 1.5f;

            public Vector2 At;
            private float _from, _to, _begins, _ends, _force;               // metres from the middle; by the match's clock; 0..1
            private float _since, _runs = 1f, _far;                         // the wave that brings it: when that began, how long it runs; the farthest it has been
            private float _pushed, _reared, _took;                          // what was left of the last push when this one began, and when that was

            /// <summary>What it has been told to do next: from where, to where; when the wave that brings it began and how long that runs;
            /// how hard, and how long it takes itself.</summary>
            private struct Order { public float From, To, Since, Runs, Force, Seconds, PerMetre; }
            private Order _asked, _worked;                                  // the last one; the one that the field knows which is being worked out
            internal bool Asked, InJob;
            internal int Frame;

            /// <summary>It has been told to go on, but what it takes is not drawn yet.</summary>
            public bool Waits => Asked || InJob;
            public float Begins => _begins;
            public float Ends => _ends;

            /// <summary>It stands so many metres out, and has for long.</summary>
            public void Rest(Vector2 at, float to)
            {
                At = at;
                _from = _to = _far = to;
                _begins = _ends = _took = 0f;
                _force = _pushed = _reared = 0f;
                Asked = InJob = false;
            }

            /// <summary>The next pulse: its wave began at since and runs to so many metres in so many seconds. From so many metres on it
            /// drives the wall before it, or from where that is, if it is still on its way; seconds and perMetre: how long that takes.</summary>
            public void Drive(float from, float to, float force, float since, float runs, float seconds, float perMetre)
            {
                _asked = new Order { From = from, To = to, Since = since, Runs = Mathf.Max(runs, 0.01f), Force = force, Seconds = seconds, PerMetre = perMetre };
                Asked = true;
            }

            /// <summary>A new field is being worked out, and knows of it.</summary>
            internal void Take()
            {
                if (!Asked) return;
                _worked = _asked;
                Asked = false;
                InJob = true;
            }

            /// <summary>It sets out. One that is still on its way goes on from where it is.</summary>
            public void SetOut(float now)
            {
                if (!Waits) return;
                var next = InJob ? _worked : _asked;
                if (InJob) InJob = false;
                else Asked = false;
                float here = Come(now);
                bool under = now > _begins && now < _ends;
                _pushed = Pushes(now);
                _reared = Rears(now);
                _took = now;
                _far = Mathf.Max(_far, here);
                _from = under ? here : next.From;
                _to = Mathf.Max(next.To, _from);
                _since = next.Since;
                _runs = next.Runs;
                _begins = under ? now : Mathf.Max(now, next.Since + WardWave.Arrives(_from / Mathf.Max(_to, 0.01f)) / WardWave.Whole * next.Runs);
                _ends = _begins + next.Seconds + next.PerMetre * (_to - _from);
                _force = next.Force;
            }

            /// <summary>So far it goes, and from where on it takes the curse: what the job has to know of it. One that has come to its end
            /// takes no more.</summary>
            internal float Reach => InJob ? Mathf.Max(_worked.To, _to) : _to;
            internal float Takes(float at) => InJob ? -1f : at < _ends ? Come(at) - 0.5f : float.MaxValue;

            /// <summary>So far the curse has given way by then: to where it has come, and while it settles there, as far beyond that as its
            /// pulse may have reached.</summary>
            internal float Clears(float at) => Come(at) + (Beyond + 0.1f) * Soft(_ends - 0.2f, _ends + Settles, at);

            /// <summary>Metres it has come by then: with the wave to where it stood, and on from there fast at first, and ever slower, for
            /// it has more and more before it.</summary>
            public float Come(float at)
            {
                if (at < _begins) return Mathf.Min(_from, _to * WardWave.Front((at - _since) / _runs * WardWave.Whole));
                float left = 1f - Mathf.Clamp01((at - _begins) / Mathf.Max(_ends - _begins, 0.01f));
                return Mathf.Lerp(_to, _from, left * left);
            }

            /// <summary>The farthest it has been by then. No wall stands beyond that.</summary>
            public float Far(float at) => Mathf.Max(_far, Come(at));

            /// <summary>How hard it pushes then, 0..1.</summary>
            public float Pushes(float at)
            {
                float since = at - _begins, now = since <= 0f ? 0f : _force * Mathf.Clamp01(since / 0.07f) * Mathf.Clamp01(1f - since / (_ends - _begins + Settles));
                return Mathf.Max(now, _pushed * Left(at));
            }

            /// <summary>How high it has reared up then, 0..1: at once, for as long as it is on its way, and then it sinks back.</summary>
            public float Rears(float at)
            {
                float since = at - _begins, now = since <= 0f ? 0f : (0.55f + 0.45f * _force) * Soft(0f, 0.14f, since) * (1f - Soft(0.7f * (_ends - _begins), _ends - _begins + Settles, since));
                return Mathf.Max(now, _reared * Left(at));
            }

            private float Left(float at) => Mathf.Clamp01(1f - (at - _took) / 0.3f);
            private static float Soft(float from, float to, float x) { x = Mathf.Clamp01((x - from) / Mathf.Max(to - from, 1e-4f)); return x * x * (3f - 2f * x); }
        }

        /// <summary>What the job knows of one: the curse has given way so far when the new field is there, and it takes that from Takes to
        /// Reach.</summary>
        private struct Driven { public float2 At; public float Come, Takes, Reach; }

        private const float MostTexels = 1.1e6f;    // of the field: half a metre each up to a map of 512 m, a metre on one of 1024 m
        private const float MorphSeconds = 0.8f;    // the front's glide to its new place
        private const float Soon = 0.03f;           // a new field lands about two frames after it was asked for
        private const int MostWalls = 8;            // TWBC_WALLS in TWBCurseField.hlsl
        private const string LookResource = "Curse";

        private static readonly int FieldId = Shader.PropertyToID("_TWBCurseField");
        private static readonly int InfoId = Shader.PropertyToID("_TWBCurseInfo");
        private static readonly int RectId = Shader.PropertyToID("_TWBCurseST");
        private static readonly int StateId = Shader.PropertyToID("_TWBCurseState");
        private static readonly int WallsId = Shader.PropertyToID("_TWBCurseWall");
        private static readonly int MapId = Shader.PropertyToID("_TWBCurseMap");
        private static readonly int HeightId = Shader.PropertyToID("_TWBCurseHeight");
        private static readonly int HeightRectId = Shader.PropertyToID("_TWBCurseHeightST");
        private static readonly int HeightSpanId = Shader.PropertyToID("_TWBCurseHeightSpan");
        private static readonly int CrustDataId = Shader.PropertyToID("_TWBCurseCrustData");
        private static readonly int DeepId = Shader.PropertyToID("_TWBCurseDeep");
        private static readonly int BodyId = Shader.PropertyToID("_TWBCurseBody");
        private static readonly int TipId = Shader.PropertyToID("_TWBCurseTip");
        private static readonly int GlowId = Shader.PropertyToID("_TWBCurseGlow");
        private static readonly int EdgeId = Shader.PropertyToID("_TWBCurseEdge");
        private static readonly int GroundId = Shader.PropertyToID("_TWBCurseGround");

        public static CurseField Instance { get; private set; }

        /// <summary>Bumped when a new field is on screen; CurseGrowth follows it.</summary>
        public int Version { get; private set; }
        /// <summary>There is curse on the map (or its last trace is still fading).</summary>
        public bool Live { get; private set; }

        private Material _look;
        private Texture2D _field, _info;
        private CurseLattice _lattice;
        private int _w, _h, _chunksX, _chunksZ;
        private float _texel;                       // metres
        private float2 _origin;
        private int _seenVersion = int.MinValue, _seenMask = int.MinValue, _due;    // _due: the frame in which a change is taken in
        private int _cursed;
        private float _clock, _ahead, _until;       // seconds since the change on screen was seen, and since the one that is being worked out; when all of it is through
        private bool _shownOnce;
        private readonly System.Collections.Generic.List<Wall> _walls = new System.Collections.Generic.List<Wall>();
        private readonly Vector4[] _wallsNow = new Vector4[MostWalls];
        private bool[] _squares;
        private int _tilesX, _tilesZ;
        private int2 _firstTile;

        private NativeArray<byte> _cells;           // by triangle: 1 where it is cursed
        private NativeArray<float2> _corners;       // the lattice's, from the field's own corner
        private NativeArray<byte> _walk;            // by texel: 1 where one can walk
        private NativeArray<int> _cellAt;           // by texel: the triangle its middle lies in
        private NativeArray<Driven> _driven;
        private NativeArray<float2> _shown, _next;  // metres to the edge, climb
        private NativeArray<half4> _fieldTexels;
        private NativeArray<Color32> _infoTexels;
        private NativeArray<byte> _chunks, _tiles;
        private NativeList<Tooth> _teeth;
        private NativeArray<byte> _kinds;
        private NativeArray<int> _columns, _stack;
        private NativeArray<float> _a, _b, _c;
        private JobHandle _job;
        private bool _running;

        // ─── Auto-mount on gameplay scenes ────────────────────────────────
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // Edit mode: these hooks subscribe in Play and stay subscribed after it
            // (no domain reload on exit), so an editor scene load would edit and
            // dirty the authored scene. Only ever act in Play / a player.
            if (!UnityEngine.Application.isPlaying) return;
            if (!MapRegistry.IsGameplayScene(scene.name)) return;
            if (Object.FindFirstObjectByType<CurseField>() != null) return;
            var go = new GameObject("[Curse Field]");
            go.AddComponent<CurseField>();
            go.AddComponent<CurseLayer>();
            go.AddComponent<CurseGrowth>();
            go.AddComponent<CurseSkin>();
        }

        private void Awake()
        {
            Instance = this;
            Shader.SetGlobalVector(StateId, Vector4.zero);
            _look = Resources.Load<Material>(LookResource);
            if (_look == null)
            {
                Debug.LogError($"[CurseField] Resources/{LookResource}.mat is missing: cursed ground cannot be drawn.");
                enabled = false;
                return;
            }
            PublishLook();
        }

        private void OnDestroy()
        {
            if (_running) _job.Complete();
            _running = false;
            Release();
            if (Instance != this) return;
            Instance = null;
            Shader.SetGlobalVector(StateId, Vector4.zero);
        }

        // ─── The look ─────────────────────────────────────────────────────

        private void PublishLook()
        {
            Shader.SetGlobalTexture(CrustDataId, _look.GetTexture("_CurseCrustData"));
            Shader.SetGlobalVector(DeepId, Colour("_CurseDeep", "_CurseWorldShows"));
            Shader.SetGlobalVector(BodyId, Colour("_CurseBody", null));
            Shader.SetGlobalVector(TipId, Colour("_CurseTip", null));
            Shader.SetGlobalVector(GlowId, Colour("_CurseGlow", "_CurseGlowStrength"));
            Shader.SetGlobalVector(EdgeId, new Vector4(_look.GetFloat("_CurseEdgeWidth"), _look.GetFloat("_CurseEdgeStrength"),
                _look.GetFloat("_CurseEdgeSpill"), _look.GetFloat("_CurseEdgeShadow")));
            Shader.SetGlobalVector(GroundId, new Vector4(TileSize, _look.GetFloat("_CurseFacetLight"),
                _look.GetFloat("_CurseBend"), _look.GetFloat("_CurseFlash")));
        }

        /// <summary>A colour of the look in linear light (globals are not converted), and a number in its alpha.</summary>
        private Vector4 Colour(string colour, string alpha)
        {
            Color c = _look.GetColor(colour).linear;
            return new Vector4(c.r, c.g, c.b, alpha != null ? _look.GetFloat(alpha) : 1f);
        }

        private void PublishState() => Shader.SetGlobalVector(StateId, new Vector4(Live ? 1f : 0f, _clock, _walls.Count, 1f / MorphSeconds));

        // ─── Following the cells ──────────────────────────────────────────

        private void Update()
        {
#if UNITY_EDITOR
            PublishLook();   // live: tweak Curse.mat in Play mode and see it
#endif
            _clock += Time.deltaTime;
            _ahead += Time.deltaTime;
            if (!_running)
            {
                Watch();
                // Where there is no curse there is nothing to wait for.
                if (!_running && _due == 0)
                    foreach (var wall in _walls)
                        if (wall.Waits && Time.frameCount > wall.Frame) wall.SetOut(Time.time);
            }
            else if (_job.IsCompleted) Land();
            bool walls = PublishWalls();
            if (_until <= 0f && !walls) return;
            PublishState();
            if (_until <= 0f || _clock < _until || _walls.Count > 0) return;
            _until = 0f;                            // the last of it is through
            if (_cursed != 0 || _running) return;
            Live = false;
            PublishState();
        }

        /// <summary>A wall of light is to be driven on (Wall.Drive): where it takes the curse, the crystal stands until the wall is there.
        /// Of too many at once those nearest to the camera are shown; what the others take is cleared as any other ground.</summary>
        public void Push(Wall wall)
        {
            wall.Frame = Time.frameCount;
            if (_walls.Contains(wall)) return;
            _walls.Add(wall);
            if (_walls.Count <= MostWalls) return;
            var camera = Camera.main;
            Vector2 eye = camera != null ? new Vector2(camera.transform.position.x, camera.transform.position.z) : wall.At;
            int out_ = 0;
            float most = -1f;
            for (int i = 0; i < _walls.Count; i++)
            {
                float off = !_walls[i].Waits && Time.time > _walls[i].Ends ? float.MaxValue : (_walls[i].At - eye).sqrMagnitude;
                if (off > most) { most = off; out_ = i; }
            }
            _walls[out_].SetOut(Time.time);
            _walls.RemoveAt(out_);
        }

        /// <summary>Tell the shaders how far each has come. One that has come to rest stays on the list as long as another is under
        /// way: the crystal it took is only gone for good from the next field on. True as long as there was any.</summary>
        private bool PublishWalls()
        {
            if (_walls.Count == 0) return false;
            float now = Time.time;
            bool any = false;
            for (int i = 0; i < _walls.Count; i++)
            {
                var wall = _walls[i];
                any |= wall.Waits || now < wall.Ends + Wall.Settles;
                _wallsNow[i] = new Vector4(wall.At.x, wall.At.y, wall.Clears(now), wall.Pushes(now));
            }
            if (!any) _walls.Clear();
            Shader.SetGlobalVectorArray(WallsId, _wallsNow);
            return true;
        }

        private void Watch()
        {
            var lattice = CurseGroundSystem.Lattice;
            if (lattice == null || lattice.SquaresX <= 0 || lattice.SquaresZ <= 0) return;
            var grid = PassabilityGrid.Instance;
            int mask = grid != null && grid.IsMaskReady ? grid.MaskGeneration : -1;
            // A pulse always has a field of its own: in the one on screen crystal still waits for the last one, that has long been by.
            bool asked = false;
            foreach (var wall in _walls) asked |= wall.Asked;
            if (!asked)
            {
                if (CurseGroundSystem.Version == _seenVersion && mask == _seenMask && lattice == _lattice) return;
                // The simulation may have stepped just now, and a ward's pulse is told of at the end of the frame only (WardPulseVfx):
                // in the next one the wall is known that takes this ground.
                if (_due == 0) { _due = Time.frameCount + 1; return; }
                if (Time.frameCount < _due) return;
            }
            _due = 0;

            bool other = Fit(lattice);
            if (other || mask != _seenMask) ReadGround(grid, mask);
            _seenVersion = CurseGroundSystem.Version;
            _seenMask = mask;
            _cursed = CurseGroundSystem.CopyCursed(_cells);
            if (_cursed == 0 && !Live) return;

            _ahead = 0f;
            if (_driven.IsCreated) _driven.Dispose();
            _driven = new NativeArray<Driven>(_walls.Count, Allocator.Persistent);
            for (int i = 0; i < _walls.Count; i++)
            {
                var wall = _walls[i];
                float then = Time.time + Soon;
                wall.Take();
                _driven[i] = new Driven { At = new float2(wall.At.x, wall.At.y), Come = wall.Clears(then), Takes = wall.Takes(then), Reach = wall.Reach };
            }
            _job = new BuildJob
            {
                CellsX = lattice.Width, CellsZ = lattice.Height, W = _w, H = _h, Texel = _texel, Origin = _origin,
                ChunksX = _chunksX, First = !_shownOnce, Glided = math.saturate((_clock + Soon) / MorphSeconds),
                Cells = _cells, Corners = _corners, Walk = _walk, CellAt = _cellAt, Walls = _driven,
                Shown = _shown, Next = _next, Field = _fieldTexels, Info = _infoTexels,
                Chunks = _chunks, Tiles = _tiles, TilesX = _tilesX, FirstTile = _firstTile, Teeth = _teeth, Kinds = _kinds, Columns = _columns, Stack = _stack, A = _a, B = _b, C = _c,
            }.Schedule();
            JobHandle.ScheduleBatchedJobs();
            _running = true;
        }

        private void Land()
        {
            _job.Complete();
            _running = false;
            _field.SetPixelData(_fieldTexels, 0);
            _field.Apply(false, false);
            _info.SetPixelData(_infoTexels, 0);
            _info.Apply(false, false);
            (_shown, _next) = (_next, _shown);
            for (int i = 0; i < _squares.Length; i++) _squares[i] = _chunks[i] != 0;

            Live = true;
            _clock = _ahead;
            _until = Mathf.Max(MorphSeconds, _clock + 0.001f);
            for (int i = _walls.Count - 1; i >= 0; i--)
            {
                var wall = _walls[i];
                if (wall.InJob) wall.SetOut(Time.time);
                else if (!wall.Waits && Time.time > wall.Ends + Wall.Settles) _walls.RemoveAt(i);     // this field has nothing that waits for it
            }
            _shownOnce = true;
            Version++;

            Shader.SetGlobalTexture(FieldId, _field);
            Shader.SetGlobalTexture(InfoId, _info);
            float sx = 1f / (_w * _texel), sz = 1f / (_h * _texel);
            Shader.SetGlobalVector(RectId, new Vector4(sx, sz, -_origin.x * sx, -_origin.y * sz));
            PublishGround();
            PublishState();
        }

        /// <summary>The terrain under the curse: its size, and its heights as a texture.</summary>
        private static void PublishGround()
        {
            var terrain = TerrainUtility.GetActiveTerrain();
            var data = terrain != null ? terrain.terrainData : null;
            Vector3 size = data != null ? data.size : Vector3.zero;
            bool there = size.x > 0f && size.z > 0f;
            Shader.SetGlobalVector(MapId, there ? new Vector4(1f / size.x, 1f / size.z, 0f, 0f) : Vector4.zero);
            Shader.SetGlobalTexture(HeightId, there ? data.heightmapTexture : (Texture)Texture2D.blackTexture);
            if (!there) return;
            // A height sample sits in the middle of its texel; a whole texel is
            // 65535 / 32766 of the terrain's height (Unity keeps the sign bit free).
            Vector3 at = terrain.transform.position;
            float res = data.heightmapResolution, sx = (res - 1f) / res / size.x, sz = (res - 1f) / res / size.z;
            Shader.SetGlobalVector(HeightRectId, new Vector4(sx, sz, 0.5f / res - at.x * sx, 0.5f / res - at.z * sz));
            float water = WaterPlane.Instance != null && !MistSea.Here ? WaterPlane.Instance.waterLevel : at.y - 1000f;
            Shader.SetGlobalVector(HeightSpanId, new Vector4(size.y * 65535f / 32766f, at.y, water, 0f));
        }

        /// <summary>Make everything the size of the field; true when it had to change.</summary>
        private bool Fit(CurseLattice lattice)
        {
            if (_field != null && lattice == _lattice) return false;
            Release();
            _lattice = lattice;
            _origin = lattice.Min;
            _texel = 0.5f;
            while (_texel < 1f && lattice.Size.x * lattice.Size.y > MostTexels * _texel * _texel) _texel += 0.25f;
            _w = Mathf.CeilToInt(lattice.Size.x / _texel);
            _h = Mathf.CeilToInt(lattice.Size.y / _texel);
            int n = _w * _h, cells = lattice.Count;
            float2 size = new float2(_w, _h) * _texel;
            _chunksX = Mathf.CeilToInt(size.x / ChunkSize);
            _chunksZ = Mathf.CeilToInt(size.y / ChunkSize);
            _field = Map("CurseField", _w, _h, TextureFormat.RGBAHalf);
            _info = Map("CurseInfo", _w, _h, TextureFormat.RGBA32);
            _cells = new NativeArray<byte>(cells, Allocator.Persistent);
            _corners = new NativeArray<float2>(lattice.CornerCount, Allocator.Persistent);
            for (int i = 0; i < _corners.Length; i++) _corners[i] = lattice.Corner(i) - _origin;
            _walk = new NativeArray<byte>(n, Allocator.Persistent);
            _cellAt = new NativeArray<int>(n, Allocator.Persistent);
            _shown = new NativeArray<float2>(n, Allocator.Persistent);
            _next = new NativeArray<float2>(n, Allocator.Persistent);
            _fieldTexels = new NativeArray<half4>(n, Allocator.Persistent);
            _infoTexels = new NativeArray<Color32>(n, Allocator.Persistent);
            _chunks = new NativeArray<byte>(_chunksX * _chunksZ, Allocator.Persistent);
            _squares = new bool[_chunksX * _chunksZ];
            _firstTile = (int2)math.floor(_origin / TileSize);
            int2 lastTile = (int2)math.floor((_origin + size - 0.01f) / TileSize);
            _tilesX = lastTile.x - _firstTile.x + 1;
            _tilesZ = lastTile.y - _firstTile.y + 1;
            _tiles = new NativeArray<byte>(_tilesX * _tilesZ, Allocator.Persistent);
            _teeth = new NativeList<Tooth>(1024, Allocator.Persistent);
            _kinds = new NativeArray<byte>(cells, Allocator.Persistent);
            _columns = new NativeArray<int>(n, Allocator.Persistent);
            _stack = new NativeArray<int>(2 * _w, Allocator.Persistent);
            _a = new NativeArray<float>(n, Allocator.Persistent);
            _b = new NativeArray<float>(n, Allocator.Persistent);
            _c = new NativeArray<float>(n, Allocator.Persistent);
            _shownOnce = false;
            return true;
        }

        private static Texture2D Map(string name, int w, int h, TextureFormat format) => new Texture2D(w, h, format, false, true)
        {
            name = name,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
        };

        private void Release()
        {
            if (_field != null) Destroy(_field);
            if (_info != null) Destroy(_info);
            if (_cells.IsCreated) _cells.Dispose();
            if (_corners.IsCreated) _corners.Dispose();
            if (_walk.IsCreated) _walk.Dispose();
            if (_cellAt.IsCreated) _cellAt.Dispose();
            if (_driven.IsCreated) _driven.Dispose();
            if (_shown.IsCreated) _shown.Dispose();
            if (_next.IsCreated) _next.Dispose();
            if (_fieldTexels.IsCreated) _fieldTexels.Dispose();
            if (_infoTexels.IsCreated) _infoTexels.Dispose();
            if (_chunks.IsCreated) _chunks.Dispose();
            if (_tiles.IsCreated) _tiles.Dispose();
            if (_teeth.IsCreated) _teeth.Dispose();
            if (_kinds.IsCreated) _kinds.Dispose();
            if (_columns.IsCreated) _columns.Dispose();
            if (_stack.IsCreated) _stack.Dispose();
            if (_a.IsCreated) _a.Dispose();
            if (_b.IsCreated) _b.Dispose();
            if (_c.IsCreated) _c.Dispose();
        }

        /// <summary>Which ground can be walked on: the squares of a metre CurseGroundSystem asks.</summary>
        private void ReadGround(PassabilityGrid grid, int mask)
        {
            var column = new int[_w];
            for (int x = 0; x < _w && mask >= 0; x++) column[x] = grid.WorldToCell(new float3(_origin.x + (x + 0.5f) * _texel, 0f, 0f)).x;
            for (int z = 0; z < _h; z++)
            {
                int row = mask < 0 ? 0 : grid.WorldToCell(new float3(0f, 0f, _origin.y + (z + 0.5f) * _texel)).y;
                for (int x = 0; x < _w; x++)
                    _walk[z * _w + x] = mask < 0 || grid.GetCell(new int2(column[x], row)) != PassabilityGrid.TerrainBlocked ? (byte)1 : (byte)0;
            }
        }

        /// <summary>Metres from (x, z) to the edge as drawn once the front has arrived (+ inside).
        /// For checks (ShaderErrorReport, CurseLookProbe): the game itself asks CurseGroundSystem.</summary>
        public static float DrawnDistance(float x, float z)
        {
            var f = Instance;
            if (f == null || !f.Live || !f._shown.IsCreated || f._running) return -16f;
            int w = f._w, h = f._h;
            float2 p = math.clamp((new float2(x, z) - f._origin) / f._texel - 0.5f, 0f, new float2(w - 1.001f, h - 1.001f));
            int2 i = (int2)p;
            float2 t = p - i;
            int a = i.y * w + i.x;
            return math.lerp(math.lerp(f._shown[a].x, f._shown[a + 1].x, t.x), math.lerp(f._shown[a + w].x, f._shown[a + w + 1].x, t.x), t.y);
        }

        // ─── For CurseGrowth, CurseLayer and CurseSkin ────────────────────

        public int ChunksX => _chunksX;
        public int ChunksZ => _chunksZ;
        public Vector2 Origin => _origin;
        /// <summary>The curse stands in this square, or did a moment ago.</summary>
        public bool ChunkCursed(int index) => _squares[index];
        /// <summary>The square (x, z) lies in, or -1 off the map.</summary>
        public int ChunkAt(float x, float z)
        {
            int cx = (int)math.floor((x - _origin.x) / ChunkSize), cz = (int)math.floor((z - _origin.y) / ChunkSize);
            return (uint)cx < (uint)_chunksX && (uint)cz < (uint)_chunksZ ? cz * _chunksX + cx : -1;
        }
        /// <summary>The tiles of the crystal layer: how many each way, and which of the world's is
        /// the first; whether the curse stands on one, or did a moment ago. Not while a job runs.</summary>
        public Vector2Int Tiles => new Vector2Int(_tilesX, _tilesZ);
        public Vector2Int FirstTile => new Vector2Int(_firstTile.x, _firstTile.y);
        public bool TileCursed(int index) => _tiles[index] != 0;
        /// <summary>The shards of the edge. Not while a job runs.</summary>
        public NativeArray<Tooth> Teeth => _teeth.AsArray();
        /// <summary>The field is being worked out: its results must not be read.</summary>
        public bool Busy => _running;
        /// <summary>Can the ground at (x, z) be walked on? (Terrain only: buildings do not count.)</summary>
        public bool Walkable(float x, float z)
        {
            int tx = (int)math.floor((x - _origin.x) / _texel), tz = (int)math.floor((z - _origin.y) / _texel);
            return (uint)tx < (uint)_w && (uint)tz < (uint)_h && _walk[tz * _w + tx] != 0;
        }

        [BurstCompile]
        private struct BuildJob : IJob
        {
            private const byte Taken = 1, Clean = 2;        // else: nobody walks there
            private const float Reach = 11f;                // how far the curse climbs unwalkable ground, metres
            private const float Hold = 0.15f;               // never closer to the edge than this at a texel's middle, so that a thin
                                                            // point of a triangle is there at all
            private const float Near = 3f;                  // so far from the triangles' sides distances are true to them, metres
            private const float Limit = 16f;
            private const float ToothSpacing = 0.72f;

            public int CellsX, CellsZ, W, H, ChunksX, TilesX;
            public float Texel, Glided;                     // Glided: how far the last change is through when this one lands
            public float2 Origin;
            public int2 FirstTile;
            public bool First;
            [ReadOnly] public NativeArray<byte> Cells;
            [ReadOnly] public NativeArray<float2> Corners;
            [ReadOnly] public NativeArray<byte> Walk;
            [ReadOnly] public NativeArray<Driven> Walls;
            public NativeArray<int> CellAt;
            public NativeArray<float2> Shown, Next;
            public NativeArray<half4> Field;
            public NativeArray<Color32> Info;
            public NativeArray<byte> Chunks, Tiles;
            public NativeList<Tooth> Teeth;
            public NativeArray<byte> Kinds;
            public NativeArray<int> Columns, Stack;
            public NativeArray<float> A, B, C;

            public void Execute()
            {
                if (First) Lay();
                else Look();
                Sort();
                Distance(Taken, A);
                ByTheSides(Taken, A, default);
                Distance(Clean, B);
                ByTheSides(Clean, B, A);
                int n = W * H;

                // Metres to the edge, and how far the curse has climbed what cannot be walked on.
                for (int i = 0; i < n; i++)
                {
                    float toCurse = A[i], toClean = B[i];
                    float d = math.clamp(toClean - toCurse, -Limit, Limit);
                    float climb = Walk[i] == 0 ? math.saturate(1f - toCurse / Reach) * math.saturate((toClean - toCurse) * 0.25f + 0.5f) : 0f;
                    Next[i] = new float2(d, climb);
                }

                // Behind the edge the folds between one side's ground and the next one's are smoothed out; the edge stays.
                for (int i = 0; i < n; i++) A[i] = Next[i].x;
                Smooth(A, 4);
                for (int i = 0; i < n; i++) B[i] = Next[i].y;
                Smooth(B, 1);
                for (int i = 0; i < n; i++)
                {
                    byte kind = KindAt(i);
                    float d = math.lerp(Next[i].x, A[i], math.saturate(math.abs(Next[i].x) - 1.2f));
                    Next[i] = new float2(kind == Taken ? math.max(d, Hold) : kind == Clean ? math.min(d, -Hold) : d, B[i]);
                }

                // Open clean ground round each point: a small pocket gets a quiet rim.
                for (int i = 0; i < n; i++) A[i] = Walk[i] != 0 && KindAt(i) == Clean ? 1f : 0f;
                Box(A, (int)math.round(4f / Texel));
                Smooth(A, 1);
                for (int i = 0; i < n; i++) C[i] = Walk[i] != 0 ? 1f : 0f;

                for (int i = 0; i < Chunks.Length; i++) Chunks[i] = 0;
                for (int i = 0; i < Tiles.Length; i++) Tiles[i] = 0;
                Farthest(out float grows, out float dies);
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        int i = y * W + x;
                        float2 to = Next[i], from = First ? to : Shown[i];
                        bool waits = Waits(x, y, from.x, to.x);
                        if (to.x > from.x) { if (from.x < 0.5f) from.x = math.max(from.x, to.x - grows); }
                        else if (to.x < 0.5f && !waits) to.x = math.max(to.x, from.x - dies);
                        Field[i] = new half4((half)from.x, (half)to.x, (half)(waits ? 1f : 0f), (half)0f);
                        Info[i] = new Color32(Byte(from.y), Byte(to.y), Byte(A[i]), Byte(C[i]));
                        if (math.max(from.x, to.x) <= -1.5f && math.max(from.y, to.y) <= 0.02f) continue;
                        Chunks[(int)(y * Texel / ChunkSize) * ChunksX + (int)(x * Texel / ChunkSize)] = 1;
                        int2 tile = (int2)math.floor((Origin + (new float2(x, y) + 0.5f) * Texel) / TileSize) - FirstTile;
                        Tiles[tile.y * TilesX + tile.x] = 1;
                    }
                PlantTeeth();
            }

            /// <summary>Metres that the edge glides at most while a patch grows, and while one dies back: a little more than the middle of
            /// any is from its rim. So it grows out of its middle, and all the time; else one that lies far from the rest would be there at a
            /// stroke, at the very end.</summary>
            private void Farthest(out float grows, out float dies)
            {
                grows = dies = 1.1f;
                for (int i = 0; i < Next.Length && !First; i++)
                {
                    float from = Shown[i].x, to = Next[i].x;
                    if (from <= 0f && to > grows) grows = to;
                    else if (to <= 0f && from > dies && !Waits(i % W, i / W, from, to)) dies = from;
                }
                grows += 0.4f;
                dies += 0.4f;
            }

            /// <summary>Is a wall of light still to come here? If so, it is that which takes the curse off this ground.</summary>
            private bool Waits(int x, int y, float from, float to)
            {
                if (to >= from || from <= -3f || Walls.Length == 0) return false;
                float2 at = (new float2(x, y) + 0.5f) * Texel + Origin;
                for (int i = 0; i < Walls.Length; i++)
                {
                    float r = math.distance(at, Walls[i].At);
                    if (r < Walls[i].Reach + Wall.Beyond && r > Walls[i].Takes) return true;
                }
                return false;
            }

            /// <summary>Metres until the nearest of them is here (TWBC_ToWall).</summary>
            private float ToWall(float2 at)
            {
                float to = Walls.Length > 0 ? 1000f : -1000f;
                for (int i = 0; i < Walls.Length; i++) to = math.min(to, math.distance(at, Walls[i].At) - Walls[i].Come);
                return to;
            }

            private static byte Byte(float v) => (byte)(math.saturate(v) * 255f + 0.5f);

            private byte KindAt(int texel) => Kinds[CellAt[texel]];

            /// <summary>What is to be seen at this moment: the last change may still be under way (TWBC_FieldAt).</summary>
            private void Look()
            {
                for (int i = 0; i < Shown.Length; i++)
                {
                    float4 f = Field[i];
                    float2 before = new float2(f.x, Info[i].r / 255f), after = new float2(f.y, Info[i].g / 255f);
                    if (f.z < 0.5f) { Shown[i] = math.lerp(before, after, Glided); continue; }
                    float to = ToWall((new float2(i % W, i / W) + 0.5f) * Texel + Origin);
                    Shown[i] = new float2(math.max(after.x, math.min(before.x, to)), math.lerp(after.y, before.y, math.saturate(to + 0.5f)));
                }
            }

            /// <summary>Which triangle the middle of each texel lies in: the same for the whole match.</summary>
            private void Lay()
            {
                for (int i = 0; i < CellAt.Length; i++) CellAt[i] = -1;
                for (int i = 0; i < CellsX * CellsZ; i++)
                {
                    CurseLattice.CornersOf(i, CellsX, out int ca, out int cb, out int cc);
                    float2 a = Corners[ca], b = Corners[cb], c = Corners[cc];
                    int2 lo = math.max((int2)math.ceil(math.min(a, math.min(b, c)) / Texel - 0.5f), 0);
                    int2 hi = math.min((int2)math.floor(math.max(a, math.max(b, c)) / Texel - 0.5f), new int2(W - 1, H - 1));
                    for (int y = lo.y; y <= hi.y; y++)
                        for (int x = lo.x; x <= hi.x; x++)
                            if (CurseLattice.Inside((new float2(x, y) + 0.5f) * Texel, a, b, c)) CellAt[y * W + x] = i;
                }
                // (One that lies on a side to the last bit may have found neither.)
                for (int i = 0; i < CellAt.Length; i++) if (CellAt[i] < 0) CellAt[i] = i > 0 ? CellAt[i - 1] : 0;
            }

            /// <summary>Cursed, clean or nobody's ground, triangle by triangle; holes of one or two clean ones count as cursed.</summary>
            private void Sort()
            {
                for (int i = 0; i < Kinds.Length; i++) Kinds[i] = 0;
                for (int i = 0; i < Walk.Length; i++) if (Walk[i] != 0) Kinds[CellAt[i]] = Clean;
                for (int i = 0; i < Kinds.Length; i++) if (Cells[i] != 0) Kinds[i] = Taken;
                for (int i = 0; i < Kinds.Length; i++)
                {
                    if (Kinds[i] != Clean) continue;
                    int n = CleanBeside(i, out int beside, out bool cursed);
                    if (n == 0 ? cursed : n == 1 && CleanBeside(beside, out _, out bool other) == 1 && (cursed || other)) Kinds[i] = Taken;
                }
            }

            private int CleanBeside(int cell, out int beside, out bool cursed)
            {
                int n = 0;
                beside = cell;
                cursed = false;
                for (int side = 0; side < 3; side++)
                {
                    int next = CurseLattice.Beside(cell, side, CellsX, CellsZ);
                    if (next < 0) continue;
                    if (Kinds[next] == Clean) { n++; beside = next; }
                    else if (Kinds[next] == Taken) cursed = true;
                }
                return n;
            }

            /// <summary>What Distance found, made true: near the sides where a kind ends, the distance is to the side
            /// itself. toCurse, where it is given, leaves out the sides that are nowhere near the curse.</summary>
            private void ByTheSides(byte kind, NativeArray<float> result, NativeArray<float> toCurse)
            {
                for (int i = 0; i < W * H; i++) C[i] = Near;
                for (int i = 0; i < Kinds.Length; i++)
                {
                    if (Kinds[i] != kind) continue;
                    CurseLattice.CornersOf(i, CellsX, out int ca, out int cb, out int cc);
                    float2 a = Corners[ca], b = Corners[cb], c = Corners[cc];
                    if (toCurse.IsCreated)
                    {
                        int2 at = math.clamp((int2)math.floor((a + b + c) / (3f * Texel)), 0, new int2(W - 1, H - 1));
                        if (toCurse[at.y * W + at.x] > 2f * Near + 4f) continue;
                    }
                    if (Ends(kind, i, 0)) Along(a, b);
                    if (Ends(kind, i, 1)) Along(b, c);
                    if (Ends(kind, i, 2)) Along(c, a);
                }
                for (int i = 0; i < W * H; i++)
                    if (result[i] > 0f) result[i] = math.lerp(C[i], result[i], math.saturate(C[i] - (Near - 1f)));
            }

            private bool Ends(byte kind, int cell, int side)
            {
                int next = CurseLattice.Beside(cell, side, CellsX, CellsZ);
                return next >= 0 && Kinds[next] != kind;
            }

            /// <summary>Into C, for the texels about it: metres to the line from a to b, where that is less.</summary>
            private void Along(float2 a, float2 b)
            {
                float2 way = b - a;
                float per = 1f / math.max(math.lengthsq(way), 1e-6f);
                int2 lo = math.max((int2)math.ceil((math.min(a, b) - Near) / Texel - 0.5f), 0);
                int2 hi = math.min((int2)math.floor((math.max(a, b) + Near) / Texel - 0.5f), new int2(W - 1, H - 1));
                for (int y = lo.y; y <= hi.y; y++)
                    for (int x = lo.x; x <= hi.x; x++)
                    {
                        float2 p = (new float2(x, y) + 0.5f) * Texel - a;
                        int i = y * W + x;
                        C[i] = math.min(C[i], math.length(p - way * math.saturate(math.dot(p, way) * per)));
                    }
            }

            /// <summary>Metres from every texel to the border of the nearest texel of a kind, 0 on one.
            /// Exact, in two passes (Meijster, Roerdink and Hesselink, 2000).</summary>
            private void Distance(byte kind, NativeArray<float> result)
            {
                int far = W + H;
                for (int x = 0; x < W; x++) Columns[x] = KindAt(x) == kind ? 0 : far;
                for (int i = W; i < W * H; i++) Columns[i] = KindAt(i) == kind ? 0 : math.min(Columns[i - W] + 1, far);
                for (int i = W * (H - 1) - 1; i >= 0; i--) Columns[i] = math.min(Columns[i], Columns[i + W] + 1);

                for (int y = 0; y < H; y++)
                {
                    int row = y * W, q = 0;      // Stack: the parabola's middle, then where it starts to be the lowest
                    Stack[0] = 0;
                    Stack[W] = 0;
                    for (int u = 1; u < W; u++)
                    {
                        while (q >= 0 && Reached(Stack[W + q], Stack[q], row) > Reached(Stack[W + q], u, row)) q--;
                        if (q < 0) { q = 0; Stack[0] = u; Stack[W] = 0; continue; }
                        int i = Stack[q], gu = Columns[row + u], gi = Columns[row + i];
                        int start = 1 + (u * u - i * i + gu * gu - gi * gi) / (2 * (u - i));
                        if (start >= W) continue;
                        q++;
                        Stack[q] = u;
                        Stack[W + q] = start;
                    }
                    for (int u = W - 1; u >= 0; u--)
                    {
                        int d2 = Reached(u, Stack[q], row);
                        result[row + u] = d2 == 0 ? 0f : (math.sqrt(d2) - 0.5f) * Texel;
                        if (u == Stack[W + q]) q--;
                    }
                }
            }

            private int Reached(int x, int i, int row)
            {
                int g = Columns[row + i];
                return (x - i) * (x - i) + g * g;
            }

            /// <summary>1-2-1 over both axes, a number of times.</summary>
            private void Smooth(NativeArray<float> v, int times)
            {
                for (int t = 0; t < times; t++)
                {
                    for (int y = 0; y < H; y++)
                        for (int x = 0; x < W; x++)
                        {
                            int i = y * W + x;
                            C[i] = 0.25f * v[y > 0 ? i - W : i] + 0.5f * v[i] + 0.25f * v[y < H - 1 ? i + W : i];
                        }
                    for (int y = 0; y < H; y++)
                        for (int x = 0; x < W; x++)
                        {
                            int i = y * W + x;
                            v[i] = 0.25f * C[x > 0 ? i - 1 : i] + 0.5f * C[i] + 0.25f * C[x < W - 1 ? i + 1 : i];
                        }
                }
            }

            /// <summary>The mean over a square of 2r + 1 texels.</summary>
            private void Box(NativeArray<float> v, int r)
            {
                float over = 1f / (2 * r + 1);
                for (int y = 0; y < H; y++)
                {
                    int row = y * W;
                    float sum = 0f;
                    for (int k = -r; k <= r; k++) sum += v[row + math.clamp(k, 0, W - 1)];
                    for (int x = 0; x < W; x++)
                    {
                        C[row + x] = sum * over;
                        sum += v[row + math.min(x + r + 1, W - 1)] - v[row + math.max(x - r, 0)];
                    }
                }
                for (int x = 0; x < W; x++)
                {
                    float sum = 0f;
                    for (int k = -r; k <= r; k++) sum += C[math.clamp(k, 0, H - 1) * W + x];
                    for (int y = 0; y < H; y++)
                    {
                        v[y * W + x] = sum * over;
                        sum += C[math.min(y + r + 1, H - 1) * W + x] - C[math.max(y - r, 0) * W + x];
                    }
                }
            }

            /// <summary>Shards stand on fixed spots, wherever the edge is or is about to pass: one that has
            /// not moved keeps its own, and a moving front carries them with it (the shader sizes each).</summary>
            private void PlantTeeth()
            {
                Teeth.Clear();
                float2 size = new float2(W, H) * Texel;
                int nx = (int)(size.x / ToothSpacing), nz = (int)(size.y / ToothSpacing);
                for (int z = 0; z < nz; z++)
                    for (int x = 0; x < nx; x++)
                    {
                        float2 at = (new float2(x, z) + 0.5f) * ToothSpacing;
                        int2 texel = math.min((int2)(at / Texel), new int2(W - 1, H - 1));
                        int i = texel.y * W + texel.x;
                        float2 near = new float2(First ? Next[i].x : Shown[i].x, Next[i].x);
                        if (math.cmax(near) < -1.8f || math.cmin(near) > 2.4f || C[i] < 0.5f) continue;

                        uint hash = math.hash(new int2(x, z));
                        var rnd = new Unity.Mathematics.Random(hash | 1u);
                        if (rnd.NextFloat() > 0.72f) continue;
                        at += (rnd.NextFloat2() - 0.5f) * ToothSpacing * 0.9f;
                        float after = At(Next, at), before = First ? after : At(Shown, at);
                        if (math.max(before, after) < -0.25f || math.min(before, after) > 0.75f) continue;
                        float r = rnd.NextFloat();
                        Teeth.Add(new Tooth { At = Origin + at, Size = 0.62f + 0.90f * r * r, Pick = rnd.NextInt(1 << 20) });
                    }
            }

            private float At(NativeArray<float2> field, float2 at)
            {
                float2 p = math.clamp(at / Texel - 0.5f, 0f, new float2(W - 1.001f, H - 1.001f));
                int2 i = (int2)p;
                float2 f = p - i;
                int a = i.y * W + i.x;
                return math.lerp(math.lerp(field[a].x, field[a + 1].x, f.x), math.lerp(field[a + W].x, field[a + W + 1].x, f.x), f.y);
            }
        }
    }
}
