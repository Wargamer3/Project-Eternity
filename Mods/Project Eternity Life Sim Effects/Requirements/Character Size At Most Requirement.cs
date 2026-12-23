using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character is at most of the size without its spells, as one that has yet to grow Large.
    public sealed class CharacterSizeAtMostRequirement : LifeSimRequirement
    {
        private CharacterAncestry.CharacterSizes _LargestSize = CharacterAncestry.CharacterSizes.Medium;

        public CharacterSizeAtMostRequirement()
            : this(null)
        {
        }

        public CharacterSizeAtMostRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Size At Most", Params)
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
            return Params.BattleContext.Self.CreatureSize.GetOwnSize() <= _LargestSize;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterSizeAtMostRequirement NewRequirement = new CharacterSizeAtMostRequirement(Params);
            NewRequirement._LargestSize = _LargestSize;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterSizeAtMostRequirement CopyRequirement = (CharacterSizeAtMostRequirement)Copy;
            _LargestSize = CopyRequirement._LargestSize;
        }

        #region Properties

        [Category("Size")]
        [Description("The largest size the character can have, without the spells that affect it.")]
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
