using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetSelfCreatureTargetType : SorcererStreetCreatureSpellTarget
    {
        public static string Name = "Sorcerer Street Self Creature";

        public SorcererStreetSelfCreatureTargetType()
            : this(null)
        {

        }

        public SorcererStreetSelfCreatureTargetType(SorcererStreetBattleParams Context)
            : base(Name, true, Context)
        {
        }

        public override bool CanActivateOnTarget(ManualSkill Spell)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            TerritoryAbilityCast TerritoryAbility = SpellContext.TerritoryAbility;
            if (SpellContext.Terrain == null)
            {
                return Params.CanActivateSpellOnTarget(Spell, this, new SpellActivationContext(SpellContext, TerritoryAbility.Terrain));
            }

            return SpellContext.Terrain == TerritoryAbility.Terrain && SpellContext.Terrain.PlayerOwner == SpellContext.SpellUser && base.CanActivateOnTarget(Spell);
        }

        public override void ActivateSkillFromMenu(ManualSkill ActiveSkill)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            Params.Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelCreatureSpellConfirm(Params.Map, SpellContext, ActiveSkill, SpellContext.TerritoryAbility.Terrain));
        }

        public override ManualSkillTarget Copy()
        {
            return new SorcererStreetSelfCreatureTargetType(Params);
        }

        public override void CopyMembers(ManualSkillTarget Copy)
        {
        }
    }
}
