using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The last zone added to the spell grows only when its user Sustains it with an option, one of those of the Spell Sustain Choices effect. Added after the Spell Zone effect.
    public sealed class SpellZoneGrowthChoiceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Zone Growth Choice";

        private string _Choice = "";

        public SpellZoneGrowthChoiceEffect()
            : base(Name, false)
        {
        }

        public SpellZoneGrowthChoiceEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Choice = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Choice);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            if (LastingSpell.ListZone.Count > 0)
            {
                LastingSpell.ListZone[LastingSpell.ListZone.Count - 1].GrowthChoice = _Choice;
            }

            return "Zone growth";
        }

        protected override BaseEffect DoCopy()
        {
            SpellZoneGrowthChoiceEffect NewEffect = new SpellZoneGrowthChoiceEffect(Params);

            NewEffect._Choice = _Choice;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellZoneGrowthChoiceEffect CopyEffect = (SpellZoneGrowthChoiceEffect)Copy;

            _Choice = CopyEffect._Choice;
        }

        #region Properties

        [Category("Zone")]
        [Description("The option of the spell that makes the zone grow.")]
        [DefaultValue("")]
        public string Choice
        {
            get
            {
                return _Choice;
            }
            set
            {
                _Choice = value;
            }
        }

        #endregion
    }
}
