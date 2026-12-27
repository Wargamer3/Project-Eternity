using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The triggering attack is rolled against a skill DC of its target instead of its AC, whose penalties don't count then. Runs at the Before Targeted By Attack moment.
    public sealed class TargetedAttackSkillArmorEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Targeted Attack Skill Armor";

        private string _SkillName = "Nature";

        public TargetedAttackSkillArmorEffect()
            : base(Name, false)
        {
        }

        public TargetedAttackSkillArmorEffect(LifeSimCharacterParams Params)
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
            TargetedAttackReaction UsedReaction = Params.TargetedAttackContext.UsedReaction;
            CharacterCombat Combat = Params.BattleContext.Self.Combat;
            UsedReaction.ReplacementArmor = 10 + Combat.GetSkillCheckModifier(_SkillName) - Combat.CircumstancePenalty(_SkillName);
            return _SkillName + " DC " + UsedReaction.ReplacementArmor;
        }

        protected override BaseEffect DoCopy()
        {
            TargetedAttackSkillArmorEffect NewEffect = new TargetedAttackSkillArmorEffect(Params);
            NewEffect._SkillName = _SkillName;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            TargetedAttackSkillArmorEffect CopyEffect = (TargetedAttackSkillArmorEffect)Copy;
            _SkillName = CopyEffect._SkillName;
        }

        #region Properties

        [Category("Reaction")]
        [Description("The skill whose DC stands for the AC, such as Nature.")]
        [DefaultValue("Nature")]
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
