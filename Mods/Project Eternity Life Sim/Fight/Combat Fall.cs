using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public abstract class CombatFallRule
    {
        public static CombatFallRule Active;

        public abstract void ApplyLanding(PlayerCharacter Character, float FallFeet, float JumpHeightFeet, float WaterDepthFeet, float WallAdjacentFeet, JumpLandingProtection Protection,
            FallArrest Arrest);
    }

    public abstract class JumpLandingProtection
    {
        public abstract bool ProtectsLanding(float FallFeet, float JumpHeightFeet);
    }

    // A landing slowed as gentle landing: the creature takes no damage from the fall.
    public sealed class GentleLandingProtection : JumpLandingProtection
    {
        public override bool ProtectsLanding(float FallFeet, float JumpHeightFeet)
        {
            return true;
        }
    }

    internal sealed class CombatFall
    {
        private bool Falling;
        private bool DrivenJump;
        private float HighestPoint;
        private float LowestPoint;
        private float JumpStart;
        private float WallAdjacentDistance;
        private Vector3 PreviousPosition;
        private MapInfo PreviousArea;
        private JumpLandingProtection Protection;
        internal bool IsFalling => Falling;

        internal void Reset(PlayerCharacter Character, float Height)
        {
            Falling = false;
            DrivenJump = false;
            HighestPoint = Height;
            LowestPoint = Height;
            JumpStart = Height;
            WallAdjacentDistance = 0f;
            PreviousPosition = Character.Position;
            PreviousPosition.Z = Height;
            PreviousArea = Character.SharedMapContex.CurrentMapInfo;
            Protection = null;
        }

        internal void BeginTraversal(PlayerCharacter Character, float Height, JumpLandingProtection Protection)
        {
            Reset(Character, Height);
            this.Protection = Protection;
            Falling = true;
            DrivenJump = true;
        }

        internal void NotePosition(PlayerCharacter Character, float Height)
        {
            MapInfo Area = Character.SharedMapContex.CurrentMapInfo;
            Vector3 Position = Character.Position;
            Position.Z = Height;
            if (Height > HighestPoint)
            {
                HighestPoint = Height;
                LowestPoint = Height;
                WallAdjacentDistance = 0f;
            }
            else if (Height < LowestPoint)
            {
                if (Character.Combat.FallWallAdjacencyFeet > 0)
                {
                    Vector3 Previous = ChunkOrigin.Rebase(PreviousPosition, PreviousArea, Area);
                    Vector3 DescentStart = Vector3.Lerp(Previous, Position, (Previous.Z - LowestPoint) / (Previous.Z - Height));
                    float WallReach = PracticeMath.ToUnits(Character.Combat.FallWallAdjacencyFeet);
                    WallAdjacentDistance += Character.Movement.Physics.GetWallAdjacentDescent(Character, DescentStart, Position, WallReach);
                }
                LowestPoint = Height;
            }
            PreviousPosition = Position;
            PreviousArea = Area;
        }

        internal void EndTraversal()
        {
            DrivenJump = false;
        }

        internal void EndTraversal(JumpLandingProtection LandingProtection)
        {
            Protection = LandingProtection;
            EndTraversal();
        }

        internal void BeginDrop(PlayerCharacter Character, float Height)
        {
            if (!Falling)
            {
                Reset(Character, Height);
                Falling = true;
            }
        }

        // A drop whose landing the protection may spare, such as a flight ending in a gentle landing.
        internal void BeginDrop(PlayerCharacter Character, float Height, JumpLandingProtection LandingProtection)
        {
            BeginDrop(Character, Height);
            Protection = LandingProtection;
        }

        internal void Observe(PlayerCharacter Character, float Height, bool Supported, float WaterDepth)
        {
            if (DrivenJump)
            {
                return;
            }
            if (!Supported)
            {
                Falling = true;
                NotePosition(Character, Height);
                return;
            }

            if (Falling && CombatFallRule.Active != null)
            {
                NotePosition(Character, Height);
                float UnitsPerFoot = PracticeMath.ToUnits(1f);
                float FallFeet = Math.Max(0f, HighestPoint - Height) / UnitsPerFoot;
                float JumpHeightFeet = Math.Max(0f, HighestPoint - JumpStart) / UnitsPerFoot;
                float WallAdjacentFeet = Math.Min(FallFeet, WallAdjacentDistance / UnitsPerFoot);
                JumpLandingProtection LandingProtection = Protection;
                Reset(Character, Height);
                CombatFallRule.Active.ApplyLanding(Character, FallFeet, JumpHeightFeet, WaterDepth / UnitsPerFoot, WallAdjacentFeet, LandingProtection, ConditionRules.GetFallArrest(Character));
                return;
            }
            Reset(Character, Height);
        }
    }
}
