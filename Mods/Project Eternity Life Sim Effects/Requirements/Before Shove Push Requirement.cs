using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment the Shove of the character succeeded, before its target is pushed.
    public sealed class BeforeShovePushRequirement : LifeSimRequirement
    {
        public BeforeShovePushRequirement()
            : this(null)
        {
        }

        public BeforeShovePushRequirement(LifeSimCharacterParams Params)
            : base(BeforeShovePushRequirementName, Params)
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
            BeforeShovePushRequirement NewRequirement = new BeforeShovePushRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
