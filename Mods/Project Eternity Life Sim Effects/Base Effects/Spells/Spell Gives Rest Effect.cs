using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures the spell reaches recover as after nights of sleep: their Hit Points and the conditions a night of rest eases. Runs at the Spell Cast moment.
    public sealed class SpellGivesRestEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Gives Rest";

        private int _Nights = 1;
        private int _HitPointsMultiplier = 1;

        public SpellGivesRestEffect()
            : base(Name, false)
        {
        }

        public SpellGivesRestEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Nights = BR.ReadInt32();
            _HitPointsMultiplier = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Nights);
            BW.Write(_HitPointsMultiplier);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            SpellOutcomeRules Outcome = Params.SpellCastContext.Outcome;
            Outcome.RestNights = _Nights;
            Outcome.RestHitPointsMultiplier = _HitPointsMultiplier;
            return _Nights + " nights of rest";
        }

        protected override BaseEffect DoCopy()
        {
            SpellGivesRestEffect NewEffect = new SpellGivesRestEffect(Params);
            NewEffect._Nights = _Nights;
            NewEffect._HitPointsMultiplier = _HitPointsMultiplier;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellGivesRestEffect CopyEffect = (SpellGivesRestEffect)Copy;
            _Nights = CopyEffect._Nights;
            _HitPointsMultiplier = CopyEffect._HitPointsMultiplier;
        }

        #region Properties

        [Category("Effects")]
        [Description("How many nights they recover from.")]
        [DefaultValue(1)]
        public int Nights
        {
            get
            {
                return _Nights;
            }

            set
            {
                _Nights = value;
            }
        }

        [Category("Effects")]
        [Description("How many times the Hit Points of a night each of them gives back, as 2 for a whole day in bed.")]
        [DefaultValue(1)]
        public int HitPointsMultiplier
        {
            get
            {
                return _HitPointsMultiplier;
            }

            set
            {
                _HitPointsMultiplier = value;
            }
        }

        #endregion
    }
}
