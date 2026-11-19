using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetItemDefeatDamageRequirement : SorcererStreetRequirement
    {
        public SorcererStreetItemDefeatDamageRequirement()
            : this(null)
        {
        }

        public SorcererStreetItemDefeatDamageRequirement(SorcererStreetBattleParams Params)
            : base(SorcererStreetBattleContext.ItemDefeatDamageRequirement, Params)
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
            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            return new SorcererStreetItemDefeatDamageRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
