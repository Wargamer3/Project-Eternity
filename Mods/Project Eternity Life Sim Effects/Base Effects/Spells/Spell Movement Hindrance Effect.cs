using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At a degree of its save, the move the creature is starting is hindered, as illusions that lead a striding creature astray: every square counts as difficult
    // terrain for it, or the spell user chooses where it goes. Added at the Spell Cast moment of a spell cast as the move starts.
    public sealed class SpellMovementHindranceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Movement Hindrance";

        private string _When = "Failure";
        private SpellMovementHindrance.Hindrances _Hindrance = SpellMovementHindrance.Hindrances.DifficultTerrain;

        public SpellMovementHindranceEffect()
            : base(Name, false)
        {
        }

        public SpellMovementHindranceEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
            _Hindrance = (SpellMovementHindrance.Hindrances)BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
            BW.Write((byte)_Hindrance);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.ListMovementHindrance.Add(new SpellMovementHindrance(_When, _Hindrance));
            return "Movement hindrance";
        }

        protected override BaseEffect DoCopy()
        {
            SpellMovementHindranceEffect NewEffect = new SpellMovementHindranceEffect(Params);

            NewEffect._When = _When;
            NewEffect._Hindrance = _Hindrance;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellMovementHindranceEffect CopyEffect = (SpellMovementHindranceEffect)Copy;

            _When = CopyEffect._When;
            _Hindrance = CopyEffect._Hindrance;
        }

        #region Properties

        [Category("Hindrance")]
        [Description("Save degree that hinders the move: Critical, Success, FailureOnly, Failure (both failures) or CriticalFailure.")]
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

        [Category("Hindrance")]
        [Description("DifficultTerrain: every square is difficult terrain for the move, which covers half its distance. SpellUserChoosesDestination: the spell user picks where it goes.")]
        [DefaultValue(SpellMovementHindrance.Hindrances.DifficultTerrain)]
        public SpellMovementHindrance.Hindrances Hindrance
        {
            get
            {
                return _Hindrance;
            }
            set
            {
                _Hindrance = value;
            }
        }

        #endregion
    }
}
