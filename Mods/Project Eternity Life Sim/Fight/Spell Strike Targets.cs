using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures the Strikes of a spell can be made against now.
    public static class SpellStrikeTargets
    {
        // CastTarget: the creature the spell is cast at, null for a spell aimed at a point, whose user chooses the creature it strikes.
        // ListStruckCreature: those the earlier Strikes of the spell were made against.
        public static List<PlayerCharacter> GetTargets(CastableSpell StrikingSpell, LifeSimSpellCastContext SpellCastContext, SpellStrikeRules StrikeRules, PlayerCharacter CastTarget,
            List<PlayerCharacter> ListStruckCreature)
        {
            PlayerCharacter SpellUser = StrikingSpell.SpellUser;
            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            if (SpellUser.Combat.CombatEncounter == null)
            {
                return ListTarget;
            }

            Weapon StrikeAttack = StrikeRules.GetAttack(SpellUser, SpellCastContext.LastingSpell);
            // Every creature in the area is struck, whatever its side: only the Strike itself can still not be made (Strike.StartSpellStrike).
            bool StrikesAnySide = StrikeRules.Target == SpellStrikeRules.Targets.EveryCreature && StrikeAttack != null && SpellStrikeRules.IsReady(StrikeAttack);
            SpellDamageArea StrikeArea = null;
            if (StrikeRules.TargetMustBeInArea)
            {
                StrikeArea = StrikingSpell.CreateDamageArea(CastTarget, SpellCastContext);
            }

            List<PlayerCharacter> ListCoveringCreature = new List<PlayerCharacter>();
            bool IsAtCoveringCreature = StrikeRules.Target == SpellStrikeRules.Targets.CoveringCreature;
            if (IsAtCoveringCreature && CastTarget != null)
            {
                ListCoveringCreature = RangedCover.GetCoveringCreatures(SpellUser, CastTarget);
            }

            foreach (PlayerCharacter Combatant in SpellUser.Combat.CombatEncounter.Fight.Bodies)
            {
                bool IsChosen = StrikeRules.Target != SpellStrikeRules.Targets.CastTarget || CastTarget == null || Combatant == CastTarget;
                if (IsAtCoveringCreature)
                {
                    IsChosen = ListCoveringCreature.Contains(Combatant);
                }
                else if (StrikeRules.Target == SpellStrikeRules.Targets.AnotherFlanker)
                {
                    IsChosen = StrikeRules.ListFlanker.Contains(Combatant);
                }

                bool IsLeft = Combatant == StrikeRules.LeftCreature;
                bool NeedsAnotherCreature = StrikeRules.Target == SpellStrikeRules.Targets.AnotherCreature || StrikeRules.Target == SpellStrikeRules.Targets.AnotherFlanker;
                bool WasStruck = NeedsAnotherCreature && ListStruckCreature.Contains(Combatant);
                if (!IsChosen || IsLeft || WasStruck || (StrikeArea != null && !StrikeArea.Contains(Combatant)) || !IsCloseEnough(SpellCastContext, Combatant, ListStruckCreature))
                {
                    continue;
                }

                bool IsStruckWithOthers = StrikesAnySide && Combatant != SpellUser && Combatant.CurrentHP > 0;
                if (IsStruckWithOthers || StrikeRules.CanStrike(SpellUser, Combatant, StrikeAttack))
                {
                    ListTarget.Add(Combatant);
                }
            }

            return ListTarget;
        }

        // The Strikes of one swing are made against creatures close to each other.
        private static bool IsCloseEnough(LifeSimSpellCastContext SpellCastContext, PlayerCharacter Combatant, List<PlayerCharacter> ListStruckCreature)
        {
            int SpacingFeet = SpellCastContext.StrikeGroup.SpacingFeet;
            return SpacingFeet == 0 || ListStruckCreature.Count == 0 || OverworldEncounter.IsWithinRange(ListStruckCreature[0], Combatant, SpacingFeet);
        }

        // The order a projectile reaches them in, or a turning blow.
        public static void PutNearestFirst(PlayerCharacter Striker, List<PlayerCharacter> ListTarget)
        {
            for (int T = 1; T < ListTarget.Count; T++)
            {
                PlayerCharacter MovedCreature = ListTarget[T];
                float Distance = CombatFrame.Distance(Striker, MovedCreature);
                int EarlierIndex = T - 1;
                while (EarlierIndex >= 0 && CombatFrame.Distance(Striker, ListTarget[EarlierIndex]) > Distance)
                {
                    ListTarget[EarlierIndex + 1] = ListTarget[EarlierIndex];
                    EarlierIndex--;
                }

                ListTarget[EarlierIndex + 1] = MovedCreature;
            }
        }

        // Without a player to choose, the spell user strikes the creature with the fewest Hit Points left.
        public static void PutWeakestFirst(List<PlayerCharacter> ListTarget)
        {
            for (int T = 1; T < ListTarget.Count; T++)
            {
                if (ListTarget[T].CurrentHP < ListTarget[0].CurrentHP)
                {
                    PlayerCharacter WeakerCreature = ListTarget[T];
                    ListTarget[T] = ListTarget[0];
                    ListTarget[0] = WeakerCreature;
                }
            }
        }
    }
}
