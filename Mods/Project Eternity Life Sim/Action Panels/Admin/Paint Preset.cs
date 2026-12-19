using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A named paint the material inspector steps through. The paint multiplies the piece's own colours, so white leaves it as authored.
    sealed class PaintPreset
    {
        public static readonly List<PaintPreset> ListPresets;

        public readonly string Name;
        public readonly Vector3 Color;

        static PaintPreset()
        {
            ListPresets = new List<PaintPreset>();
            ListPresets.Add(new PaintPreset("Unpainted", Vector3.One));
            ListPresets.Add(new PaintPreset("Limewash", new Vector3(1f, .96f, .86f)));
            ListPresets.Add(new PaintPreset("Ochre", new Vector3(1f, .8f, .45f)));
            ListPresets.Add(new PaintPreset("Brick red", new Vector3(.9f, .45f, .35f)));
            ListPresets.Add(new PaintPreset("Rose", new Vector3(1f, .72f, .75f)));
            ListPresets.Add(new PaintPreset("Sage", new Vector3(.7f, .85f, .65f)));
            ListPresets.Add(new PaintPreset("Sky blue", new Vector3(.65f, .8f, 1f)));
            ListPresets.Add(new PaintPreset("Lavender", new Vector3(.8f, .7f, .95f)));
            ListPresets.Add(new PaintPreset("Walnut stain", new Vector3(.62f, .48f, .36f)));
            ListPresets.Add(new PaintPreset("Charcoal", new Vector3(.42f, .42f, .45f)));
        }

        public PaintPreset(string Name, Vector3 Color)
        {
            this.Name = Name;
            this.Color = Color;
        }

        // The preset with this paint, or -1 when the paint was set some other way.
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
