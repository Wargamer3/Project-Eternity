using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The saves against the spell are against the DC of a skill of its user, such as Intimidation. Added at the Spell Cast moment.
    public sealed class SpellSkillDifficultyEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Skill Difficulty";

        private string _SkillName = "";
        private bool _KeepsHigherDifficulty = false;

        public SpellSkillDifficultyEffect()
            : base(Name, false)
        {
        }

        public SpellSkillDifficultyEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SkillName = BR.ReadString();
            _KeepsHigherDifficulty = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SkillName);
            BW.Write(_KeepsHigherDifficulty);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            int SkillDifficulty = 10 + Params.BattleContext.Self.Combat.GetSkillCheckModifier(_SkillName);
            if (!_KeepsHigherDifficulty || SkillDifficulty > Params.SpellCastContext.DifficultyClass)
            {
                Params.SpellCastContext.DifficultyClass = SkillDifficulty;
            }

            return _SkillName + " DC";
        }

        protected override BaseEffect DoCopy()
        {
            SpellSkillDifficultyEffect NewEffect = new SpellSkillDifficultyEffect(Params);
            NewEffect._SkillName = _SkillName;
            NewEffect._KeepsHigherDifficulty = _KeepsHigherDifficulty;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellSkillDifficultyEffect CopyEffect = (SpellSkillDifficultyEffect)Copy;
            _SkillName = CopyEffect._SkillName;
            _KeepsHigherDifficulty = CopyEffect._KeepsHigherDifficulty;
        }

        #region Properties

        [Category("Difficulty")]
        [Description("The skill, by its name.")]
        [DefaultValue("")]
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

        [Category("Defense")]
        [Description("The DC the spell already has stays when it is higher than that of the skill.")]
        [DefaultValue(false)]
        public bool KeepsHigherDifficulty
        {
            get
            {
                return _KeepsHigherDifficulty;
            }
            set
            {
                _KeepsHigherDifficulty = value;
            }
        }

        #endregion
    }
}
