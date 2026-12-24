using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //The spell user chooses an area. The effects run once and read the chosen area from the spell.
    public sealed class SorcererStreetAreaTargetType : ManualSkillActivationSorcererStreet
    {
        public static string Name = "Sorcerer Street Area";

        public SorcererStreetAreaTargetType()
            : this(null)
        {
        }

        public SorcererStreetAreaTargetType(SorcererStreetBattleParams Params)
            : base(Name, true, Params)
        {
        }

        public override ManualSkillTarget Copy()
        {
            return new SorcererStreetAreaTargetType(Params);
        }

        public override void CopyMembers(ManualSkillTarget Copy)
        {
        }

        public override bool CanActivateOnTarget(ManualSkill Spell)
        {
            SpellActivationContext SpellUserContext = new SpellActivationContext(Params.GlobalSpellContext);
            SpellUserContext.Target = SpellUserContext.SpellUser;
            return MapSpellCast.MeetsSpellRequirements(Params.Map, Spell, SpellUserContext);
        }

        public override void ActivateSkillFromMenu(ManualSkill Spell)
        {
            Params.Map.ListActionMenuChoice.AddToPanelListAndSelect(new AreaChoice(Params.Map, Params.GlobalSpellContext, Spell));
        }

        public override bool PreviewForAI(ManualSkill Spell)
        {
            AIEffectPreview Preview = Params.AIEffectPreview;
            Preview.ListTargetSpellContext = new List<SpellActivationContext>();
            foreach (Area TargetArea in Params.Map.ListArea)
            {
                SpellActivationContext AreaSpellContext = new SpellActivationContext(Params.GlobalSpellContext);
                AreaSpellContext.TargetArea = TargetArea;
                Preview.ListTargetSpellContext.Add(AreaSpellContext);
            }

            Preview.TargetScoring = new AIBestTargetScoring();
            return true;
        }

        private sealed class AreaChoice : ActionPanelSpellAreaChoice
        {
            private readonly ManualSkill Spell;

            public AreaChoice(SorcererStreetMap Map, SpellActivationContext SpellContext, ManualSkill Spell)
                : base(Map, SpellContext, new List<Area>(Map.ListArea))
            {
                this.Spell = Spell;
            }

            protected override void Choose(int ChoiceIndex)
            {
                RestoreBoardView();
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelNoTargetSpellConfirm(Map, CreateAreaSpellContext(ChoiceIndex), Spell));
            }
        }
    }
}
