// Enso Soundscapes (Unity port) — what is on the System panel, which pops out of Hatch 9: how
// hard Enso works the headset or PC, the settings you rarely change, and what the
// controllers report, for finding problems. The bar at the top is yellow, orange or red with the
// load (see SystemLoad.cs). Each button calls one of the public methods below.
using UnityEngine;

namespace Enso.UnityApp
{
    public sealed class SystemPanel : PanelContent
    {
        static Locomotion Move => EnsoRig.Instance.Locomotion;

        readonly SystemLoad load = new SystemLoad();
        PopOutPanel panel;
        TextMesh frames, verdict, cpu, heightText, bubbleText, angleText, readout;
        Material fewer, more, less, wider; // the arrows of the head bubble and the snap turn

        // ---------------- what the buttons call ----------------

        public void ResetLayout() => EnsoApp.Instance.ResetLayout();

        public void UseTeleport() => Move.Smooth = false;
        public void UseSmooth() => Move.Smooth = true;
        public void MoveWithLeftStick() => Move.LeftStickMoves = true;
        public void MoveWithRightStick() => Move.LeftStickMoves = false;
        public void StepSnapAngle(int direction) => Move.StepSnapAngle(direction);
        public void ToggleAllowRepeat() => Move.AllowRepeat = !Move.AllowRepeat;
        public void ToggleAboutFace() => Move.AboutFace = !Move.AboutFace;

        /// <summary>at: 0 is the lowest the planets can orbit, 1 the highest.</summary>
        public void SetOrbitHeight(float at) => OrbitArray.SetHeight(Mathf.Lerp(OrbitArray.LowestHeight, OrbitArray.HighestHeight, at));
        public void StepHeadBubble(int direction) => HeadBubble.Size += direction;

        public void UseSimpleOrbs() => VoiceOrb.SlantedDrags = false;
        public void UseAdvancedOrbs() => VoiceOrb.SlantedDrags = true;

        // ---------------- what is where ----------------

        public override void Build(PopOutPanel onPanel, Transform page)
        {
            panel = onPanel;
            const float pitch = 0.077f, first = -0.155f, second = 0.0125f; // rows apart, and where their controls start
            float left = -panel.Width / 2 + 0.03f, right = -left, y = panel.Height / 2 - 0.115f;
            var half = new Vector2(0.265f, 0.058f);
            void Name(string text) => Ui3D.PanelText(page, text, 0.024f, Ui3D.MutedText, new Vector2(left, y), TextAnchor.MiddleLeft);
            void Rule(float at) => Ui3D.Quad(page, "Rule", new Vector2(right - left, 0.002f), Ui3D.ButtonHover, new Vector3(0, at, Ui3D.PartOut), false);
            void Choice(string a, UnityEngine.Events.UnityAction useA, System.Func<bool> isA, string b, UnityEngine.Events.UnityAction useB)
            {
                Ui3D.Button(page, half, new Vector2(-0.0225f, y), a, 0.024f, isA).Calls(useA);
                Ui3D.Button(page, half, new Vector2(0.2575f, y), b, 0.024f, () => !isA()).Calls(useB);
            }
            TextMesh Arrows(string name, UnityEngine.Events.UnityAction<int> step, out Material down, out Material up)
            {
                var size = new Vector2(0.075f, 0.058f);
                Ui3D.ArrowButton(page, name, size, new Vector2(first + size.x / 2, y), false, out down).Calls(step, -1);
                Ui3D.ArrowButton(page, name, size, new Vector2(second + size.x, y), true, out up).Calls(step, 1);
                return Ui3D.PanelText(page, "", 0.028f, Ui3D.TextColor, new Vector2((first + second + size.x * 1.5f) / 2, y));
            }

            // How hard it is working
            frames = Ui3D.PanelText(page, "", 0.042f, Color.white, new Vector2(left, y), TextAnchor.MiddleLeft);
            verdict = Ui3D.PanelText(page, "", 0.026f, Ui3D.TextColor, new Vector2(right, y), TextAnchor.MiddleRight);
            y -= 0.046f;
            cpu = Ui3D.PanelText(page, "", 0.024f, Ui3D.TextColor, new Vector2(left, y), TextAnchor.MiddleLeft);
            Rule(y - 0.032f);

            y -= 0.08f;
            Name("Layout");
            Ui3D.Button(page, half, new Vector2(-0.0225f, y), "Reset layout", 0.024f).Calls(ResetLayout);

            // How the thumbsticks move you
            y -= pitch;
            Name("Thumbstick");
            Choice("Teleport", UseTeleport, () => !Move.Smooth, "Smooth", UseSmooth);
            y -= pitch;
            Name("Smooth uses");
            Choice("Left", MoveWithLeftStick, () => Move.LeftStickMoves, "Right", MoveWithRightStick);
            y -= pitch;
            Name("Snap turn");
            angleText = Arrows("Snap turn", StepSnapAngle, out less, out wider);
            Ui3D.Checkbox(page, 0.042f, new Vector2(0.17f, y), "Allow repeat", 0.17f, 0.024f, () => Move.AllowRepeat).Calls(ToggleAllowRepeat);
            y -= pitch * 0.85f;
            Ui3D.Checkbox(page, 0.042f, new Vector2(first + 0.021f, y), "About face 180", 0.2f, 0.024f, () => Move.AboutFace).Calls(ToggleAboutFace);
            Ui3D.PanelText(page, "pull the stick back", 0.018f, Ui3D.MutedText, new Vector2(0.149f, y), TextAnchor.MiddleLeft);

            // How high the planets orbit
            y -= pitch;
            Name("Orbit height");
            Ui3D.Slider(page, "Orbit height", 0.36f, new Vector2(0.04f, y),
                () => Mathf.InverseLerp(OrbitArray.LowestHeight, OrbitArray.HighestHeight, OrbitArray.Height)).Calls(SetOrbitHeight);
            heightText = Ui3D.PanelText(page, "", 0.024f, Ui3D.TextColor, new Vector2(right, y), TextAnchor.MiddleRight);

            // How far the sun and its energy stay away from your head
            y -= pitch;
            Name("Head bubble");
            bubbleText = Arrows("Head bubble", StepHeadBubble, out fewer, out more);
            Ui3D.PanelText(page, "keeps the sun out of your face", 0.018f, Ui3D.MutedText, new Vector2(0.149f, y), TextAnchor.MiddleLeft);

            // Whether one drag on a sound orb may change both its settings
            y -= pitch;
            Name("Orb control");
            Choice("Simple", UseSimpleOrbs, () => !VoiceOrb.SlantedDrags, "Advanced", UseAdvancedOrbs);

            // For working out what a headset's controllers report.
            Rule(y - 0.055f);
            readout = Ui3D.PanelText(page, "", 0.02f, Ui3D.MutedText, new Vector2(0, (y - 0.055f - panel.Height / 2) / 2));
        }

        void OnEnable() => load.Restart(); // what happened while it was hidden doesn't count

        void Update()
        {
            if (load.Tick(Time.unscaledDeltaTime))
            {
                panel.SetTitleColor(load.Level == LoadLevel.Red ? PopOutPanel.Red : load.Level == LoadLevel.Orange ? PopOutPanel.Orange : PopOutPanel.Yellow);
                frames.text = load.FrameRate.ToString("0") + (load.FullRate > 0 ? " of " + load.FullRate.ToString("0") : "") + " frames a second";
                verdict.text = load.Level == LoadLevel.Red ? "Turn on the\nair conditioning!" : load.Level == LoadLevel.Orange ? "Working hard" : "Not too taxed";
                cpu.text = load.Cpu < 0 ? "CPU load: not available here"
                    : "CPU load " + Percent(load.Cpu) + " of all " + SystemInfo.processorCount + " cores,  main thread " + Percent(load.MainThread) + " busy";
            }
            angleText.text = Move.SnapAngle + "°";
            Gray(less, Move.SnapAngle > 0);
            Gray(wider, Move.SnapAngle < 90);
            heightText.text = OrbitArray.Height.ToString("0.0") + " m";
            bubbleText.text = HeadBubble.Size.ToString();
            Gray(fewer, HeadBubble.Size > 0);
            Gray(more, HeadBubble.Size < HeadBubble.Largest);
            readout.text = EnsoRig.Instance.ControllerReadout;
        }

        static string Percent(float share) => (share * 100).ToString("0") + "%";
        static void Gray(Material arrow, bool usable) => Ui3D.SetColor(arrow, usable ? Ui3D.TextColor : Ui3D.ButtonHover);
    }
}
