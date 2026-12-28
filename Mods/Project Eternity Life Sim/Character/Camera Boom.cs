using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What holds the view behind a character: it is shorter in front of what would hide the character, and rises over a roof that leaves it too little room.
    public sealed class CameraBoom
    {
        // How far short of what is in its way the view stops, so that its near plane doesn't cut into it.
        private const float Margin = 6f;
        // On a surface nearly along its way, that is much farther back along it, up to this many times.
        private const float LongestMargin = 3f;
        // The camera never comes onto what it looks at: it would face nowhere.
        private const float ClosestBoom = 2f;
        // With less than this share of its length free, the view rises by steps until it has it, or to the step that leaves it the most.
        private const float FreeShare = .45f;
        private const float RaiseStepDegrees = 12f;
        private const float HighestPitchDegrees = 80f;
        private const float RaiseRate = 6f;

        private readonly PlayerCharacter Character;
        // How much higher than the player asks the view is, in radians.
        private float RaisedPitch;

        public CameraBoom(PlayerCharacter Character)
        {
            this.Character = Character;
        }

        // From the feet of the character to the view the player asks for.
        public Vector3 GetOffset(ThirdPersonRig Rig)
        {
            return Rig.Offset(Rig.Pitch + RaisedPitch, Rig.Distance);
        }

        public void Follow(ThirdPersonRig Rig, Vector3 Feet, Vector3 LookTarget, float Seconds)
        {
            RaisedPitch = MathHelper.Lerp(RaisedPitch, GetWantedRaise(Rig, Feet, LookTarget), 1f - MathF.Exp(-RaiseRate * Seconds));
        }

        // The camera comes in front of the ground between it and the character it looks at, so the walls and ceiling of a tunnel, or a
        // hill behind the character, do not hide the character. The roofs and the floors of buildings, and the stones of a dungeon, stop it the same way.
        public Vector3 GetUnblockedPosition(IList<MapInfo> ListMap, Vector3 LookTarget, Vector3 WantedPosition)
        {
            Vector3 Way = WantedPosition - LookTarget;
            float WantedLength = Way.Length();
            if (WantedLength <= Margin)
            {
                return WantedPosition;
            }

            Ray ViewRay = new Ray(LookTarget, Way / WantedLength);
            ChunkSurfaceHit WayHit;
            if (IsInDungeon())
            {
                if (ChunkSolidQuery.TryRay(ListMap, ViewRay, WantedLength + Margin, int.MaxValue, out WayHit))
                {
                    return LookTarget + ViewRay.Direction * Math.Max(WayHit.Distance - Margin, ClosestBoom);
                }

                return WantedPosition;
            }

            float FreeLength = GetUncoveredLength(ViewRay, WantedLength);
            if (ChunkSurfaceQuery.TryRay(ListMap, ViewRay, WantedLength + Margin, out WayHit))
            {
                FreeLength = Math.Min(FreeLength, WayHit.Distance - Margin);
            }

            if (FreeLength >= WantedLength)
            {
                return WantedPosition;
            }

            return LookTarget + ViewRay.Direction * Math.Max(FreeLength, ClosestBoom);
        }

        private bool IsInDungeon()
        {
            return WorldStream.DungeonPlaces.GetHallsOf(Character) != null;
        }

        // How far the view can go back before a roof or a floor of a building.
        private float GetUncoveredLength(Ray ViewRay, float WantedLength)
        {
            float Distance = WantedLength + Margin * LongestMargin;
            Vector3 Normal;
            if (!ViewCover.GetHit(CombatFrame.FrameOf(Character), ViewRay, ref Distance, out Normal))
            {
                return WantedLength;
            }

            float Steepness = Math.Max(Math.Abs(Vector3.Dot(Normal, ViewRay.Direction)), 1f / LongestMargin);
            return Math.Min(WantedLength, Distance - Margin / Steepness);
        }

        // The smallest raise that leaves the view enough room, or else the one that leaves it the most.
        private float GetWantedRaise(ThirdPersonRig Rig, Vector3 Feet, Vector3 LookTarget)
        {
            if (IsInDungeon())
            {
                return 0f;
            }

            float BestRaise = 0f;
            float LargestShare = 0f;
            for (float Raise = 0f; Raise == 0f || Rig.Pitch + Raise <= MathHelper.ToRadians(HighestPitchDegrees); Raise += MathHelper.ToRadians(RaiseStepDegrees))
            {
                Vector3 Way = Feet + Rig.Offset(Rig.Pitch + Raise, Rig.Distance) - LookTarget;
                float WantedLength = Way.Length();
                if (WantedLength <= Margin)
                {
                    return 0f;
                }

                float Share = GetUncoveredLength(new Ray(LookTarget, Way / WantedLength), WantedLength) / WantedLength;
                if (Share >= FreeShare)
                {
                    return Raise;
                }

                if (Share > LargestShare)
                {
                    LargestShare = Share;
                    BestRaise = Raise;
                }
            }

            return BestRaise;
        }
    }
}
