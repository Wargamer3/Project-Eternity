using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the roll made against the character has no fortune effect yet.
    public sealed class DefensiveRollWithoutFortuneRequirement : LifeSimRequirement
    {
        public DefensiveRollWithoutFortuneRequirement()
            : this(null)
        {
        }

        public DefensiveRollWithoutFortuneRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Defensive Roll Without Fortune", Params)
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
            return !Params.DefensiveRollContext.UsesFortune;
        }

        public override BaseSkillRequirement Copy()
        {
            DefensiveRollWithoutFortuneRequirement NewRequirement = new DefensiveRollWithoutFortuneRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
