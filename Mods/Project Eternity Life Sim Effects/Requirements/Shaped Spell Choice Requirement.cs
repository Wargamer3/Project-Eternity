using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Shapes Spell moment, valid when its user took the option as it shaped the spell, such as an energy.
    public sealed class ShapedSpellChoiceRequirement : LifeSimRequirement
    {
        private string _Choice = "";

        public ShapedSpellChoiceRequirement()
            : this(null)
        {
        }

        public ShapedSpellChoiceRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Shaped Spell Choice", Params)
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
            return Params.SpellCastContext.SpellshapeChoice == _Choice;
        }

        public override BaseSkillRequirement Copy()
        {
            ShapedSpellChoiceRequirement NewRequirement = new ShapedSpellChoiceRequirement(Params);
            NewRequirement._Choice = _Choice;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            ShapedSpellChoiceRequirement CopyRequirement = (ShapedSpellChoiceRequirement)Copy;
            _Choice = CopyRequirement._Choice;
        }

        #region Properties

        [Category("Spell")]
        [Description("One of the options of the action that shapes the spell.")]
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
