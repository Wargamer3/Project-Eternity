using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A named lamp colour the light inspector steps through.
    sealed class LampColorPreset
    {
        public static readonly List<LampColorPreset> ListPresets;

        public readonly string Name;
        public readonly Vector3 Color;

        static LampColorPreset()
        {
            ListPresets = new List<LampColorPreset>();
            ListPresets.Add(new LampColorPreset("Warm", LampGlow.Color));
            ListPresets.Add(new LampColorPreset("Candle", new Vector3(1f, .6f, .26f)));
            ListPresets.Add(new LampColorPreset("Hearth", new Vector3(1f, .45f, .15f)));
            ListPresets.Add(new LampColorPreset("White", new Vector3(1f, .97f, .9f)));
            ListPresets.Add(new LampColorPreset("Moonlight", new Vector3(.62f, .74f, 1f)));
            ListPresets.Add(new LampColorPreset("Arcane", new Vector3(.72f, .45f, 1f)));
            ListPresets.Add(new LampColorPreset("Spirit", new Vector3(.4f, 1f, .7f)));
            ListPresets.Add(new LampColorPreset("Ember", new Vector3(1f, .25f, .12f)));
        }

        public LampColorPreset(string Name, Vector3 Color)
        {
            this.Name = Name;
            this.Color = Color;
        }

        // The preset with this colour, or -1 when the colour was set some other way.
        public static int IndexOf(Vector3 Color)
        {
            for (int P = 0; P < ListPresets.Count; P++)
            {
                if (Vector3.DistanceSquared(ListPresets[P].Color, Color) < .0001f)
                {
                    return P;
                }
            }
            return -1;
        }
    }
}
