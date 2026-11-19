using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetAllPlayerTargetType : SorcererStreetTarget
    {
        public static string Name = "Sorcerer Street All Player";

        public SorcererStreetAllPlayerTargetType()
            : this(null)
        {

        }

        public SorcererStreetAllPlayerTargetType(SorcererStreetBattleParams Context)
            : base(Name, true, false, Context)
        {
        }

        public override bool CanActivateOnTarget(ManualSkill Spell)
        {
            if (Params.GlobalSpellContext.Target != null)
            {
                return AllowsPlayerSpell(Spell) && Params.Map.MeetsSpellRequirements(Spell, Params.GlobalSpellContext) && CanActivateSpellEffects(Spell);
            }
            foreach (SpellActivationContext PlayerChoice in GetSpellTargets(Spell, out bool RandomPlayer))
            {
                if (Params.CanActivateSpellOnTarget(Spell, this, PlayerChoice))
                {
                    return true;
                }
            }
            return false;
        }

        public override List<SpellActivationContext> GetSpellTargets(ManualSkill Spell, out bool RandomPlayer)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            RandomPlayer = false;
            List<SpellActivationContext> ListChoice = new List<SpellActivationContext>();
            SorcererStreetMap Map = Params.Map;
            foreach (int PlayerIndex in Map.GetOccupiedPlayerIndexes())
            {
                ListChoice.Add(new SpellActivationContext(SpellContext, Map.ListPlayer[PlayerIndex], null, SpellContext.Location));
            }
            return ListChoice;
        }

        public override void ActivateSkillFromMenu(ManualSkill ActiveSkill)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            Params.Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelAllPlayersSpellConfirm(Params.Map, SpellContext, ActiveSkill, Params.Map.ListPlayer.IndexOf(SpellContext.SpellUser), true));
        }

        public override ManualSkillTarget Copy()
        {
            return new SorcererStreetAllPlayerTargetType(Params);
        }

        public override void CopyMembers(ManualSkillTarget Copy)
        {
        }
    }
}
