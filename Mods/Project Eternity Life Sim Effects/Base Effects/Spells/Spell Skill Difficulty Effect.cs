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
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SkillName);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.DifficultyClass = 10 + Params.BattleContext.Self.Combat.GetSkillCheckModifier(_SkillName);
            return _SkillName + " DC";
        }

        protected override BaseEffect DoCopy()
        {
            SpellSkillDifficultyEffect NewEffect = new SpellSkillDifficultyEffect(Params);
            NewEffect._SkillName = _SkillName;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellSkillDifficultyEffect CopyEffect = (SpellSkillDifficultyEffect)Copy;
            _SkillName = CopyEffect._SkillName;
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

        #endregion
    }
}
