using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid while the spell being cast is cast with this option, such as the damage type chosen for a resistance.
    public sealed class SpellCastChoiceRequirement : LifeSimRequirement
    {
        private string _Choice = "";

        public SpellCastChoiceRequirement()
            : this(null)
        {
        }

        public SpellCastChoiceRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Spell Cast Choice", Params)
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
            return SpellOptions.HasOption(Params.SpellCastContext.Choice, _Choice);
        }

        public override BaseSkillRequirement Copy()
        {
            SpellCastChoiceRequirement NewRequirement = new SpellCastChoiceRequirement(Params);
            NewRequirement._Choice = _Choice;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SpellCastChoiceRequirement CopyRequirement = (SpellCastChoiceRequirement)Copy;
            _Choice = CopyRequirement._Choice;
        }

        #region Properties

        [Category("Spell")]
        [Description("The option the spell must be cast with, one of the choices its Spell Cast Choices effect lists.")]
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
