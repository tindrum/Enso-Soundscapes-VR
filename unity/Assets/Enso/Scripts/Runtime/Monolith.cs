// Enso Soundscapes (Unity port) — the guide. A green dome pulses on Hatch 6, behind where you
// start. The trigger or the bumper on it makes a black monolith pop out of the hatch and grow, and
// the guide scrolls up its face. The bumper on the monolith pauses the text and starts it again.
// Hold the trigger on it and drag to move the text by hand; that never moves the monolith.
// The trigger or the bumper on the hatch puts it away.
// The words are in Resources/EnsoGuide/monolith-guide.txt.
using UnityEngine;

namespace Enso.UnityApp
{
    public sealed class Monolith : MonoBehaviour, IPointerTarget, ISwitchable
    {
        // The sides are 1 : 4 : 9, the squares of 1, 2 and 3, as in Arthur C. Clarke's novel.
        const float Unit = 0.25f;
        const float Width = 4 * Unit, Height = 9 * Unit, Depth = Unit;
        const float FromHatch = 0.29f;                          // meters from the middle of the hatch to its face

        const float RiseSeconds = 2.2f, SinkSeconds = 1.3f;
        const float SmallAt = 0.06f;                            // its size in the hatch, compared with full size
        const float Hop = 0.3f;                                 // meters

        // ---- the text, in meters ----
        const float LetterSize = 0.04f, Margin = 0.07f;
        const float WindowBottom = 0.45f, WindowTop = 2.17f, FadeOver = 0.14f;
        const float StartTop = 1.5f;                            // height of the top of the text when it starts
        const float EndBottom = 1.05f;                          // and of its bottom when it stops
        const float ScrollSpeed = 0.022f;                       // meters per second
        const float WaitFirst = 2f, TextFade = 0.6f;            // seconds
        const float FootSize = 0.03f, FootFirst = 0.33f, FootSecond = 0.27f;

        const float Knock = 0.7f, KnockSeconds = 0.1f, GrowRumble = 0.25f;

        enum State { In, Rising, Out, Sinking }
        State state = State.In;
        Vector3 hatch, stand;
        Transform slab;
        BoxCollider box;
        Material slabMat;
        GuideLetters page, playing, pausedLine, below;
        HatchDome dome;
        float risen, shown, read, longest, wait, knockUntil;
        bool paused;
        Pointer dragger;
        float dragHeight;

        static readonly int ShadeId = Shader.PropertyToID("_Monolith"), ShadeTopId = Shader.PropertyToID("_MonolithTop");

        public static Monolith Create(Transform parent)
        {
            var go = new GameObject("Monolith");
            go.transform.SetParent(parent, false);
            var m = go.AddComponent<Monolith>();
            m.Build(parent);
            return m;
        }

        void Build(Transform parent)
        {
            hatch = MoonGround.GuideHatch;
            // It stands on the far side of the hatch and faces the middle of the room.
            Vector3 outward = new Vector3(hatch.x, 0, hatch.z).normalized;
            stand = hatch + outward * (FromHatch + Depth / 2);
            stand.y = 0;
            transform.rotation = Quaternion.LookRotation(outward, Vector3.up);

            slab = new GameObject("Slab").transform;
            slab.SetParent(transform, false);
            slab.localPosition = new Vector3(0, Height / 2, 0);
            slab.localScale = new Vector3(Width, Height, Depth);
            slab.gameObject.AddComponent<MeshFilter>().sharedMesh = Cube();
            var shader = Resources.Load<Shader>("EnsoMonolith");
            if (shader == null) Debug.LogWarning("[Enso] EnsoMonolith shader not found, so the monolith is plain black.");
            slabMat = shader != null ? new Material(shader) : Ui3D.Unlit(Color.black);
            slabMat.SetVector("_Size", new Vector4(Width, Height, Depth, 0));
            slab.gameObject.AddComponent<MeshRenderer>().sharedMaterial = slabMat;

            box = gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0, Height / 2, 0);
            box.size = new Vector3(Width, Height, Depth);

            var file = Resources.Load<TextAsset>("EnsoGuide/monolith-guide");
            if (file == null) Debug.LogWarning("[Enso] monolith-guide.txt is missing from Resources/EnsoGuide, so the monolith is blank.");
            float column = Width - 2 * Margin;
            var text = new GuideText(file != null ? file.text : "", LetterSize, column, GuideLetters.Advance);
            page = Letters("Guide", -column / 2, 0);
            page.Set(text.Letters);
            page.Material.SetVector("_Window", new Vector4(WindowBottom, WindowTop, FadeOver, 0));
            longest = Mathf.Max(0, text.Height - (StartTop - EndBottom));
            playing = Foot("Playing", text.Playing, FootFirst);
            pausedLine = Foot("Paused", text.Paused, FootFirst);
            below = Foot("Below", text.Below, FootSecond);

            dome = HatchDome.Create(parent, "Hatch 6 Dome", hatch, Toggle);
            Place();
        }

        GuideLetters Letters(string name, float x, float y)
        {
            var g = GuideLetters.Create(transform, name);
            g.transform.localPosition = new Vector3(x, y, -Depth / 2 - 0.002f);
            return g;
        }

        GuideLetters Foot(string name, string line, float height)
        {
            var g = Letters(name, 0, height);
            g.Set(GuideText.OneLine(line, FootSize, Ink.Small, GuideLetters.Advance));
            return g;
        }

        void OnDestroy()
        {
            Destroy(slab.GetComponent<MeshFilter>().sharedMesh);
            Destroy(slabMat);
            Shader.SetGlobalFloat(ShadeTopId, 0);
        }

        // ---------------- in and out of the hatch ----------------

        void Toggle(Pointer p)
        {
            if (state == State.In)
            {
                state = State.Rising;
                read = 0;
                wait = WaitFirst;
                paused = false;
            }
            else if (state == State.Out) state = State.Sinking;
            else return;
            dragger = null;
            knockUntil = Time.time + KnockSeconds;
        }

        void Update()
        {
            bool resting = state == State.In || state == State.Out;
            if (state == State.Rising)
            {
                risen = Mathf.MoveTowards(risen, 1, Time.deltaTime / RiseSeconds);
                if (risen >= 1) { state = State.Out; knockUntil = Time.time + KnockSeconds; }
            }
            else if (state == State.Sinking)
            {
                risen = Mathf.MoveTowards(risen, 0, Time.deltaTime / SinkSeconds);
                if (risen <= 0) { state = State.In; knockUntil = Time.time + KnockSeconds; }
            }
            shown = Mathf.MoveTowards(shown, state == State.Out ? 1 : 0, Time.deltaTime / (state == State.Out ? TextFade : TextFade / 3));
            if (state == State.Out && !paused && dragger == null)
            {
                if (wait > 0) wait -= Time.deltaTime;
                else read = Mathf.Min(read + ScrollSpeed * Time.deltaTime, longest);
            }
            dome.Pulsing = state == State.In;
            dome.Usable = resting;
            // Still for as long as nothing changes, apart from the text.
            if (!resting || risen > 0 || slab.gameObject.activeSelf) Place();

            float strength = Time.time < knockUntil ? Knock : resting ? 0 : GrowRumble * (state == State.Rising ? risen : 1 - risen);
            EnsoRig.Instance.Left.Feel(strength);
            EnsoRig.Instance.Right.Feel(strength);
        }

        void Place()
        {
            bool there = risen > 0;
            slab.gameObject.SetActive(there);
            box.enabled = state == State.Out;
            // First a small one climbs out of the hatch. Then it hops across to its place, growing on the way.
            float climb = Mathf.Clamp01(risen / 0.2f), grow = Mathf.SmoothStep(0, 1, (risen - 0.12f) / 0.88f);
            float size = Mathf.Lerp(SmallAt, 1, grow);
            Vector3 at = Vector3.Lerp(hatch, stand, grow);
            at.y += Hop * Mathf.Sin(Mathf.PI * grow) - (1 - climb * (2 - climb)) * size * Height;
            transform.position = at;
            transform.localScale = Vector3.one * size;

            // Its shadow on the moon (see MoonLight.cginc).
            float across = Mathf.Abs(transform.right.x), along = Mathf.Abs(transform.right.z);
            Shader.SetGlobalVector(ShadeId, new Vector4(at.x, at.z,
                (Width * across + Depth * along) * size / 2, (Width * along + Depth * across) * size / 2));
            Shader.SetGlobalFloat(ShadeTopId, there ? Mathf.Max(0, at.y + size * Height) : 0);

            bool lit = shown > 0;
            page.transform.localPosition = new Vector3(page.transform.localPosition.x, StartTop + read, page.transform.localPosition.z);
            page.gameObject.SetActive(lit);
            below.gameObject.SetActive(lit);
            playing.gameObject.SetActive(lit && !paused);
            pausedLine.gameObject.SetActive(lit && paused);
            foreach (var g in new[] { page, playing, pausedLine, below }) g.Material.SetFloat("_Shown", shown);
        }

        // ---------------- pointing at the monolith ----------------

        /// <summary>The bumper.</summary>
        public void Switch(Pointer p)
        {
            if (state != State.Out) return;
            paused = !paused;
            wait = 0;
            p.Rumble = 0.6f;
        }

        public void Hover(bool on) { }

        public void Press(Pointer p, RaycastHit hit)
        {
            if (state != State.Out || dragger != null || !OnFace(p, out dragHeight)) return;
            dragger = p;
            wait = 0;
        }

        public void Drag(Pointer p)
        {
            if (dragger != p || !OnFace(p, out float height)) return;
            read = Mathf.Clamp(read + height - dragHeight, 0, longest);
            dragHeight = height;
        }

        public void Release(Pointer p)
        {
            if (dragger == p) dragger = null;
        }

        /// <summary>How high on the monolith's face this points, meters. Off its ends, it counts as the end.</summary>
        bool OnFace(Pointer p, out float height)
        {
            height = 0;
            var face = new Plane(transform.forward, transform.position - transform.forward * (Depth / 2));
            if (!face.Raycast(new Ray(p.Origin, p.Direction), out float distance)) return false;
            height = Mathf.Clamp(p.Origin.y + p.Direction.y * distance, 0, Height);
            return true;
        }

        /// <summary>A cube 1 across. Made here because a build may leave out Unity's own.</summary>
        static Mesh Cube()
        {
            var verts = new Vector3[24];
            var normals = new Vector3[24];
            var tris = new int[36];
            for (int face = 0; face < 6; face++)
            {
                Vector3 n = Vector3.zero, a = Vector3.zero;
                n[face / 2] = face % 2 == 0 ? 1 : -1;
                a[(face / 2 + 1) % 3] = 1;
                Vector3 b = Vector3.Cross(n, a);
                int v = face * 4, t = face * 6;
                for (int i = 0; i < 4; i++)
                {
                    verts[v + i] = (n + a * (i == 0 || i == 3 ? -1 : 1) + b * (i < 2 ? -1 : 1)) / 2;
                    normals[v + i] = n;
                }
                tris[t] = v; tris[t + 1] = v + 1; tris[t + 2] = v + 2;
                tris[t + 3] = v; tris[t + 4] = v + 2; tris[t + 5] = v + 3;
            }
            return new Mesh { name = "Monolith", vertices = verts, normals = normals, triangles = tris };
        }
    }
}
