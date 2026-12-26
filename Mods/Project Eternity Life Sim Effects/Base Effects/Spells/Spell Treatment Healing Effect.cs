using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Hit Points a treatment gives back to its patient on the degree of its check.
    public sealed class SpellTreatmentHealingEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Treatment Healing";

        private string _When = "Success";
        private int _DiceCount = 2;
        private int _DieFaces = 8;
        private int _HitPoints = 0;
        private bool _ClosesWounds = false;

        public SpellTreatmentHealingEffect()
            : base(Name, false)
        {
        }

        public SpellTreatmentHealingEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
            _DiceCount = BR.ReadInt32();
            _DieFaces = BR.ReadInt32();
            _HitPoints = BR.ReadInt32();
            _ClosesWounds = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
            BW.Write(_DiceCount);
            BW.Write(_DieFaces);
            BW.Write(_HitPoints);
            BW.Write(_ClosesWounds);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            DamageExpression HealedHitPoints = new DamageExpression();
            HealedHitPoints.Count = _DiceCount;
            HealedHitPoints.Faces = _DieFaces;
            HealedHitPoints.Bonus = _HitPoints;
            Params.SpellCastContext.Outcome.Treatment.ListHealing.Add(new TreatmentHealing(_When, HealedHitPoints, _ClosesWounds));
            return "Heals the patient";
        }

        protected override BaseEffect DoCopy()
        {
            SpellTreatmentHealingEffect NewEffect = new SpellTreatmentHealingEffect(Params);
            NewEffect._When = _When;
            NewEffect._DiceCount = _DiceCount;
            NewEffect._DieFaces = _DieFaces;
            NewEffect._HitPoints = _HitPoints;
            NewEffect._ClosesWounds = _ClosesWounds;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellTreatmentHealingEffect CopyEffect = (SpellTreatmentHealingEffect)Copy;
            _When = CopyEffect._When;
            _DiceCount = CopyEffect._DiceCount;
            _DieFaces = CopyEffect._DieFaces;
            _HitPoints = CopyEffect._HitPoints;
            _ClosesWounds = CopyEffect._ClosesWounds;
        }

        #region Properties

        [Category("Treatment")]
        [Description("The degrees of the check that give them: Always, Hit for any success, Success for one that isn't critical, Critical, Failure for any, FailureOnly, CriticalFailure, or several separated by |.")]
        [DefaultValue("Success")]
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
        [DefaultValue(2)]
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
        [Description("The Hit Points added to the dice.")]
        [DefaultValue(0)]
        public int HitPoints
        {
            get
            {
                return _HitPoints;
            }

            set
            {
                _HitPoints = value;
            }
        }

        [Category("Treatment")]
        [Description("The patient loses the wounded condition too.")]
        [DefaultValue(false)]
        public bool ClosesWounds
        {
            get
            {
                return _ClosesWounds;
            }

            set
            {
                _ClosesWounds = value;
            }
        }

        #endregion
    }
}
