using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetAllCreaturesAreaTargetType : SorcererStreetCreatureSpellTarget
    {
        public static string Name = "Sorcerer Street All Creatures Area";

        public SorcererStreetAllCreaturesAreaTargetType()
            : this(null)
        {

        }

        public SorcererStreetAllCreaturesAreaTargetType(SorcererStreetBattleParams Context)
            : base(Name, false, Context)
        {
        }

        protected override List<TerrainSorcererStreet> GetSpellTerritories()
        {
            return Params.Map.GetOccupiedTerritoriesInPlayerArea(Params.GlobalSpellContext.SpellUser);
        }

        public override void ActivateSkillFromMenu(ManualSkill ActiveSkill)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            Params.Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelAllCreatureInAreaSpellConfirm(Params.Map, SpellContext, ActiveSkill, Params.Map.ListPlayer.IndexOf(SpellContext.SpellUser)));
        }

        public override ManualSkillTarget Copy()
        {
            return new SorcererStreetAllCreaturesAreaTargetType(Params);
        }

        public override void CopyMembers(ManualSkillTarget Copy)
        {
        }
    }
}
