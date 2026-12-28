using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The zone of the spell only moves when its user Sustains it with this option, as a small creature that walks or strikes. Added at the Spell Cast moment, after Spell
    // Zone Move.
    public sealed class SpellZoneMovesWithChoiceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Zone Moves With Choice";

        private string _Choice = "Walk";

        public SpellZoneMovesWithChoiceEffect()
            : base(Name, false)
        {
        }

        public SpellZoneMovesWithChoiceEffect(LifeSimCharacterParams Params)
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
            LastingSpell.SustainRules.ZoneMoveChoice = _Choice;
            return "Moves with " + _Choice;
        }

        protected override BaseEffect DoCopy()
        {
            SpellZoneMovesWithChoiceEffect NewEffect = new SpellZoneMovesWithChoiceEffect(Params);
            NewEffect._Choice = _Choice;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellZoneMovesWithChoiceEffect CopyEffect = (SpellZoneMovesWithChoiceEffect)Copy;
            _Choice = CopyEffect._Choice;
        }

        #region Properties

        [Category("Effects")]
        [Description("The option of the Sustain that moves it.")]
        [DefaultValue("Walk")]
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
