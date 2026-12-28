// Enso Soundscapes (Unity port) — a panel that pops out of a hatch. The control panel, About
// and System are all this one class. The panels are objects in the Enso scene, inside "Panels":
// their title, color, size and hatch are in the Inspector, and what is on each one comes from
// the PanelContent beside it (ControlPanel.cs, AboutPanel.cs, SystemPanel.cs).
//
// A new one from code:
//     PopOutPanel.Create<MyContent>("Weather", "weather", Color.cyan, height, width, depth, hatchHour);
// Leave out <MyContent> for an empty panel. Or duplicate one in the scene.
//
// All of them work alike: grip to move, bumper to hide, and the green dome on the hatch to
// hide or bring back (PanelHatch.cs). Whatever you put inside the panel's object, beside
// "Built from code", is decoration: it moves, hides and breaks up along with the panel.
using System.Collections.Generic;
using UnityEngine;

namespace Enso.UnityApp
{
    /// <summary>What is on a panel. Goes on the same object as its PopOutPanel.</summary>
    public abstract class PanelContent : MonoBehaviour
    {
        /// <summary>
        /// Puts everything inside "page". (0, 0, 0) there is the middle of the panel's front. Also runs in the
        /// Editor, where there is no music, headset or room yet: leave those to Update and to the buttons.
        /// </summary>
        public abstract void Build(PopOutPanel panel, Transform page);
    }

    [DisallowMultipleComponent]
    public sealed class PopOutPanel : MonoBehaviour, ISwitchable
    {
        // The three panels of this app all have this size, meters.
        public const float UsualHeight = 1.15f, UsualWidth = 0.84f, UsualDepth = 0.03f;
        /// <summary>Height of the colored bar at the top, meters.</summary>
        public const float BarHeight = 0.07f;
        /// <summary>The child that holds everything made here. It is made again each time, and never saved.</summary>
        public const string BuiltName = "Built from code";

        public static readonly Color Blue = new Color(0.05f, 0.27f, 0.72f), Green = new Color(0.04f, 0.42f, 0.17f),
            Yellow = new Color(0.93f, 0.76f, 0.1f), Orange = new Color(0.93f, 0.45f, 0.05f), Red = new Color(0.78f, 0.1f, 0.08f);

        const float HomeHeight = 1.3f; // of the panel's middle, meters
        const float Tilt = 8f;                          // degrees back, square to your eyes from the middle of the base
        const float FaceInset = 0.008f, FaceProud = 0.0015f; // the dark faces leave a lighter frame, and stand this far off the box

        [Tooltip("Shown on the bar at the top.")]
        public string Title = "Panel";
        [Tooltip("A name of its own, for remembering where you put it. No two panels may share one.")]
        public string Id = "panel";
        [Tooltip("The bar across the top, on the front, the back and the edges.")]
        public Color TitleColor = Blue;
        [Tooltip("Meters.")] public float Height = UsualHeight;
        [Tooltip("Meters.")] public float Width = UsualWidth;
        [Tooltip("Meters.")] public float Depth = UsualDepth;
        [Tooltip("The hatch it pops out of, as an hour on a clock lying on the floor: 12 is straight ahead, 3 to the right, 9 to the left. 6 is the monolith's."), Range(1, 12)]
        public int HatchHour = 12;
        [Tooltip("Out when the app starts, instead of inside its hatch.")]
        public bool StartsOut;

        /// <summary>Every panel in the running app, hidden ones too.</summary>
        public static readonly List<PopOutPanel> All = new List<PopOutPanel>();

        public Grabbable Grab { get; private set; }
        PanelHatch hatch;
        Material bar;
        TextMesh title, hint;
        const string HintText = "grip to move, bumper to hide";
        bool hintNoBumper; // which words it shows, see ButtonWords

        /// <summary>Makes a panel and its hatch's dome while the app runs. It starts inside the hatch, unless startsOut.</summary>
        public static PopOutPanel Create(string title, string id, Color titleColor, float height = UsualHeight, float width = UsualWidth, float depth = UsualDepth, int hatchHour = 12, bool startsOut = false)
        {
            var panel = Make(title, id, titleColor, height, width, depth, hatchHour, startsOut);
            panel.Begin();
            return panel;
        }

        /// <summary>The same, with something on it.</summary>
        public static PopOutPanel Create<T>(string title, string id, Color titleColor, float height = UsualHeight, float width = UsualWidth, float depth = UsualDepth, int hatchHour = 12, bool startsOut = false) where T : PanelContent
        {
            var panel = Make(title, id, titleColor, height, width, depth, hatchHour, startsOut);
            panel.gameObject.AddComponent<T>();
            panel.Begin();
            return panel;
        }

        static PopOutPanel Make(string title, string id, Color titleColor, float height, float width, float depth, int hatchHour, bool startsOut)
        {
            var go = new GameObject(title);
            go.transform.SetParent(EnsoApp.Instance.World, false);
            var p = go.AddComponent<PopOutPanel>();
            p.Title = title;
            p.Id = id;
            p.TitleColor = titleColor;
            p.Height = height;
            p.Width = width;
            p.Depth = depth;
            p.HatchHour = hatchHour;
            p.StartsOut = startsOut;
            return p;
        }

        /// <summary>Call once when the app starts. Brings the scene's panels to life, or makes the usual three if the scene has none.</summary>
        public static void BeginAll()
        {
            All.Clear();
            var found = new List<PopOutPanel>();
            foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                found.AddRange(root.GetComponentsInChildren<PopOutPanel>());
            foreach (var panel in found) panel.Begin();
            if (found.Count > 0) return;
            Create<ControlPanel>("Enso Soundscapes", "control", Blue, hatchHour: 12, startsOut: true);
            Create<AboutPanel>("About", "about", Green, hatchHour: 3);
            Create<SystemPanel>("System", "system", Yellow, hatchHour: 9);
        }

        void Begin()
        {
            All.Add(this);
            Build();
            Grab = gameObject.AddComponent<Grabbable>();
            Grab.OnMoved = () => EnsoApp.Instance.SaveLayout();
            BuriedMarker.Create(Grab, Title, TitleColor, Height / 2, Height / 2 + 0.1f);
            GoHome();
            hatch = PanelHatch.Create(EnsoApp.Instance.World, this);
        }

        void Update()
        {
            if (hintNoBumper == ButtonWords.NoBumper || hint == null) return;
            hintNoBumper = ButtonWords.NoBumper;
            hint.text = ButtonWords.Fit(HintText);
        }

        void OnDestroy()
        {
            All.Remove(this);
            if (hatch != null) Destroy(hatch.gameObject);
        }

        // ---------------- what it does ----------------

        /// <summary>Back at the edge of the base, straight out from its hatch, facing you.</summary>
        public void GoHome()
        {
            Vector3 at = MoonGround.HatchAt(HatchHour);
            at.y = 0;
            transform.position = at.normalized * MoonBase.CityEdge + Vector3.up * HomeHeight;
            EnsoRig.FaceViewer(transform);
            transform.rotation *= Quaternion.Euler(Tilt, 0, 0);
        }

        /// <summary>The bumper on it.</summary>
        public void Switch(Pointer p)
        {
            if (!Grab.Marker.Hiding) hatch.Hide(p); // under the ground, only its circle can be seen
        }

        /// <summary>Puts every panel into its hatch, out of sight, so that you come back to an empty moon.</summary>
        public static void PutAllAway()
        {
            foreach (var panel in All) if (panel.hatch != null) panel.hatch.PutAway();
        }

        public void SetTitleColor(Color color)
        {
            if (color == TitleColor && bar != null) return;
            TitleColor = color;
            if (bar == null) return;
            Ui3D.SetColor(bar, color);
            // Dark letters on a bright bar.
            bool bright = 0.3f * color.r + 0.59f * color.g + 0.11f * color.b > 0.5f;
            title.color = bright ? new Color(0.06f, 0.06f, 0.06f) : Color.white;
            hint.color = bright ? new Color(0.15f, 0.13f, 0.1f) : new Color(0.85f, 0.87f, 0.9f);
        }

        // ---------------- building ----------------

        /// <summary>Makes the panel from its settings, in place of what was made before.</summary>
        public void Build()
        {
            RemoveBuilt();
            var built = Child(transform, BuiltName);

            // A box with dark faces, and a bar that wraps around its top so that you know it from behind too.
            float below = Height - BarHeight;
            Ui3D.Box(built, "Body", new Vector3(Width, below, Depth), Ui3D.ButtonColor, new Vector3(0, -BarHeight / 2, Depth / 2));
            var face = new Vector2(Width - 2 * FaceInset, below - FaceInset);
            var middle = new Vector3(0, -BarHeight / 2 + FaceInset / 2, 0);
            Ui3D.Quad(built, "Front", face, Ui3D.PanelColor, middle + new Vector3(0, 0, -FaceProud), false);
            Ui3D.Quad(built, "Back", face, Ui3D.PanelColor, middle + new Vector3(0, 0, Depth + FaceProud), false).transform.localRotation = Quaternion.Euler(0, 180, 0);

            float barY = Height / 2 - BarHeight / 2;
            bar = Ui3D.Box(built, "Title bar", new Vector3(Width, BarHeight, Depth), TitleColor, new Vector3(0, barY, Depth / 2)).GetComponent<MeshRenderer>().sharedMaterial;
            title = Ui3D.PanelText(built, Title, 0.036f, Color.white, new Vector2(-Width / 2 + 0.03f, barY), TextAnchor.MiddleLeft);
            hint = Ui3D.PanelText(built, ButtonWords.Fit(HintText), 0.018f, Color.white, new Vector2(Width / 2 - 0.03f, barY), TextAnchor.MiddleRight);
            title.name = "Title";
            hint.name = "Hint";
            Color color = TitleColor;
            TitleColor = Color.clear;
            SetTitleColor(color);

            foreach (var content in GetComponents<PanelContent>()) content.Build(this, Child(built, content.GetType().Name));
        }

        public void RemoveBuilt()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
                if (transform.GetChild(i).name == BuiltName) Ui3D.Remove(transform.GetChild(i).gameObject);
        }

        static Transform Child(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

#if UNITY_EDITOR
        /// <summary>A setting was changed in the Inspector (see PanelPreview.cs).</summary>
        public static System.Action<PopOutPanel> Edited;
        void OnValidate()
        {
            Height = Mathf.Max(Height, BarHeight * 2);
            Width = Mathf.Max(Width, 0.1f);
            Depth = Mathf.Max(Depth, 0.002f);
            if (!Application.isPlaying) Edited?.Invoke(this);
        }
#endif
    }
}
