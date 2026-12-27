// Enso Soundscapes (Unity port) — the round menu that opens around a tempo orb when you
// press the bumper on it. It stays where it opened, while the orb moves on, and faces you. Keep
// the bumper down and drag outward through a slice: it stretches after you, and at
// its limit it does what it says. Or let go, and pick a slice later by pressing the bumper on
// it. Once the menu is open, the trigger does the same as the bumper. To cancel, point back at the middle, where a small black hole swallows the menu, or press
// either one anywhere else.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Enso.UnityApp
{
    /// <summary>
    /// Which slice of a round menu is being dragged out, and how far. Slice 0 is at the top, and the others
    /// follow clockwise.
    /// </summary>
    public struct RadialDrag
    {
        /// <summary>A slice stretches to this many times the menu's radius, and is then chosen.</summary>
        public const float Limit = 2.3f;

        /// <summary>-1 while the pointer is in the hole.</summary>
        public int Slice;
        /// <summary>How far that slice reaches now, where 1 is the edge of the menu.</summary>
        public float Reach;
        public bool AtLimit => Slice >= 0 && Reach >= Limit;

        public static int SliceAt(float x, float y, int slices)
        {
            float turns = Mathf.Atan2(x, y) / (2 * Mathf.PI);
            return (int)Mathf.Repeat(Mathf.Floor(turns * slices + 0.5f), slices);
        }

        /// <summary>x and y are from the middle of the menu, in the same units as its hole and radius.</summary>
        public void MoveTo(float x, float y, float hole, float radius, int slices)
        {
            float far = Mathf.Sqrt(x * x + y * y);
            // Once a slice has been pulled past the edge, it stays the one, even if you don't pull straight.
            if (far < hole) Slice = -1;
            else if (Slice < 0 || far <= radius) Slice = SliceAt(x, y, slices);
            Reach = Slice < 0 ? 1f : Mathf.Clamp(far / radius, 1f, Limit);
        }
    }

    /// <summary>
    /// Canceling by pointing at the middle of the menu. It opens with the pointer there, so that counts only once the
    /// pointer has been outside. Crossing the middle on the way to another slice is too quick to cancel.
    /// </summary>
    public struct CenterCancel
    {
        public const float Seconds = 0.45f;

        bool beenOut;
        /// <summary>How far along it is, 0 to 1.</summary>
        public float Pull;

        /// <summary>Call every frame. far: how far from the middle the pointer is. True once it has been there long enough.</summary>
        public bool Tick(float far, float hole, float dt)
        {
            if (far > hole) beenOut = true;
            Pull = Mathf.MoveTowards(Pull, beenOut && far < hole ? 1f : 0f, dt / Seconds);
            return Pull >= 1f;
        }
    }

    public sealed class OrbitMenu : MonoBehaviour, IHoverPoint, ISwitchHold
    {
        public readonly struct Item
        {
            public readonly string Label;
            public readonly Func<bool> Can; // whether it can be chosen now; always, if there is none
            public readonly Action Do;
            public Item(string label, Func<bool> can, Action act) { Label = label; Can = can; Do = act; }
            public bool Ready => Can == null || Can();
        }

        const int Spheres = 3;
        const int MostItems = 8; // OrbitMenu.cginc has room for as many
        // Sizes for every meter that the menu is away from you, so that it always looks equally large.
        const float SmallestHole = 0.03f, SliceDepth = 0.075f, TextHeight = 0.016f;
        const float Around = 1.5f,  LeastDepth = 0.05f;    // room around the orb, times its size; and the least depth of a slice, in meters
        const float InSeconds = 0.25f, OutSeconds = 0.2f, SpringBack = 8f, LightUp = 8f;
        const float ForgottenSeconds = 15f;                // closes by itself when nobody has pointed at it for this long
        const float TickRumble = 0.5f, TickSeconds = 0.04f, PullRumble = 0.35f, ChosenRumble = 1f, SwallowRumble = 0.6f;
        const float SwallowSeconds = 0.9f, DrawnInBy = 0.8f; // by then the menu is in, and the black hole itself closes
        static readonly Color OffText = new Color(0.36f, 0.37f, 0.39f);

        public bool IsOpen { get; private set; }
        static OrbitMenu latest;
        /// <summary>A menu is open, so a trigger pull anywhere else closes it.</summary>
        public static bool AnyOpen => latest != null && latest.IsOpen;

        /// <summary>The slice that a pointer is on, or -1.</summary>
        public int PointedAt => driver != null ? drag.Slice : hoverFrame >= Time.frameCount - 1 ? hoverSlice : -1;

        Item[] items = new Item[0];
        readonly List<TextMesh> labels = new List<TextMesh>();
        readonly float[] reach = new float[MostItems], lit = new float[MostItems], able = new float[MostItems];
        readonly bool[] wasPressed = new bool[3], wasBumper = new bool[3];
        Material mat, funnelMat;
        Mesh quad, funnel;
        Transform funnelShape;
        float falling; // the funnel's own clock, which runs faster while it pulls
        BoxCollider box;
        float hole, radius, away, shown, forgotten, tickUntil;
        int openedFrame, hoverFrame = -1, hoverSlice, chosen = -1;
        Color color;

        Pointer user;         // the one that opened the menu, or was last used on it
        CenterCancel cancel;
        bool swallowed;
        float gone;           // how far the black hole is with that, 0 to 1. There is no way back
        Pointer driver;       // the one whose bumper or trigger is held on the orb or on the menu
        bool byHand, tapping; // tapping: it was pressed on a slice, and hasn't left it
        int tapSlice;
        RadialDrag drag;
        Vector2 last;

        public static OrbitMenu Create(Transform parent)
        {
            var go = new GameObject("Orbit Menu");
            go.transform.SetParent(parent, false);
            var m = go.AddComponent<OrbitMenu>();
            m.box = go.AddComponent<BoxCollider>();
            var shader = Resources.Load<Shader>("EnsoOrbitMenu");
            if (shader == null) Debug.LogWarning("[Enso] EnsoOrbitMenu shader not found, so the orbit menu shows only its text.");
            else
            {
                m.quad = new Mesh
                {
                    name = "Orbit Menu",
                    vertices = new[] { new Vector3(-1, -1, 0), new Vector3(-1, 1, 0), new Vector3(1, 1, 0), new Vector3(1, -1, 0) },
                    triangles = new[] { 0, 1, 2, 0, 2, 3 }
                };
                m.quad.bounds = new Bounds(Vector3.zero, Vector3.one * 20f); // the shader makes it as large as it needs to be
                m.mat = new Material(shader);
                go.AddComponent<MeshFilter>().sharedMesh = m.quad;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = m.mat;
                mr.sortingOrder = 5; // over the planets' glow and the belts
            }
            m.BuildFunnel();
            go.SetActive(false);
            return m;
        }

        /// <summary>
        /// The black hole in the middle. The shader bends this flat disc into a funnel, away from you, and moves the
        /// spheres. x and y: the place on a disc of radius 1, or a sphere's corner. z: 0 for the disc, or 1 and up for the spheres.
        /// </summary>
        void BuildFunnel()
        {
            var shader = Resources.Load<Shader>("EnsoFunnel");
            if (shader == null) { Debug.LogWarning("[Enso] EnsoFunnel shader not found, so the orbit menu has no black hole."); return; }
            const int around = 48, rings = 20;
            var at = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i <= rings; i++)
                for (int k = 0; k <= around; k++)
                {
                    float far = Mathf.Max(i / (float)rings, 0.01f), a = k * 2 * Mathf.PI / around;
                    at.Add(new Vector3(Mathf.Sin(a) * far, Mathf.Cos(a) * far, 0));
                    if (i == rings || k == around) continue;
                    int n = i * (around + 1) + k, up = n + around + 1;
                    tris.AddRange(new[] { n, up, up + 1, n, up + 1, n + 1 });
                }
            for (int i = 1; i <= Spheres; i++) // after the disc, so that they are drawn over it
            {
                int n = at.Count;
                at.Add(new Vector3(-1, -1, i)); at.Add(new Vector3(-1, 1, i)); at.Add(new Vector3(1, 1, i)); at.Add(new Vector3(1, -1, i));
                tris.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
            }
            funnel = new Mesh { name = "Funnel" };
            funnel.SetVertices(at);
            funnel.SetTriangles(tris, 0, false);
            funnel.bounds = new Bounds(Vector3.zero, Vector3.one * 8f);
            funnelMat = new Material(shader);
            var go = new GameObject("Funnel");
            funnelShape = go.transform;
            funnelShape.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = funnel;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = funnelMat;
            mr.sortingOrder = 4; // under the slices
        }

        void OnDestroy()
        {
            if (quad != null) Destroy(quad);
            if (mat != null) Destroy(mat);
            if (funnel != null) Destroy(funnel);
            if (funnelMat != null) Destroy(funnelMat);
        }

        /// <summary>
        /// Opens around an orb, while p still holds the bumper on it. byHand: the controller is in the orb, so its own
        /// place counts instead of where its ray points. The first item is at the top, and the others follow clockwise.
        /// </summary>
        public void Open(Pointer p, bool byHand, Vector3 at, float orbRadius, Color ringColor, params Item[] list)
        {
            items = list;
            this.byHand = byHand;
            transform.position = at;
            FaceYou();
            away = Vector3.Distance(at, EnsoRig.HeadPosition);
            hole = Mathf.Max(orbRadius * Around, away * SmallestHole);
            radius = hole + Mathf.Max(away * SliceDepth, LeastDepth);
            box.size = new Vector3(radius * 2, radius * 2, 0.01f);
            box.enabled = true;
            color = ringColor;
            shown = forgotten = 0;
            chosen = -1;
            for (int i = 0; i < MostItems; i++) { reach[i] = 1; lit[i] = 0; able[i] = i < items.Length && items[i].Ready ? 1 : 0; }
            for (int i = 0; i < items.Length; i++)
            {
                if (i == labels.Count)
                {
                    var t = Ui3D.Text(transform, "", 1f, Ui3D.TextColor, Vector3.zero);
                    t.GetComponent<MeshRenderer>().sortingOrder = 6;
                    labels.Add(t);
                }
                labels[i].text = items[i].Label;
            }
            for (int i = 0; i < labels.Count; i++) labels[i].gameObject.SetActive(i < items.Length);
            driver = user = p;
            cancel = default;
            swallowed = false;
            gone = 0;
            tapping = false;
            drag = new RadialDrag { Slice = -1, Reach = 1 };
            last = Vector2.zero;
            openedFrame = Time.frameCount;
            IsOpen = true;
            latest = this;
            gameObject.SetActive(true);
            NotePresses();
            p.Rumble = TickRumble;
            Draw();
        }

        public void Close()
        {
            IsOpen = false;
            driver = null;
            box.enabled = false;
        }

        // ---------------- pointing and dragging ----------------

        public void Hover(bool on) { }

        public void HoverAt(Pointer p, RaycastHit hit)
        {
            Vector3 at = transform.InverseTransformPoint(hit.point);
            float far = new Vector2(at.x, at.y).magnitude;
            hoverSlice = far < hole || far > radius ? -1 : RadialDrag.SliceAt(at.x, at.y, items.Length);
            hoverFrame = Time.frameCount;
        }

        public void Press(Pointer p, RaycastHit hit) => PressAt(p, hit.point);
        public void Switch(Pointer p) => PressAt(p, p.HitPoint);
        public void SwitchDrag(Pointer p) => DragBy(p);
        public void SwitchRelease(Pointer p) => LetGo(p);

        void PressAt(Pointer p, Vector3 point)
        {
            Vector3 at = transform.InverseTransformPoint(point);
            last = new Vector2(at.x, at.y);
            // The collider is square, so its corners count as clicking away.
            if (last.magnitude < hole) Swallow(p);
            else if (last.magnitude > radius) Close();
            else StartOn(p);
        }

        /// <summary>
        /// For when the bumper or trigger is pressed on an orb that is passing in front of the menu: true if it points at a
        /// slice, which then has it, and not the orb.
        /// </summary>
        public bool Takes(Pointer p)
        {
            if (!IsOpen) return false;
            byHand = false;
            last = Vector2.zero;
            last = Where(p);
            if (last.magnitude < hole || last.magnitude > radius) return false;
            StartOn(p);
            return true;
        }

        void StartOn(Pointer p)
        {
            if (p != user) cancel = default;
            driver = user = p;
            byHand = false;
            drag = new RadialDrag { Slice = -1, Reach = 1 };
            drag.MoveTo(last.x, last.y, hole, radius, items.Length);
            tapping = true;
            tapSlice = drag.Slice;
        }

        public void Drag(Pointer p) => DragBy(p);
        public void Release(Pointer p) => LetGo(p);

        /// <summary>Call every frame while the bumper or trigger that was pressed on the orb or the menu stays down.</summary>
        public void DragBy(Pointer p)
        {
            if (!IsOpen || p != driver) return;
            last = Where(p);
            int before = drag.Slice;
            drag.MoveTo(last.x, last.y, hole, radius, items.Length);
            if (drag.Slice != before && drag.Slice >= 0) tickUntil = Time.unscaledTime + TickSeconds;
            tapping &= drag.Slice == tapSlice && drag.Reach <= 1f;
            bool ready = drag.Slice >= 0 && items[drag.Slice].Ready;
            if (ready && drag.AtLimit) { Choose(drag.Slice, p); return; }
            if (Time.unscaledTime < tickUntil) p.Rumble = TickRumble;
            else if (ready && drag.Reach > 1f) p.Rumble = PullRumble * (drag.Reach - 1f) / (RadialDrag.Limit - 1f);
        }

        /// <summary>It is let go. Short of the limit, nothing is chosen, unless it was a click on one slice.</summary>
        public void LetGo(Pointer p)
        {
            if (!IsOpen || p != driver) return;
            driver = null;
            byHand = false;
            forgotten = 0;
            if (tapping && items[tapSlice].Ready) Choose(tapSlice, p);
        }

        /// <summary>Canceled by the middle: the menu is drawn into the black hole.</summary>
        void Swallow(Pointer p)
        {
            swallowed = true;
            cancel.Pull = 1f;
            p.Feel(SwallowRumble);
            Close();
        }

        /// <summary>Cancels once the pointer that uses the menu has come back to the middle for a moment.</summary>
        void PullIn(float dt)
        {
            Vector2 before = last;
            last = new Vector2(radius * 9f, 0); // if it points past the menu altogether, it isn't in the middle
            float far = user.Tracked ? Where(user).magnitude : radius * 9f;
            last = before;
            if (cancel.Tick(far, hole, dt)) Swallow(user);
        }

        void Choose(int slice, Pointer p)
        {
            chosen = slice;
            p.Feel(ChosenRumble);
            Close();
            items[slice].Do();
        }

        /// <summary>Where the pointer is on the menu, from its middle.</summary>
        Vector2 Where(Pointer p)
        {
            Vector3 from = transform.InverseTransformPoint(p.Origin);
            if (byHand) return new Vector2(from.x, from.y);
            Vector3 way = transform.InverseTransformDirection(p.Direction);
            if (way.z < 0.05f || from.z > 0) return last; // pointing past the menu, or from behind it
            Vector3 at = from + way * (-from.z / way.z);
            return new Vector2(at.x, at.y);
        }

        // ---------------- every frame ----------------

        /// <summary>True if a trigger or bumper was pressed since the last frame on something other than the menu.</summary>
        bool ClickedAway()
        {
            bool click = false;
            for (int i = 0; i < 3; i++)
            {
                var p = Hand(i);
                if (!p.Tracked || p == driver) continue;
                click |= p.Pressed && !wasPressed[i] && !ReferenceEquals(p.Active, this);
                click |= p.Bumper && !wasBumper[i] && !ReferenceEquals(p.Switching, this);
            }
            NotePresses();
            return click && Time.frameCount != openedFrame;
        }

        void NotePresses()
        {
            for (int i = 0; i < 3; i++)
            {
                wasPressed[i] = Hand(i).Pressed;
                wasBumper[i] = Hand(i).Bumper;
            }
        }

        static Pointer Hand(int i) => i == 0 ? EnsoRig.Instance.Left : i == 1 ? EnsoRig.Instance.Right : EnsoRig.Instance.MousePointer;

        void FaceYou()
        {
            Vector3 look = transform.position - EnsoRig.HeadPosition;
            if (look.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(look);
        }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            bool pointedAt = hoverFrame == Time.frameCount;
            if (IsOpen)
            {
                forgotten = driver != null || pointedAt ? 0 : forgotten + dt;
                if (ClickedAway() || forgotten > ForgottenSeconds) Close();
                else PullIn(dt);
            }
            else if (!swallowed) cancel.Pull = 0;
            falling += dt * (1f + 3f * cancel.Pull);
            if (swallowed)
            {
                if (gone < DrawnInBy && gone + dt / SwallowSeconds >= DrawnInBy) user.Feel(ChosenRumble);
                gone += dt / SwallowSeconds;
                shown = Mathf.Min(shown, Mathf.InverseLerp(1f, DrawnInBy, gone));
            }
            else shown = Mathf.MoveTowards(shown, IsOpen ? 1f : 0f, dt / (IsOpen ? InSeconds : OutSeconds));
            if (!IsOpen && shown <= 0f) { gameObject.SetActive(false); return; }
            FaceYou();
            for (int i = 0; i < items.Length; i++)
            {
                if (IsOpen) able[i] = items[i].Ready ? 1f : 0f;
                bool pulled = driver != null && drag.Slice == i, held = pulled && able[i] > 0;
                bool on = i == chosen || able[i] > 0 && (pulled || driver == null && pointedAt && hoverSlice == i);
                lit[i] = Mathf.MoveTowards(lit[i], on ? 1f : 0f, dt * LightUp);
                if (held) reach[i] = drag.Reach;
                else if (i != chosen) reach[i] = Mathf.MoveTowards(reach[i], 1f, dt * SpringBack);
            }
            if (chosen >= 0) lit[chosen] = 1.6f; // a flash as it goes
            Draw();
        }

        void Draw()
        {
            float size = swallowed ? 1f : Mathf.SmoothStep(0.7f, 1f, shown);
            float drawn = Mathf.Clamp01(gone / DrawnInBy);
            drawn *= drawn * 1.001f; // a hair past the end, so that nothing is left of the rim
            for (int i = 0; i < items.Length; i++)
            {
                float turn = i * 2 * Mathf.PI / items.Length, far = (hole + radius * reach[i]) * 0.5f * size;
                // Into the black hole, like the slices (MenuDrawnIn in OrbitMenu.cginc).
                float now = Mathf.Sqrt(Mathf.Max(0f, far * far - drawn * radius * radius)), left = now / far;
                turn += 2.2f * drawn * (1f - left);
                far = now;
                labels[i].transform.localPosition = new Vector3(Mathf.Sin(turn) * far, Mathf.Cos(turn) * far, -0.002f * away);
                labels[i].characterSize = Mathf.Max(left, 0.001f) * Mathf.Max(away, 0.4f) * TextHeight / 9.6f * (1f + 0.35f * (reach[i] - 1f));
                var c = able[i] > 0 ? Color.Lerp(Ui3D.TextColor, Color.white, lit[i]) : OffText;
                c.a = shown * Mathf.Clamp01(left * 2f);
                labels[i].color = c;
            }
            if (funnelMat != null)
            {
                funnelShape.localScale = Vector3.one * (hole * (swallowed ? shown : size));
                funnelMat.SetFloat("_Clock", falling);
                funnelMat.SetFloat("_Pull", cancel.Pull);
                funnelMat.SetFloat("_Shown", shown);
            }
            if (mat == null) return;
            mat.SetColor("_Color", color);
            mat.SetVector("_Shape", new Vector4(hole, radius, items.Length, shown));
            mat.SetFloat("_Size", size);
            mat.SetFloat("_Drawn", drawn);
            mat.SetFloat("_Extent", radius * RadialDrag.Limit * 1.05f);
            mat.SetFloat("_Clock", Time.unscaledTime % 600f);
            mat.SetFloatArray("_Reach", reach);
            mat.SetFloatArray("_Lit", lit);
            mat.SetFloatArray("_Able", able);
        }
    }
}
