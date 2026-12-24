using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent is not too large for the character, as one it can lift.
    public sealed class OpponentRelativeSizeRequirement : LifeSimRequirement
    {
        private int _LargestDifference = 0;

        public OpponentRelativeSizeRequirement()
            : this(null)
        {
        }

        public OpponentRelativeSizeRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Relative Size", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _LargestDifference = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_LargestDifference);
        }

        public override bool CanActivatePassive()
        {
            PlayerCharacter Opponent = Params.BattleContext.Opponent;
            if (Opponent == null)
            {
                return false;
            }

            return Convert.ToInt32(Opponent.CreatureSize.GetSize()) - Convert.ToInt32(Params.BattleContext.Self.CreatureSize.GetSize()) <= _LargestDifference;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentRelativeSizeRequirement NewRequirement = new OpponentRelativeSizeRequirement(Params);
            NewRequirement._LargestDifference = _LargestDifference;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentRelativeSizeRequirement CopyRequirement = (OpponentRelativeSizeRequirement)Copy;
            _LargestDifference = CopyRequirement._LargestDifference;
        }

        #region Properties

        [Category("Opponent")]
        [Description("How many sizes larger than the character the opponent can be. 0 for its own size at most, and a negative number for smaller ones only.")]
        [DefaultValue(0)]
        public int LargestDifference
        {
            get
            {
                return _LargestDifference;
            }
            set
            {
                _LargestDifference = value;
            }
        }

        #endregion
    }
}
