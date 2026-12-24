using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid in the turn of the character when it was hidden from the opponent, or undetected by it, as that turn started.
    public sealed class StartedTurnUnobservedRequirement : LifeSimRequirement
    {
        public StartedTurnUnobservedRequirement()
            : this(null)
        {
        }

        public StartedTurnUnobservedRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Started Turn Unobserved", Params)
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
            return Params.BattleContext.Fight.Awareness.StartedTurnUnobservedBy(Params.BattleContext.Self, Params.BattleContext.Opponent);
        }

        public override BaseSkillRequirement Copy()
        {
            StartedTurnUnobservedRequirement NewRequirement = new StartedTurnUnobservedRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
