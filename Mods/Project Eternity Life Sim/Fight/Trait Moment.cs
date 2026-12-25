using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Plays the skills of the traits and feats of a creature that act at a moment without a Strike nor a spell of its own, as when it rolls initiative.
    public static class TraitMoment
    {
        // The same for a check the creature just made about its opponent, whose degree the skills can read (Life Sim Check Degree).
        public static void PlayCheck(Skirmish Fight, PlayerCharacter Opponent, string MomentRequirementName, CheckEvent Check)
        {
            LifeSimSpellCastContext SpellCastContext = LifeSimCharacterParams.GlobalParams.SpellCastContext;
            ReactionTrigger CastTrigger = SpellCastContext.Trigger;
            SpellCastContext.Trigger = new ReactionTrigger(Check.Creature, null, null, null, null, Check, null);
            Play(Fight, Check.Creature, Opponent, MomentRequirementName);
            SpellCastContext.Trigger = CastTrigger;
        }

        // Opponent: the creature the moment is about. Null for none. What was being activated goes on afterwards with its own creatures.
        public static void Play(Skirmish Fight, PlayerCharacter Creature, PlayerCharacter Opponent, string MomentRequirementName)
        {
            LifeSimBattleContext BattleContext = LifeSimCharacterParams.GlobalParams.BattleContext;
            PlayerCharacter PlayedSelf = BattleContext.Self;
            PlayerCharacter PlayedOpponent = BattleContext.Opponent;
            StrikeRoll PlayedRoll = BattleContext.Roll;
            Skirmish PlayedFight = BattleContext.Fight;
            foreach (BaseAutomaticSkill TraitSkill in Creature.GetTraitSkills())
            {
                BattleContext.Self = Creature;
                BattleContext.Opponent = Opponent;
                BattleContext.Roll = null;
                BattleContext.Fight = Fight;
                TraitSkill.AddSkillEffectsToTarget(MomentRequirementName);
            }

            BattleContext.Self = PlayedSelf;
            BattleContext.Opponent = PlayedOpponent;
            BattleContext.Roll = PlayedRoll;
            BattleContext.Fight = PlayedFight;
        }
    }
}
