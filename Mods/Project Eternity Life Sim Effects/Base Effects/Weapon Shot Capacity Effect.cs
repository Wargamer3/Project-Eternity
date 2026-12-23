using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The weapon holds more than one shot, in barrels or in a magazine.
    public sealed class WeaponShotCapacityEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Weapon Shot Capacity";

        private WeaponLoad.ShotStorages _ShotStorage = WeaponLoad.ShotStorages.RotatingBarrels;
        private int _ShotCapacity = 2;
        private int _MagazineReloadActions = 3;
        private bool _FiresAllBarrels = false;

        public WeaponShotCapacityEffect()
            : base(Name, false)
        {
        }

        public WeaponShotCapacityEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ShotStorage = (WeaponLoad.ShotStorages)BR.ReadByte();
            _ShotCapacity = BR.ReadInt32();
            _MagazineReloadActions = BR.ReadInt32();
            _FiresAllBarrels = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_ShotStorage);
            BW.Write(_ShotCapacity);
            BW.Write(_MagazineReloadActions);
            BW.Write(_FiresAllBarrels);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            WeaponLoad Load = Params.WeaponPropertiesContext.Weapon.Load;
            Load.ShotStorage = _ShotStorage;
            Load.ShotCapacity = _ShotCapacity;
            Load.MagazineReloadActions = _MagazineReloadActions;
            Load.FiresAllBarrels = _FiresAllBarrels;

            return _ShotCapacity + " shots";
        }

        protected override BaseEffect DoCopy()
        {
            WeaponShotCapacityEffect NewEffect = new WeaponShotCapacityEffect(Params);

            NewEffect._ShotStorage = _ShotStorage;
            NewEffect._ShotCapacity = _ShotCapacity;
            NewEffect._MagazineReloadActions = _MagazineReloadActions;
            NewEffect._FiresAllBarrels = _FiresAllBarrels;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            WeaponShotCapacityEffect CopyEffect = (WeaponShotCapacityEffect)Copy;

            _ShotStorage = CopyEffect._ShotStorage;
            _ShotCapacity = CopyEffect._ShotCapacity;
            _MagazineReloadActions = CopyEffect._MagazineReloadActions;
            _FiresAllBarrels = CopyEffect._FiresAllBarrels;
        }

        #region Properties

        [Category("Weapon")]
        [Description("Where the shots are: in barrels that can each be fired at once, in barrels that must be turned into place, or in a magazine replaced once it is empty.")]
        [DefaultValue(WeaponLoad.ShotStorages.RotatingBarrels)]
        public WeaponLoad.ShotStorages ShotStorage
        {
            get
            {
                return _ShotStorage;
            }
            set
            {
                _ShotStorage = value;
            }
        }

        [Category("Weapon")]
        [Description("How many shots the weapon holds.")]
        [DefaultValue(2)]
        public int ShotCapacity
        {
            get
            {
                return _ShotCapacity;
            }
            set
            {
                _ShotCapacity = value;
            }
        }

        [Category("Weapon")]
        [Description("Actions it takes to replace an empty magazine. Barrels are loaded with the Reload of the weapon instead.")]
        [DefaultValue(3)]
        public int MagazineReloadActions
        {
            get
            {
                return _MagazineReloadActions;
            }
            set
            {
                _MagazineReloadActions = value;
            }
        }

        [Category("Weapon")]
        [Description("Lets one Strike fire all the barrels, when each of them is loaded.")]
        [DefaultValue(false)]
        public bool FiresAllBarrels
        {
            get
            {
                return _FiresAllBarrels;
            }
            set
            {
                _FiresAllBarrels = value;
            }
        }

        #endregion
    }
}
