using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The weapon gives the creature that holds it a capability, as an action of one of its runes.
    public sealed class WeaponCapabilityEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Weapon Capability";

        private string _CapabilityPath = "";

        public WeaponCapabilityEffect()
            : base(Name, false)
        {
        }

        public WeaponCapabilityEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _CapabilityPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_CapabilityPath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.WeaponPropertiesContext.Weapon.AddCapability(new CharacterCapability(_CapabilityPath, null));

            return "Gives " + _CapabilityPath;
        }

        protected override BaseEffect DoCopy()
        {
            WeaponCapabilityEffect NewEffect = new WeaponCapabilityEffect(Params);

            NewEffect._CapabilityPath = _CapabilityPath;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            WeaponCapabilityEffect CopyEffect = (WeaponCapabilityEffect)Copy;

            _CapabilityPath = CopyEffect._CapabilityPath;
        }

        #region Properties

        [Category("Capability")]
        [Description("Path of the capability, relative to the Capabilities folder and without its extension.")]
        [DefaultValue("")]
        public string CapabilityPath
        {
            get
            {
                return _CapabilityPath;
            }
            set
            {
                _CapabilityPath = value;
            }
        }

        #endregion
    }
}
