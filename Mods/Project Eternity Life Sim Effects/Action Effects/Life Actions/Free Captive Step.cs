using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Frees a captive of a dungeon floor, once the character stands beside them.
    public sealed class FreeCaptiveStep : LifeSimStep
    {
        private const string StepName = "Free Captive";

        private readonly PlayerCharacter Captive;

        public FreeCaptiveStep(PlayerCharacter Owner, PlayerCharacter Captive)
            : base(StepName, Owner, 0d)
        {
            this.Captive = Captive;
        }

        public static bool CanFree(PlayerCharacter Saver, PlayerCharacter Captive)
        {
            DungeonGroup Group = WorldStream.DungeonPlaces.GetGroupOf(Saver);
            return Group != null && !Saver.Combat.Incapacitated && Group.Place.Dwellers.HoldsCaptive(Captive);
        }

        public static bool IsInReach(PlayerCharacter Saver, PlayerCharacter Captive)
        {
            return Vector3.Distance(ArenaGround.GetWorldPosition(Saver), ArenaGround.GetWorldPosition(Captive)) <= LifeOrder.Reach;
        }

        public override bool Update(GameTime Time)
        {
            if (CanFree(Owner, Captive) && IsInReach(Owner, Captive))
            {
                WorldStream.DungeonPlaces.GetGroupOf(Owner).Free(Captive, Owner);
            }

            return false;
        }

        protected override AutomatedAction Copy()
        {
            return new FreeCaptiveStep(Owner, Captive);
        }
    }
}
