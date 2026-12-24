using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the attack roll made the Strike a critical hit by itself, and not a rule that turns a hit into one, as a keen blade.
    public sealed class StrikeCriticalRolledRequirement : LifeSimRequirement
    {
        public StrikeCriticalRolledRequirement()
            : this(null)
        {
        }

        public StrikeCriticalRolledRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Critical Rolled", Params)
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
            return Params.BattleContext.Roll.IsCriticalByRoll;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeCriticalRolledRequirement NewRequirement = new StrikeCriticalRolledRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
