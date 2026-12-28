namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The body of a jumper that holds onto the wall at the end of its jump, until it springs off or lets go. One with a weapon in its hands keeps the pose of its jump.
    // Its clip is in Tools/Blender/create_climbing_clips.py.
    public sealed class WallHoldMotion
    {
        private const float HandsHeight = 1.4f * PracticeMath.UnitsPerMeter;
        private const float LongestWay = .75f * PracticeMath.UnitsPerMeter;

        private readonly PlayerCharacter Character;
        // Null for a body that holds onto no wall.
        private WallBeside Wall;
        private bool HasLookedForWall;
        private string HeldClip;

        public WallHoldMotion(PlayerCharacter Character)
        {
            this.Character = Character;
        }

        public bool OwnsPose()
        {
            return Wall != null && HeldClip != null && Character.Animation.BodyModel != null && Character.Animation.BodyModel.ActiveAnimationName == HeldClip;
        }

        // Follows the hold of the jumper on its wall. True while this motion picks the clip of the body.
        public bool PlayClip(string HandsName)
        {
            if (Character.Combat.CombatEncounter == null || !Character.Combat.CombatEncounter.IsHoldingWall(Character))
            {
                HasLookedForWall = false;
                Wall = null;
                return false;
            }

            if (!HasLookedForWall)
            {
                HasLookedForWall = true;
                HeldClip = CharacterAnimation.FindClip(Character.Animation.BodyModel, "Wall Hold Idle");
                if (HandsName == "Unarmed" && HeldClip != null)
                {
                    Wall = WallBeside.Find(Character, HandsHeight, LongestWay);
                }
            }

            if (Wall == null)
            {
                return false;
            }

            Character.RotationMatrix = Wall.GetFacingRotation();
            Character.Animation.HoldFightClip(HeldClip);
            return true;
        }
    }
}
