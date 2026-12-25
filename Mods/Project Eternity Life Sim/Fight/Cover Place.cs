using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Where a combatant stood when its cover was last looked at, and whether something it has acts when it gains cover.
    public sealed class CoverPlace
    {
        private const float MovedFeet = 2.5f;

        private readonly PlayerCharacter Creature;
        private readonly bool ActsOnCover;
        private FramedPoint Place;
        private bool HasTakenCover;

        public CoverPlace(PlayerCharacter Creature)
        {
            this.Creature = Creature;
            foreach (BaseAutomaticSkill TraitSkill in Creature.GetTraitSkills())
            {
                if (LifeSimRequirement.HasRequirement(TraitSkill, LifeSimRequirement.GainsCoverRequirementName))
                {
                    ActsOnCover = true;
                }
            }
        }

        // True once each time the creature gains cover: it just took it, or it stands at another place that gives it some.
        public bool NoteCover(OverworldEncounter Encounter)
        {
            if (!ActsOnCover || Creature.CurrentHP <= 0)
            {
                return false;
            }

            bool HadTakenCover = HasTakenCover;
            HasTakenCover = TakenCover.IsTaken(Creature);
            if (HasTakenCover && !HadTakenCover)
            {
                Place = FramedPoint.GetPlaceOf(Creature);
                return true;
            }

            if (Encounter.IsMoving(Creature) || !HasMoved())
            {
                return false;
            }

            Place = FramedPoint.GetPlaceOf(Creature);
            return TakenCover.HasCover(Encounter.Fight, Creature);
        }

        private bool HasMoved()
        {
            return Place == null || Vector3.Distance(Place.GetPointFor(Creature), Creature.Position) > PracticeMath.ToUnits(MovedFeet);
        }
    }
}
