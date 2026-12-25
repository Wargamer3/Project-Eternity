using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the spell is not cast with an option, for what the option alone needs.
    public sealed class SpellCastChoiceNotTakenRequirement : LifeSimRequirement
    {
        private string _Choice = "";

        public SpellCastChoiceNotTakenRequirement()
            : this(null)
        {
        }

        public SpellCastChoiceNotTakenRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Spell Cast Choice Not Taken", Params)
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
            return !SpellOptions.HasOption(Params.SpellCastContext.Choice, _Choice);
        }

        public override BaseSkillRequirement Copy()
        {
            SpellCastChoiceNotTakenRequirement NewRequirement = new SpellCastChoiceNotTakenRequirement(Params);
            NewRequirement._Choice = _Choice;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SpellCastChoiceNotTakenRequirement CopyRequirement = (SpellCastChoiceNotTakenRequirement)Copy;
            _Choice = CopyRequirement._Choice;
        }

        #region Properties

        [Category("Spell")]
        [Description("The option, as the Spell Cast Choices effect names it.")]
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
