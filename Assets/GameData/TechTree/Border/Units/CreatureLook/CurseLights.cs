// CurseLights.cs
// The light about the curse's creatures, and their dust (docs/Design/Art_Direction.md § 6.13):
// glows, lines and stars in the air, glows and rings on the ground. Whoever has one to show
// adds it, every frame it is to be seen; all of them are drawn at the end of the frame, in two
// calls, by TWBCurseLight.shader. There are no objects behind them.
//
// Presentation only.

using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheWaningBorder.Rendering
{
    internal sealed class CurseLights : IDisposable
    {
        private struct Sheet
        {
            public Vector4 At, To, Colour;
        }

        private sealed class Layer
        {
            public Sheet[] All;
            public int Many;
            public GraphicsBuffer Buffer;
            public RenderParams Params;

            public Layer(int most, Material material)
            {
                All = new Sheet[most];
                if (material == null) return;
                Buffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, most, 48);
                var block = new MaterialPropertyBlock();
                block.SetBuffer(SheetsId, Buffer);
                Params = new RenderParams(material)
                {
                    worldBounds = new Bounds(Vector3.zero, Vector3.one * 100000f), shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, matProps = block,
                };
            }

            public void Put(Vector4 at, Vector4 to, Vector4 colour)
            {
                if (Many < All.Length) All[Many++] = new Sheet { At = at, To = to, Colour = colour };
            }

            public void Draw(Camera camera)
            {
                if (Many > 0 && Buffer != null)
                {
                    Buffer.SetData(All, 0, 0, Many);
                    Params.camera = camera;
                    Graphics.RenderPrimitives(Params, MeshTopology.Triangles, Many * 6);
                }
                Many = 0;
            }
        }

        private static readonly int SheetsId = Shader.PropertyToID("_Sheets");

        private readonly Layer _air, _ground;

        /// <summary>How many were drawn last, for the probes.</summary>
        public int LastDrawn { get; private set; }

        public CurseLights(Material air, Material ground)
        {
            _air = new Layer(6000, air);
            _ground = new Layer(400, ground);
        }

        public void Dispose()
        {
            _air.Buffer?.Dispose();
            _ground.Buffer?.Dispose();
        }

        private static Vector4 At(Vector3 p, float w) => new Vector4(p.x, p.y, p.z, w);

        /// <summary>A round glow, <paramref name="r"/> metres from its middle to where it ends.</summary>
        public void Dot(Vector3 p, float r, Vector3 colour, float k)
        {
            if (k > 0.004f) _air.Put(At(p, r), new Vector4(0f, 0f, 0f, 0f), colour * k);
        }

        /// <summary>Dust: it is no light, it hides what is behind it.</summary>
        public void Puff(Vector3 p, float r, Vector3 colour, float k)
        {
            if (k > 0.004f) _air.Put(At(p, r), new Vector4(0f, 0f, 0f, 0f), At(colour, Mathf.Min(k, 1f)));
        }

        /// <summary><paramref name="w"/>: from its middle to its edge.</summary>
        public void Line(Vector3 a, Vector3 b, float w, Vector3 colour, float k)
        {
            if (k > 0.004f) _air.Put(At(a, w), At(b, 1f), colour * k);
        }

        public void Star(Vector3 p, float r, Vector3 colour, float k, float turn = 0f)
        {
            if (k > 0.004f) _air.Put(At(p, r), new Vector4(turn, 0f, 0f, 2f), colour * k);
        }

        /// <summary>A glow on the ground about there.</summary>
        public void Floor(Vector3 p, float r, Vector3 colour, float k)
        {
            if (k > 0.004f) _ground.Put(At(p, r), new Vector4(0f, 0f, 0f, 3f), colour * k);
        }

        /// <summary>A ring on the ground, <paramref name="thick"/> as a share of how large it is.</summary>
        public void Ring(Vector3 p, float r, float thick, Vector3 colour, float k)
        {
            if (k > 0.004f) _ground.Put(At(p, r), new Vector4(thick, 0f, 0f, 4f), colour * k);
        }

        public void Draw(Camera camera)
        {
            LastDrawn = _air.Many + _ground.Many;
            _ground.Draw(camera);
            _air.Draw(camera);
        }
    }
}
