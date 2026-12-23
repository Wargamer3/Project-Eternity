using ProjectEternity.Core;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a spell attack does once its damage is dealt: it splashes around its target, and its target attempts the saves its degree asks for.
    public static class SpellAttackAftermath
    {
        // The sequences it starts, as the damage of the splash and the reactions to it, join the list.
        public static void AddSequences(Skirmish Fight, PlayerCharacter SpellUser, PlayerCharacter Target, string SpellName, StrikeRoll Roll, StrikeDegree Degree,
            List<EncounterSequence> ListFollowUpSequence)
        {
            foreach (SpellSplash ActiveSplash in Roll.SpellOutcome.ListSplash)
            {
                if (FightRoll.ConditionMatches(ActiveSplash.When, Degree))
                {
                    AddSplash(Fight, SpellUser, Target, SpellName, ActiveSplash, ListFollowUpSequence);
                }
            }

            foreach (SpellAttackSave AskedSave in Roll.SpellOutcome.ListAttackSave)
            {
                if (FightRoll.ConditionMatches(AskedSave.When, Degree) && Target.CurrentHP > 0)
                {
                    StrikeRoll SaveRoll = Spellcast.CreateSaveRoll(SpellUser, Roll.ListSpellTraitPath, AskedSave.Save, AskedSave.DifficultyClass, new List<DamagePacket>(), AskedSave.ListCondition);
                    SaveRoll.SpellOutcome.SourceSpell = Roll.SpellOutcome.SourceSpell;
                    CombatLogLine OpeningLine = new CombatLogLine().AddCombatant(Target).AddText(" saves against ").AddAction(SpellName).AddText(".");
                    ListFollowUpSequence.Add(new EncounterSpellSave(Fight, SpellUser, Target, OpeningLine, SpellName, SaveRoll, RandomHelper.Next(20) + 1));
                }
            }
        }

        private static void AddSplash(Skirmish Fight, PlayerCharacter SpellUser, PlayerCharacter Target, string SpellName, SpellSplash ActiveSplash, List<EncounterSequence> ListFollowUpSequence)
        {
            int Damage = FightRoll.PacketAmount(ActiveSplash.Damage, 0, false);
            foreach (PlayerCharacter SplashedCreature in DamageSplash.GetSplashedCreatures(Fight, Target, ActiveSplash.RangeFeet))
            {
                ListFollowUpSequence.Add(DamageSplash.CreateDamage(Fight, SpellUser, SplashedCreature, SpellName, ActiveSplash.Damage.Type, Damage,
                    Spellcast.CreateAutomaticDamageRoll()));
            }
        }
    }
}
