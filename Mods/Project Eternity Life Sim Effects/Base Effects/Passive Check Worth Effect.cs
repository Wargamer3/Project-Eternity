using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Tells the AI what the result of the checks that have a trait (Passive Check Trait) is worth to the character besides what the action does, as the panache it gains
    // from it. It changes nothing for a player. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveCheckWorthEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Check Worth";

        private string _TraitPath = "";
        private string _ConditionName = "";
        private string _Degrees = "Success|CriticalSuccess";
        private int _Damage = 7;

        public PassiveCheckWorthEffect()
            : base(Name, false)
        {
        }

        public PassiveCheckWorthEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _TraitPath = BR.ReadString();
            _ConditionName = BR.ReadString();
            _Degrees = BR.ReadString();
            _Damage = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_TraitPath);
            BW.Write(_ConditionName);
            BW.Write(_Degrees);
            BW.Write(_Damage);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.ListCheckWorth.Add(new CheckWorth(_TraitPath, _ConditionName, _Degrees, _Damage));
            return "Worth " + _Damage;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveCheckWorthEffect NewEffect = new PassiveCheckWorthEffect(Params);
            NewEffect._TraitPath = _TraitPath;
            NewEffect._ConditionName = _ConditionName;
            NewEffect._Degrees = _Degrees;
            NewEffect._Damage = _Damage;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveCheckWorthEffect CopyEffect = (PassiveCheckWorthEffect)Copy;
            _TraitPath = CopyEffect._TraitPath;
            _ConditionName = CopyEffect._ConditionName;
            _Degrees = CopyEffect._Degrees;
            _Damage = CopyEffect._Damage;
        }

        #region Properties

        [Category("Check")]
        [Description("The path of the trait under Life Sim/Traits.")]
        [DefaultValue("")]
        public string TraitPath
        {
            get
            {
                return _TraitPath;
            }

            set
            {
                _TraitPath = value;
            }
        }

        [Category("Check")]
        [Description("The condition the result gives: the check is worth nothing more to a character that has it already.")]
        [DefaultValue("")]
        public string ConditionName
        {
            get
            {
                return _ConditionName;
            }

            set
            {
                _ConditionName = value;
            }
        }

        [Category("Check")]
        [Description("The degrees that give it, separated by |: CriticalFailure, Failure, Success or CriticalSuccess.")]
        [DefaultValue("Success|CriticalSuccess")]
        public string Degrees
        {
            get
            {
                return _Degrees;
            }

            set
            {
                _Degrees = value;
            }
        }

        [Category("Check")]
        [Description("What it is worth, in average damage.")]
        [DefaultValue(7)]
        public int Damage
        {
            get
            {
                return _Damage;
            }

            set
            {
                _Damage = value;
            }
        }

        #endregion
    }
}
