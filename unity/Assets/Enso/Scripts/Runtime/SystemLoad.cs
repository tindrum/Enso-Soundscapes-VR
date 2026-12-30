// Enso Soundscapes (Unity port) — measures how hard Enso works the headset or PC, for the
// System panel: frames drawn against frames the headset asks for, and the time the processor
// spends on Enso, asked from the operating system. In the Unity Editor that includes the Editor.
//
// Without a headset nothing may set the pace. Then Unity draws as many frames as it can, which keeps the main thread
// busy all the time, however little work each frame is. So without one, the shares are what the same work would come to at UsualRate.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.XR;

namespace Enso.UnityApp
{
    /// <summary>Yellow: not too taxed. Orange: working hard. Red: too much.</summary>
    public enum LoadLevel { Yellow, Orange, Red }

    public sealed class SystemLoad
    {
        // ---- where the colors change. Load is that of the busier of: all cores together, or Unity's main
        // thread, which has to finish its work in time for every frame. 1 = no time to spare. On the Steam Frame, Enso
        // reaches about 0.35 at its busiest, so these are set to show its ups and downs, well before it runs out of time ----
        const float OrangeFrom = 0.25f, RedFrom = 0.5f;
        /// <summary>Red as well when this share of the headset's frames is missing, which also shows an overworked graphics chip.</summary>
        const float TooManyMissing = 0.1f;
        /// <summary>Frames a second to judge by when there is no headset, as many as most of them ask for.</summary>
        public const float UsualRate = 90f;
        const float SampleSeconds = 1f;
        const int SamplesToRise = 2, SamplesToFall = 4; // in a row, so that one hiccup doesn't change the color

        public float FrameRate { get; private set; }
        /// <summary>Frames a second that the headset asks for. 0 if there is none, or it doesn't say.</summary>
        public float FullRate { get; private set; }
        /// <summary>Share of all the processor's cores that Enso uses, 0 to 1 (at UsualRate if FullRate is 0). -1 if it can't be measured.</summary>
        public float Cpu { get; private set; } = -1;
        /// <summary>Share of the time that Unity's main thread is busy, 0 to 1, likewise.</summary>
        public float MainThread { get; private set; }
        public LoadLevel Level { get; private set; }

        float seconds;
        int frames, unlike;
        double allBefore, mainBefore;
        bool started;

        public void Restart() => started = false;

        /// <summary>Call every frame, from the main thread. True when there are new numbers, about once a second.</summary>
        public bool Tick(float dt)
        {
            if (!started)
            {
                started = true;
                CpuSeconds(out allBefore, out mainBefore);
                seconds = 0;
                frames = unlike = 0;
                return false;
            }
            seconds += dt;
            frames++;
            if (seconds < SampleSeconds) return false;

            FrameRate = frames / seconds;
            FullRate = HeadsetRate();
            if (CpuSeconds(out double all, out double main))
            {
                float span = FullRate > 0 ? seconds : frames / UsualRate; // how long these frames take, or would take
                Cpu = Mathf.Clamp01((float)((all - allBefore) / span / SystemInfo.processorCount));
                MainThread = Mathf.Clamp01((float)((main - mainBefore) / span));
                allBefore = all;
                mainBefore = main;
            }
            else { Cpu = -1; MainThread = 0; }
            seconds = 0;
            frames = 0;

            float load = Mathf.Max(Cpu, MainThread);
            bool missing = FullRate > 0 && FrameRate < FullRate * (1 - TooManyMissing);
            var now = missing || load >= RedFrom ? LoadLevel.Red : load >= OrangeFrom ? LoadLevel.Orange : LoadLevel.Yellow;
            unlike = now == Level ? 0 : unlike + 1;
            if (unlike >= (now > Level ? SamplesToRise : SamplesToFall)) { Level = now; unlike = 0; }
            return true;
        }

        static readonly List<XRDisplaySubsystem> displays = new List<XRDisplaySubsystem>();

        static float HeadsetRate()
        {
            SubsystemManager.GetSubsystems(displays);
            foreach (var display in displays)
                if (display.running && display.TryGetDisplayRefreshRate(out float rate)) return rate;
            return 0;
        }

        // ---------------- asking the operating system ----------------

        static bool unavailable;

        /// <summary>Seconds of processor time used so far, by all of Enso and by the thread that asks.</summary>
        static bool CpuSeconds(out double all, out double thread)
        {
            all = thread = 0;
            if (unavailable) return false;
            try
            {
#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
                if (!GetProcessTimes(GetCurrentProcess(), out _, out _, out long kernel, out long user)) return false;
                all = (kernel + user) * 1e-7;
                if (!GetThreadTimes(GetCurrentThread(), out _, out _, out kernel, out user)) return false;
                thread = (kernel + user) * 1e-7;
                return true;
#else
                return Clock(ProcessClock, out all) && Clock(ThreadClock, out thread);
#endif
            }
            catch (Exception e)
            {
                unavailable = true;
                Debug.LogWarning("[Enso] Couldn't measure the CPU load: " + e.Message);
                return false;
            }
        }

#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
        [DllImport("kernel32")] static extern IntPtr GetCurrentProcess();
        [DllImport("kernel32")] static extern IntPtr GetCurrentThread();
        [DllImport("kernel32")] static extern bool GetProcessTimes(IntPtr process, out long created, out long ended, out long kernel, out long user);
        [DllImport("kernel32")] static extern bool GetThreadTimes(IntPtr thread, out long created, out long ended, out long kernel, out long user);
#else
#if UNITY_EDITOR_OSX || (UNITY_STANDALONE_OSX && !UNITY_EDITOR)
        const int ProcessClock = 12, ThreadClock = 16;
#else
        const int ProcessClock = 2, ThreadClock = 3; // Linux and Android
#endif
#if UNITY_ANDROID && !UNITY_EDITOR
        const string Library = "c";
#else
        const string Library = "libc";
#endif
        struct Timespec { public long Seconds, Nanoseconds; }
        [DllImport(Library)] static extern int clock_gettime(int clock, out Timespec time);

        static bool Clock(int clock, out double at)
        {
            bool ok = clock_gettime(clock, out Timespec t) == 0;
            at = t.Seconds + t.Nanoseconds * 1e-9;
            return ok;
        }
#endif
    }
}
