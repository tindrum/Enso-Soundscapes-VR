// Enso Soundscapes (Unity port) — a painting on a nail. Hold it with the grip and push it aside to look behind it. Let
// go and it swings back, scraping along the wall, and may come to rest a little off level. Set it nearly level by hand
// and it snaps to exactly level. It doesn't come off the wall. PictureSwing.cs has the swinging.
using UnityEngine;

namespace Enso.UnityApp
{
    public sealed class WallPainting : MonoBehaviour, IGrippable, ITouchable
    {
        const float OffWall = 0.006f;               // meters, with room for a picture behind it
        const float NailBelowTop = 0.03f;
        const float ShortestArm = 0.25f, AddedArm = 0.35f; // meters: a hand close to the nail turns it as if it were farther down
        const float LoudAt = 90f;                   // degrees per second: the scraping is loudest from here on
        const float Loudness = 0.35f;

        readonly PictureSwing swing = new PictureSwing();
        AudioSource scraping;
        Quaternion straight;
        Pointer holder;
        Vector2 addedArm;
        float distance, lastHand, handAngle, handSpeed, shownAngle, heard;

        /// <summary>piece: a painting with its middle at its own origin, facing its own +Z.</summary>
        public static WallPainting Create(Transform piece, AudioClip scrape)
        {
            Bounds size = SizeOf(piece);
            var nail = new GameObject(piece.name + " on its nail").transform;
            nail.SetParent(piece.parent, false);
            nail.localRotation = piece.localRotation;
            nail.position = piece.TransformPoint(new Vector3(0, size.max.y - NailBelowTop, OffWall));
            piece.SetParent(nail, true);
            var w = nail.gameObject.AddComponent<WallPainting>();
            w.straight = nail.localRotation;
            var box = nail.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = piece.localPosition + size.center;
            box.size = size.size;
            w.scraping = nail.gameObject.AddComponent<AudioSource>();
            w.scraping.clip = scrape;
            w.scraping.loop = true;
            w.scraping.playOnAwake = false;
            w.scraping.volume = 0;
            w.scraping.spatialBlend = 1;
            w.scraping.dopplerLevel = 0;
            w.scraping.minDistance = 0.8f;
            w.scraping.maxDistance = 12;
            return w;
        }

        /// <summary>The box around all of a piece, in its own directions.</summary>
        public static Bounds SizeOf(Transform piece)
        {
            var all = new Bounds();
            bool any = false;
            foreach (var f in piece.GetComponentsInChildren<MeshFilter>(true))
            {
                Bounds b = f.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                    Vector3 at = piece.InverseTransformPoint(f.transform.TransformPoint(corner));
                    if (any) all.Encapsulate(at); else all = new Bounds(at, Vector3.zero);
                    any = true;
                }
            }
            return all;
        }

        public bool CanGrip(RaycastHit hit) => holder == null;

        public void Grip(Pointer p, RaycastHit hit)
        {
            holder = p;
            distance = hit.distance;
            addedArm = Vector2.zero;
            Vector2 arm = Arm(p);
            if (arm.magnitude < ShortestArm)
            {
                float a = swing.Angle * Mathf.Deg2Rad;
                addedArm = new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * AddedArm; // down along the painting
            }
            lastHand = Toward(Arm(p));
            handAngle = swing.Angle;
            handSpeed = 0;
        }

        public void GripMove(Pointer p)
        {
            if (holder != p || this == null) return; // the room can vanish while you hold it
            float before = swing.Angle, hand = Toward(Arm(p));
            handAngle += Mathf.DeltaAngle(lastHand, hand); // added up, so that it doesn't jump when your hand passes over the nail
            lastHand = hand;
            float now = swing.Hold(handAngle);
            float speed = (now - before) / Mathf.Max(Time.deltaTime, 0.001f);
            handSpeed = Mathf.Lerp(handSpeed, speed, 1 - Mathf.Exp(-20 * Time.deltaTime));
            p.Rumble = now == 0 && before != 0 ? 0.5f : 0.25f * Mathf.Clamp01(Mathf.Abs(speed) / LoudAt); // a knock when it is level
        }

        public void GripRelease(Pointer p)
        {
            if (holder != p) return;
            holder = null;
            swing.LetGo(handSpeed);
        }

        /// <summary>From the nail to the hand, or to the point on its ray that took hold, flat along the wall.</summary>
        Vector2 Arm(Pointer p)
        {
            Vector3 at = transform.parent.InverseTransformPoint(p.Origin + p.Direction * distance) - transform.localPosition;
            at = Quaternion.Inverse(straight) * at;
            return new Vector2(at.x, at.y) + addedArm;
        }

        static float Toward(Vector2 arm) => Mathf.Atan2(arm.y, arm.x) * Mathf.Rad2Deg;

        void LateUpdate()
        {
            if (holder == null) swing.Move(Time.deltaTime);
            float speed = Mathf.Abs(swing.Angle - shownAngle) / Mathf.Max(Time.deltaTime, 0.001f);
            if (swing.Angle != shownAngle)
            {
                shownAngle = swing.Angle;
                transform.localRotation = straight * Quaternion.Euler(0, 0, shownAngle);
            }
            heard = Mathf.Lerp(heard, Mathf.Clamp01(speed / LoudAt), 1 - Mathf.Exp(-25 * Time.deltaTime));
            if (scraping.clip == null) return;
            bool audible = heard > 0.01f;
            if (audible && !scraping.isPlaying) { scraping.time = Random.value * scraping.clip.length * 0.9f; scraping.Play(); }
            else if (!audible && scraping.isPlaying) scraping.Stop();
            scraping.volume = Loudness * Mathf.Sqrt(heard);
            scraping.pitch = 0.75f + 0.45f * heard;
        }

        // The trigger does nothing here. These make it a target that a hand can also be inside of.
        public void Hover(bool on) { }
        public void Press(Pointer p, RaycastHit hit) { }
        public void Drag(Pointer p) { }
        public void Release(Pointer p) { }
    }
}
