using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Met when the creature neutralized damage from the attack its opponent just made.</summary>
    public sealed class SorcererStreetDamageNeutralizedRequirement : SorcererStreetRequirement
    {
        public const string RequirementName = "Sorcerer Street Damage Neutralized";

        public SorcererStreetDamageNeutralizedRequirement()
            : this(null)
        {
        }

        public SorcererStreetDamageNeutralizedRequirement(SorcererStreetBattleParams Params)
            : base(RequirementName, Params)
        {
        }

        public override bool CanActivatePassive()
        {
            return Params.GlobalContext.OpponentCreature.DamageNeutralizedByOpponent > 0;
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        public override BaseSkillRequirement Copy()
        {
            return new SorcererStreetDamageNeutralizedRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
