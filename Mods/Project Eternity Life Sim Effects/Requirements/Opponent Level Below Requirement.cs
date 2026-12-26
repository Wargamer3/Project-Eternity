using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the level of the opponent is lower than the character's.
    public sealed class OpponentLevelBelowRequirement : LifeSimRequirement
    {
        public OpponentLevelBelowRequirement()
            : this(null)
        {
        }

        public OpponentLevelBelowRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Level Below", Params)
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

            return Params.BattleContext.Opponent.Level < Params.BattleContext.Self.Level;
        }

        public override BaseSkillRequirement Copy()
        {
            return new OpponentLevelBelowRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
