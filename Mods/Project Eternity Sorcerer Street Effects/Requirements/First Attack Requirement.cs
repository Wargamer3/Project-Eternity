using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>True on the attacker's first hit of its turn, false on the second hit of Attack Twice.</summary>
    public sealed class SorcererStreetFirstAttackRequirement : SorcererStreetRequirement
    {
        public SorcererStreetFirstAttackRequirement()
            : this(null)
        {
        }

        public SorcererStreetFirstAttackRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street First Attack", Params)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        public override bool CanActivatePassive()
        {
            return Params.GlobalContext.AttackerStrikeNumber == 1;
        }

        public override BaseSkillRequirement Copy()
        {
            return new SorcererStreetFirstAttackRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
