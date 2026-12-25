// Enso Soundscapes (Unity port) — makes the orbs that go round the rings
// something you can hold. Pull the trigger on one to stop it, move along the
// ring to drag it forward or back, and let go to set it off again from there.
// Stray too far above or below its ring and it slips out of your grip. While
// you hold one, a thin belt shaped like the Van Allen belts fades in to keep
// the next orbs at a distance.
using UnityEngine;

namespace Enso.UnityApp
{
    /// <summary>Orb number Index on one ring. OrbitArray moves it along with the orb you see.</summary>
    public sealed class TempoOrb : MonoBehaviour, ITouchable
    {
        // Rumble strength, 0 to 1.
        const float HoldRumble = 0.25f, BeltRumble = 0.55f, SlipRumble = 0.8f;
        const float TouchDistance = 0.4f; // picked up closer than this, it follows your hand instead of the ray

        public OrbitRing Ring;
        public int Index;
        public bool Hovered { get; private set; }
        /// <summary>How far the hand is above or below the ring: 0 to 1, where it slips.</summary>
        public float Strain { get; private set; }
        /// <summary>How far above or below the ring the hand may go, in meters.</summary>
        public float GripHeight { get; private set; }

        Transform center;
        SphereCollider ball;
        Pointer holder;
        float reach;         // distance along the ray to the hand's hold, when it's close
        Vector3 hold;        // where the hand or ray is on the ring's wall, seen from the center
        float startHeight;

        public bool Held => holder != null;
        VoiceOrbit Orbit => Ring.Voice.Orbit;

        public static TempoOrb Create(Transform parent, OrbitRing ring, int index)
        {
            var go = new GameObject(ring.Voice.Name + " Orb " + (index + 1));
            go.transform.SetParent(parent, false);
            var orb = go.AddComponent<TempoOrb>();
            orb.Ring = ring;
            orb.Index = index;
            orb.center = parent;
            orb.ball = go.AddComponent<SphereCollider>();
            orb.ball.enabled = false;
            return orb;
        }

        /// <summary>Call every frame. Orbs that can't be seen can't be held.</summary>
        public void Follow()
        {
            bool exists = Index < Orbit.Count && !Ring.Muted && !Ring.Moving;
            if (Held && !(exists && Orbit.Orbs[Index].Held)) LetGo();
            bool on = exists && (Held || Ring.Views[Index].Alpha > 0.3f);
            if (ball.enabled != on) ball.enabled = on;
            if (!exists) return;
            transform.localPosition = OrbitModel.PointAt(OrbitModel.StartAngle + Ring.PastDegrees(Index), Ring.Radius);
            // Easier to point at than it looks: never less than about 3 degrees wide.
            float far = Vector3.Distance(transform.position, EnsoRig.HeadPosition);
            ball.radius = Mathf.Max(OrbitModel.PlanetSize(Ring) * 0.7f, far * 0.025f);
        }

        void OnDestroy() => LetGo();

        void LetGo()
        {
            if (holder == null) return;
            holder = null;
            Strain = 0;
            if (Index < Orbit.Count) Orbit.Release(Index);
        }

        public void Hover(bool on) => Hovered = on;

        public void Press(Pointer p, RaycastHit hit)
        {
            if (Held || !ball.enabled) return;
            holder = p;
            reach = hit.distance < TouchDistance ? hit.distance : -1;
            hold = center.InverseTransformPoint(hit.point);
            hold = Reach(p);
            startHeight = hold.y;
            Orbit.Grab(Index);
        }

        /// <summary>Where the hand or ray is on the ring's wall now.</summary>
        Vector3 Reach(Pointer p)
        {
            Vector3 from = center.InverseTransformPoint(p.Origin), dir = center.InverseTransformDirection(p.Direction);
            return reach >= 0 ? from + dir * reach : OrbitModel.OnWall(from, dir, Ring.Radius, hold);
        }

        public void Drag(Pointer p)
        {
            if (holder != p) return; // it slipped, or the other hand has it
            Vector3 now = Reach(p);
            // Both the belt and this limit grow with distance, because a small turn of the wrist moves a far orb a lot.
            GripHeight = Mathf.Max(OrbitModel.PlanetSize(Ring) * 1.6f, 0.09f * Vector3.Distance(center.InverseTransformPoint(p.Origin), now));
            Strain = Mathf.Abs(now.y - startHeight) / GripHeight;
            if (Strain >= 1f) { LetGo(); return; }

            float moved = Mathf.DeltaAngle(OrbitModel.AngleOf(hold), OrbitModel.AngleOf(now));
            hold = now;
            Orbit.Drag(Index, moved / Ring.StepDegrees);
            p.Rumble = Mathf.Max(Mathf.Lerp(HoldRumble, BeltRumble, Ring.Views[Index].Belt), SlipRumble * Mathf.InverseLerp(0.6f, 1f, Strain));
        }

        public void Release(Pointer p) { if (holder == p) LetGo(); }
    }

    /// <summary>The belt around a held orb: loops of a magnet's field, thin and slowly turning.</summary>
    public sealed class OrbitBelt
    {
        const int Loops = 14, Segments = 28;
        const float HeightOfLoop = 0.385f; // how tall a field loop of width 1 is, above the middle

        readonly Transform shape;
        readonly Material mat;

        public OrbitBelt(Transform shape, Material mat) { this.shape = shape; this.mat = mat; Hide(); }

        public void Hide() { if (shape.gameObject.activeSelf) shape.gameObject.SetActive(false); }

        public void Show(Vector3 at, float width, float height, Color color, float alpha)
        {
            if (alpha <= 0.01f) { Hide(); return; }
            if (!shape.gameObject.activeSelf) shape.gameObject.SetActive(true);
            shape.localPosition = at;
            shape.localRotation = Quaternion.Euler(0, Time.time * 12f % 360f, 0);
            float grow = Mathf.Lerp(0.8f, 1f, alpha); // swells a little as it fades in
            shape.localScale = new Vector3(width * grow, height / HeightOfLoop * grow, width * grow);
            color = Color.Lerp(color, Color.white, 0.35f);
            color.a = alpha;
            Ui3D.SetColor(mat, color);
        }

        /// <summary>Two nested sets of field loops, 1 wide from the middle, with a faint skin between the outer ones.</summary>
        public static Mesh BuildMesh()
        {
            var verts = new System.Collections.Generic.List<Vector3>();
            var colors = new System.Collections.Generic.List<Color>();
            var tris = new System.Collections.Generic.List<int>();

            // A strip along a field loop, from angle a to b around the middle.
            void Strip(float a, float b, float inner, float outer, float alpha)
            {
                int first = verts.Count;
                for (int i = 0; i <= Segments; i++)
                {
                    float t = Mathf.PI * i / Segments;
                    // Fades toward the middle, where all the loops meet.
                    var c = new Color(1, 1, 1, alpha * Mathf.Sin(t));
                    verts.Add(FieldLoop(t, a, inner)); colors.Add(c);
                    verts.Add(FieldLoop(t, b, outer)); colors.Add(c);
                    if (i == Segments) break;
                    int v = first + i * 2;
                    tris.AddRange(new[] { v, v + 1, v + 3, v, v + 3, v + 2 });
                }
            }

            for (int i = 0; i < Loops; i++)
            {
                float a = i * 2 * Mathf.PI / Loops, step = 2 * Mathf.PI / Loops;
                // Each line is two thin strips at right angles, so that it shows from every side.
                Strip(a - 0.008f, a + 0.008f, 1f, 1f, 0.6f);
                Strip(a, a, 0.985f, 1f, 0.6f);
                float mid = a + step / 2;
                Strip(mid - 0.008f, mid + 0.008f, 0.66f, 0.66f, 0.35f);
                Strip(mid, mid, 0.65f, 0.66f, 0.35f);
                Strip(a, a + step, 1f, 1f, 0.06f);
            }
            var m = new Mesh { name = "Orbit Belt" };
            m.SetVertices(verts);
            m.SetColors(colors);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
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
