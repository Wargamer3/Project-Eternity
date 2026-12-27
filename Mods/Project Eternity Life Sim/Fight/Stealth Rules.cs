using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The checks of Hide, Sneak and Seek: Stealth against the Perception DC of an observer, or Perception against the Stealth DC of a creature,
    // and what a creature needs to stay hidden from an observer it can be seen by: cover or greater cover against it, or concealment from it.
    public static class StealthRules
    {
        // Greater cover, or a creature no line of sight reaches. Standard cover gives its own +2.
        public const int GreaterCoverBonus = 4;
        // The lesser cover of a creature in the way gives +1: it isn't enough to hide behind.
        public const int StandardCoverBonus = 2;

        public static int GetStealthDC(PlayerCharacter Creature)
        {
            return 10 + Creature.Combat.GetStealthModifier() - Creature.Combat.CircumstancePenalty("Stealth");
        }

        // A Stealth check against the observer's Perception DC. The cover bonus is the circumstance bonus the creature's cover gives it against the observer.
        public static StrikeDegree RollStealth(PlayerCharacter Creature, CheckAgainstEachDC StealthCheck, int CoverBonus, PlayerCharacter Observer)
        {
            int CircumstanceBonus = Math.Max(CoverBonus, Creature.ActiveSpells.GetExtraBonusAgainst("Circumstance", "Stealth", Observer));
            return StealthCheck.GetDegree(Creature.Combat.GetStealthModifier() + CircumstanceBonus, Creature.Combat.CircumstancePenalty("Stealth"),
                Observer.Combat.GetPerceptionDC() + Observer.ActiveSpells.GetExtraBonusAgainst("Status", RollNames.Perception, Creature));
        }

        // What a circumstance bonus to Sneak alone adds to the bonus the creature has for every Stealth check.
        public static int GetSneakBonus(PlayerCharacter Creature)
        {
            return Math.Max(0, Creature.Combat.GetPassiveRollBonus("Circumstance", RollNames.Sneak) - Creature.ActiveSpells.GetBonus("Circumstance", "Stealth"));
        }

        // The modifier of the observer's Perception checks, its bonuses less its penalties.
        public static int GetPerceptionModifier(PlayerCharacter Observer)
        {
            return Observer.Combat.Perception + Observer.ActiveSpells.GetPerceptionBonus() - Observer.Combat.StatusPenalty("Perception") - Observer.Combat.CircumstancePenalty("Perception");
        }

        // A Perception check against the creature's Stealth DC.
        // ActionBonus: the circumstance bonus to the action that asks for it, as a Seek with sharper senses.
        public static StrikeDegree RollPerception(PlayerCharacter Observer, int Natural, PlayerCharacter Creature, int ActionBonus)
        {
            int SeekBonus = Math.Max(ActionBonus, Observer.Combat.GetSeekBonus(Creature));
            int Modifier = GetPerceptionModifier(Observer) + Observer.ActiveSpells.GetExtraBonusAgainst("Status", RollNames.Perception, Creature)
                + Math.Max(SeekBonus, Observer.ActiveSpells.GetExtraBonusAgainst("Circumstance", RollNames.Perception, Creature));
            StrikeDegree Degree = PracticeMath.Degree(Natural, Modifier, 0, GetStealthDC(Creature));
            if (Degree == StrikeDegree.Success && Observer.Combat.HasFlag(ConditionRules.SeeksCriticallyFlag))
            {
                return StrikeDegree.CriticalSuccess;
            }

            return Degree;
        }

        // A Perception check against a DC that isn't a creature's Stealth, as that of a spell hard to notice.
        public static StrikeDegree RollPerceptionAgainst(PlayerCharacter Observer, int Natural, int DifficultyClass)
        {
            return PracticeMath.Degree(Natural, GetPerceptionModifier(Observer), 0, DifficultyClass);
        }

        // The Stealth bonus the creature's cover gives against the observer: 4 for greater cover or no line of sight, 2 for standard cover, and 0 for less.
        public static int GetCoverBonus(Skirmish Fight, PlayerCharacter Observer, PlayerCharacter Creature)
        {
            RangedCover Cover = Fight.GetRangedCover(Observer, Creature);
            if (Cover.Blocked)
            {
                return GreaterCoverBonus;
            }

            int BestCover = Math.Max(Cover.ArmorBonus, Creature.ActiveSpells.GetBonusAgainst("Circumstance", RollNames.Cover, Observer));
            if (BestCover < StandardCoverBonus)
            {
                return 0;
            }

            return Math.Min(BestCover, GreaterCoverBonus);
        }

        // Concealed by its conditions, the light, a zone or a spell, or seen only through its invisibility, in a way it can Hide with: not by a spell
        // whose concealment leaves its location obvious, as gloom mantle. Darkness that hides it counts too.
        public static bool IsConcealedFrom(Skirmish Fight, PlayerCharacter Observer, PlayerCharacter Creature)
        {
            return EncounterSight.GetConcealmentDifficulty(Fight, Observer, Creature, false, true) >= EncounterSight.ConcealedDifficulty;
        }

        // One that blends in the wild, or whose double draws the eyes.
        public static bool NeedsNoHidingPlace(PlayerCharacter Creature)
        {
            return Creature.Combat.HidesInPlainSight || Creature.Combat.WildSkills.CanHideAnywhere();
        }

        // True when the creature has cover or greater cover against the observer, is concealed from it or blends in the wild: what Hide needs, and what keeps it hidden.
        public static bool CanHideFrom(Skirmish Fight, PlayerCharacter Observer, PlayerCharacter Creature)
        {
            return NeedsNoHidingPlace(Creature) || GetCoverBonus(Fight, Observer, Creature) > 0 || IsConcealedFrom(Fight, Observer, Creature)
                || IsBehindCreature(Fight, Observer, Creature, false);
        }

        // True when one of the creatures between the two, whose cover isn't enough for others, hides it: a larger one, or an ally for a creature that isn't Sneaking.
        public static bool IsBehindCreature(Skirmish Fight, PlayerCharacter Observer, PlayerCharacter Creature, bool IsSneaking)
        {
            bool UsesAllies = Creature.Combat.HidesBehindAllies && !IsSneaking;
            if (!UsesAllies && !Creature.Combat.HidesBehindLargerCreatures)
            {
                return false;
            }

            foreach (PlayerCharacter CoveringCreature in RangedCover.GetCoveringCreatures(Observer, Creature))
            {
                bool IsLarger = Creature.Combat.HidesBehindLargerCreatures && CoveringCreature.CreatureSize.GetSize() > Creature.CreatureSize.GetSize();
                if (IsLarger || (UsesAllies && Fight.Relations.IsAllied(Creature, CoveringCreature)))
                {
                    return true;
                }
            }

            return false;
        }

        // True for a creature that can end a Sneak where nothing hides it.
        public static bool CanSneakInOpen(Skirmish Fight, PlayerCharacter Creature)
        {
            return Creature.Combat.SneaksInOpen || (Creature.Combat.SneaksInDimLight && EncounterLight.GetLightLevel(Fight, Creature) != EncounterLight.LightLevels.Bright);
        }
    }
}
