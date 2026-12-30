using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character reaches farther with every melee weapon it holds, whatever its hands and its traits, and with one of its unarmed attacks. The longest of what lengthens
    // a weapon counts.
    public sealed class PassiveAnyWeaponReachEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Any Weapon Reach";

        private int _BonusFeet = 5;
        private string _AttackName = "Fist";

        public PassiveAnyWeaponReachEffect()
            : base(Name, false)
        {
        }

        public PassiveAnyWeaponReachEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _BonusFeet = BR.ReadInt32();
            _AttackName = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_BonusFeet);
            BW.Write(_AttackName);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.ListWeaponReach.Add(new WeaponReach(_AttackName, _BonusFeet));
            return "Weapon reach +" + _BonusFeet;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveAnyWeaponReachEffect NewEffect = new PassiveAnyWeaponReachEffect(Params);
            NewEffect._BonusFeet = _BonusFeet;
            NewEffect._AttackName = _AttackName;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveAnyWeaponReachEffect CopyEffect = (PassiveAnyWeaponReachEffect)Copy;
            _BonusFeet = CopyEffect._BonusFeet;
            _AttackName = CopyEffect._AttackName;
        }

        #region Properties

        [Category("Reach")]
        [Description("How much farther, in feet.")]
        [DefaultValue(5)]
        public int BonusFeet
        {
            get
            {
                return _BonusFeet;
            }

            set
            {
                _BonusFeet = value;
            }
        }

        [Category("Reach")]
        [Description("The name of the unarmed attack that reaches farther too, as Fist. Empty for none.")]
        [DefaultValue("Fist")]
        public string AttackName
        {
            get
            {
                return _AttackName;
            }

            set
            {
                _AttackName = value;
            }
        }

        #endregion
    }
}
