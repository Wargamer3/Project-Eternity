using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character can end its moves in the space of an ally. Only two creatures share a space. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveSharesSpaceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Shares Space";

        private CharacterAncestry.CharacterSizes _LargestOwnSize = CharacterAncestry.CharacterSizes.Small;
        private CharacterAncestry.CharacterSizes _LargestAllySize = CharacterAncestry.CharacterSizes.Small;

        public PassiveSharesSpaceEffect()
            : base(Name, false)
        {
        }

        public PassiveSharesSpaceEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _LargestOwnSize = (CharacterAncestry.CharacterSizes)BR.ReadByte();
            _LargestAllySize = (CharacterAncestry.CharacterSizes)BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_LargestOwnSize);
            BW.Write((byte)_LargestAllySize);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.SpaceSharing.AllowAllies(_LargestOwnSize, _LargestAllySize);
            return "Shares the space of its allies";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveSharesSpaceEffect NewEffect = new PassiveSharesSpaceEffect(Params);
            NewEffect._LargestOwnSize = _LargestOwnSize;
            NewEffect._LargestAllySize = _LargestAllySize;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveSharesSpaceEffect CopyEffect = (PassiveSharesSpaceEffect)Copy;
            _LargestOwnSize = CopyEffect._LargestOwnSize;
            _LargestAllySize = CopyEffect._LargestAllySize;
        }

        #region Properties

        [Category("Space")]
        [Description("The largest size the character can have for it.")]
        [DefaultValue(CharacterAncestry.CharacterSizes.Small)]
        public CharacterAncestry.CharacterSizes LargestOwnSize
        {
            get
            {
                return _LargestOwnSize;
            }

            set
            {
                _LargestOwnSize = value;
            }
        }

        [Category("Space")]
        [Description("The largest ally.")]
        [DefaultValue(CharacterAncestry.CharacterSizes.Small)]
        public CharacterAncestry.CharacterSizes LargestAllySize
        {
            get
            {
                return _LargestAllySize;
            }

            set
            {
                _LargestAllySize = value;
            }
        }

        #endregion
    }
}
