// CurseField.cs
// Where the curse is, for everything that draws it (docs/Design/Art_Direction.md
// § 6.6). CurseGroundSystem's 2 m cells are the truth - the same cells that
// hurt - and this turns them into one smooth field on the GPU:
//   _TWBCurseField  metres to the curse's edge (+ inside, - outside), before
//                   and after the last change, so the front glides over it
//   _TWBCurseInfo   how far it has climbed ground nobody can walk on (cliffs,
//                   outcrops, deep water) before / after, how much open clean
//                   ground lies about, and where one can walk at all
// Every shader reads them through Shaders/Curse/TWBCurseField.hlsl. The colours
// are Resources/Curse.mat's, published as globals from here, so ground, water,
// rock and standing crystal are tuned in one place (live in the Editor).
//
// THE DRAWN EDGE IS THE DAMAGE EDGE. Smoothing never carries a texel over to
// the other side, so the line stays within half a metre of the true cell
// border. The one exception is a hole of one or two clean cells: it is drawn
// sealed, because there is no room in it to stand clear.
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

        private const int TexelsPerCell = 2;
        private const float MorphSeconds = 0.8f;
        private const string LookResource = "Curse";

        private static readonly int FieldId = Shader.PropertyToID("_TWBCurseField");
        private static readonly int InfoId = Shader.PropertyToID("_TWBCurseInfo");
        private static readonly int RectId = Shader.PropertyToID("_TWBCurseST");
        private static readonly int StateId = Shader.PropertyToID("_TWBCurseState");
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
        private int _cellsX, _cellsZ, _chunksX, _chunksZ;
        private float2 _origin;
        private int _seenVersion = int.MinValue, _seenMask = int.MinValue;
        private int _cursed;
        private float _blend = 1f;
        private bool _shownOnce;
        private bool[] _squares;
        private int _tilesX, _tilesZ;
        private int2 _firstTile;

        private NativeArray<byte> _cells;         // bit 0: cursed, bit 1: can be walked on
        private NativeArray<float2> _shown, _next; // metres to the edge, climb
        private NativeArray<half2> _fieldTexels;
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

        private void PublishState() => Shader.SetGlobalVector(StateId, new Vector4(Live ? 1f : 0f, _blend, 0f, 0f));

        // ─── Following the cells ──────────────────────────────────────────

        private void Update()
        {
#if UNITY_EDITOR
            PublishLook();   // live: tweak Curse.mat in Play mode and see it
#endif
            if (_running)
            {
                // The front waits where it is until its next stretch is known.
                if (!_job.IsCompleted) return;
                Land();
            }
            else if (_blend >= 1f) Watch();

            if (_blend >= 1f) return;
            _blend = Mathf.Min(1f, _blend + Time.deltaTime / MorphSeconds);
            if (_blend >= 1f && _cursed == 0) Live = false;
            PublishState();
        }

        private void Watch()
        {
            if (!CurseGroundSystem.Ready || CurseGroundSystem.Width <= 0 || CurseGroundSystem.Height <= 0) return;
            var grid = PassabilityGrid.Instance;
            int mask = grid != null && grid.IsMaskReady ? grid.MaskGeneration : -1;
            if (CurseGroundSystem.Version == _seenVersion && mask == _seenMask) return;

            bool resized = Fit();
            if (resized || mask != _seenMask) ReadGround(grid, mask);
            _seenVersion = CurseGroundSystem.Version;
            _seenMask = mask;
            ReadCells();
            if (_cursed == 0 && !Live) return;

            _job = new BuildJob
            {
                CellsX = _cellsX, CellsZ = _cellsZ, W = _cellsX * TexelsPerCell, H = _cellsZ * TexelsPerCell,
                Texel = CurseGroundSystem.CellSize / TexelsPerCell, Origin = _origin,
                ChunksX = _chunksX, First = !_shownOnce,
                Cells = _cells, Shown = _shown, Next = _next, Field = _fieldTexels, Info = _infoTexels,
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
            _blend = _shownOnce ? 0f : 1f;       // what is there at the start of a match simply is there
            _shownOnce = true;
            Version++;

            Shader.SetGlobalTexture(FieldId, _field);
            Shader.SetGlobalTexture(InfoId, _info);
            float sx = 1f / (_cellsX * CurseGroundSystem.CellSize), sz = 1f / (_cellsZ * CurseGroundSystem.CellSize);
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
        private bool Fit()
        {
            int x = CurseGroundSystem.Width, z = CurseGroundSystem.Height;
            _origin = CurseGroundSystem.Origin;
            if (_field != null && x == _cellsX && z == _cellsZ) return false;
            Release();
            _cellsX = x;
            _cellsZ = z;
            int w = x * TexelsPerCell, h = z * TexelsPerCell, n = w * h;
            _chunksX = Mathf.CeilToInt(x * CurseGroundSystem.CellSize / ChunkSize);
            _chunksZ = Mathf.CeilToInt(z * CurseGroundSystem.CellSize / ChunkSize);
            _field = Map("CurseField", w, h, TextureFormat.RGHalf);
            _info = Map("CurseInfo", w, h, TextureFormat.RGBA32);
            _cells = new NativeArray<byte>(x * z, Allocator.Persistent);
            _shown = new NativeArray<float2>(n, Allocator.Persistent);
            _next = new NativeArray<float2>(n, Allocator.Persistent);
            _fieldTexels = new NativeArray<half2>(n, Allocator.Persistent);
            _infoTexels = new NativeArray<Color32>(n, Allocator.Persistent);
            _chunks = new NativeArray<byte>(_chunksX * _chunksZ, Allocator.Persistent);
            _squares = new bool[_chunksX * _chunksZ];
            _firstTile = (int2)math.floor(_origin / TileSize);
            int2 lastTile = (int2)math.floor((_origin + new float2(x, z) * CurseGroundSystem.CellSize - 0.01f) / TileSize);
            _tilesX = lastTile.x - _firstTile.x + 1;
            _tilesZ = lastTile.y - _firstTile.y + 1;
            _tiles = new NativeArray<byte>(_tilesX * _tilesZ, Allocator.Persistent);
            _teeth = new NativeList<Tooth>(1024, Allocator.Persistent);
            _kinds = new NativeArray<byte>(x * z, Allocator.Persistent);
            _columns = new NativeArray<int>(n, Allocator.Persistent);
            _stack = new NativeArray<int>(2 * w, Allocator.Persistent);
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

        /// <summary>Which cells can be walked on: the rule CurseGroundSystem spreads by.</summary>
        private void ReadGround(PassabilityGrid grid, int mask)
        {
            const float cell = CurseGroundSystem.CellSize;
            for (int z = 0; z < _cellsZ; z++)
                for (int x = 0; x < _cellsX; x++)
                {
                    bool walk = mask < 0 || grid.GetCell(grid.WorldToCell(
                        new float3(_origin.x + (x + 0.5f) * cell, 0f, _origin.y + (z + 0.5f) * cell))) != PassabilityGrid.TerrainBlocked;
                    _cells[z * _cellsX + x] = walk ? (byte)2 : (byte)0;
                }
        }

        private void ReadCells()
        {
            _cursed = 0;
            for (int z = 0; z < _cellsZ; z++)
                for (int x = 0; x < _cellsX; x++)
                {
                    int i = z * _cellsX + x;
                    int walk = _cells[i] & 2;
                    bool cursed = CurseGroundSystem.CursedCell(x, z);
                    if (cursed) _cursed++;
                    _cells[i] = (byte)(walk | (cursed ? 1 : 0));
                }
        }

        /// <summary>Metres from (x, z) to the edge as drawn once the front has arrived (+ inside).
        /// For checks (ShaderErrorReport, CurseLookProbe): the game itself asks CurseGroundSystem.</summary>
        public static float DrawnDistance(float x, float z)
        {
            var f = Instance;
            if (f == null || !f.Live || !f._shown.IsCreated || f._running) return -16f;
            int w = f._cellsX * TexelsPerCell, h = f._cellsZ * TexelsPerCell;
            float2 p = math.clamp((new float2(x, z) - f._origin) * (TexelsPerCell / CurseGroundSystem.CellSize) - 0.5f, 0f, new float2(w - 1.001f, h - 1.001f));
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
            int cx = (int)math.floor((x - _origin.x) / CurseGroundSystem.CellSize), cz = (int)math.floor((z - _origin.y) / CurseGroundSystem.CellSize);
            return (uint)cx < (uint)_cellsX && (uint)cz < (uint)_cellsZ && (_cells[cz * _cellsX + cx] & 2) != 0;
        }

        [BurstCompile]
        private struct BuildJob : IJob
        {
            private const byte Taken = 1, Clean = 2;        // else: nobody walks there
            private const float Reach = 11f;                // how far the curse climbs unwalkable ground, metres
            private const float Hold = 0.36f;               // never closer to the edge than this at a texel's middle: keeps its side,
                                                            // and a tongue one cell wide is more than two edge lines
            private const float Limit = 16f;
            private const float ToothSpacing = 0.72f;

            public int CellsX, CellsZ, W, H, ChunksX, TilesX;
            public float Texel;
            public float2 Origin;
            public int2 FirstTile;
            public bool First;
            [ReadOnly] public NativeArray<byte> Cells;
            [ReadOnly] public NativeArray<float2> Shown;
            public NativeArray<float2> Next;
            public NativeArray<half2> Field;
            public NativeArray<Color32> Info;
            public NativeArray<byte> Chunks, Tiles;
            public NativeList<Tooth> Teeth;
            public NativeArray<byte> Kinds;
            public NativeArray<int> Columns, Stack;
            public NativeArray<float> A, B, C;

            public void Execute()
            {
                Sort();
                Distance(Taken, A);
                Distance(Clean, B);
                int n = W * H;

                // Metres to the edge, and how far the curse has climbed what cannot be walked on.
                for (int i = 0; i < n; i++)
                {
                    float toCurse = A[i], toClean = B[i];
                    float d = math.clamp(toClean - toCurse, -Limit, Limit);
                    bool blocked = KindAt(i) == 0;
                    float climb = blocked ? math.saturate(1f - toCurse / Reach) * math.saturate((toClean - toCurse) * 0.25f + 0.5f) : 0f;
                    Next[i] = new float2(d, climb);
                }

                for (int i = 0; i < n; i++) A[i] = Next[i].x;
                Smooth(A, 4);
                for (int i = 0; i < n; i++) B[i] = Next[i].y;
                Smooth(B, 1);
                for (int i = 0; i < n; i++)
                {
                    byte kind = KindAt(i);
                    float d = kind == Taken ? math.max(A[i], Hold) : kind == Clean ? math.min(A[i], -Hold) : A[i];
                    Next[i] = new float2(d, B[i]);
                }

                // Open clean ground round each point: a small pocket gets a quiet rim.
                for (int i = 0; i < n; i++) A[i] = KindAt(i) == Clean ? 1f : 0f;
                Box(A, 4);
                Smooth(A, 1);
                for (int i = 0; i < n; i++) C[i] = KindAt(i) != 0 ? 1f : 0f;

                for (int i = 0; i < Chunks.Length; i++) Chunks[i] = 0;
                for (int i = 0; i < Tiles.Length; i++) Tiles[i] = 0;
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        int i = y * W + x;
                        float2 to = Next[i], from = First ? to : Shown[i];
                        Field[i] = new half2((half)from.x, (half)to.x);
                        Info[i] = new Color32(Byte(from.y), Byte(to.y), Byte(A[i]), Byte(C[i]));
                        if (math.max(from.x, to.x) <= -1.5f && math.max(from.y, to.y) <= 0.02f) continue;
                        Chunks[(int)(y * Texel / ChunkSize) * ChunksX + (int)(x * Texel / ChunkSize)] = 1;
                        int2 tile = (int2)math.floor((Origin + (new float2(x, y) + 0.5f) * Texel) / TileSize) - FirstTile;
                        Tiles[tile.y * TilesX + tile.x] = 1;
                    }
                PlantTeeth();
            }

            private static byte Byte(float v) => (byte)(math.saturate(v) * 255f + 0.5f);

            private byte KindAt(int texel) => Kinds[texel / W / TexelsPerCell * CellsX + texel % W / TexelsPerCell];

            /// <summary>Cursed, clean or unwalkable; holes of one or two clean cells count as cursed.</summary>
            private void Sort()
            {
                for (int i = 0; i < Cells.Length; i++) Kinds[i] = (Cells[i] & 2) == 0 ? (byte)0 : (Cells[i] & 1) != 0 ? Taken : Clean;
                for (int y = 0; y < CellsZ; y++)
                    for (int x = 0; x < CellsX; x++)
                    {
                        if (!IsClean(x, y)) continue;
                        int n = CleanBeside(x, y, out int bx, out int by, out bool cursed);
                        if (n == 0 ? cursed : n == 1 && CleanBeside(bx, by, out _, out _, out bool other) == 1 && (cursed || other))
                            Kinds[y * CellsX + x] = Taken;
                    }
            }

            // Asked of the cells, not of Kinds, which Sort is changing.
            private bool IsClean(int x, int y) => (uint)x < (uint)CellsX && (uint)y < (uint)CellsZ && Cells[y * CellsX + x] == 2;

            private int CleanBeside(int x, int y, out int cx, out int cy, out bool cursed)
            {
                int n = 0;
                cx = x;
                cy = y;
                cursed = false;
                for (int k = 0; k < 4; k++)
                {
                    int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), ny = y + (k == 2 ? 1 : k == 3 ? -1 : 0);
                    if (IsClean(nx, ny)) { n++; cx = nx; cy = ny; }
                    else if ((uint)nx < (uint)CellsX && (uint)ny < (uint)CellsZ && Cells[ny * CellsX + nx] == 3) cursed = true;
                }
                return n;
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
