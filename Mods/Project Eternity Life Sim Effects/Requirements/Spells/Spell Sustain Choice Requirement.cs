using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the spell user Sustains the spell with this option (Spell Sustain Choices). At the other moments, the last option it cast or Sustained the spell with.
    public sealed class SpellSustainChoiceRequirement : LifeSimRequirement
    {
        private string _Choice = "";

        public SpellSustainChoiceRequirement()
            : this(null)
        {
        }

        public SpellSustainChoiceRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Spell Sustain Choice", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Choice = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Choice);
        }

        public override bool CanActivatePassive()
        {
            return Params.SpellCastContext.SustainChoice == _Choice;
        }

        public override BaseSkillRequirement Copy()
        {
            SpellSustainChoiceRequirement NewRequirement = new SpellSustainChoiceRequirement(Params);

            NewRequirement._Choice = _Choice;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SpellSustainChoiceRequirement CopyRequirement = (SpellSustainChoiceRequirement)Copy;

            _Choice = CopyRequirement._Choice;
        }

        #region Properties

        [Category("Spell")]
        [Description("The option of the spell.")]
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
