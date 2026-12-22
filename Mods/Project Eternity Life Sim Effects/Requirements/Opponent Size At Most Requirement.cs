using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent is of this size or smaller, as the creature a hedge prison can close around. At the Spell Target Check moment, with Spell Cast Rank,
    // a size that grows with the rank.
    public sealed class OpponentSizeAtMostRequirement : LifeSimRequirement
    {
        private CharacterAncestry.CharacterSizes _LargestSize = CharacterAncestry.CharacterSizes.Medium;

        public OpponentSizeAtMostRequirement()
            : this(null)
        {
        }

        public OpponentSizeAtMostRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Size At Most", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _LargestSize = (CharacterAncestry.CharacterSizes)BR.ReadByte();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_LargestSize);
        }

        public override bool CanActivatePassive()
        {
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            return Params.BattleContext.Opponent.CreatureSize.GetSize() <= _LargestSize;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentSizeAtMostRequirement NewRequirement = new OpponentSizeAtMostRequirement(Params);

            NewRequirement._LargestSize = _LargestSize;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentSizeAtMostRequirement CopyRequirement = (OpponentSizeAtMostRequirement)Copy;

            _LargestSize = CopyRequirement._LargestSize;
        }

        #region Properties

        [Category("Opponent")]
        [Description("The largest size the opponent can be: Tiny, Small, Medium, Large, Huge or Gargantuan.")]
        [DefaultValue(CharacterAncestry.CharacterSizes.Medium)]
        public CharacterAncestry.CharacterSizes LargestSize
        {
            get
            {
                return _LargestSize;
            }
            set
            {
                _LargestSize = value;
            }
        }

        #endregion
    }
}
