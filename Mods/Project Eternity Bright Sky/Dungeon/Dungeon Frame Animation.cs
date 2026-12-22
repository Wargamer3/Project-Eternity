using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A map cfg's PT_ROT or PT_SCALE (FrameObjAnim, InitObjAnime on the part's model): a frame of a part's model that turns on and on (PT_ROT:
    /// from, then a step a tick, about X, Y and Z, in degrees in the cfg and radians here) or swells back and forth between two scales (PT_SCALE: from, to, a step a tick),
    /// as the Gallery of Time's boss chambers pulse and their celestial spheres turn, and the Demon Shaft's sky turns over the Black Knight.
    /// </summary>
    public class DungeonFrameAnimation
    {
        /// <summary>
        /// The game's full colour: a frame colour of 128 shows the picture as it is.
        /// </summary>
        private const float FullColor = 128f;

        public readonly int PartNumber;
        public readonly string FrameName;
        public readonly DungeonObjectAnimation.Properties Property;
        public readonly DungeonObjectAnimation.Modes Mode;
        public readonly Vector3 From;
        public readonly Vector3 To;
        public readonly Vector3 Step;

        public DungeonFrameAnimation(int PartNumber, string FrameName, DungeonObjectAnimation.Properties Property, DungeonObjectAnimation.Modes Mode,
            Vector3 From, Vector3 To, Vector3 Step)
        {
            this.PartNumber = PartNumber;
            this.FrameName = FrameName;
            this.Property = Property;
            this.Mode = Mode;
            this.From = From;
            this.To = To;
            this.Step = Step;
        }

        /// <summary>
        /// A new playing copy, from its start.
        /// </summary>
        public DungeonObjectAnimation CreatePlayer()
        {
            DungeonObjectAnimation Player = new DungeonObjectAnimation();
            Player.Start(0, Property, Mode, Step, From, To);
            return Player;
        }

        /// <summary>
        /// ObjAnimePlay on the frame: the turn, the place, the scale or the colour; then the next value.
        /// </summary>
        public static void Play(PlacedPartModel PlacedModel, string FrameName, DungeonObjectAnimation Player, Random AnimationRandom)
        {
            if (Player.Property == DungeonObjectAnimation.Properties.Rotation)
            {
                PlacedModel.SetObjectRotation(FrameName, Player.Current);
            }
            else if (Player.Property == DungeonObjectAnimation.Properties.Scale)
            {
                PlacedModel.SetObjectScale(FrameName, Player.Current);
            }
            else if (Player.Property == DungeonObjectAnimation.Properties.Position)
            {
                PlacedModel.SetObjectOffset(FrameName, Player.Current);
            }
            else if (Player.Property == DungeonObjectAnimation.Properties.Color)
            {
                PlacedModel.SetObjectColor(FrameName, Player.Current / FullColor);
            }

            Player.Advance(AnimationRandom);
        }

        /// <summary>
        /// The frame names a part's animations need switchable on its models.
        /// </summary>
        public static List<string> GetFrameNames(List<DungeonFrameAnimation> ListAnimation, int PartNumber)
        {
            List<string> ListFrameName = new List<string>();
            foreach (DungeonFrameAnimation ActiveAnimation in ListAnimation)
            {
                if (ActiveAnimation.PartNumber == PartNumber && !ListFrameName.Contains(ActiveAnimation.FrameName))
                {
                    ListFrameName.Add(ActiveAnimation.FrameName);
                }
            }

            return ListFrameName;
        }
    }
}
