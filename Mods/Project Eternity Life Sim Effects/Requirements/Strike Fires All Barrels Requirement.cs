using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the Strike fires every barrel of its weapon at once.
    public sealed class StrikeFiresAllBarrelsRequirement : LifeSimRequirement
    {
        public StrikeFiresAllBarrelsRequirement()
            : this(null)
        {
        }

        public StrikeFiresAllBarrelsRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Fires All Barrels", Params)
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
            return Params.BattleContext.Roll.FiresAllBarrels;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeFiresAllBarrelsRequirement NewRequirement = new StrikeFiresAllBarrelsRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
