using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent is the master of the companion that acts, as the witch its familiar heals.
    public sealed class OpponentIsMasterRequirement : LifeSimRequirement
    {
        public OpponentIsMasterRequirement()
            : this(null)
        {
        }

        public OpponentIsMasterRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Is Master", Params)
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
            PlayerCharacter Opponent = Params.BattleContext.Opponent;
            return Opponent != null && Params.BattleContext.Self.Combat.Owner == Opponent;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentIsMasterRequirement NewRequirement = new OpponentIsMasterRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
