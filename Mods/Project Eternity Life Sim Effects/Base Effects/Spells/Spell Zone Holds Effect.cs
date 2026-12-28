using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // On a result of its save as it leaves the zones of the spell, a creature goes back into them, where it last stood, and its move ends, as in a space that loops back on
    // itself. Goes with the Spell Zone Leave moment.
    public sealed class SpellZoneHoldsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Zone Holds";

        private string _When = "Failure";

        public SpellZoneHoldsEffect()
            : base(Name, false)
        {
        }

        public SpellZoneHoldsEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Outcome.HoldsInZonesWhen = _When;
            return "Holds in the zone";
        }

        protected override BaseEffect DoCopy()
        {
            SpellZoneHoldsEffect NewEffect = new SpellZoneHoldsEffect(Params);
            NewEffect._When = _When;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellZoneHoldsEffect CopyEffect = (SpellZoneHoldsEffect)Copy;
            _When = CopyEffect._When;
        }

        #region Properties

        [Category("Save")]
        [Description("The result of the save that keeps the creature in, or several separated by |.")]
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
