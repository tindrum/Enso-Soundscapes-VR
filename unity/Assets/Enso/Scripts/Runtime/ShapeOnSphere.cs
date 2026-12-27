// Enso Soundscapes (Unity port) — a playground for the tools in SphereShapes.cs. The app itself
// doesn't use it. In the Editor:
//
//   1. Open the Enso scene and choose GameObject > 3D Object > Sphere. Set its Position to -2, 1.5, 2.
//   2. With the sphere selected, choose Add Component > Shape On Sphere.
//   3. Press Play, look left (hold the right mouse button and drag), and change the settings in the Inspector.
//
// Don't save the scene afterward, or delete the sphere first, unless you want it in the app.
// All it does is in Start and Update below. Copy what you like.
using UnityEngine;

namespace Enso.UnityApp
{
    public sealed class ShapeOnSphere : MonoBehaviour
    {
        public enum Kind { Omega, Star, Triangle }

        public Kind Shape = Kind.Omega;
        [Range(0.2f, 0.95f)] public float Size = 0.75f;
        [Range(1, 60)] public int Circles = 24;
        [Range(0.02f, 0.1f)] public float SmallCircle = 0.055f;
        [Range(0.02f, 0.14f)] public float MediumCircle = 0.09f;
        [Range(0.05f, 2f)] public float Speed = 0.5f;
        public Color Color = new Color(1f, 0.62f, 0.2f);

        Swarm swarm;
        Transform[] markers = new Transform[0];
        bool changed;

        void Start()
        {
            foreach (var m in markers) if (m != null) Destroy(m.gameObject);

            // 1. The shape, as an outline on flat paper.
            Vector2[] outline = Shape == Kind.Omega ? Shapes.Omega() : Shape == Kind.Star ? Shapes.Star(5) : Shapes.Triangle();
            outline = Shapes.Scaled(outline, Size);

            // 2. The circles inside it.
            swarm = new Swarm(outline, Swarm.SmallAndMedium(Circles, SmallCircle, MediumCircle));

            // Something to see for each circle.
            markers = new Transform[Circles];
            for (int i = 0; i < Circles; i++)
            {
                var dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(dot.GetComponent<Collider>());
                dot.name = "Circle " + i;
                dot.GetComponent<MeshRenderer>().sharedMaterial = Ui3D.Unlit(Color);
                markers[i] = dot.transform;
            }
        }

        void Update()
        {
            // 3. Let them swirl.
            swarm.Fastest = Speed;
            swarm.Slowest = Speed * 0.45f;
            swarm.Swirl(Time.deltaTime);

            // 4. Press them onto the sphere, on the side that faces you.
            float radius = transform.lossyScale.x * 0.5f; // Unity's sphere is 1 wide
            Vector3 facing = (EnsoRig.HeadPosition - transform.position).normalized;
            for (int i = 0; i < swarm.Count; i++)
            {
                markers[i].position = SpherePress.Onto(swarm.At(i), transform.position, radius, facing, Vector3.up);
                markers[i].localScale = Vector3.one * (swarm.RadiusOf(i) * 2f * radius);
            }
        }

        /// <summary>Unity calls this when you change something in the Inspector.</summary>
        void OnValidate() { changed = swarm != null; }
        void LateUpdate() { if (changed) { changed = false; Start(); } }

        void OnDestroy() { foreach (var m in markers) if (m != null) Destroy(m.gameObject); }
    }
}
