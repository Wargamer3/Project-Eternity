using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The counteract check of the action is rolled with a skill instead of the spell attack modifier, as a curse broken with Religion. The best of the skills counts.
    public sealed class SpellCounteractWithSkillEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Counteract With Skill";

        private string _Skills = "Religion";

        public SpellCounteractWithSkillEffect()
            : base(Name, false)
        {
        }

        public SpellCounteractWithSkillEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Skills = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Skills);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            int BestModifier = int.MinValue;
            foreach (string CounteractSkill in _Skills.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                BestModifier = Math.Max(BestModifier, Params.BattleContext.Self.Combat.GetSkillCheckModifier(CounteractSkill));
            }

            Params.SpellCastContext.AttackBonus = BestModifier;
            return _Skills + " counteract check";
        }

        protected override BaseEffect DoCopy()
        {
            SpellCounteractWithSkillEffect NewEffect = new SpellCounteractWithSkillEffect(Params);
            NewEffect._Skills = _Skills;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellCounteractWithSkillEffect CopyEffect = (SpellCounteractWithSkillEffect)Copy;
            _Skills = CopyEffect._Skills;
        }

        #region Properties

        [Category("Counteract")]
        [Description("The skills, separated by |.")]
        [DefaultValue("Religion")]
        public string Skills
        {
            get
            {
                return _Skills;
            }

            set
            {
                _Skills = value;
            }
        }

        #endregion
    }
}
