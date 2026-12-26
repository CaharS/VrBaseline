using System;
using System.Collections.Generic;
using UnityEngine;

namespace VrBaseline.Behaviours.Catalog
{
    // The numbers of the experience that is open, by name. Whoever asks for one that does not exist gets a new one at 0.
    public static class GameValues
    {
        static readonly Dictionary<string, GameValue> s_Values = new Dictionary<string, GameValue>(StringComparer.OrdinalIgnoreCase);
        static readonly List<GameValue> s_All = new List<GameValue>();

        public static GameValue Get(string name)
        {
            if (s_Values.TryGetValue(name, out GameValue value))
                return value;
            value = new GameValue();
            s_Values.Add(name, value);
            s_All.Add(value);
            return value;
        }

        // Another experience, or the same one from the beginning. Nobody hears from the old ones again.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear()
        {
            s_Values.Clear();
            s_All.Clear();
        }

        public static void Tick(float seconds)
        {
            for (int i = 0; i < s_All.Count; i++)
                s_All[i].Tick(seconds);
        }
    }
}
