using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // On the degree of the save or the spell attack, a condition of the creature goes up by the increase, never above the maximum, as fear that deepens; a creature
    // without it gains it at the increase (SpellConditionIncrease). Added at the Spell Cast moment.
    public sealed class SpellConditionIncreaseEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Condition Increase";

        private string _ConditionName = "Frightened";
        private int _Increase = 1;
        private int _Maximum = 4;
        private string _When = "CriticalFailure";

        public SpellConditionIncreaseEffect()
            : base(Name, false)
        {
        }

        public SpellConditionIncreaseEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ConditionName = BR.ReadString();
            _Increase = BR.ReadInt32();
            _Maximum = BR.ReadInt32();
            _When = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ConditionName);
            BW.Write(_Increase);
            BW.Write(_Maximum);
            BW.Write(_When);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.ListConditionIncrease.Add(new SpellConditionIncrease(_When, _ConditionName, _Increase, _Maximum));

            return "Condition increase";
        }

        protected override BaseEffect DoCopy()
        {
            SpellConditionIncreaseEffect NewEffect = new SpellConditionIncreaseEffect(Params);

            NewEffect._ConditionName = _ConditionName;
            NewEffect._Increase = _Increase;
            NewEffect._Maximum = _Maximum;
            NewEffect._When = _When;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellConditionIncreaseEffect CopyEffect = (SpellConditionIncreaseEffect)Copy;

            _ConditionName = CopyEffect._ConditionName;
            _Increase = CopyEffect._Increase;
            _Maximum = CopyEffect._Maximum;
            _When = CopyEffect._When;
        }

        #region Properties

        [Category("Condition")]
        [Description("The condition raised, as Frightened.")]
        [DefaultValue("Frightened")]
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

        [Category("Condition")]
        [Description("How much its value goes up. Negative to lower it: it ends once its value would be 0.")]
        [DefaultValue(1)]
        public int Increase
        {
            get
            {
                return _Increase;
            }
            set
            {
                _Increase = value;
            }
        }

        [Category("Condition")]
        [Description("The value it can't go above.")]
        [DefaultValue(4)]
        public int Maximum
        {
            get
            {
                return _Maximum;
            }
            set
            {
                _Maximum = value;
            }
        }

        [Category("Condition")]
        [Description("The degrees, separated by |, as Failure|CriticalFailure.")]
        [DefaultValue("CriticalFailure")]
        public string When
        {
            get
            {
                return _When;
            }
            set
            {
                _When = value;
            }
        }

        #endregion
    }
}
