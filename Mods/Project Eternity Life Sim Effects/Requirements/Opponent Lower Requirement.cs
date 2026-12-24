using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The opponent is lower than the spell user was as it started the cast, before the moves that are part of the spell, as a target it falls on from above.
    public sealed class OpponentLowerRequirement : LifeSimRequirement
    {
        public OpponentLowerRequirement()
            : this(null)
        {
        }

        public OpponentLowerRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Lower", Params)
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
            if (Opponent == null)
            {
                return false;
            }

            return CombatFrame.PositionSeenBy(Params.BattleContext.Self, Opponent).Z < Params.SpellCastContext.StartHeight - PracticeMath.ToUnits(1f);
        }

        public override BaseSkillRequirement Copy()
        {
            return new OpponentLowerRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
