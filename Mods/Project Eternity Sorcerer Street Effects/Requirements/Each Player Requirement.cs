using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //Activated by For Each Player once for every player it places in the context.
    public sealed class SorcererStreetEachPlayerRequirement : SorcererStreetRequirement
    {
        public SorcererStreetEachPlayerRequirement()
            : this(null)
        {
        }

        public SorcererStreetEachPlayerRequirement(SorcererStreetBattleParams Params)
            : base(ForEachPlayerEffect.EachPlayerRequirementName, Params)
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
            return new SorcererStreetEachPlayerRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
