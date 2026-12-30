using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the option the spell was cast with has the part: one made of two choices has the first before a colon, as: When you are hurt: Strike.
    public sealed class SpellChoicePartRequirement : LifeSimRequirement
    {
        private string _First = "";
        private string _Second = "";

        public SpellChoicePartRequirement()
            : this(null)
        {
        }

        public SpellChoicePartRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Spell Choice Part", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _First = BR.ReadString();
            _Second = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_First);
            BW.Write(_Second);
        }

        public override bool CanActivatePassive()
        {
            string CastChoice = Params.SpellCastContext.Choice;
            return (_First.Length == 0 || CastChoiceText.GetGroup(CastChoice) == _First) && (_Second.Length == 0 || CastChoiceText.GetOption(CastChoice) == _Second);
        }

        public override BaseSkillRequirement Copy()
        {
            SpellChoicePartRequirement NewRequirement = new SpellChoicePartRequirement(Params);
            NewRequirement._First = _First;
            NewRequirement._Second = _Second;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SpellChoicePartRequirement CopyRequirement = (SpellChoicePartRequirement)Copy;
            _First = CopyRequirement._First;
            _Second = CopyRequirement._Second;
        }

        #region Properties

        [Category("Choice")]
        [Description("What the option has before its colon. Empty for any.")]
        [DefaultValue("")]
        public string First
        {
            get
            {
                return _First;
            }

            set
            {
                _First = value;
            }
        }

        [Category("Choice")]
        [Description("What the option has after its colon. Empty for any.")]
        [DefaultValue("")]
        public string Second
        {
            get
            {
                return _Second;
            }

            set
            {
                _Second = value;
            }
        }

        #endregion
    }
}
