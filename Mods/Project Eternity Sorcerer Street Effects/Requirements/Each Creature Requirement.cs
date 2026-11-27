using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //Activated by For Each Creature once for every creature it places in the context.
    public sealed class SorcererStreetEachCreatureRequirement : SorcererStreetRequirement
    {
        public SorcererStreetEachCreatureRequirement()
            : this(null)
        {
        }

        public SorcererStreetEachCreatureRequirement(SorcererStreetBattleParams Params)
            : base(ForEachCreatureEffect.EachCreatureRequirementName, Params)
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
            return new SorcererStreetEachCreatureRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
