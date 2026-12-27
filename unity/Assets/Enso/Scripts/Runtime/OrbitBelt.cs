// Enso Soundscapes (Unity port) — the belt around a tempo orb: loops of a magnet's
// field, like the Van Allen belts, thin and slowly turning. Other planets that come
// close dent it. It drifts apart when its planet explodes, and grows back from the
// middle in lightning afterward. EnsoBelt.shader bends and lights it.
using System.Collections.Generic;
using UnityEngine;

namespace Enso.UnityApp
{
    /// <summary>
    /// What one hand feels of one belt: a punch on the way in and another on the way out, and next to
    /// nothing in between.
    /// </summary>
    public struct BeltTouch
    {
        const float Punch = 1f, PunchSeconds = 0.07f, Hum = 0.04f;
        const float EdgeRoom = 0.03f; // meters a hand must come back out, so that one resting on the edge isn't punched again and again

        bool known, inside; // known: the belt was there a moment ago too, so a change means that the hand crossed its edge
        float punchUntil;

        /// <summary>Call every frame, with no belt while there is none to feel. Returns the rumble, 0 to 1.</summary>
        public float Feel(OrbitBelt belt, Vector3 hand, float now)
        {
            if (belt == null || !belt.Solid) { known = inside = false; punchUntil = 0; return 0; }
            bool isIn = belt.Contains(hand, inside ? EdgeRoom : 0);
            if (known && isIn != inside) punchUntil = now + PunchSeconds;
            known = true;
            inside = isIn;
            return now < punchUntil ? Punch : isIn ? Hum : 0;
        }
    }

    public sealed class OrbitBelt
    {
        const int Loops = 14, Segments = 28; // Belt.cginc counts on this many segments
        const float LineStrength = 0.6f, InnerLineStrength = 0.35f, SkinStrength = 0.03f;
        const int MaxPresses = 4;
        const float Clearance = 1.15f, ExtraRoom = 0.03f; // room kept around a planet: times its size, plus this part of the belt's width

        readonly Transform shape;
        readonly Material mat;
        readonly Vector4[] presses = new Vector4[MaxPresses];
        int pressCount;
        Vector4 crush; // see CrushedBy
        float width;
        /// <summary>There is enough of it to feel.</summary>
        public bool Solid { get; private set; }

        public OrbitBelt(Transform shape, Material mat) { this.shape = shape; this.mat = mat; Hide(); }

        public void Hide() { if (shape.gameObject.activeSelf) shape.gameObject.SetActive(false); }

        /// <summary>Call first, every frame: where its middle is, and how far it reaches from there in meters.</summary>
        public void Place(Vector3 at, float halfWidth)
        {
            shape.localPosition = at;
            width = halfWidth;
            pressCount = 0;
            crush = Vector4.zero;
            for (int i = 0; i < MaxPresses; i++) presses[i] = Vector4.zero;
        }

        /// <summary>Then for every other planet. Ones too far away to touch the belt are ignored.</summary>
        public void PressedBy(Vector3 planet, float radius)
        {
            if (radius <= 0 || pressCount == MaxPresses) return;
            Vector3 from = (planet - shape.localPosition) * (1f / width);
            float room = radius * Clearance / width + ExtraRoom;
            if (from.sqrMagnitude > (1 + room) * (1 + room)) return;
            presses[pressCount++] = new Vector4(from.x, from.y, from.z, room);
        }

        /// <summary>The energy beam runs past at this distance in meters, in this direction. The belt crumples against it like a metal bowl.</summary>
        public void CrushedBy(Vector3 toward, float far)
        {
            if (far < width) crush = new Vector4(toward.x, toward.y, toward.z, Mathf.Max(far / width, 0.001f));
        }

        /// <summary>fold: 0 = as usual, 1 = drawn back into the planet.</summary>
        public void Show(Color color, float ringShown, in OrbView v, float fold)
        {
            if (!shape.gameObject.activeSelf) shape.gameObject.SetActive(true);
            shape.localScale = Vector3.one * width;
            Solid = v.Belt > 0.3f && fold < 0.3f && v.BeltRelease <= 0f;
            color = Color.Lerp(color, Color.white, 0.35f);
            color.a = ringShown;
            mat.SetColor("_Color", color);
            mat.SetFloat("_Spin", Time.time * 0.2f % (2 * Mathf.PI));
            mat.SetFloat("_Show", v.Belt);
            mat.SetFloat("_Reach", Mathf.SmoothStep(0f, 1f, v.BeltReach * (1f - fold)));
            mat.SetFloat("_Release", v.BeltRelease);
            mat.SetFloat("_Clock", Time.time);
            mat.SetFloat("_Zap", v.BeltZap);
            mat.SetVectorArray("_Press", presses);
            mat.SetVector("_Crush", crush);
        }

        /// <summary>
        /// Whether a point, measured from the belt's middle, is in the bubble that the belt forms. That takes in
        /// the hollows above and below the planet, where no loops run. margin: how much larger to make it, in meters.
        /// </summary>
        public bool Contains(Vector3 point, float margin)
        {
            point *= 1f / (width + margin);
            float far = point.magnitude;
            if (far > 1f) return false;
            if (far < 1e-4f) return true;
            Vector3 toward = point * (1f / far);
            float keep = 1f;
            for (int i = 0; i < pressCount; i++) keep = Mathf.Min(keep, Squeeze(toward, presses[i]));
            // A field loop is highest at 0.544 of its reach. Nearer than that, the bubble has a flat top.
            float across = Mathf.Max(0.544f, Mathf.Sqrt(point.x * point.x + point.z * point.z) / keep);
            if (across >= 1f) return false;
            float s2 = Mathf.Pow(across, 2f / 3f);
            return Mathf.Abs(point.y) / keep < s2 * Mathf.Sqrt(1f - s2);
        }

        /// <summary>How much of its size the belt keeps in this direction. The same as in Belt.cginc.</summary>
        public static float Squeeze(Vector3 toward, Vector4 press)
        {
            var at = new Vector3(press.x, press.y, press.z);
            float far = Mathf.Sqrt(at.sqrMagnitude);
            if (press.w <= 0 || far < 0.001f) return 1f;
            float deep = Mathf.Clamp(1f - (far - press.w), 0f, 0.9f);
            float wide = 1f - Mathf.Sqrt(1f - Mathf.Min(0.9f, press.w * press.w / (far * far)));
            return 1f - deep * Mathf.Exp(-0.4f * (1f - Vector3.Dot(toward, at) / far) / Mathf.Max(wide, 0.001f));
        }

        /// <summary>Two nested sets of field loops, 1 wide from the middle, with a faint skin between the outer ones.</summary>
        public static Mesh BuildMesh()
        {
            var verts = new List<Vector3>();
            var strands = new List<Vector4>(); // along the line (0 to 1), number of the line, strength
            var tris = new List<int>();

            // A strip along a field loop, from angle a to b around the middle.
            void Strip(int line, float a, float b, float inner, float outer, float strength)
            {
                int first = verts.Count;
                for (int i = 0; i <= Segments; i++)
                {
                    float along = i / (float)Segments, t = Mathf.PI * along;
                    // Fades toward the middle, where all the loops meet.
                    var strand = new Vector4(along, line, strength * Mathf.Sin(t), 0);
                    verts.Add(FieldLoop(t, a, inner)); strands.Add(strand);
                    verts.Add(FieldLoop(t, b, outer)); strands.Add(strand);
                    if (i == Segments) break;
                    int v = first + i * 2;
                    tris.AddRange(new[] { v, v + 1, v + 3, v, v + 3, v + 2 });
                }
            }

            for (int i = 0; i < Loops; i++)
            {
                float a = i * 2 * Mathf.PI / Loops, step = 2 * Mathf.PI / Loops;
                // Each line is two thin strips at right angles, so that it shows from every side.
                Strip(i, a - 0.008f, a + 0.008f, 1f, 1f, LineStrength);
                Strip(i, a, a, 0.985f, 1f, LineStrength);
                float mid = a + step / 2;
                Strip(i + Loops, mid - 0.008f, mid + 0.008f, 0.66f, 0.66f, InnerLineStrength);
                Strip(i + Loops, mid, mid, 0.65f, 0.66f, InnerLineStrength);
                Strip(i + 2 * Loops, a, a + step, 1f, 1f, SkinStrength); // Belt.cginc knows the skin by these numbers
            }
            var m = new Mesh { name = "Orbit Belt" };
            m.SetVertices(verts);
            m.SetUVs(0, strands);
            m.SetTriangles(tris, 0);
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 3.2f); // with room to drift apart
            return m;
        }

        /// <summary>A point on a magnet's field line: t runs from the top (0) round to the bottom (pi).</summary>
        static Vector3 FieldLoop(float t, float around, float width)
        {
            float s = Mathf.Sin(t), r = width * s * s;
            return new Vector3(Mathf.Sin(around) * r * s, r * Mathf.Cos(t), Mathf.Cos(around) * r * s);
        }
    }
}
