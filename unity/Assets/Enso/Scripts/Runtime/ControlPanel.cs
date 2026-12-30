// Enso Soundscapes (Unity port) — what is on the control panel, which pops out of Hatch 12:
// Play/Stop, the master volume, the six tracks, auto-cycling, your own key and mode, whether
// you see the moon or your real room, "Photosensitive safe", Reset layout, and what comes next. How it moves and hides is in
// PopOutPanel.cs. Each button calls one of the public methods below.
using UnityEngine;

namespace Enso.UnityApp
{
    public sealed class ControlPanel : PanelContent
    {
        static Conductor Conductor => EnsoApp.Instance.Conductor;

        Button3D play, cycle;
        TextMesh status, keyText, modeText, trackInfo, flashInfo;
        bool? toldSafe;

        // What it says under "Photosensitive safe".
        const string SafeText = "Calms the fast flashing. If flashing lights ever gave you a seizure,\nas Pokémon episode 38, \"Dennō Senshi Porygon\" did to many kids,\nleave it checked. Uncheck it and you're on your own.";
        const string UnsafeText = "Fast, bright flashing is on. It can cause seizures, even if you\nnever had one before. You're on your own.\nEnso checks this again at every start.";
        static readonly Color Warning = new Color(1f, 0.62f, 0.25f);

        // ---------------- what the buttons call ----------------

        public void TogglePlaying() => Conductor.TogglePlaying();

        public void ToggleAutoCycle()
        {
            bool on = !Conductor.Cycler.Enabled;
            // Turning auto-cycle back on returns to the track's own key.
            if (on && Conductor.UsingCustomKey) Conductor.SelectTrack(Conductor.ActivePresetId);
            Conductor.Cycler.SetEnabled(on);
        }

        public void SetVolume(float level) => MasterBus.Level = level;
        public void ToggleMuted() => MasterBus.Muted = !MasterBus.Muted;
        public void SelectTrack(string id) => Conductor.SelectTrack(id);

        public void StepKey(int direction)
        {
            Conductor.CurrentKey(out int tonic, out int mode);
            if (mode < 0) mode = 0;
            Conductor.SetCustomKey(tonic + direction, mode);
        }

        public void StepMode(int direction)
        {
            Conductor.CurrentKey(out int tonic, out int mode);
            int n = Theory.ModeNames.Length;
            mode = mode < 0 ? 0 : (mode + direction + n) % n;
            Conductor.SetCustomKey(tonic, mode);
        }

        public void ShowMoon() => EnsoRig.Instance.PassThrough.Set(false);
        public void ShowRealRoom() => EnsoRig.Instance.PassThrough.Set(true);

        public void TogglePhotosensitiveSafe() => Photosensitive.Safe = !Photosensitive.Safe;

        /// <summary>Panels, orbs and planets back to where they started, and you in the middle.</summary>
        public void ResetLayout() => EnsoApp.Instance.ResetLayout();

        // ---------------- what is where ----------------

        public override void Build(PopOutPanel panel, Transform page)
        {
            float left = -panel.Width / 2 + 0.03f, y = panel.Height / 2 - 0.145f;
            void Name(string text) => Ui3D.PanelText(page, text, 0.026f, Ui3D.MutedText, new Vector2(left, y), TextAnchor.MiddleLeft);

            var wide = new Vector2(0.38f, 0.095f);
            play = Ui3D.Button(page, wide, new Vector2(-0.2f, y), "Play", 0.042f, () => Conductor.IsPlaying).Calls(TogglePlaying);
            cycle = Ui3D.Button(page, wide, new Vector2(0.2f, y), "Auto-cycle: On", 0.032f, () => Conductor.Cycler.Enabled).Calls(ToggleAutoCycle);

            // The volume of everything together
            y -= 0.108f;
            Name("Volume");
            Ui3D.Slider(page, "Volume", 0.4f, new Vector2(0.01f, y), () => MasterBus.Level).Calls(SetVolume);
            Ui3D.Checkbox(page, 0.044f, new Vector2(0.275f, y), "Muted", 0.09f, 0.025f, () => MasterBus.Muted).Calls(ToggleMuted);

            // Tracks: two columns of three, in circle-of-fifths order.
            y -= 0.085f;
            Name("Tracks");
            trackInfo = Ui3D.PanelText(page, "", 0.022f, Ui3D.MutedText, new Vector2(-left, y), TextAnchor.MiddleRight);
            var order = EnsoData.CircleOfFifthsOrder;
            for (int i = 0; i < order.Length; i++)
            {
                string id = order[i];
                var preset = EnsoData.Presets[id];
                Ui3D.Button(page, new Vector2(0.38f, 0.085f), new Vector2(i % 2 == 0 ? -0.2f : 0.2f, y - 0.07f - i / 2 * 0.094f),
                    preset.Name + "  ·  " + Theory.GetScale(preset.ScaleId).KeyLabel, 0.023f,
                    () => Conductor.ActivePresetId == id && !Conductor.UsingCustomKey).Calls(SelectTrack, id);
            }

            y -= 0.07f + 3 * 0.094f - 0.005f;
            Name("Key");
            keyText = Stepper(page, y, StepKey);
            y -= 0.084f;
            Name("Mode");
            modeText = Stepper(page, y, StepMode);

            // What is around you
            y -= 0.084f;
            Name("Around you");
            var half = new Vector2(0.27f, 0.062f);
            Ui3D.Button(page, half, new Vector2(-0.025f, y), "Moon", 0.026f, () => !EnsoRig.Instance.PassThrough.On).Calls(ShowMoon);
            Ui3D.Button(page, half, new Vector2(0.255f, y), "Real room", 0.026f, () => EnsoRig.Instance.PassThrough.On).Calls(ShowRealRoom);

            // Whether anything may flash fast
            y -= 0.084f;
            Ui3D.Checkbox(page, 0.044f, new Vector2(left + 0.022f, y), "Photosensitive safe", 0.26f, 0.027f, () => Photosensitive.Safe).Calls(TogglePhotosensitiveSafe);
            Ui3D.Button(page, half, new Vector2(0.255f, y + 0.004f), "Reset layout", 0.026f).Calls(ResetLayout);
            flashInfo = Ui3D.PanelText(page, SafeText, 0.0245f, Ui3D.MutedText, new Vector2(left, y - 0.077f), TextAnchor.MiddleLeft);

            status = Ui3D.PanelText(page, "", 0.022f, Ui3D.TextColor, new Vector2(0, -panel.Height / 2 + 0.032f));
        }

        static TextMesh Stepper(Transform page, float y, UnityEngine.Events.UnityAction<int> step)
        {
            var size = new Vector2(0.09f, 0.062f);
            Ui3D.Button(page, size, new Vector2(-0.115f, y), "<", 0.032f).Calls(step, -1);
            Ui3D.Button(page, size, new Vector2(0.345f, y), ">", 0.032f).Calls(step, 1);
            return Ui3D.PanelText(page, "", 0.032f, Ui3D.TextColor, new Vector2(0.115f, y));
        }

        void Update()
        {
            play.Label.text = Conductor.IsPlaying ? "Stop" : "Play";
            cycle.Label.text = Conductor.Cycler.Enabled ? "Auto-cycle: On" : "Auto-cycle: Off";
            Conductor.CurrentKey(out int tonic, out int mode);
            keyText.text = EnsoData.NoteNames[tonic];
            var scale = Conductor.CurrentScale;
            modeText.text = mode >= 0 ? Theory.ModeNames[mode] : scale.ModeName;
            trackInfo.text = scale.KeyLabel + " · " + Theory.KeySignatureLabel(scale.KeySigFifths);
            status.text = Status(scale.Name);
            if (toldSafe == Photosensitive.Safe) return;
            toldSafe = Photosensitive.Safe;
            flashInfo.text = Photosensitive.Safe ? SafeText : UnsafeText;
            flashInfo.color = Photosensitive.Safe ? Ui3D.MutedText : Warning;
        }

        static string Status(string scale)
        {
            string roomProblem = EnsoRig.Instance.PassThrough.Problem;
            if (roomProblem != null) return roomProblem;
            var cycler = Conductor.Cycler;
            if (Conductor.UsingCustomKey) return "Your key: " + scale + ". Auto-cycle is off. Pick a track to return to its key.";
            if (cycler.Blending) return "Moving to " + EnsoData.Presets[cycler.ToPresetId].Name + "...";
            if (!Conductor.IsPlaying) return Monolith.SetFirst ? "Press Play to start.  Behind you: the green dome on Hatch 6."
                : "Press Play to start.  Guide: green dome on Hatch 6, behind you.";
            if (!cycler.Enabled) return "Playing " + Conductor.ActivePreset.Name;
            int seconds = Mathf.CeilToInt(cycler.SecondsUntilNextTrack);
            string next = EnsoData.Presets[cycler.NextPresetId(Conductor.ActivePresetId)].Name;
            return string.Format("Next: {0} in {1}:{2:00}", next, seconds / 60, seconds % 60);
        }
    }
}
