using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class StrikeCriticalRequirement : LifeSimRequirement
    {
        public StrikeCriticalRequirement()
            : this(null)
        {
        }

        public StrikeCriticalRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Critical", Params)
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
            return Params.BattleContext.Roll.Critical;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeCriticalRequirement NewRequirement = new StrikeCriticalRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
