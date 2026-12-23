using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The opponent is above its user: it stands or flies higher, or it is a larger creature.
    public sealed class OpponentAboveRequirement : LifeSimRequirement
    {
        public OpponentAboveRequirement()
            : this(null)
        {
        }

        public OpponentAboveRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Above", Params)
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
            PlayerCharacter Self = Params.BattleContext.Self;
            if (Opponent == null)
            {
                return false;
            }

            if (Opponent.CreatureSize.GetSize() > Self.CreatureSize.GetSize())
            {
                return true;
            }

            return CombatFrame.PositionSeenBy(Self, Opponent).Z > Self.Position.Z + PracticeMath.ToUnits(1f);
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentAboveRequirement NewRequirement = new OpponentAboveRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }

        #region Properties


        #endregion
    }
}
