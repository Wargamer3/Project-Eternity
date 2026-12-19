using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetAllPlayerTargetType : ManualSkillActivationSorcererStreet
    {
        public static string Name = "Sorcerer Street All Player";

        public SorcererStreetAllPlayerTargetType()
            : this(null)
        {
        }

        public SorcererStreetAllPlayerTargetType(SorcererStreetBattleParams Params)
            : base(Name, true, Params)
        {
        }

        public override ManualSkillTarget Copy()
        {
            return new SorcererStreetAllPlayerTargetType(Params);
        }

        public override void CopyMembers(ManualSkillTarget Copy)
        {
        }

        public override bool CanActivateOnTarget(ManualSkill Spell)
        {
            SorcererStreetMap Map = Params.Map;
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            foreach (int TargetPlayerIndex in Map.GetOccupiedPlayerIndexes())
            {
                Player TargetPlayer = Map.ListPlayer[TargetPlayerIndex];
                SpellActivationContext TargetSpellContext = new SpellActivationContext(SpellContext);
                TargetSpellContext.Target = TargetPlayer;
                if (TargetPlayer.TeamIndex < 0 || !MapSpellCast.MeetsSpellRequirements(Map, Spell, TargetSpellContext))
                {
                    continue;
                }

                Params.GlobalSpellContext = TargetSpellContext;
                Params.GlobalContext.SetMapEffectTarget(Map, null, TargetPlayerIndex, null, null, TargetPlayerIndex);
                Params.GlobalContext.SpellContext = TargetSpellContext;
                Params.GlobalPlayerContext.SetPlayer(TargetPlayerIndex, TargetPlayer);

                bool EffectsCanActivate = true;
                foreach (BaseEffect ActiveEffect in Spell.ListEffect)
                {
                    if (!ActiveEffect.CanActivate())
                    {
                        EffectsCanActivate = false;
                        break;
                    }
                }

                if (EffectsCanActivate)
                {
                    return true;
                }
            }

            return false;
        }

        public override void ActivateSkillFromMenu(ManualSkill Spell)
        {
            SorcererStreetMap Map = Params.Map;
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelAllPlayersSpellConfirm(Map, SpellContext, Spell, Map.ListPlayer.IndexOf(SpellContext.SpellUser)));
        }

        public override bool PreviewForAI(ManualSkill Spell)
        {
            SorcererStreetMap Map = Params.Map;
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            AIEffectPreview Preview = Params.AIEffectPreview;
            Preview.ListTargetSpellContext = new List<SpellActivationContext>();
            foreach (int TargetPlayerIndex in Map.GetOccupiedPlayerIndexes())
            {
                SpellActivationContext TargetSpellContext = new SpellActivationContext(SpellContext);
                TargetSpellContext.Target = Map.ListPlayer[TargetPlayerIndex];
                Preview.ListTargetSpellContext.Add(TargetSpellContext);
            }

            Preview.TargetScoring = new AIAllTargetsScoring();
            return true;
        }
    }
}
