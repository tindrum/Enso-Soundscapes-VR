// Enso Soundscapes (Unity port) — the one control panel: Play/Stop, the master volume, the six
// tracks, auto-cycling, your own key and mode, how the thumbstick moves you, whether
// you see the moon or your real room, how high the planets orbit, and how strict drags and thumbstick pushes on a sound orb are. Grip it to move it.
// Press the bumper on it to put it away in Hatch 12 (see PanelHatch.cs).
// The About button swaps the controls for the credits (see AboutPage.cs).
using System;
using UnityEngine;

namespace Enso.UnityApp
{
    public sealed class ControlPanel : MonoBehaviour, ISwitchable
    {
        Conductor conductor;
        TextMesh status, gripText, keyText, modeText, trackInfo, heightText, bubbleText;
        Material fewer, more; // the arrows of the head bubble
        public Grabbable Grab { get; private set; }
        public Action ResetLayout;
        public Action<Pointer> OnHide;
        /// <summary>Puts it in its usual place, facing you.</summary>
        public Action GoHome;

        public const float W = 0.84f, H = 1.15f;

        public static ControlPanel Create(Transform parent, Conductor conductor)
        {
            var go = new GameObject("Control Panel");
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<ControlPanel>();
            p.conductor = conductor;
            p.Build();
            return p;
        }

        void Build()
        {
            var t = transform;
            Ui3D.Quad(t, "Background", new Vector2(W, H), Ui3D.PanelColor, new Vector3(0, 0, 0.016f), true);

            Ui3D.Quad(t, "Header", new Vector2(W, 0.07f), Ui3D.HeaderColor, new Vector3(0, H / 2 - 0.035f, 0), false);
            Ui3D.Text(t, "Enso Soundscapes", 0.034f, Ui3D.TextColor, new Vector3(-W / 2 + 0.03f, H / 2 - 0.035f, -0.004f), TextAnchor.MiddleLeft);
            Ui3D.Text(t, "grip to move, bumper to hide", 0.018f, Ui3D.MutedText, new Vector3(W / 2 - 0.165f, H / 2 - 0.035f, -0.004f), TextAnchor.MiddleRight);
            var controls = Page("Controls");
            var about = Page("About");
            AboutPage.Build(about, W, H);
            about.gameObject.SetActive(false);
            Ui3D.Button(t, new Vector2(0.13f, 0.05f), new Vector3(W / 2 - 0.08f, H / 2 - 0.035f, 0),
                () => about.gameObject.activeSelf ? "Back" : "About",
                () =>
                {
                    bool show = !about.gameObject.activeSelf;
                    about.gameObject.SetActive(show);
                    controls.gameObject.SetActive(!show);
                },
                () => about.gameObject.activeSelf, 0.024f);
            Grab = gameObject.AddComponent<Grabbable>();
            BuriedMarker.Create(Grab, "Control panel", Ui3D.Accent, H / 2, H / 2 + 0.1f);

            t = controls;
            float y = H / 2 - 0.13f;
            Ui3D.Button(t, new Vector2(0.24f, 0.075f), new Vector3(-0.27f, y, 0),
                () => conductor.IsPlaying ? "Stop" : "Play", conductor.TogglePlaying, () => conductor.IsPlaying, 0.036f);
            Ui3D.Button(t, new Vector2(0.27f, 0.075f), new Vector3(0.0f, y, 0),
                () => conductor.Cycler.Enabled ? "Auto-cycle: On" : "Auto-cycle: Off",
                () =>
                {
                    bool on = !conductor.Cycler.Enabled;
                    // Turning auto-cycle back on returns to the track's own key.
                    if (on && conductor.UsingCustomKey) conductor.SelectTrack(conductor.ActivePresetId);
                    conductor.Cycler.SetEnabled(on);
                },
                () => conductor.Cycler.Enabled, 0.026f);
            Ui3D.Button(t, new Vector2(0.24f, 0.075f), new Vector3(0.27f, y, 0),
                () => "Reset layout", () => ResetLayout?.Invoke(), null, 0.026f);

            // The volume of everything together
            y -= 0.085f;
            Ui3D.Text(t, "Volume", 0.024f, Ui3D.MutedText, new Vector3(-W / 2 + 0.03f, y, -0.004f), TextAnchor.MiddleLeft);
            Ui3D.Slider(t, 0.4f, new Vector3(0.01f, y, 0), () => MasterBus.Level, at => MasterBus.Level = at);
            Ui3D.Checkbox(t, 0.042f, new Vector3(0.275f, y, 0), "Muted", 0.09f, 0.024f, () => MasterBus.Muted, on => MasterBus.Muted = on);

            // Tracks: two columns of three, in circle-of-fifths order.
            y -= 0.085f;
            Ui3D.Text(t, "Tracks", 0.022f, Ui3D.MutedText, new Vector3(-W / 2 + 0.03f, y, -0.004f), TextAnchor.MiddleLeft);
            trackInfo = Ui3D.Text(t, "", 0.02f, Ui3D.MutedText, new Vector3(W / 2 - 0.03f, y, -0.004f), TextAnchor.MiddleRight);
            var order = EnsoData.CircleOfFifthsOrder;
            for (int i = 0; i < order.Length; i++)
            {
                string id = order[i];
                var preset = EnsoData.Presets[id];
                int col = i % 2, row = i / 2;
                var pos = new Vector3(col == 0 ? -0.2f : 0.2f, y - 0.06f - row * 0.07f, 0);
                Ui3D.Button(t, new Vector2(0.38f, 0.06f), pos,
                    () => preset.Name + "  ·  " + Theory.GetScale(preset.ScaleId).KeyLabel,
                    () => conductor.SelectTrack(id),
                    () => conductor.ActivePresetId == id && !conductor.UsingCustomKey, 0.022f);
            }

            // Key and mode
            y -= 0.06f + 3 * 0.07f + 0.02f;
            Ui3D.Text(t, "Key", 0.024f, Ui3D.MutedText, new Vector3(-W / 2 + 0.03f, y, -0.004f), TextAnchor.MiddleLeft);
            Ui3D.Button(t, new Vector2(0.06f, 0.055f), new Vector3(-0.24f, y, 0), () => "<", () => StepKey(-1), null, 0.03f);
            keyText = Ui3D.Text(t, "", 0.03f, Ui3D.TextColor, new Vector3(-0.15f, y, -0.004f));
            Ui3D.Button(t, new Vector2(0.06f, 0.055f), new Vector3(-0.06f, y, 0), () => ">", () => StepKey(1), null, 0.03f);

            Ui3D.Text(t, "Mode", 0.024f, Ui3D.MutedText, new Vector3(0.02f, y, -0.004f), TextAnchor.MiddleLeft);
            Ui3D.Button(t, new Vector2(0.06f, 0.055f), new Vector3(0.14f, y, 0), () => "<", () => StepMode(-1), null, 0.03f);
            modeText = Ui3D.Text(t, "", 0.02f, Ui3D.TextColor, new Vector3(0.265f, y, -0.004f));
            Ui3D.Button(t, new Vector2(0.06f, 0.055f), new Vector3(0.39f, y, 0), () => ">", () => StepMode(1), null, 0.03f);

            // How the thumbstick moves you
            y -= 0.07f;
            var move = EnsoRig.Instance.Locomotion;
            Ui3D.Text(t, "Thumbstick", 0.024f, Ui3D.MutedText, new Vector3(-W / 2 + 0.03f, y, -0.004f), TextAnchor.MiddleLeft);
            Ui3D.Button(t, new Vector2(0.24f, 0.055f), new Vector3(-0.03f, y, 0),
                () => "Warp", () => move.PushToMove = false, () => !move.PushToMove, 0.024f);
            Ui3D.Button(t, new Vector2(0.24f, 0.055f), new Vector3(0.23f, y, 0),
                () => "Push to move", () => move.PushToMove = true, () => move.PushToMove, 0.024f);

            // What is around you
            y -= 0.07f;
            var room = EnsoRig.Instance.PassThrough;
            Ui3D.Text(t, "Around you", 0.024f, Ui3D.MutedText, new Vector3(-W / 2 + 0.03f, y, -0.004f), TextAnchor.MiddleLeft);
            Ui3D.Button(t, new Vector2(0.24f, 0.055f), new Vector3(-0.03f, y, 0),
                () => "Moon", () => room.Set(false), () => !room.On, 0.024f);
            Ui3D.Button(t, new Vector2(0.24f, 0.055f), new Vector3(0.23f, y, 0),
                () => "Real room", () => room.Set(true), () => room.On, 0.024f);

            // How high the planets orbit
            y -= 0.07f;
            Ui3D.Text(t, "Orbit height", 0.024f, Ui3D.MutedText, new Vector3(-W / 2 + 0.03f, y, -0.004f), TextAnchor.MiddleLeft);
            Ui3D.Slider(t, 0.36f, new Vector3(0.03f, y, 0),
                () => Mathf.InverseLerp(OrbitArray.LowestHeight, OrbitArray.HighestHeight, OrbitArray.Height),
                at => OrbitArray.SetHeight(Mathf.Lerp(OrbitArray.LowestHeight, OrbitArray.HighestHeight, at)));
            heightText = Ui3D.Text(t, "", 0.024f, Ui3D.TextColor, new Vector3(0.31f, y, -0.004f));

            // How far the sun and its energy stay away from your head
            y -= 0.07f;
            Ui3D.Text(t, "Head bubble", 0.024f, Ui3D.MutedText, new Vector3(-W / 2 + 0.03f, y, -0.004f), TextAnchor.MiddleLeft);
            fewer = Ui3D.ArrowButton(t, new Vector2(0.075f, 0.055f), new Vector3(-0.1125f, y, 0), false, () => HeadBubble.Size--);
            bubbleText = Ui3D.Text(t, "", 0.03f, Ui3D.TextColor, new Vector3(-0.03f, y, -0.004f));
            more = Ui3D.ArrowButton(t, new Vector2(0.075f, 0.055f), new Vector3(0.0525f, y, 0), true, () => HeadBubble.Size++);
            Ui3D.Text(t, "keeps the sun out of your face", 0.018f, Ui3D.MutedText, new Vector3(0.11f, y, -0.004f), TextAnchor.MiddleLeft);

            // Whether one drag on a sound orb may change both its settings
            y -= 0.07f;
            Ui3D.Text(t, "Orb control", 0.024f, Ui3D.MutedText, new Vector3(-W / 2 + 0.03f, y, -0.004f), TextAnchor.MiddleLeft);
            Ui3D.Button(t, new Vector2(0.24f, 0.055f), new Vector3(-0.03f, y, 0),
                () => "Simple", () => VoiceOrb.SlantedDrags = false, () => !VoiceOrb.SlantedDrags, 0.024f);
            Ui3D.Button(t, new Vector2(0.24f, 0.055f), new Vector3(0.23f, y, 0),
                () => "Advanced", () => VoiceOrb.SlantedDrags = true, () => VoiceOrb.SlantedDrags, 0.024f);

            // For working out what a headset's controllers report.
            gripText = Ui3D.Text(t, "", 0.02f, Ui3D.MutedText, new Vector3(0, -H / 2 + 0.09f, -0.004f));
            status = Ui3D.Text(t, "", 0.02f, Ui3D.MutedText, new Vector3(0, -H / 2 + 0.03f, -0.004f));
        }

        /// <summary>Everything below the header, so that it can be shown and hidden together.</summary>
        Transform Page(string name)
        {
            var page = new GameObject(name).transform;
            page.SetParent(transform, false);
            return page;
        }

        public void Switch(Pointer p)
        {
            if (!Grab.Marker.Hiding) OnHide?.Invoke(p); // under the ground, only its circle can be seen
        }

        void StepKey(int dir)
        {
            conductor.CurrentKey(out int tonic, out int mode);
            if (mode < 0) mode = 0;
            conductor.SetCustomKey(tonic + dir, mode);
        }

        void StepMode(int dir)
        {
            conductor.CurrentKey(out int tonic, out int mode);
            int n = Theory.ModeNames.Length;
            mode = mode < 0 ? 0 : (mode + dir + n) % n;
            conductor.SetCustomKey(tonic, mode);
        }

        void Update()
        {
            conductor.CurrentKey(out int tonic, out int mode);
            keyText.text = EnsoData.NoteNames[tonic];
            modeText.text = mode >= 0 ? Theory.ModeNames[mode] : conductor.CurrentScale.ModeName;
            var sc = conductor.CurrentScale;
            trackInfo.text = sc.KeyLabel + " · " + Theory.KeySignatureLabel(sc.KeySigFifths);

            heightText.text = OrbitArray.Height.ToString("0.0") + " m";
            bubbleText.text = HeadBubble.Size.ToString();
            Ui3D.SetColor(fewer, HeadBubble.Size > 0 ? Ui3D.TextColor : Ui3D.ButtonHover);
            Ui3D.SetColor(more, HeadBubble.Size < HeadBubble.Largest ? Ui3D.TextColor : Ui3D.ButtonHover);

            string s;
            string roomProblem = EnsoRig.Instance.PassThrough.Problem;
            if (roomProblem != null) s = roomProblem;
            else if (conductor.UsingCustomKey) s = "Your key: " + sc.Name + ". Auto-cycle is off. Pick a track to return to its key.";
            else if (conductor.Cycler.Blending) s = "Moving to " + EnsoData.Presets[conductor.Cycler.ToPresetId].Name + "...";
            else if (conductor.Cycler.Enabled && conductor.IsPlaying)
            {
                int secs = Mathf.CeilToInt(conductor.Cycler.SecondsUntilNextTrack);
                string next = EnsoData.Presets[conductor.Cycler.NextPresetId(conductor.ActivePresetId)].Name;
                s = string.Format("Next: {0} in {1}:{2:00}", next, secs / 60, secs % 60);
            }
            else s = conductor.IsPlaying ? "Playing " + conductor.ActivePreset.Name : "Press Play to start.  Guide: green dome on Hatch 6, behind you.";
            status.text = s;
            gripText.text = EnsoRig.Instance.ControllerReadout;
        }
    }
}
