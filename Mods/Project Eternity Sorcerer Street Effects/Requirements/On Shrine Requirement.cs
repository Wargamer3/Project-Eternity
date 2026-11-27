using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetOnShrineRequirement : SorcererStreetRequirement
    {
        public SorcererStreetOnShrineRequirement()
            : this(null)
        {
        }

        public SorcererStreetOnShrineRequirement(SorcererStreetBattleParams Params)
            : base(ShrineEvent.OnShrineRequirementName, Params)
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
            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            return new SorcererStreetOnShrineRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
