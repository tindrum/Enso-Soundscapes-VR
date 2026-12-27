// Enso Soundscapes (Unity port) — "Photosensitive safe" on the control panel. While it is checked, everything
// that flashes fast is calmed: the light show in the monolith, the energy beams, the belts' lightning, planets
// that explode, and so on. It is checked again at every start and never saved, on purpose.
//
// The aim is that no large part of what you see flashes more than three times in a second. That is the usual limit
// for television and the web, but nobody has tested this app for it. Anything new that flashes has to ask Safe here,
// or _FlashesAllowed in a shader.
using UnityEngine;

namespace Enso.UnityApp
{
    public static class Photosensitive
    {
        /// <summary>How fast lightning and sparks run while it is checked: they jump twice a second instead of 11 times.</summary>
        const float CalmPace = 0.18f;
        /// <summary>The fastest that repeated snap turns may come while it is checked, in seconds from one to the next.</summary>
        const float CalmTurns = 0.5f;

        static readonly int AllowedId = Shader.PropertyToID("_FlashesAllowed"); // 0 where nobody sets it, which is the safe side
        static bool safe = true;

        public static bool Safe
        {
            get => safe;
            set
            {
                safe = value;
                Shader.SetGlobalFloat(AllowedId, value ? 0 : 1);
                StickGesture.QuickestRepeat = value ? CalmTurns : 0;
            }
        }

        /// <summary>Multiply the clock of anything that crackles by this.</summary>
        public static float Pace => safe ? CalmPace : 1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Start() => Safe = true;
    }
}
