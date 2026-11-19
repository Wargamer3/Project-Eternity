using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetNoTargetTargetType : SorcererStreetTarget
    {
        public static string Name = "Sorcerer Street No Target";

        public SorcererStreetNoTargetTargetType()
            : this(null)
        {

        }

        public SorcererStreetNoTargetTargetType(SorcererStreetBattleParams Context)
            : base(Name, true, true, Context)
        {
        }

        public override bool CanActivateOnTarget(ManualSkill Spell)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            return Params.Map.MeetsSpellRequirements(Spell, new SpellActivationContext(SpellContext, SpellContext.SpellUser, null, SpellContext.Location));
        }

        public override List<SpellActivationContext> GetSpellTargets(ManualSkill Spell, out bool RandomPlayer)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            RandomPlayer = false;
            return new List<SpellActivationContext> { SpellContext };
        }

        public override void ActivateSkillFromMenu(ManualSkill ActiveSkill)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            Params.Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelNoTargetSpellConfirm(Params.Map, SpellContext, ActiveSkill));
        }

        public override ManualSkillTarget Copy()
        {
            return new SorcererStreetNoTargetTargetType(Params);
        }

        public override void CopyMembers(ManualSkillTarget Copy)
        {
        }
    }
}
