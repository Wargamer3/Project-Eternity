using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetNoTargetTargetType : ManualSkillActivationSorcererStreet
    {
        public static string Name = "Sorcerer Street No Target";

        public SorcererStreetNoTargetTargetType()
            : this(null)
        {
        }

        public SorcererStreetNoTargetTargetType(SorcererStreetBattleParams Params)
            : base(Name, true, Params)
        {
        }

        public override ManualSkillTarget Copy()
        {
            return new SorcererStreetNoTargetTargetType(Params);
        }

        public override void CopyMembers(ManualSkillTarget Copy)
        {
        }

        public override bool CanActivateOnTarget(ManualSkill Spell)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            SpellActivationContext SpellUserContext = new SpellActivationContext(SpellContext);
            SpellUserContext.Target = SpellContext.SpellUser;

            return MapSpellCast.MeetsSpellRequirements(Params.Map, Spell, SpellUserContext);
        }

        public override void ActivateSkillFromMenu(ManualSkill Spell)
        {
            Params.Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelNoTargetSpellConfirm(Params.Map, Params.GlobalSpellContext, Spell));
        }

        public override bool PreviewForAI(ManualSkill Spell)
        {
            AIEffectPreview Preview = Params.AIEffectPreview;
            Preview.ListTargetSpellContext = new List<SpellActivationContext>();
            Preview.ListTargetSpellContext.Add(Params.GlobalSpellContext);
            Preview.TargetScoring = new AIBestTargetScoring();
            return true;
        }
    }
}
