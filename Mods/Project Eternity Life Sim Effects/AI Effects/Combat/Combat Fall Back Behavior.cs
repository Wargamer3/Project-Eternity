using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A hurt creature gets away from the hostile next to it, toward its friends when it can. Each time it wants to a little less: cornered, it fights to the end.
    /// </summary>
    public sealed class CombatFallBackBehavior : CombatInstinctBehavior
    {
        private const string Name = "Combat Fall Back";
        private const int BaseWeight = 10;
        // Farther than this, nothing presses it.
        private const float PressedFeet = 15f;
        private const float FallBackFeet = 35f;
        private const float LongestWayToFriendFeet = 60f;
        // How close to a friend it stops.
        private const float BesideFriendFeet = 5f;
        private const int SeverityLostEachTime = 25;

        public CombatFallBackBehavior()
            : base(Name, BaseWeight)
        {
        }

        public override AIBehavior Copy()
        {
            CombatFallBackBehavior Clone = new CombatFallBackBehavior();
            CopyTo(Clone);
            return Clone;
        }

        protected override int GetAISeverity()
        {
            PlayerCharacter Owner = Params.Owner;
            OverworldEncounter Encounter = Owner.Combat.CombatEncounter;
            if (!Encounter.CanUseStride(Owner) || SituationAI.HasJustChosen(Owner, Name))
            {
                return 0;
            }

            PlayerCharacter NearestHostile = Encounter.Fight.NearestHostile(Owner);
            if (NearestHostile == null || CombatFrame.Distance(Owner, NearestHostile) > PracticeMath.ToUnits(PressedFeet))
            {
                return 0;
            }

            return SituationAI.GetDanger(Owner) - SeverityLostEachTime * SituationAI.CountChoices(Owner, Name);
        }

        protected override void AddAISteps(List<AutomatedAction> ListSteps)
        {
            PlayerCharacter Owner = Params.Owner;
            OverworldEncounter Encounter = Owner.Combat.CombatEncounter;
            PlayerCharacter NearestHostile = Encounter.Fight.NearestHostile(Owner);
            Vector3 Place;
            if (FindPlaceBesideFriend(Owner, NearestHostile, out Place) || SafePlaceAI.FindPlaceAway(Owner, NearestHostile, PracticeMath.ToUnits(FallBackFeet), out Place))
            {
                ListSteps.Add(new CombatStrideStep(Owner, Encounter, Place));
            }
        }

        // Behind the closest friend that is on its feet and doesn't stand on the side of the hostile.
        private static bool FindPlaceBesideFriend(PlayerCharacter Owner, PlayerCharacter Hostile, out Vector3 Place)
        {
            Place = Owner.Position;
            Skirmish Fight = Owner.Combat.CombatEncounter.Fight;
            Vector3 HostilePosition = CombatFrame.PositionSeenBy(Owner, Hostile);
            float ShortestWay = PracticeMath.ToUnits(LongestWayToFriendFeet);
            bool IsFound = false;
            foreach (PlayerCharacter Friend in Fight.Bodies)
            {
                if (Friend == Owner || Friend.CurrentHP <= 0 || !Fight.Relations.IsAlly(Owner, Friend) || SituationAI.GetWounds(Friend) > 0f)
                {
                    continue;
                }

                Vector3 FriendPosition = CombatFrame.PositionSeenBy(Owner, Friend);
                Vector3 PastFriend = FriendPosition - HostilePosition;
                Vector3 WayToFriend = FriendPosition - Owner.Position;
                float Way = WayToFriend.Length();
                if (Way >= ShortestWay || Way < PracticeMath.ToUnits(BesideFriendFeet) * 2f || Vector3.Dot(WayToFriend, HostilePosition - Owner.Position) > 0f)
                {
                    continue;
                }

                Vector3 Behind = FriendPosition + Vector3.Normalize(PastFriend) * PracticeMath.ToUnits(BesideFriendFeet);
                if (SafePlaceAI.IsOpen(Owner, Behind))
                {
                    ShortestWay = Way;
                    Place = Behind;
                    IsFound = true;
                }
            }

            return IsFound;
        }
    }
}
