using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Raises the cap a stance puts on the Dexterity modifier added to Armor Class.
    public sealed class PassiveStanceDexterityCapEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Stance Dexterity Cap";

        private string _StancePath = "";
        private int _DexterityCap = 1;

        public PassiveStanceDexterityCapEffect()
            : base(Name, false)
        {
        }

        public PassiveStanceDexterityCapEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _StancePath = BR.ReadString();
            _DexterityCap = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_StancePath);
            BW.Write(_DexterityCap);
        }

        public override bool CanActivate()
        {
            return !string.IsNullOrEmpty(_StancePath);
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.RaiseStanceDexterityCap(_StancePath, _DexterityCap);

            return "Stance Dexterity cap " + _DexterityCap;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveStanceDexterityCapEffect NewEffect = new PassiveStanceDexterityCapEffect(Params);

            NewEffect._StancePath = _StancePath;
            NewEffect._DexterityCap = _DexterityCap;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveStanceDexterityCapEffect CopyEffect = (PassiveStanceDexterityCapEffect)Copy;

            _StancePath = CopyEffect._StancePath;
            _DexterityCap = CopyEffect._DexterityCap;
        }

        #region Properties

        [Category("Stance")]
        [Description("Capability path identifying the stance whose Dexterity cap increases.")]
        [DefaultValue("")]
        public string StancePath
        {
            get
            {
                return _StancePath;
            }
            set
            {
                _StancePath = value;
            }
        }

        [Category("Stance")]
        [Description("Minimum Dexterity cap granted while in this stance.")]
        [DefaultValue(1)]
        public int DexterityCap
        {
            get
            {
                return _DexterityCap;
            }
            set
            {
                _DexterityCap = value;
            }
        }

        #endregion
    }
}
