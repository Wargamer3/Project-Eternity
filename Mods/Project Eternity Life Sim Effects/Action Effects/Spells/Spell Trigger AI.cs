using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the AI expects from a spell that hurts its target when it acts, as lungs that freeze whoever casts with them: one action of the target, the one that hurts it the
    // most among two Strikes, a spell when it has any and a walk to the creature it attacks, after a failed save. Nothing for a target such a cast affects already.
    public static class SpellTriggerAI
    {
        public static int GetAITriggeredDamage(Skirmish Fight, CastableSpell SpellToCast, ActiveSpell PreviewSpell, PlayerCharacter AimTarget)
        {
            if (AimTarget.ActiveSpells.IsAffectedBy(SpellToCast.CastSpell.RelativePath))
            {
                return 0;
            }

            // The creature the target attacks: the one the spell names, or its user.
            PlayerCharacter LikelyFoe = SpellToCast.SpellUser;
            if (SpellToCast.Naming.ListCreature.Count > 0)
            {
                LikelyFoe = SpellToCast.Naming.ListCreature[0];
            }

            PreviewSpell.RememberSaveDegree(AimTarget, StrikeDegree.Failure);
            int MostDamage = 0;
            if (SpellToCast.HasSkillsForMoment(LifeSimRequirement.UsesAnActionRequirementName))
            {
                MostDamage = GetAIActionDamage(Fight, SpellToCast, PreviewSpell, AimTarget, LikelyFoe);
            }

            if (SpellToCast.HasSkillsForMoment(LifeSimRequirement.FinishedMoveRequirementName))
            {
                MostDamage = Math.Max(MostDamage, GetAIMoveDamage(SpellToCast, PreviewSpell, AimTarget, LikelyFoe));
            }

            return MostDamage;
        }

        private static int GetAIActionDamage(Skirmish Fight, CastableSpell SpellToCast, ActiveSpell PreviewSpell, PlayerCharacter AimTarget, PlayerCharacter LikelyFoe)
        {
            LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
            int MostDamage = 0;
            foreach (CreatureAction LikelyAction in GetAILikelyActions(Fight, LikelyFoe, AimTarget))
            {
                LikelyAction.BeginsHostility = LikelyAction.ListFoe.Count > 0;
                LikelyAction.IsOnOwnTurn = true;
                Params.SpellCasts.BeginNestedCast();
                Params.BattleContext.TriggeringAction = LikelyAction;
                LifeSimSpellCastContext MomentContext = SpellToCast.PrepareMoment(PreviewSpell, AimTarget, LifeSimRequirement.UsesAnActionRequirementName);
                MostDamage = Math.Max(MostDamage, CastableSpell.GetAverageDamage(MomentContext));
                // The marks of the first Strike count for the second, as for a spell that answers more than one.
                foreach (SpellCreatureMark GivenMark in MomentContext.Outcome.TimedOutcome.ListMark)
                {
                    PreviewSpell.AddMark(new CreatureMark(AimTarget, GivenMark.MarkName, GivenMark.StartClock(AimTarget, SpellToCast.SpellUser, Fight), GivenMark.BarsAttacks));
                }

                Params.SpellCasts.EndNestedCast();
            }

            return MostDamage;
        }

        // The target walks up to its foe with one Stride.
        private static int GetAIMoveDamage(CastableSpell SpellToCast, ActiveSpell PreviewSpell, PlayerCharacter AimTarget, PlayerCharacter LikelyFoe)
        {
            LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
            Params.SpellCasts.BeginNestedCast();
            Params.BattleContext.FinishedMove = new CreatureMove(AimTarget, FramedPoint.GetPlaceOf(AimTarget), FramedPoint.GetPlaceOf(LikelyFoe), PracticeMath.StrideUnits(AimTarget));
            int Damage = CastableSpell.GetAverageDamage(SpellToCast.PrepareMoment(PreviewSpell, AimTarget, LifeSimRequirement.FinishedMoveRequirementName));
            Params.SpellCasts.EndNestedCast();
            return Damage;
        }

        // Two Strikes, then each spell the target has.
        private static List<CreatureAction> GetAILikelyActions(Skirmish Fight, PlayerCharacter LikelyFoe, PlayerCharacter AimTarget)
        {
            List<CreatureAction> ListLikelyAction = new List<CreatureAction>();
            Weapon StrikeWeapon = OverworldEncounter.GetEncounterStrikeWeapon(AimTarget);
            if (StrikeWeapon != null)
            {
                ListLikelyAction.Add(CreatureAction.CreateStrike(Fight, AimTarget, LikelyFoe, StrikeWeapon, CreatureAction.Scopes.Whole));
                ListLikelyAction.Add(CreatureAction.CreateStrike(Fight, AimTarget, LikelyFoe, StrikeWeapon, CreatureAction.Scopes.Whole));
            }

            foreach (Spell OwnedSpell in AimTarget.GetKnownAndPreparedSpells())
            {
                if (!OwnedSpell.IsAction() && OwnedSpell.CastingTime != Spell.CastingTimes.Reaction)
                {
                    ListLikelyAction.Add(new CastableSpell(AimTarget, OwnedSpell).CreateCastActionWithoutFoe());
                }
            }

            return ListLikelyAction;
        }
    }
}
