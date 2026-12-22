using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Once the creature saved, the spell user flies in a straight line directly away from it, as one that flutters away from its attacker in a shower of sparks:
    // the move provokes reactions, except from that creature at the degree given (EncounterSpellUserFlight). Added at the Spell Cast moment.
    public sealed class SpellUserFliesAwayEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell User Flies Away";

        private int _DistanceFeet = 10;
        private int _DistanceFeetPerHeighten = 0;
        private string _IgnoresReactionsWhen = "CriticalFailure";

        public SpellUserFliesAwayEffect()
            : base(Name, false)
        {
        }

        public SpellUserFliesAwayEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DistanceFeet = BR.ReadInt32();
            _DistanceFeetPerHeighten = BR.ReadInt32();
            _IgnoresReactionsWhen = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DistanceFeet);
            BW.Write(_DistanceFeetPerHeighten);
            BW.Write(_IgnoresReactionsWhen);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            SpellCastContext.Outcome.SpellUserFlightFeet = _DistanceFeet + _DistanceFeetPerHeighten * SpellCastContext.HeightenSteps;
            SpellCastContext.Outcome.FlightIgnoresReactionsWhen = _IgnoresReactionsWhen;

            return "Flies away";
        }

        protected override BaseEffect DoCopy()
        {
            SpellUserFliesAwayEffect NewEffect = new SpellUserFliesAwayEffect(Params);

            NewEffect._DistanceFeet = _DistanceFeet;
            NewEffect._DistanceFeetPerHeighten = _DistanceFeetPerHeighten;
            NewEffect._IgnoresReactionsWhen = _IgnoresReactionsWhen;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellUserFliesAwayEffect CopyEffect = (SpellUserFliesAwayEffect)Copy;

            _DistanceFeet = CopyEffect._DistanceFeet;
            _DistanceFeetPerHeighten = CopyEffect._DistanceFeetPerHeighten;
            _IgnoresReactionsWhen = CopyEffect._IgnoresReactionsWhen;
        }

        #region Properties

        [Category("Flight")]
        [Description("How far the spell user flies, in feet.")]
        [DefaultValue(10)]
        public int DistanceFeet
        {
            get
            {
                return _DistanceFeet;
            }
            set
            {
                _DistanceFeet = value;
            }
        }

        [Category("Flight")]
        [Description("The feet added for each heighten interval above the spell's rank.")]
        [DefaultValue(0)]
        public int DistanceFeetPerHeighten
        {
            get
            {
                return _DistanceFeetPerHeighten;
            }
            set
            {
                _DistanceFeetPerHeighten = value;
            }
        }

        [Category("Flight")]
        [Description("The degree of the creature's save at which the flight doesn't provoke it. Empty for none.")]
        [DefaultValue("CriticalFailure")]
        public string IgnoresReactionsWhen
        {
            get
            {
                return _IgnoresReactionsWhen;
            }
            set
            {
                _IgnoresReactionsWhen = value;
            }
        }

        #endregion
    }
}
