using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The actions the combatants use for free as they roll initiative, before the first turn, as the rage that comes at once to a barbarian. One a skill lets the combatant
    // use because of another combatant, as a hunter that sees its favored prey, is used against that one.
    public sealed class InitiativeActions
    {
        private readonly Skirmish Fight;
        // The actions the combatant that chooses now already used: each is used once.
        private readonly List<string> ListUsedActionPath;

        public InitiativeActions(Skirmish Fight)
        {
            this.Fight = Fight;
            ListUsedActionPath = new List<string>();
        }

        // The actions the skills of the combatant let it use now, once per option of each.
        public List<CastableSpell> GetActions(PlayerCharacter Combatant)
        {
            List<CastableSpell> ListFreeAction = new List<CastableSpell>();
            if (Combatant.Combat.Incapacitated || Combatant.Combat.PreventsActions() || Combatant.Combat.WaitsForActionRecovery())
            {
                return ListFreeAction;
            }

            List<string> ListUntargetedPath = new List<string>();
            foreach (Spell UntargetedAction in GetSkillActions(Combatant, null))
            {
                ListUntargetedPath.Add(UntargetedAction.RelativePath);
                AddOptions(ListFreeAction, Combatant, UntargetedAction, null);
            }

            foreach (PlayerCharacter OtherCombatant in GetOthersNearestFirst(Combatant))
            {
                foreach (Spell TargetedAction in GetSkillActions(Combatant, OtherCombatant))
                {
                    if (!ListUntargetedPath.Contains(TargetedAction.RelativePath))
                    {
                        AddOptions(ListFreeAction, Combatant, TargetedAction, OtherCombatant);
                    }
                }
            }

            return ListFreeAction;
        }

        // The actions its skills let the combatant use because of the other one. Null for those it can use whoever fights.
        private List<Spell> GetSkillActions(PlayerCharacter Combatant, PlayerCharacter OtherCombatant)
        {
            List<Spell> ListSkillAction = LifeSimCharacterParams.GlobalParams.InitiativeContext.ListFreeAction;
            ListSkillAction.Clear();
            TraitMoment.Play(Fight, Combatant, OtherCombatant, LifeSimRequirement.RollsInitiativeRequirementName);
            List<Spell> ListOfferedAction = new List<Spell>(ListSkillAction);
            // A reaction spell for that moment is cast at another combatant, as two allies that charge together.
            if (OtherCombatant != null)
            {
                foreach (Spell ReactionSpell in Combatant.GetReactionSpells())
                {
                    if (new CastableSpell(Combatant, ReactionSpell).HasSkillsForMoment(LifeSimRequirement.RollsInitiativeRequirementName))
                    {
                        ListOfferedAction.Add(ReactionSpell);
                    }
                }
            }

            return ListOfferedAction;
        }

        private List<PlayerCharacter> GetOthersNearestFirst(PlayerCharacter Combatant)
        {
            List<PlayerCharacter> ListOtherCombatant = new List<PlayerCharacter>();
            foreach (PlayerCharacter OtherCombatant in Fight.Bodies)
            {
                if (OtherCombatant == Combatant || OtherCombatant.CurrentHP <= 0)
                {
                    continue;
                }

                int NearerCount = 0;
                while (NearerCount < ListOtherCombatant.Count
                    && CombatFrame.Distance(Combatant, ListOtherCombatant[NearerCount]) <= CombatFrame.Distance(Combatant, OtherCombatant))
                {
                    NearerCount++;
                }

                ListOtherCombatant.Insert(NearerCount, OtherCombatant);
            }

            return ListOtherCombatant;
        }

        private void AddOptions(List<CastableSpell> ListFreeAction, PlayerCharacter Combatant, Spell SkillAction, PlayerCharacter Target)
        {
            CastableSpell FreeAction = new CastableSpell(Combatant, SkillAction);
            if (ListUsedActionPath.Contains(SkillAction.RelativePath) || !FreeAction.CanCast() || (Target != null && !FreeAction.CanTarget(Fight, Target, 0)))
            {
                return;
            }

            List<CastableSpell> ListOptionAction = new List<CastableSpell>();
            foreach (string Option in FreeAction.GetCastChoices())
            {
                ListOptionAction.Add(FreeAction.CreateWithChoice(Option));
            }

            if (ListOptionAction.Count == 0)
            {
                ListOptionAction.Add(FreeAction);
            }

            foreach (CastableSpell OptionAction in ListOptionAction)
            {
                OptionAction.InitiativeTarget = Target;
                ListFreeAction.Add(OptionAction);
            }
        }

        public void Use(CastableSpell FreeAction)
        {
            ListUsedActionPath.Add(FreeAction.CastSpell.RelativePath);
            FreeAction.UsedOnInitiative = true;
            FreeAction.Cast(Fight, FreeAction.InitiativeTarget, 0, RandomHelper.Next(20) + 1);
        }

        // The next combatant chooses: it used nothing yet.
        public void Reset()
        {
            ListUsedActionPath.Clear();
        }
    }
}
