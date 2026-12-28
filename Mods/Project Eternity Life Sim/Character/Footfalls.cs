using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A foot set down: an effect of Content/Animations/Life Sim/Footsteps, named after what it lands on.
    public static class Footfalls
    {
        public enum Grounds { Stone, Wood, Dirt, Grass, Snow, Water }

        public const string Folder = "Footsteps/";
        private const float WalkVolume = .55f;
        // How much louder a sprint is than a walk.
        private const float SprintVolume = .45f;
        private const float SneakVolume = .22f;
        // A floor this far over the ground was built.
        private const float FloorUnits = 4f;
        // The walk of a body without a human skeleton sets feet down this often in each cycle of its clip.
        private const int FootfallsPerCycle = 2;

        // WorldPlace: where the foot lands, in absolute space.
        public static void Add(PlayerCharacter Walker, Vector3 WorldPlace)
        {
            float Volume = WalkVolume + SprintVolume * Walker.Movement.Locomotion.SprintBlend;
            if (Walker.Movement.Sneak.Active)
            {
                Volume = SneakVolume;
            }

            WorldBurst NewBurst = new WorldBurst(WorldBursts.GetVariantName(Folder + GetGround(Walker)), WorldPlace, Matrix.Identity);
            NewBurst.Volume = Volume;
            NewBurst.Pitch = BlowEffects.GetPitch(Walker);
            WorldBursts.Add(NewBurst);
        }

        // A hand or a foot of a climber gets on a wall. WorldPlace: where, in absolute space.
        public static void AddOnWall(PlayerCharacter Climber, Vector3 WorldPlace, float Volume)
        {
            WorldBurst NewBurst = new WorldBurst(WorldBursts.GetVariantName(Folder + GetGround(Climber)), WorldPlace, Matrix.Identity);
            NewBurst.Volume = Volume;
            NewBurst.Pitch = BlowEffects.GetPitch(Climber);
            WorldBursts.Add(NewBurst);
        }

        // For a body without a human skeleton: its clip went from one moment to the other.
        public static void FollowClip(PlayerCharacter Walker, double PreviousSeconds)
        {
            LifeSimModel Body = Walker.Animation.BodyModel;
            if (!CreatureSteps.CrossesGround(Body.ActiveAnimationName) || Walker.Combat.FliesAtLandSpeed)
            {
                return;
            }

            BlowEffects.Bodies Substance = BlowEffects.GetBody(Walker);
            if (Substance == BlowEffects.Bodies.Spirit || Substance == BlowEffects.Bodies.Slime)
            {
                return;
            }

            double StepSeconds = Body.AnimationDuration(Body.ActiveAnimationName) / FootfallsPerCycle;
            if (Math.Floor(PreviousSeconds / StepSeconds) != Math.Floor(Body.AnimationSeconds / StepSeconds))
            {
                Add(Walker, WorldAnchor.Absolute(Walker.Animation.GetWorldPlace()));
            }
        }

        private static Grounds GetGround(PlayerCharacter Walker)
        {
            if (WorldStream.DungeonPlaces.GetHallsOf(Walker) != null)
            {
                return Grounds.Stone;
            }

            Vector3 Shift = ChunkOrigin.Shift(Walker.SharedMapContex.CurrentMapInfo);
            GroundCover Cover = SurfaceData.At(Walker.Position.X + Shift.X, Walker.Position.Y + Shift.Z, Walker.Position.Z);
            if (Cover.Hit && Walker.Position.Z > Cover.Height + FloorUnits)
            {
                return Grounds.Wood;
            }

            switch (Cover.Kind)
            {
                case SurfaceKind.Water:
                    return Grounds.Water;

                case SurfaceKind.Snow:
                    return Grounds.Snow;

                case SurfaceKind.Rock:
                    return Grounds.Stone;

                case SurfaceKind.Grass:
                    return Grounds.Grass;

                default:
                    return Grounds.Dirt;
            }
        }
    }
}
