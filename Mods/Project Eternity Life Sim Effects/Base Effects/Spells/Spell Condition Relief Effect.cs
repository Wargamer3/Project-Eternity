using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell lessens the conditions the creatures it affects would gain, as fear for one full of confidence.
    public sealed class SpellConditionReliefEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Condition Relief";

        private string _ValueConditionNames = "Frightened";
        private string _RoundConditionNames = "";
        private int _Amount = 1;
        private int _MinimumValue = 0;
        private string _EndsSpellWhen = "";

        public SpellConditionReliefEffect()
            : base(Name, false)
        {
        }

        public SpellConditionReliefEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ValueConditionNames = BR.ReadString();
            _RoundConditionNames = BR.ReadString();
            _Amount = BR.ReadInt32();
            _MinimumValue = BR.ReadInt32();
            _EndsSpellWhen = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ValueConditionNames);
            BW.Write(_RoundConditionNames);
            BW.Write(_Amount);
            BW.Write(_MinimumValue);
            BW.Write(_EndsSpellWhen);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            SpellCastContext.LastingSpell.ListConditionRelief.Add(new ActiveSpellConditionRelief(_ValueConditionNames, _RoundConditionNames, _Amount, _MinimumValue, _EndsSpellWhen));
            return "Lessens " + _ValueConditionNames + "," + _RoundConditionNames;
        }

        protected override BaseEffect DoCopy()
        {
            SpellConditionReliefEffect NewEffect = new SpellConditionReliefEffect(Params);
            NewEffect._ValueConditionNames = _ValueConditionNames;
            NewEffect._RoundConditionNames = _RoundConditionNames;
            NewEffect._Amount = _Amount;
            NewEffect._MinimumValue = _MinimumValue;
            NewEffect._EndsSpellWhen = _EndsSpellWhen;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellConditionReliefEffect CopyEffect = (SpellConditionReliefEffect)Copy;
            _ValueConditionNames = CopyEffect._ValueConditionNames;
            _RoundConditionNames = CopyEffect._RoundConditionNames;
            _Amount = CopyEffect._Amount;
            _MinimumValue = CopyEffect._MinimumValue;
            _EndsSpellWhen = CopyEffect._EndsSpellWhen;
        }

        #region Properties

        [Category("Condition")]
        [Description("The names of the conditions, separated by commas, whose value it lowers.")]
        [DefaultValue("Frightened")]
        public string ValueConditionNames
        {
            get
            {
                return _ValueConditionNames;
            }
            set
            {
                _ValueConditionNames = value;
            }
        }

        [Category("Condition")]
        [Description("The names of the conditions, separated by commas, whose duration it shortens, never below 1 round.")]
        [DefaultValue("")]
        public string RoundConditionNames
        {
            get
            {
                return _RoundConditionNames;
            }
            set
            {
                _RoundConditionNames = value;
            }
        }

        [Category("Condition")]
        [Description("How much it lowers the value, or how many rounds it takes off.")]
        [DefaultValue(1)]
        public int Amount
        {
            get
            {
                return _Amount;
            }
            set
            {
                _Amount = value;
            }
        }

        [Category("Condition")]
        [Description("The value it leaves at least. 0 when it can keep the creature from gaining the condition.")]
        [DefaultValue(0)]
        public int MinimumValue
        {
            get
            {
                return _MinimumValue;
            }
            set
            {
                _MinimumValue = value;
            }
        }

        [Category("Condition")]
        [Description("The degree of the save that gave the condition, or several separated by |, that ends the spell for the creature once it lessened it. Always for any condition, whatever gave it. Empty for a spell that goes on.")]
        [DefaultValue("")]
        public string EndsSpellWhen
        {
            get
            {
                return _EndsSpellWhen;
            }
            set
            {
                _EndsSpellWhen = value;
            }
        }

        #endregion
    }
}
