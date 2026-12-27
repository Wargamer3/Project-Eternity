using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // On a result of its save, a creature can't come closer to the user of the spell in its zones: it can't walk into one, and in one, it can only go sideways or away.
    // Goes with an aura around its user.
    public sealed class SpellZoneRepelsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Zone Repels";

        private string _When = "Failure";

        public SpellZoneRepelsEffect()
            : base(Name, false)
        {
        }

        public SpellZoneRepelsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.BarsZonesWhen = _When;
            Params.SpellCastContext.Outcome.RepelsBarredCreature = true;
            return "Repels";
        }

        protected override BaseEffect DoCopy()
        {
            SpellZoneRepelsEffect NewEffect = new SpellZoneRepelsEffect(Params);
            NewEffect._When = _When;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellZoneRepelsEffect CopyEffect = (SpellZoneRepelsEffect)Copy;
            _When = CopyEffect._When;
        }

        #region Properties

        [Category("Zone")]
        [Description("The result, as that of a condition.")]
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

        #endregion
    }
}
