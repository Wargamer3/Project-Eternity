using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetBoostingOwnerRequirement : SorcererStreetRequirement
    {
        public SorcererStreetBoostingOwnerRequirement()
            : this(null)
        {
        }

        public SorcererStreetBoostingOwnerRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street Boosting Owner", Params)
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
            SorcererStreetBattleContext Context = Params.GlobalContext;
            return Context.BoostTerritory != null && Context.BoostTerritory.PlayerOwner == Context.SelfCreature.Owner;
        }

        public override BaseSkillRequirement Copy()
        {
            return new SorcererStreetBoostingOwnerRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
