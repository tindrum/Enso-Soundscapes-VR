// Enso Soundscapes (Unity port) — a circle on the moon above anything that was
// moved down into the ground, where it can't be seen. Grip the circle, and the
// thing comes up out of the ground into your grip.
using System.Collections.Generic;
using UnityEngine;

namespace Enso.UnityApp
{
    public sealed class BuriedMarker : MonoBehaviour
    {
        const float Radius = 0.25f, AboveGround = 0.03f;
        const int Points = 40;

        Transform thing;
        Grabbable grab;
        Collider handle;
        LineRenderer circle;
        GameObject sign;
        float top, lift;
        readonly List<GameObject> hidden = new List<GameObject>();

        /// <summary>top: how far the thing reaches above its middle. lift: how high its middle comes up out of the ground.</summary>
        public static void Create(Grabbable grab, string name, Color color, float top, float lift)
        {
            var go = new GameObject("Buried Marker");
            go.transform.SetParent(grab.transform, false);
            var m = go.AddComponent<BuriedMarker>();
            m.thing = grab.transform;
            m.grab = grab;
            m.top = top;
            m.lift = lift;
            grab.Marker = m;

            m.sign = new GameObject("Sign");
            m.sign.transform.SetParent(go.transform, false);
            var box = m.sign.AddComponent<BoxCollider>();
            box.center = new Vector3(0, 0.07f, 0);
            box.size = new Vector3(Radius * 2, 0.2f, Radius * 2);
            m.handle = box;
            Ui3D.Text(m.sign.transform, name, 0.045f, Color.Lerp(color, Color.white, 0.5f), new Vector3(0, 0.12f, 0));

            var ring = new GameObject("Circle");
            ring.transform.SetParent(m.sign.transform, false);
            m.circle = ring.AddComponent<LineRenderer>();
            m.circle.loop = true;
            m.circle.positionCount = Points;
            m.circle.widthMultiplier = 0.03f;
            m.circle.alignment = LineAlignment.TransformZ; // lie flat on the ground
            m.circle.sharedMaterial = Ui3D.Transparent(new Color(color.r, color.g, color.b, 0.9f));
            m.circle.sharedMaterial.renderQueue = 3100; // over anything else drawn on the ground
            m.sign.SetActive(false);
        }

        /// <summary>The thing is under the ground, and nobody is holding it.</summary>
        public bool Hiding => hidden.Count > 0;

        public bool Owns(Collider c) => c == handle;

        /// <summary>Bring the thing up out of the ground.</summary>
        public void Raise()
        {
            Vector3 at = thing.position;
            thing.position = new Vector3(at.x, MoonGround.HeightAt(at.x, at.z) + lift, at.z);
            Unhide();
            sign.SetActive(false);
        }

        void LateUpdate()
        {
            Vector3 at = thing.position;
            // In the real room there is no ground to hide anything.
            bool buried = MoonGround.Shown && at.y + top < MoonGround.HeightAt(at.x, at.z);
            if (sign.activeSelf != buried) sign.SetActive(buried);
            // While it's down there, the ray must find the circle and not the thing itself.
            if (buried && !grab.Grabbed) Hide(); else Unhide();
            if (buried) Place(at);
        }

        void Place(Vector3 at)
        {
            float ground = MoonGround.HeightAt(at.x, at.z);
            for (int i = 0; i < Points; i++) ground = Mathf.Max(ground, MoonGround.HeightAt(at.x + Edge(i).x, at.z + Edge(i).z));
            var middle = new Vector3(at.x, ground + AboveGround, at.z);
            sign.transform.position = middle;
            EnsoRig.FaceViewer(sign.transform);
            circle.transform.rotation = Quaternion.Euler(90, 0, 0);
            for (int i = 0; i < Points; i++) circle.SetPosition(i, middle + Edge(i));
        }

        static Vector3 Edge(int i)
        {
            float a = i * 2 * Mathf.PI / Points;
            return new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * Radius;
        }

        void Hide()
        {
            if (hidden.Count > 0) return;
            foreach (Transform part in thing)
                if (part != transform && part.gameObject.activeSelf) hidden.Add(part.gameObject);
            foreach (var part in hidden) part.SetActive(false);
        }

        void Unhide()
        {
            foreach (var part in hidden) part.SetActive(true);
            hidden.Clear();
        }
    }
}
