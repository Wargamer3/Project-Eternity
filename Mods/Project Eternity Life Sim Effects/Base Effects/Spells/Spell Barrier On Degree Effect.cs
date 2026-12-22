using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // On the degree of the save of a creature, the barrier the spell describes (Spell Barrier, shaped as a cage) closes around it, as a hedge prison, with the
    // Hit Points of each section on that degree (SpellBarrierRaise). On a degree that says so, the spell ends at the start of its user's next turn. Added at the
    // Spell Cast moment, after the Spell Barrier effect.
    public sealed class SpellBarrierOnDegreeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Barrier On Degree";

        private string _When = "Failure";
        private int _HitPointsPercent = 100;
        private int _HitPoints = 0;
        private int _HitPointsPerHeighten = 0;
        private bool _EndsAtSpellUserTurnStart = false;

        public SpellBarrierOnDegreeEffect()
            : base(Name, false)
        {
        }

        public SpellBarrierOnDegreeEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
            _HitPointsPercent = BR.ReadInt32();
            _HitPoints = BR.ReadInt32();
            _HitPointsPerHeighten = BR.ReadInt32();
            _EndsAtSpellUserTurnStart = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
            BW.Write(_HitPointsPercent);
            BW.Write(_HitPoints);
            BW.Write(_HitPointsPerHeighten);
            BW.Write(_EndsAtSpellUserTurnStart);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            LastingSpell.PlacesBarriersOnResult = true;
            SpellCastContext.Outcome.ListBarrierRaise.Add(new SpellBarrierRaise(_When, SpellCastContext.Barrier.Copy(), LastingSpell, _HitPointsPercent, _HitPoints, _HitPointsPerHeighten,
                SpellCastContext.HeightenSteps, _EndsAtSpellUserTurnStart));

            return "Barrier on degree";
        }

        protected override BaseEffect DoCopy()
        {
            SpellBarrierOnDegreeEffect NewEffect = new SpellBarrierOnDegreeEffect(Params);

            NewEffect._When = _When;
            NewEffect._HitPointsPercent = _HitPointsPercent;
            NewEffect._HitPoints = _HitPoints;
            NewEffect._HitPointsPerHeighten = _HitPointsPerHeighten;
            NewEffect._EndsAtSpellUserTurnStart = _EndsAtSpellUserTurnStart;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellBarrierOnDegreeEffect CopyEffect = (SpellBarrierOnDegreeEffect)Copy;

            _When = CopyEffect._When;
            _HitPointsPercent = CopyEffect._HitPointsPercent;
            _HitPoints = CopyEffect._HitPoints;
            _HitPointsPerHeighten = CopyEffect._HitPointsPerHeighten;
            _EndsAtSpellUserTurnStart = CopyEffect._EndsAtSpellUserTurnStart;
        }

        #region Properties

        [Category("Barrier")]
        [Description("Save degree: Critical, Success, FailureOnly, Failure (both failures) or CriticalFailure.")]
        [DefaultValue("Failure")]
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

        [Category("Barrier")]
        [Description("The share, in percent, of the Hit Points each section has, as 50 for half or 150 for half again.")]
        [DefaultValue(100)]
        public int HitPointsPercent
        {
            get
            {
                return _HitPointsPercent;
            }
            set
            {
                _HitPointsPercent = value;
            }
        }

        [Category("Barrier")]
        [Description("The Hit Points of each section on the degree. 0 for those of the barrier.")]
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

        [Category("Barrier")]
        [Description("The Hit Points each section gains on the degree for each step the spell is heightened, with Hit Points given here.")]
        [DefaultValue(0)]
        public int HitPointsPerHeighten
        {
            get
            {
                return _HitPointsPerHeighten;
            }
            set
            {
                _HitPointsPerHeighten = value;
            }
        }

        [Category("Barrier")]
        [Description("True when the spell ends at the start of its user's next turn on this degree.")]
        [DefaultValue(false)]
        public bool EndsAtSpellUserTurnStart
        {
            get
            {
                return _EndsAtSpellUserTurnStart;
            }
            set
            {
                _EndsAtSpellUserTurnStart = value;
            }
        }

        #endregion
    }
}
