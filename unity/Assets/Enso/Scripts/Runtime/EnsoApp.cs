// Enso Soundscapes (Unity port) — entry point. Starts by itself in any scene
// (no setup needed): builds the rig, the floor, the six instrument orbs, the
// pop-out panels and the audio, loads the piano samples, and runs the music.
using System;
using System.Collections;
using System.Collections.Generic;
using Enso.Audio;
using UnityEngine;

namespace Enso.UnityApp
{
    public sealed class EnsoApp : MonoBehaviour
    {
        public static EnsoApp Instance { get; private set; }

        [Tooltip("Keep the web version's release re-timing during track blends (see EnsoSynth).")]
        public bool FaithfulTransitionReleases = true;
        [Tooltip("Distance of the instrument orbs from the center of the room, meters.")]
        public float RingRadius = MoonBase.CityEdge;
        [Tooltip("Start playing as soon as the app opens.")]
        public bool AutoPlay = false;

        public EnsoSynth Synth { get; private set; }
        public Conductor Conductor { get; private set; }

        readonly List<VoiceOrb> orbs = new List<VoiceOrb>();
        AudioSource room;
        /// <summary>Holds everything the app makes in the room, except the ground.</summary>
        public Transform World { get; private set; }
        const string LayoutKey = "enso.layout.v2" /* a new number when the starting places change */, PanelPrefix = "panel ";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<EnsoApp>() != null) return;
            MoonGround.AddDecorations(UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects());
            new GameObject("Enso").AddComponent<EnsoApp>();
        }

        /// <summary>False hides the sound orbs. They play on.</summary>
        public bool InstrumentsShown
        {
            set { foreach (var orb in orbs) if (orb != null) orb.Shown = value; }
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            Application.runInBackground = true;

            Synth = new EnsoSynth(AudioSettings.outputSampleRate) { FaithfulTransitionReleases = FaithfulTransitionReleases };
            Conductor = new Conductor(Synth, AutoCycler.RandomPresetId(null)); // a different track each time
            // Orbs start at the edge of the base; boost their dry sound so it matches the original mix there.
            Synth.DirectMakeup = 1f / EnsoAudio.Rolloff(RingRadius);

            var rig = EnsoRig.Create();
            rig.Cam.gameObject.AddComponent<MasterBus>().Synth = Synth;

            BuildRoom();
            var world = World = new GameObject("Enso World").transform;

            for (int i = 0; i < EnsoSynth.VoiceIds.Length; i++)
            {
                var def = Array.Find(EnsoData.Voices, v => v.Id == EnsoSynth.VoiceIds[i]);
                var orb = VoiceOrb.Create(world, def, Synth, Conductor, i * 2);
                orb.Grab.OnMoved = SaveLayout;
                orbs.Add(orb);
            }
            room = EnsoAudio.RoomChannel(world, Synth);
            OrbitArray.Create(world, Conductor);

            PopOutPanel.BeginAll();
            Monolith.Create(world);

            DefaultLayout();
            LoadLayout();

            // Start every channel on the same audio clock tick so they stay in step.
            double start = AudioSettings.dspTime + 0.2;
            foreach (var o in orbs) o.StartAudio(start);
            room.PlayScheduled(start);

            StartCoroutine(LoadPiano());
            if (AutoPlay) Conductor.SetPlaying(true);
        }

        void Update()
        {
            Synth.FaithfulTransitionReleases = FaithfulTransitionReleases;
            Conductor.Tick(Time.unscaledDeltaTime);
        }

        // ---------------- room ----------------

        void BuildRoom()
        {
            MoonGround.Create();

            // A faint circle where the instruments stand.
            var ringGo = new GameObject("Instrument Ring");
            var lr = ringGo.AddComponent<LineRenderer>();
            lr.loop = true;
            lr.useWorldSpace = true;
            lr.widthMultiplier = 0.01f;
            lr.sharedMaterial = Ui3D.Transparent(new Color(0.65f, 0.78f, 0.98f, 0.25f));
            const int seg = 96;
            lr.positionCount = seg;
            for (int i = 0; i < seg; i++)
            {
                float a = i * Mathf.PI * 2 / seg;
                float x = Mathf.Sin(a) * RingRadius, z = Mathf.Cos(a) * RingRadius;
                lr.SetPosition(i, new Vector3(x, MoonGround.LandAt(x, z) + 0.015f, z));
            }
        }

        // ---------------- layout ----------------

        // Where each orb starts on the circle, in degrees clockwise from Hatch 12. The panels are at 0, 90 (Hatch 3) and
        // 270 (Hatch 9). The piano and the bell, which start their notes most sharply, are halfway between them in front.
        // The four deep, slow instruments share the half behind you evenly, from the lowest to the highest.
        static readonly Dictionary<string, float> StartAngles = new Dictionary<string, float>
        {
            { "piano", 45 }, { "drone", 126 }, { "tape", 162 }, { "pad", 198 }, { "choir", 234 }, { "bell", 315 }
        };

        void DefaultLayout()
        {
            foreach (var orb in orbs)
            {
                float a = StartAngles[orb.VoiceId] * Mathf.Deg2Rad;
                orb.transform.position = new Vector3(Mathf.Sin(a) * RingRadius, 1.1f, Mathf.Cos(a) * RingRadius);
            }
        }

        /// <summary>Everything back where it was the first time, and you in the middle. The Reset layout button on the control panel.</summary>
        public void ResetLayout()
        {
            OrbStack.TakeApart();
            foreach (var o in orbs) { o.FaceYou(); o.Controls.SlideTo(0); }
            PlayerPrefs.DeleteKey(LayoutKey);
            EnsoRig.Instance.Locomotion.ReturnToMiddle();
            DefaultLayout();
            foreach (var panel in PopOutPanel.All) panel.GoHome();
            foreach (var v in Conductor.Prob.Voices) v.Orbit.SpreadEvenly();
            OrbitArray.FitHeight();
        }

        [Serializable] class Placement { public string id; public Vector3 pos; public Quaternion rot; public bool tilted; public float spin, controls; }
        [Serializable] class LayoutData { public List<Placement> items = new List<Placement>(); public List<string> stacks = new List<string>(); public bool linedUp; }

        public void SaveLayout()
        {
            var data = new LayoutData();
            foreach (var o in orbs) data.items.Add(new Placement { id = o.VoiceId, pos = o.transform.position, rot = o.Stack.Lead.Way, tilted = o.Stack.Lead.Tilted, spin = o.Spin, controls = o.Controls.Goal });
            foreach (var panel in PopOutPanel.All) data.items.Add(new Placement { id = PanelPrefix + panel.Id, pos = panel.transform.position, rot = panel.transform.rotation });
            data.stacks = OrbStack.Save();
            data.linedUp = true;
            PlayerPrefs.SetString(LayoutKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        void LoadLayout()
        {
            string json = PlayerPrefs.GetString(LayoutKey, "");
            if (string.IsNullOrEmpty(json)) return;
            LayoutData data;
            try { data = JsonUtility.FromJson<LayoutData>(json); } catch (Exception) { return; }
            if (data?.items == null) return;
            foreach (var p in data.items)
            {
                var panel = PopOutPanel.All.Find(q => PanelPrefix + q.Id == p.id);
                if (panel != null) panel.transform.SetPositionAndRotation(p.pos, p.rot);
                else orbs.Find(o => o.VoiceId == p.id)?.Restore(p.pos, p.rot, p.tilted, p.spin, p.controls);
            }
            if (data.stacks == null) return;
            foreach (string line in data.stacks)
            {
                OrbStack stack = null;
                foreach (string id in line.Split(','))
                {
                    var orb = orbs.Find(o => o.VoiceId == id);
                    if (orb == null) continue;
                    if (stack == null) stack = orb.Stack; else stack.Add(orb);
                }
                if (!data.linedUp) stack?.LevelControls(); // saved before they did that
            }
        }

        // ---------------- piano samples ----------------

        /// <summary>
        /// Loads Resources/EnsoPiano/*.ogg (made by "Enso > Configure Project", which also sets them to
        /// Decompress On Load so their data can be read). Middle zones first, like the web version.
        /// Until a zone loads, the piano uses the nearest loaded zone, or a soft stand-in tone.
        /// </summary>
        IEnumerator LoadPiano()
        {
            var zones = new List<PianoBank.Zone>(PianoBank.Zones);
            zones.Sort((a, b) => Priority(a.Midi).CompareTo(Priority(b.Midi)));
            foreach (var z in zones)
            {
                var clip = Resources.Load<AudioClip>("EnsoPiano/" + z.Prefix + "v1");
                if (clip == null) continue;
                yield return LoadClip(clip, s => Synth.Piano.AddZone(z.Midi, s), z.Midi);
            }
            foreach (var name in PianoBank.MechNames)
            {
                var clip = Resources.Load<AudioClip>("EnsoPiano/" + name);
                if (clip == null) continue;
                yield return LoadClip(clip, s => Synth.Piano.AddMech(name, s), -1);
            }
            if (Synth.Piano.LoadedZones == 0)
                Debug.LogWarning("[Enso] No piano samples found in Resources/EnsoPiano. Run Enso > Configure Project, or see README.");
        }

        static int Priority(int midi) => (midi >= 36 && midi <= 84) ? 0 : 1;

        static IEnumerator LoadClip(AudioClip clip, Action<PianoSample> add, int normalizeMidi)
        {
            if (clip.loadState != AudioDataLoadState.Loaded) clip.LoadAudioData();
            while (clip.loadState == AudioDataLoadState.Loading) yield return null;
            if (clip.loadState != AudioDataLoadState.Loaded) yield break;
            var buf = new float[clip.samples * clip.channels];
            if (clip.GetData(buf, 0)) add(new PianoSample(buf, clip.channels, clip.frequency, normalizeMidi));
            Resources.UnloadAsset(clip);
            yield return null;
        }
    }
}
