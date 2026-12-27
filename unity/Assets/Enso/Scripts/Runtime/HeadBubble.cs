// Enso Soundscapes (Unity port) — a bubble around your head in which the sun and its
// energy don't show, so that they are never in your face. Its size is a whole number of
// head sizes, set on the control panel. The shaders do the hiding (HeadBubble.cginc).
using UnityEngine;

namespace Enso.UnityApp
{
    public static class HeadBubble
    {
        public const int Largest = 11, Usual = 6;
        const float HeadRadius = 0.1f; // meters, about that of a grown-up's head
        const string SizeKey = "enso.headBubble";
        static readonly int Bubble = Shader.PropertyToID("_HeadBubble");
        static int size = -1; // not read yet

        /// <summary>The bubble's radius as a number of head radiuses. 0 = no bubble. Kept for the next time you start.</summary>
        public static int Size
        {
            get
            {
                if (size < 0) size = Mathf.Clamp(PlayerPrefs.GetInt(SizeKey, Usual), 0, Largest);
                return size;
            }
            set
            {
                value = Mathf.Clamp(value, 0, Largest);
                if (value == Size) return;
                size = value;
                PlayerPrefs.SetInt(SizeKey, size);
                PlayerPrefs.Save();
            }
        }

        /// <summary>Tells the shaders where your head is now.</summary>
        public static void Follow()
        {
            Vector4 at = EnsoRig.HeadPosition;
            at.w = Size * HeadRadius;
            Shader.SetGlobalVector(Bubble, at);
        }
    }
}
