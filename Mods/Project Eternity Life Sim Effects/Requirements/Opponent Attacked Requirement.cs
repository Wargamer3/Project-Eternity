using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the character already attacked the opponent since its turn started, with a Strike, a spell or a maneuver such as a Trip. Strike First Attack On Target asks
    // the same of the Strike being made.
    public sealed class OpponentAttackedRequirement : LifeSimRequirement
    {
        public OpponentAttackedRequirement()
            : this(null)
        {
        }

        public OpponentAttackedRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Attacked", Params)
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
            return Params.BattleContext.Self.Combat.RoundStrikes.HasAttacked(Params.BattleContext.Opponent);
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentAttackedRequirement NewRequirement = new OpponentAttackedRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
