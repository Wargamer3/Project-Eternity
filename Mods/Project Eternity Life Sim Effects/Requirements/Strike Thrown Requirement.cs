using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the weapon of the Strike is thrown.
    public sealed class StrikeThrownRequirement : LifeSimRequirement
    {
        public StrikeThrownRequirement()
            : this(null)
        {
        }

        public StrikeThrownRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Thrown", Params)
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
            return Params.BattleContext.Roll.IsThrown;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeThrownRequirement NewRequirement = new StrikeThrownRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
