using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The creature has no territory ability.
    /// </summary>
    public sealed class NoTerritoryAbilityRequirement : SorcererStreetRequirement
    {
        public NoTerritoryAbilityRequirement()
            : this(null)
        {
        }

        public NoTerritoryAbilityRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street No Territory Ability", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        public override bool CanActivatePassive()
        {
            return Params.GlobalContext.SelfCreature.Creature.TerritoryAbility == null;
        }

        public override BaseSkillRequirement Copy()
        {
            return new NoTerritoryAbilityRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
