// Enso Soundscapes (Unity port) — the Mandelbrot set on the front of the monolith while that is blank, after the journey. It zooms in
// to one of 36 tiny copies of the whole set, and is over. Hold the trigger on it to steer. MandelbrotRide.cs decides where it goes, MandelbrotPainter.cs makes the pictures in the background, and this
// copies each one to the graphics chip, a strip in every frame, and lays the newest few over each other (EnsoMonolithFractal.shader).
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace Enso.UnityApp
{
    public sealed class MonolithFractal : MonoBehaviour
    {
        const int MostThreads = 3;              // and never more than half of the processor's cores
        const int StripRows = 64;               // of pixels, in every frame. The pictures' heights are multiples of this
        const float SeenFrom = 25f;             // meters. Farther away, or out of sight, it stands still and costs nothing
        const float FadeIn = 1.5f;              // seconds, at first

        MeshRenderer face;
        Mesh mesh;
        Material material;
        MandelbrotRide ride;
        readonly RenderTexture[] textures = new RenderTexture[MandelbrotRide.Layers]; // in the order of the ride's layers
        readonly Vector4[] places = new Vector4[MandelbrotRide.Layers], shapes = new Vector4[MandelbrotRide.Layers];
        Texture2D strip;
        MandelbrotPicture coming;
        int rows;
        float shown;
        bool failed;
        /// <summary>You steered into the black, so the monolith is plain from now on. See BeginAnew.</summary>
        public bool Over { get; private set; }
        static readonly int PlacesId = Shader.PropertyToID("_Places"), ShapesId = Shader.PropertyToID("_Shapes"), ShownId = Shader.PropertyToID("_Shown");
        static readonly int[] PictureIds = System.Array.ConvertAll(new[] { "_Picture0", "_Picture1", "_Picture2", "_Picture3", "_Picture4" }, Shader.PropertyToID);

        /// <summary>Puts one on the front of a slab of this size, whose foot is at the parent. Null if it can't be shown.</summary>
        public static MonolithFractal Create(Transform parent, float width, float height, float depth)
        {
            var shader = Resources.Load<Shader>("EnsoMonolithFractal");
            if (shader == null || (SystemInfo.copyTextureSupport & UnityEngine.Rendering.CopyTextureSupport.TextureToRT) == 0)
            {
                Debug.LogWarning("[Enso] The Mandelbrot set can't be shown here, so the monolith stays blank.");
                return null;
            }
            var go = new GameObject("Mandelbrot Set");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0, height / 2, -depth / 2);
            var f = go.AddComponent<MonolithFractal>();
            float x = width / 2, y = height / 2;
            f.mesh = new Mesh
            {
                name = "Mandelbrot Set",
                vertices = new[] { new Vector3(-x, -y), new Vector3(-x, y), new Vector3(x, y), new Vector3(x, -y) },
                normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back },
                triangles = new[] { 0, 1, 2, 0, 2, 3 }
            };
            go.AddComponent<MeshFilter>().sharedMesh = f.mesh;
            f.material = new Material(shader);
            f.material.SetVector("_Size", new Vector4(width, height, depth, 0));
            f.face = go.AddComponent<MeshRenderer>();
            f.face.sharedMaterial = f.material;
            f.face.enabled = false;
            return f;
        }

        /// <summary>
        /// Call every frame. there: it can be seen, unless you look away. going: it moves by itself. steering: a trigger is held, at this place, in heights of the
        /// monolith from its middle.
        /// </summary>
        public void Move(bool there, bool going, bool steering, Vector2 at)
        {
            bool seen = there && face.isVisible && transform.InverseTransformPoint(EnsoRig.HeadPosition).z < 0
                && (EnsoRig.HeadPosition - transform.position).sqrMagnitude < SeenFrom * SeenFrom;
            bool gone = failed || Over;
            face.enabled = there && !gone;
            if (gone && ride != null) StopRide();
            if (gone || !there || ride != null && !seen) return;
            if (ride == null)
            {
                ride = new MandelbrotRide(Mathf.Clamp(SystemInfo.processorCount / 2, 1, MostThreads), Random.Range(0, int.MaxValue));
                shown = 0;
            }
            if (ride.Error != null)
            {
                Debug.LogWarning("[Enso] The Mandelbrot set stopped: " + ride.Error);
                StopRide();
                failed = true;
                return;
            }
            ride.Move(Time.deltaTime, steering, at.x, at.y, going, Photosensitive.Safe);
            Over = ride.Over; // it is all black by now, as the monolith is without it
            if (coming == null)
            {
                coming = ride.Paint();
                rows = 0;
                if (coming != null) MakeRoom(coming.Wide, coming.High);
            }
            else CopyStrip();
            Draw();
        }

        // One for each hand.
        readonly BeamColors[] beams = { new BeamColors(), new BeamColors() };
        readonly int[] beamSeen = { -1, -1 };   // the frame it was last pointed here

        /// <summary>
        /// Call every frame that a beam points at the front, at this place in heights of it from its middle. The beam takes on the colors there, keeps the last one
        /// over black, and turns white once it is all black.
        /// </summary>
        public void Paint(Pointer p, Vector2 at)
        {
            int hand = p.IsLeft ? 0 : 1;
            var beam = beams[hand];
            if (Time.frameCount - beamSeen[hand] > 2) beam.Begin();
            beamSeen[hand] = Time.frameCount;
            if (!Over && ride != null && ride.ColorAt(at.x, at.y, out float r, out float g, out float b)) beam.PointAt(r, g, b);
            beam.Move(Time.deltaTime, Over);
            p.Beam = beam;
        }

        /// <summary>The next time it can be seen, it begins with the whole set, even if you ended it.</summary>
        public void BeginAnew()
        {
            StopRide();
            Over = false;
        }

        /// <summary>The monolith is gone, or not blank any more. The next time, it begins with the whole set again.</summary>
        public void StopRide()
        {
            face.enabled = false;
            if (ride == null) return;
            ride.Dispose();
            ride = null;
            coming = null;
            for (int i = 0; i < textures.Length; i++) Drop(ref textures[i]);
            if (strip != null) Destroy(strip);
            strip = null;
        }

        static void Drop(ref RenderTexture texture)
        {
            if (texture == null) return;
            texture.Release();
            Destroy(texture);
            texture = null;
        }

        /// <summary>The oldest layer's texture takes the new picture. By now nothing of it can be seen.</summary>
        void MakeRoom(int wide, int high)
        {
            if (strip == null || strip.width != wide)
            {
                if (strip != null) Destroy(strip);
                strip = new Texture2D(wide, StripRows, GraphicsFormat.R8G8B8A8_SRGB, TextureCreationFlags.None) { name = "Mandelbrot strip" };
            }
            var old = textures[0];
            if (old != null && old.width == wide && old.height == high) return;
            Drop(ref textures[0]);
            textures[0] = new RenderTexture(wide, high, 0, GraphicsFormat.R8G8B8A8_SRGB)
            {
                name = "Mandelbrot picture", useMipMap = true, autoGenerateMips = false,
                filterMode = FilterMode.Trilinear, anisoLevel = 4, wrapMode = TextureWrapMode.Clamp
            };
            textures[0].Create();
        }

        void CopyStrip()
        {
            strip.SetPixelData(coming.Pixels, 0, rows * coming.Wide);
            strip.Apply(false);
            Graphics.CopyTexture(strip, 0, 0, 0, 0, coming.Wide, StripRows, textures[0], 0, 0, 0, rows);
            rows += StripRows;
            if (rows < coming.High) return;
            textures[0].GenerateMips();
            coming = null;
            ride.Show();
            var newest = textures[0];
            System.Array.Copy(textures, 1, textures, 0, textures.Length - 1);
            textures[textures.Length - 1] = newest;
        }

        void Draw()
        {
            bool any = false;
            for (int i = 0; i < textures.Length; i++)
            {
                bool ready = ride.LayerAt(i, out double ax, out double ay, out double bx, out double by, out double halfWide, out double part);
                any |= ready;
                places[i] = new Vector4((float)ax, (float)ay, (float)bx, (float)by);
                shapes[i] = new Vector4(ready ? (float)halfWide : 1, (float)MandelbrotPicture.HalfHigh, (float)part, 0);
                material.SetTexture(PictureIds[i], ready ? textures[i] : (Texture)Texture2D.blackTexture);
            }
            if (any) shown = Mathf.MoveTowards(shown, 1, Time.deltaTime / FadeIn);
            material.SetVectorArray(PlacesId, places);
            material.SetVectorArray(ShapesId, shapes);
            material.SetFloat(ShownId, Mathf.SmoothStep(0, 1, shown));
        }

        void OnDestroy()
        {
            StopRide();
            Destroy(material);
            Destroy(mesh);
        }
    }
}
