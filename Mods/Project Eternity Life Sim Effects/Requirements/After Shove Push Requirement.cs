using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment the push of the Shove of the character is made.
    public sealed class AfterShovePushRequirement : LifeSimRequirement
    {
        public AfterShovePushRequirement()
            : this(null)
        {
        }

        public AfterShovePushRequirement(LifeSimCharacterParams Params)
            : base(AfterShovePushRequirementName, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        public override BaseSkillRequirement Copy()
        {
            AfterShovePushRequirement NewRequirement = new AfterShovePushRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
