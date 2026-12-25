using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character reaches farther with a base weapon it holds in some hands, as a staff that lengthens in both.
    public sealed class PassiveWeaponReachEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Weapon Reach";

        private string _BaseWeaponPath = "";
        private int _Hands = 2;
        private int _ReachFeet = 5;

        public PassiveWeaponReachEffect()
            : base(Name, false)
        {
        }

        public PassiveWeaponReachEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _BaseWeaponPath = BR.ReadString();
            _Hands = BR.ReadInt32();
            _ReachFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_BaseWeaponPath);
            BW.Write(_Hands);
            BW.Write(_ReachFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.ListWeaponReach.Add(new WeaponReach(_BaseWeaponPath, _Hands, _ReachFeet));
            return "Longer reach";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveWeaponReachEffect NewEffect = new PassiveWeaponReachEffect(Params);
            NewEffect._BaseWeaponPath = _BaseWeaponPath;
            NewEffect._Hands = _Hands;
            NewEffect._ReachFeet = _ReachFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveWeaponReachEffect CopyEffect = (PassiveWeaponReachEffect)Copy;
            _BaseWeaponPath = CopyEffect._BaseWeaponPath;
            _Hands = CopyEffect._Hands;
            _ReachFeet = CopyEffect._ReachFeet;
        }

        #region Properties

        [Category("Weapon")]
        [Description("Path of the base weapon under Life Sim/Weapons, without the extension.")]
        [DefaultValue("")]
        public string BaseWeaponPath
        {
            get
            {
                return _BaseWeaponPath;
            }

            set
            {
                _BaseWeaponPath = value;
            }
        }

        [Category("Weapon")]
        [Description("How many hands must hold it.")]
        [DefaultValue(2)]
        public int Hands
        {
            get
            {
                return _Hands;
            }

            set
            {
                _Hands = value;
            }
        }

        [Category("Weapon")]
        [Description("How much farther it reaches, in feet.")]
        [DefaultValue(5)]
        public int ReachFeet
        {
            get
            {
                return _ReachFeet;
            }

            set
            {
                _ReachFeet = value;
            }
        }

        #endregion
    }
}
