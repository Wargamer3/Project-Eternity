using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The damage a treatment deals to its patient on the degree of its check, before it heals, as a surgery.
    public sealed class SpellTreatmentHarmEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Treatment Harm";

        private string _When = "CriticalFailure";
        private int _DiceCount = 1;
        private int _DieFaces = 8;
        private int _Damage = 0;
        private string _DamageType = "";

        public SpellTreatmentHarmEffect()
            : base(Name, false)
        {
        }

        public SpellTreatmentHarmEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
            _DiceCount = BR.ReadInt32();
            _DieFaces = BR.ReadInt32();
            _Damage = BR.ReadInt32();
            _DamageType = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
            BW.Write(_DiceCount);
            BW.Write(_DieFaces);
            BW.Write(_Damage);
            BW.Write(_DamageType);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            DamageExpression DealtDamage = new DamageExpression();
            DealtDamage.Count = _DiceCount;
            DealtDamage.Faces = _DieFaces;
            DealtDamage.Bonus = _Damage;
            Params.SpellCastContext.Outcome.Treatment.ListHarm.Add(new TreatmentHarm(_When, DealtDamage, _DamageType));
            return "Hurts the patient";
        }

        protected override BaseEffect DoCopy()
        {
            SpellTreatmentHarmEffect NewEffect = new SpellTreatmentHarmEffect(Params);
            NewEffect._When = _When;
            NewEffect._DiceCount = _DiceCount;
            NewEffect._DieFaces = _DieFaces;
            NewEffect._Damage = _Damage;
            NewEffect._DamageType = _DamageType;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellTreatmentHarmEffect CopyEffect = (SpellTreatmentHarmEffect)Copy;
            _When = CopyEffect._When;
            _DiceCount = CopyEffect._DiceCount;
            _DieFaces = CopyEffect._DieFaces;
            _Damage = CopyEffect._Damage;
            _DamageType = CopyEffect._DamageType;
        }

        #region Properties

        [Category("Treatment")]
        [Description("The degrees of the check that deal it: Always, Hit for any success, Success for one that isn't critical, Critical, Failure for any, FailureOnly, CriticalFailure, or several separated by |.")]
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

        [Category("Treatment")]
        [Description("How many dice are rolled.")]
        [DefaultValue(1)]
        public int DiceCount
        {
            get
            {
                return _DiceCount;
            }

            set
            {
                _DiceCount = value;
            }
        }

        [Category("Treatment")]
        [Description("The faces of each die.")]
        [DefaultValue(8)]
        public int DieFaces
        {
            get
            {
                return _DieFaces;
            }

            set
            {
                _DieFaces = value;
            }
        }

        [Category("Treatment")]
        [Description("The damage added to the dice.")]
        [DefaultValue(0)]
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

        [Category("Treatment")]
        [Description("The type of the damage, as Slashing. Empty for damage without a type.")]
        [DefaultValue("")]
        public string DamageType
        {
            get
            {
                return _DamageType;
            }

            set
            {
                _DamageType = value;
            }
        }

        #endregion
    }
}
