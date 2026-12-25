using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell lets the creatures it reaches that are held Escape as a free action once it took effect, as an ally a champion frees. Runs at the Spell Cast moment, and at the
    // Spell Sustain moment.
    public sealed class SpellFreeEscapeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Free Escape";

        private bool _IsForOne = false;
        private string _SpellUserSkillNames = "";
        private string _CooldownKey = "Escape";

        public SpellFreeEscapeEffect()
            : base(Name, false)
        {
        }

        public SpellFreeEscapeEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _IsForOne = BR.ReadBoolean();
            _SpellUserSkillNames = BR.ReadString();
            _CooldownKey = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_IsForOne);
            BW.Write(_SpellUserSkillNames);
            BW.Write(_CooldownKey);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.ListFollowUp.Add(new SpellEscapeFollowUp(_IsForOne, _SpellUserSkillNames, _CooldownKey, true));
            return "Escape as a free action";
        }

        protected override BaseEffect DoCopy()
        {
            SpellFreeEscapeEffect NewEffect = new SpellFreeEscapeEffect(Params);
            NewEffect._IsForOne = _IsForOne;
            NewEffect._SpellUserSkillNames = _SpellUserSkillNames;
            NewEffect._CooldownKey = _CooldownKey;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellFreeEscapeEffect CopyEffect = (SpellFreeEscapeEffect)Copy;
            _IsForOne = CopyEffect._IsForOne;
            _SpellUserSkillNames = CopyEffect._SpellUserSkillNames;
            _CooldownKey = CopyEffect._CooldownKey;
        }

        #region Properties

        [Category("Escape")]
        [Description("Only one of the creatures can Escape, which the user of the spell chooses.")]
        [DefaultValue(false)]
        public bool IsForOne
        {
            get
            {
                return _IsForOne;
            }
            set
            {
                _IsForOne = value;
            }
        }

        [Category("Escape")]
        [Description("The skills of the user of the spell a creature can roll with its modifier when it is better, separated by commas.")]
        [DefaultValue("")]
        public string SpellUserSkillNames
        {
            get
            {
                return _SpellUserSkillNames;
            }
            set
            {
                _SpellUserSkillNames = value;
            }
        }

        [Category("Escape")]
        [Description("Shared identifier of the Escape actions, which prevents them from being repeated on a critical failure.")]
        [DefaultValue("Escape")]
        public string CooldownKey
        {
            get
            {
                return _CooldownKey;
            }
            set
            {
                _CooldownKey = value;
            }
        }

        #endregion
    }
}
