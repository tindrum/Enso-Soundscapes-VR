// Enso Soundscapes (Unity port) — a plain gray controller, for when the headset's own
// model is missing or cannot be located (see ControllerModel.cs). It has a trigger, a grip, a thumbstick and the
// lettered buttons, about where most controllers have them. Each of the three that do Enso's jobs has
// its own color, lights up while you press it, and has a label that shows while you look at your hand.
// For a few well-known headsets on a PC, a model of the real controller takes the place of the gray shapes (see
// ReadyModel.cs). It gets the same light and labels.
using GLTFast;
using UnityEngine;

namespace Enso.UnityApp
{
    public sealed class StandInController : MonoBehaviour
    {
        // Labels: letter height, how far to the side they stand and how far apart, all in meters.
        const float LabelHeight = 0.013f, LabelAside = 0.05f, LabelApart = 0.014f, LineWidth = 0.001f;
        // The exit button's label stands closer in and toward you. Labels above one another keep at least this gap.
        const float ExitAside = 0.04f, ExitBack = 0.01f, LabelGap = 0.004f;
        // They show within this many degrees of where you look, and are gone beyond the second. Nor do they show farther away than an arm.
        const float LookFull = 22, LookGone = 30, ArmFull = 0.7f, ArmGone = 0.85f, FadeSeconds = 0.15f;

        static readonly Color Plastic = new Color(0.35f, 0.37f, 0.42f), Dark = new Color(0.16f, 0.17f, 0.2f), Letter = new Color(0.95f, 0.95f, 0.95f);
        static readonly Color SettingsColor = new Color(0.45f, 0.68f, 1f), TriggerColor = new Color(1f, 0.75f, 0.25f), GripColor = new Color(0.4f, 0.85f, 0.5f), ExitColor = new Color(1f, 0.45f, 0.4f);
        static readonly Vector3 HeadAt = new Vector3(0, -0.008f, -0.03f), HeadSize = new Vector3(0.06f, 0.035f, 0.07f);

        /// <summary>A button that does one of Enso's jobs, and its label.</summary>
        sealed class Part
        {
            public Transform At;
            public Material Look;
            public Color Color;
            public Renderer Real; // the same button on a model of the real controller, if that shows
            public TextMesh Label;
            public LineRenderer Line;
            public float Side, Up; // where its label goes, as you see it: 1 is right or up
            public float Aside = LabelAside, Back; // how far to the side, and how far toward you
            public int Lines = 1;
            public float Shift; // how far up it moves, to make room for another label

            public Vector3 Middle => Real != null ? Real.bounds.center : At.position;
        }

        float inward; // the side the lettered buttons are on: the thumb side of each hand. 1 is right
        GameObject gray;       // the plain shapes
        ReadyModel ready;      // the real controller instead, or null
        bool chosen;           // which of the two it is has been decided
        IDeferAgent loadBudget;
        Transform stick;
        Quaternion stickRest;
        Part face, bumper, trigger, grip;
        Part exit; // the button that takes you out of Enso. Only on the models of real controllers: elsewhere it isn't known where it is
        GameObject faceOnly;   // the lettered buttons, for controllers without a bumper
        Material lineLook;
        float shown;           // how clearly the labels show, 0 to 1

        public static StandInController Create(string hand, Transform origin, bool isLeft, IDeferAgent loadBudget)
        {
            var go = new GameObject(hand + " Stand-in Controller");
            go.SetActive(false);
            go.transform.SetParent(origin, false);
            var c = go.AddComponent<StandInController>();
            c.inward = isLeft ? 1 : -1;
            c.loadBudget = loadBudget;
            c.Build(isLeft ? "X" : "A", isLeft ? "Y" : "B");
            return c;
        }

        void Build(string first, string second)
        {
            var plastic = ControllerModel.NewMaterial(Plastic);
            var dark = ControllerModel.NewMaterial(Dark);
            var slope = Quaternion.Euler(55, 0, 0);
            var handle = new Vector3(0, -0.045f, -0.08f);
            gray = new GameObject("Gray");
            gray.transform.SetParent(transform, false);
            Shape(gray.transform, PrimitiveType.Sphere, HeadAt, Quaternion.identity, HeadSize, plastic);
            Shape(gray.transform, PrimitiveType.Capsule, handle, slope, new Vector3(0.032f, 0.055f, 0.032f), plastic);

            // Outward of the lettered buttons, as on the Touch and Vive controllers.
            stick = Shape(gray.transform, PrimitiveType.Cylinder, OnTop(-inward * 0.009f, -0.022f), Quaternion.identity, new Vector3(0.017f, 0.005f, 0.017f), dark);
            stickRest = stick.localRotation;

            faceOnly = new GameObject("Lettered buttons");
            faceOnly.transform.SetParent(gray.transform, false);
            face = Job(SettingsColor, first + ": settings", inward, 0);
            face.At = Button(first, OnTop(inward * 0.012f, -0.045f), face.Look);
            Button(second, OnTop(inward * 0.018f, -0.03f), dark);

            bumper = Job(SettingsColor, "Bumper: settings", inward, 0);
            bumper.At = Shape(gray.transform, PrimitiveType.Cube, new Vector3(0, -0.006f, 0.004f), Quaternion.identity, new Vector3(0.03f, 0.008f, 0.01f), bumper.Look);
            exit = Job(ExitColor, "Noob\nEjector", -inward, -1.4f); // below the trigger's label: see MakeRoom
            exit.Lines = 2;
            exit.Aside = ExitAside;
            exit.Back = ExitBack;
            trigger = Job(TriggerColor, "Trigger: play, press", -inward, 1);
            trigger.At = Shape(gray.transform, PrimitiveType.Capsule, new Vector3(0, -0.026f, -0.012f), Quaternion.Euler(-20, 0, 0), new Vector3(0.014f, 0.014f, 0.016f), trigger.Look);
            grip = Job(GripColor, "Grip: move", inward, -1); // the side its button is on
            grip.At = Shape(gray.transform, PrimitiveType.Sphere, handle + slope * new Vector3(inward * 0.013f, 0.012f, 0), slope, new Vector3(0.012f, 0.036f, 0.018f), grip.Look);
        }

        /// <summary>A place on top of the head, x to the right and z forward.</summary>
        static Vector3 OnTop(float x, float z)
        {
            float a = 2 * (x - HeadAt.x) / HeadSize.x, b = 2 * (z - HeadAt.z) / HeadSize.z;
            return new Vector3(x, HeadAt.y + HeadSize.y / 2 * Mathf.Sqrt(Mathf.Max(0, 1 - a * a - b * b)), z);
        }

        static Transform Shape(Transform parent, PrimitiveType type, Vector3 at, Quaternion turned, Vector3 size, Material look)
        {
            var go = GameObject.CreatePrimitive(type);
            Destroy(go.GetComponent<Collider>()); // the ray must not hit your own controller
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localRotation = turned;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = look;
            return go.transform;
        }

        Transform Button(string letter, Vector3 at, Material look)
        {
            const float half = 0.003f;
            var button = Shape(faceOnly.transform, PrimitiveType.Cylinder, at, Quaternion.identity, new Vector3(0.012f, half, 0.012f), look);
            var text = Ui3D.Text(faceOnly.transform, letter, 0.011f, Letter, at + Vector3.up * (half + 0.0005f));
            text.transform.localRotation = Quaternion.Euler(90, 0, 0); // lying on it, to be read from above
            Ui3D.OnPanel(text);
            return button;
        }

        Part Job(Color color, string words, float side, float up)
        {
            var part = new Part { Color = color, Look = ControllerModel.NewMaterial(color * 0.6f), Side = side, Up = up };
            part.Label = Ui3D.Text(transform, words, LabelHeight, color, Vector3.zero, side > 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
            Ui3D.OnPanel(part.Label);
            var line = new GameObject("Line");
            line.transform.SetParent(transform, false);
            part.Line = line.AddComponent<LineRenderer>();
            part.Line.useWorldSpace = true;
            part.Line.positionCount = 2;
            part.Line.widthMultiplier = LineWidth;
            if (lineLook == null) lineLook = Ui3D.Transparent(Color.white);
            part.Line.sharedMaterial = lineLook;
            return part;
        }

        /// <summary>Puts it in your hand. Call every frame while it shows.</summary>
        public void Show(Pointer p)
        {
            transform.SetPositionAndRotation(p.Origin, p.Rotation);
            if (!chosen)
            {
                if (ready == null) ready = ReadyModel.ForHeadset(p, inward > 0, transform, loadBudget);
                chosen = ready == null || !ready.Loading;
                if (chosen && ready != null && ready.Loaded)
                {
                    gray.SetActive(false);
                    TakeOver(face, ready.Settings);
                    if (p.IsWand) face.Label.text = "Menu: settings";
                    exit.At = ready.Exit;
                    if (ready.IsWand)
                    {
                        PutOnSide(exit, inward); // below the menu button's label
                        exit.Up = -1.5f;
                        PutOnSide(grip, -inward); // out of its way: wands have a grip button on both sides
                    }
                    TakeOver(trigger, ready.Trigger);
                    TakeOver(grip, ready.Grip);
                }
            }
            bool real = ready != null && ready.Loaded;
            if (real) ready.Show(p);
            bool letters = ButtonWords.Now != ButtonWords.Kind.Bumper;
            if (faceOnly.activeSelf != letters) faceOnly.SetActive(letters);
            if (bumper.At.gameObject.activeSelf == letters) bumper.At.gameObject.SetActive(!letters);

            stick.localRotation = Quaternion.Euler(p.Stick.y * 20, 0, -p.Stick.x * 20) * stickRest;
            Light(face, p.Bumper);
            Light(bumper, p.Bumper);
            Light(trigger, p.Pressed);
            Light(grip, p.Gripping);

            var head = EnsoRig.Instance.Head;
            Vector3 toHand = transform.TransformPoint(HeadAt) - head.position;
            float wanted = Mathf.Min(Mathf.InverseLerp(LookGone, LookFull, Vector3.Angle(head.forward, toHand)), Mathf.InverseLerp(ArmGone, ArmFull, toHand.magnitude));
            shown = Mathf.MoveTowards(shown, wanted, Time.unscaledDeltaTime / FadeSeconds);
            MakeRoom(head, letters, real);
            Label(face, head, letters && (!real || face.Real != null) ? shown : 0);
            Label(bumper, head, letters || real ? 0 : shown);
            Label(exit, head, real && exit.At != null ? shown : 0);
            Label(trigger, head, shown);
            Label(grip, head, shown);
        }

        void OnDestroy() => ready?.Release();

        /// <summary>The model's own button lights up and gets the label from now on.</summary>
        static void TakeOver(Part part, Renderer[] button)
        {
            if (button.Length == 0) return;
            part.Real = button[0];
            part.Look = new Material(button[0].sharedMaterial); // the whole model shares one, and only this part must light up
            foreach (var r in button) r.sharedMaterial = part.Look;
        }

        static void Light(Part part, bool pressed) => part.Look.SetColor(GLTFast.Materials.MaterialProperty.EmissiveFactor, pressed ? part.Color * 0.4f : Color.black);

        static void PutOnSide(Part part, float side)
        {
            part.Side = side;
            part.Label.anchor = side > 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
            part.Label.alignment = side > 0 ? TextAlignment.Left : TextAlignment.Right;
        }

        /// <summary>Tilting the hand brings the buttons, and so their labels, closer together as you see them. The trigger's label then
        /// moves up, clear of the exit button's, and the grip's moves down, clear of the settings button's.</summary>
        void MakeRoom(Transform head, bool letters, bool real)
        {
            trigger.Shift = grip.Shift = 0;
            if (real && exit.At != null && exit.Side == trigger.Side) trigger.Shift = Mathf.Max(0, Overlap(trigger, exit, head));
            var settings = letters || real ? face : bumper;
            if (grip.Side == settings.Side) grip.Shift = -Mathf.Max(0, Overlap(settings, grip, head, true));
        }

        /// <summary>How far one of the two must move for the upper label to clear the lower one, as you see them, in meters.</summary>
        static float Overlap(Part upper, Part lower, Transform head, bool moveLower = false)
        {
            Vector3 u = head.InverseTransformPoint(Spot(upper, head)), l = head.InverseTransformPoint(Spot(lower, head));
            const float near = 0.05f;
            if (u.z < near || l.z < near) return 0;
            float bottom = (u.y - upper.Lines * LabelHeight * 0.6f) / u.z, top = (l.y + lower.Lines * LabelHeight * 0.6f + LabelGap) / l.z;
            return (top - bottom) * (moveLower ? l.z : u.z);
        }

        /// <summary>Beside its button as you see it, whichever way the hand is turned.</summary>
        static Vector3 Spot(Part part, Transform head) =>
            part.Middle + head.right * (part.Side * part.Aside) + head.up * (part.Up * LabelApart + part.Shift) - head.forward * part.Back;

        static void Label(Part part, Transform head, float alpha)
        {
            bool on = alpha > 0;
            if (part.Label.gameObject.activeSelf != on)
            {
                part.Label.gameObject.SetActive(on);
                part.Line.gameObject.SetActive(on);
            }
            if (!on) return;
            Vector3 from = part.Middle, at = Spot(part, head);
            part.Label.transform.SetPositionAndRotation(at, Quaternion.LookRotation(at - head.position, head.up));
            var color = part.Color;
            color.a = alpha;
            part.Label.color = color;
            part.Line.startColor = part.Line.endColor = color;
            part.Line.SetPosition(0, from);
            part.Line.SetPosition(1, at - head.right * (part.Side * 0.003f));
        }
    }
}
