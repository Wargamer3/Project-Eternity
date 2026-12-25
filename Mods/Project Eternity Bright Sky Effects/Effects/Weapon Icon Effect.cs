using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The icon of the power over the weapon in the menu. Goes with the Description requirement.
    /// </summary>
    public sealed class WeaponIconEffect : DarkCloud2Effect
    {
        public const string Name = "Bright Sky Weapon Icon";
        private const int DefaultIconIndex = 0;

        private int _IconIndex;

        public WeaponIconEffect()
            : this(null)
        {
        }

        public WeaponIconEffect(DarkCloud2EffectParams Params)
            : base(Name, Params)
        {
            _IconIndex = DefaultIconIndex;
        }

        protected override void Load(BinaryReader BR)
        {
            _IconIndex = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_IconIndex);
        }

        protected override string DoExecuteEffect()
        {
            Params.GlobalContext.DescribedEffect.IconIndex = _IconIndex;
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            WeaponIconEffect NewEffect = new WeaponIconEffect(Params);
            NewEffect._IconIndex = _IconIndex;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            WeaponIconEffect CopiedEffect = (WeaponIconEffect)Copy;
            _IconIndex = CopiedEffect._IconIndex;
        }

        #region Properties

        [Category("Icon"),
        Description("Place of the icon in the menu's status picture, from 0 to 11."),
        DefaultValue(DefaultIconIndex)]
        public int IconIndex
        {
            get
            {
                return _IconIndex;
            }
            set
            {
                _IconIndex = value;
            }
        }

        #endregion
    }
}
