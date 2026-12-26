using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The opponent is of some size or bigger.
    public sealed class OpponentSizeAtLeastRequirement : LifeSimRequirement
    {
        private CharacterAncestry.CharacterSizes _SmallestSize = CharacterAncestry.CharacterSizes.Large;

        public OpponentSizeAtLeastRequirement()
            : this(null)
        {
        }

        public OpponentSizeAtLeastRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Size At Least", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SmallestSize = (CharacterAncestry.CharacterSizes)BR.ReadByte();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_SmallestSize);
        }

        public override bool CanActivatePassive()
        {
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            return Params.BattleContext.Opponent.CreatureSize.GetSize() >= _SmallestSize;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentSizeAtLeastRequirement NewRequirement = new OpponentSizeAtLeastRequirement(Params);
            NewRequirement._SmallestSize = _SmallestSize;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentSizeAtLeastRequirement CopyRequirement = (OpponentSizeAtLeastRequirement)Copy;
            _SmallestSize = CopyRequirement._SmallestSize;
        }

        #region Properties

        [Category("Opponent")]
        [Description("The smallest size.")]
        [DefaultValue(CharacterAncestry.CharacterSizes.Large)]
        public CharacterAncestry.CharacterSizes SmallestSize
        {
            get
            {
                return _SmallestSize;
            }

            set
            {
                _SmallestSize = value;
            }
        }

        #endregion
    }
}
