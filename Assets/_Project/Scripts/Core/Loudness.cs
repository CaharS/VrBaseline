using UnityEngine;

namespace VrBaseline.Core
{
    // How loud the whole game is. The player's own volume and moments of silence must not undo each other.
    public static class Loudness
    {
        static float s_Volume = 1f;
        static float s_Hush;

        // As the player sets it, from 0 to 1.
        public static float Volume
        {
            get => s_Volume;
            set
            {
                s_Volume = Mathf.Clamp01(value);
                Apply();
            }
        }

        // 0 leaves everything as loud as it is, 1 silences it.
        public static float Hush
        {
            get => s_Hush;
            set
            {
                s_Hush = Mathf.Clamp01(value);
                Apply();
            }
        }

        // What the volume means for a sound. Squared, because half the power hardly sounds quieter.
        public static float Level => s_Volume * s_Volume;

        static void Apply() => AudioListener.volume = Level * (1f - s_Hush);

        // Keeps Play mode clean when domain reload is off.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            s_Volume = 1f;
            s_Hush = 0f;
            Apply();
        }
    }
}
