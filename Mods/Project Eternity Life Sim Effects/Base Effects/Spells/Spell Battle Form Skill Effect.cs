using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The modifier the spell's battle form gives a skill, such as the Stealth of a mouse, besides the skill of the form itself. Added after the Spell Battle Form effect.
    public sealed class SpellBattleFormSkillEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Battle Form Skill";

        private string _SkillName = "Stealth";
        private int _Modifier = 10;
        private bool _KeepsHigherModifier = true;

        public SpellBattleFormSkillEffect()
            : base(Name, false)
        {
        }

        public SpellBattleFormSkillEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SkillName = BR.ReadString();
            _Modifier = BR.ReadInt32();
            _KeepsHigherModifier = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SkillName);
            BW.Write(_Modifier);
            BW.Write(_KeepsHigherModifier);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            BattleForm Form = Params.SpellCastContext.LastingSpell.Form;
            if (Form != null)
            {
                Form.ListSkill.Add(new BattleFormSkill(_SkillName, _Modifier, _KeepsHigherModifier));
            }

            return "Battle form skill";
        }

        protected override BaseEffect DoCopy()
        {
            SpellBattleFormSkillEffect NewEffect = new SpellBattleFormSkillEffect(Params);

            NewEffect._SkillName = _SkillName;
            NewEffect._Modifier = _Modifier;
            NewEffect._KeepsHigherModifier = _KeepsHigherModifier;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellBattleFormSkillEffect CopyEffect = (SpellBattleFormSkillEffect)Copy;

            _SkillName = CopyEffect._SkillName;
            _Modifier = CopyEffect._Modifier;
            _KeepsHigherModifier = CopyEffect._KeepsHigherModifier;
        }

        #region Properties

        [Category("Form")]
        [Description("The skill: Acrobatics, Athletics, Performance or Stealth.")]
        [DefaultValue("Stealth")]
        public string SkillName
        {
            get
            {
                return _SkillName;
            }
            set
            {
                _SkillName = value;
            }
        }

        [Category("Form")]
        [Description("The modifier the form gives it.")]
        [DefaultValue(10)]
        public int Modifier
        {
            get
            {
                return _Modifier;
            }
            set
            {
                _Modifier = value;
            }
        }

        [Category("Form")]
        [Description("True when the creature uses its own modifier when it is higher.")]
        [DefaultValue(true)]
        public bool KeepsHigherModifier
        {
            get
            {
                return _KeepsHigherModifier;
            }
            set
            {
                _KeepsHigherModifier = value;
            }
        }

        #endregion
    }
}
