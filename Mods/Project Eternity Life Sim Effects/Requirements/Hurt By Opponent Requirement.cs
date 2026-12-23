using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The opponent damaged the character since the opponent's last turn started, so since the end of the character's own last turn.
    public sealed class HurtByOpponentRequirement : LifeSimRequirement
    {
        public HurtByOpponentRequirement()
            : this(null)
        {
        }

        public HurtByOpponentRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Hurt By Opponent", Params)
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
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            return Params.BattleContext.Opponent.Combat.ListHurtThisTurn.Contains(Params.BattleContext.Self);
        }

        public override BaseSkillRequirement Copy()
        {
            HurtByOpponentRequirement NewRequirement = new HurtByOpponentRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
