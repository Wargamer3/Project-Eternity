using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetDifferentOwnersRequirement : SorcererStreetRequirement
    {
        public SorcererStreetDifferentOwnersRequirement()
            : this(null)
        {
        }

        public SorcererStreetDifferentOwnersRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street Different Owners", Params)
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
            BattleCreatureInfo SelfCreature = Params.GlobalContext.SelfCreature;
            BattleCreatureInfo OpponentCreature = Params.GlobalContext.OpponentCreature;

            return SelfCreature.Owner != OpponentCreature.Owner;
        }

        public override BaseSkillRequirement Copy()
        {
            return new SorcererStreetDifferentOwnersRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
