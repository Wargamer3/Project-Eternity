using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Shows the barriers that spells raise during an encounter, each frame: each standing section as a box with the look of its barrier,
    // and the rubble a destroyed section leaves on the ground.
    public static class EncounterSpellBarrierDrawing
    {
        // How much of the scene a section hides, by what a creature with normal vision sees through its barrier: everything, part of it,
        // or almost nothing, as the faint shimmer of a wall of force.
        private const float OpaqueOpacity = 1f;
        private const float ConcealingOpacity = .65f;
        private const float ClearOpacity = .18f;
        // The rubble lies along the foot of the destroyed section, as wide as the section was thick, and never narrower than this.
        private const float LeastRubbleWidthFeet = 2f;
        private const float RubbleAlpha = .85f;

        // The look of the barriers by the name their form gives, as Stone or Fire.
        private static readonly Dictionary<string, SpellBarrierLook> DicLookByName = new Dictionary<string, SpellBarrierLook>
        {
            { "Stone", new SpellBarrierLook(new Vector3(.52f, .5f, .46f), false, 0f, 0f) },
            { "Ice", new SpellBarrierLook(new Vector3(.7f, .86f, .96f), false, 0f, 0f) },
            { "Fire", new SpellBarrierLook(new Vector3(1f, .46f, .12f), true, .35f, 11f) },
            { "Thorns", new SpellBarrierLook(new Vector3(.33f, .3f, .16f), false, 0f, 0f) },
            { "Force", new SpellBarrierLook(new Vector3(.62f, .78f, 1f), false, .5f, 3f) },
            { "Shadow", new SpellBarrierLook(new Vector3(.08f, .06f, .11f), false, 0f, 0f) },
            { "Light", new SpellBarrierLook(new Vector3(.95f, .88f, .62f), true, .15f, 2.5f) },
            { "Glass", new SpellBarrierLook(new Vector3(.8f, .92f, .95f), false, 0f, 0f) },
            { "Hedge", new SpellBarrierLook(new Vector3(.24f, .44f, .18f), false, 0f, 0f) },
            { "Metal", new SpellBarrierLook(new Vector3(.56f, .58f, .62f), false, 0f, 0f) },
            { "Wind", new SpellBarrierLook(new Vector3(.86f, .9f, .92f), false, .45f, 6f) },
            { "Bone", new SpellBarrierLook(new Vector3(.88f, .84f, .72f), false, 0f, 0f) },
            { "Flesh", new SpellBarrierLook(new Vector3(.66f, .34f, .34f), false, 0f, 0f) },
            { "Earth", new SpellBarrierLook(new Vector3(.2f, .15f, .1f), false, 0f, 0f) },
        };

        public static void Add(Skirmish Fight, NavMapGameManager MapManager)
        {
            float Seconds = SkyDraw.CloudClock;
            foreach (SpellBarrier RaisedBarrier in Fight.GetSpellBarriers())
            {
                SpellBarrierLook BarrierLook = DicLookByName[RaisedBarrier.Form.Look];
                Vector3 Shift = ChunkOrigin.Shift(RaisedBarrier.Frame);
                float Opacity = GetOpacity(RaisedBarrier.Form.SightNormal);
                if (RaisedBarrier.Form.Shape == SpellBarrierForm.Shapes.Bridge)
                {
                    // Creatures see over a bridge, not through it.
                    Opacity = OpaqueOpacity;
                }

                for (int S = 0; S < RaisedBarrier.ListSection.Count; S++)
                {
                    BarrierSection DrawnSection = RaisedBarrier.ListSection[S];
                    if (RaisedBarrier.Form.IsDug)
                    {
                        // What is dug into the ground shows as a strip of it.
                        AddRubble(MapManager, DrawnSection, Shift, BarrierLook.Swatch);
                    }
                    else if (!DrawnSection.IsDestroyed)
                    {
                        float SectionOpacity = Opacity * BarrierLook.GetFlickerShare(Seconds, S);
                        foreach (BoxVolume Box in DrawnSection.GetBoxes())
                        {
                            Vector3 Foot = ChunkOrigin.ModelWorld(Box.Position, Shift);
                            MapManager.AddBarrierBox(Foot, Box.Width, Box.Length, Box.Height, Box.Angle, BarrierLook.Swatch, SectionOpacity, BarrierLook.Glows);
                        }
                    }
                    else if (DrawnSection.LeavesLeftover)
                    {
                        AddRubble(MapManager, DrawnSection, Shift, BarrierLook.Swatch);
                    }
                }
            }
        }

        // The color of the barriers of the look given, as Stone, for what they leave in the world.
        public static Vector3 GetLookSwatch(string Look)
        {
            return DicLookByName[Look].Swatch;
        }

        private static float GetOpacity(SpellBarrierForm.Sights Sight)
        {
            switch (Sight)
            {
                case SpellBarrierForm.Sights.Opaque:
                    return OpaqueOpacity;

                case SpellBarrierForm.Sights.Concealing:
                    return ConcealingOpacity;

                default:
                    return ClearOpacity;
            }
        }

        // The rubble of a destroyed section, or a trench, lies on the ground along the foot of the section, in the color of its barrier.
        private static void AddRubble(NavMapGameManager MapManager, BarrierSection LaidSection, Vector3 Shift, Vector3 Swatch)
        {
            List<Vector3> ListFoot = new List<Vector3>();
            ListFoot.Add(ChunkOrigin.ModelWorld(LaidSection.Start, Shift));
            ListFoot.Add(ChunkOrigin.ModelWorld(LaidSection.End, Shift));
            float RubbleWidth = Math.Max(LaidSection.ThicknessUnits, PracticeMath.ToUnits(LeastRubbleWidthFeet));
            MapManager.AddGroundPath(ListFoot, RubbleWidth, new Color(Swatch.X, Swatch.Y, Swatch.Z, RubbleAlpha));
        }
    }
}
