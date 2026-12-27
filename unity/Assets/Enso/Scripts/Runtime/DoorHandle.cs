// Enso Soundscapes (Unity port) — the handle of a door that doesn't open. Hold it with the grip and it turns down
// as far as your hand goes, with a faint sound of the lock. Let go and it springs back.
using UnityEngine;

namespace Enso.UnityApp
{
    public sealed class DoorHandle : MonoBehaviour, IGrippable, ITouchable
    {
        const float MostTurned = 70f;               // degrees
        const float Lever = 0.11f;                  // meters: how far your hand goes down to turn it by one radian
        const float Catches = 12f;                  // degrees: from here on the lock moves, and is heard
        const float Spring = 20f;                   // how fast it returns, per second
        const float Loudness = 0.45f;

        AudioSource sound;
        AudioClip down, up;
        Pointer holder;
        float distance, startHeight, startAngle, angle;
        float way = 1;                              // 1 when the lever points to the door's +X, -1 when it points to -X
        bool caught;

        /// <summary>lever: the part of the model that turns, about its own origin and the direction that the door faces.</summary>
        public static DoorHandle Create(Transform door, Transform lever, AudioClip down, AudioClip up)
        {
            var go = new GameObject("Door handle");
            go.transform.SetParent(door, false);
            go.transform.position = lever.position;
            var shape = lever.GetComponentInChildren<MeshFilter>();
            float points = shape == null ? 0 : go.transform.InverseTransformPoint(shape.transform.TransformPoint(shape.sharedMesh.bounds.center)).x;
            lever.SetParent(go.transform, true);
            var h = go.AddComponent<DoorHandle>();
            h.way = points < 0 ? -1 : 1;
            h.down = down;
            h.up = up;
            h.sound = go.AddComponent<AudioSource>();
            h.sound.playOnAwake = false;
            h.sound.spatialBlend = 1;
            h.sound.dopplerLevel = 0;
            h.sound.minDistance = 0.4f;
            h.sound.maxDistance = 8;
            // Larger than the handle, so that it is easy to catch.
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0.055f * h.way, 0, 0.02f);
            box.size = new Vector3(0.20f, 0.10f, 0.11f);
            return h;
        }

        public bool CanGrip(RaycastHit hit) => holder == null;

        public void Grip(Pointer p, RaycastHit hit)
        {
            holder = p;
            distance = hit.distance;
            startHeight = HandHeight(p);
            startAngle = angle;
        }

        public void GripMove(Pointer p)
        {
            if (holder != p || this == null) return; // the room can vanish while you hold it
            float turned = startAngle + (startHeight - HandHeight(p)) / Lever * Mathf.Rad2Deg;
            float before = angle;
            angle = Mathf.Clamp(turned, 0, MostTurned);
            if (!caught && angle > Catches) { caught = true; Play(down); }
            else if (caught && angle < Catches / 2) { caught = false; Play(up); }
            if (angle != before) p.Rumble = angle >= MostTurned ? 0.5f : 0.12f; // a knock where it stops
            Show();
        }

        public void GripRelease(Pointer p)
        {
            if (holder != p || this == null) return;
            holder = null;
            if (caught) Play(up);
            caught = false;
        }

        /// <summary>The height of the point on the ray where it took hold.</summary>
        float HandHeight(Pointer p) => p.Origin.y + p.Direction.y * distance;

        void Play(AudioClip clip) { if (clip != null) sound.PlayOneShot(clip, Loudness); }

        void Update()
        {
            if (holder != null || angle == 0) return;
            angle *= Mathf.Exp(-Spring * Time.deltaTime);
            if (angle < 0.05f) angle = 0;
            Show();
        }

        // Its door faces +Z. For a lever that points to +X, down is a negative turn.
        void Show() => transform.localRotation = Quaternion.Euler(0, 0, -angle * way);

        // The trigger does nothing here. These make it a target that a hand can also be inside of.
        public void Hover(bool on) { }
        public void Press(Pointer p, RaycastHit hit) { }
        public void Drag(Pointer p) { }
        public void Release(Pointer p) { }
    }
}
