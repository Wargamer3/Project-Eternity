using System;
using System.Collections.Generic;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// How far a sound takes the mouth to each of the three shapes a face has for it: open for an A, round for an O and wide for an E.
    /// </summary>
    public sealed class CharacterMouthShape
    {
        private static readonly Dictionary<SceneFacePose.MouthSounds, CharacterMouthShape> DicShapeBySound = CreateMouthShapes();

        public readonly float OpenPart;
        public readonly float RoundPart;
        public readonly float WidePart;

        private CharacterMouthShape(float OpenPart, float RoundPart, float WidePart)
        {
            this.OpenPart = OpenPart;
            this.RoundPart = RoundPart;
            this.WidePart = WidePart;
        }

        public static CharacterMouthShape Get(SceneFacePose.MouthSounds Sound)
        {
            return DicShapeBySound[Sound];
        }

        private static Dictionary<SceneFacePose.MouthSounds, CharacterMouthShape> CreateMouthShapes()
        {
            Dictionary<SceneFacePose.MouthSounds, CharacterMouthShape> DicCreatedShape = new Dictionary<SceneFacePose.MouthSounds, CharacterMouthShape>();
            foreach (SceneFacePose.MouthSounds Sound in Enum.GetValues(typeof(SceneFacePose.MouthSounds)))
            {
                DicCreatedShape.Add(Sound, Create(Sound));
            }

            return DicCreatedShape;
        }

        private static CharacterMouthShape Create(SceneFacePose.MouthSounds Sound)
        {
            switch (Sound)
            {
                case SceneFacePose.MouthSounds.A:
                    return new CharacterMouthShape(.75f, 0f, 0f);

                case SceneFacePose.MouthSounds.E:
                    return new CharacterMouthShape(0f, 0f, .7f);

                case SceneFacePose.MouthSounds.I:
                    return new CharacterMouthShape(0f, 0f, .45f);

                case SceneFacePose.MouthSounds.O:
                    return new CharacterMouthShape(0f, .8f, 0f);

                case SceneFacePose.MouthSounds.U:
                    return new CharacterMouthShape(0f, .5f, 0f);

                case SceneFacePose.MouthSounds.ShortU:
                    return new CharacterMouthShape(.1f, .4f, 0f);

                case SceneFacePose.MouthSounds.J:
                    return new CharacterMouthShape(0f, .3f, .1f);

                case SceneFacePose.MouthSounds.R:
                    return new CharacterMouthShape(.1f, .25f, 0f);

                case SceneFacePose.MouthSounds.H:
                    return new CharacterMouthShape(.3f, 0f, 0f);

                case SceneFacePose.MouthSounds.K:
                    return new CharacterMouthShape(.2f, 0f, .1f);

                case SceneFacePose.MouthSounds.L:
                    return new CharacterMouthShape(.25f, 0f, .05f);

                case SceneFacePose.MouthSounds.D:
                    return new CharacterMouthShape(.1f, 0f, .2f);

                case SceneFacePose.MouthSounds.S:
                case SceneFacePose.MouthSounds.N:
                case SceneFacePose.MouthSounds.Y:
                    return new CharacterMouthShape(0f, 0f, .3f);

                case SceneFacePose.MouthSounds.F:
                    return new CharacterMouthShape(0f, 0f, .12f);

                default:
                    // Closed lips.
                    return new CharacterMouthShape(0f, 0f, 0f);
            }
        }
    }
}
