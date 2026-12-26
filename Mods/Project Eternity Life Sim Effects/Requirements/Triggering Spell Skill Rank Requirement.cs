using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // As a spell is cast, valid when the character has the rank in the skill of its tradition, or in one it uses instead.
    public sealed class TriggeringSpellSkillRankRequirement : LifeSimRequirement
    {
        private Proficiency.ProficiencyRanks _MinimumRank = Proficiency.ProficiencyRanks.Master;

        public TriggeringSpellSkillRankRequirement()
            : this(null)
        {
        }

        public TriggeringSpellSkillRankRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Triggering Spell Skill Rank", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MinimumRank = (Proficiency.ProficiencyRanks)BR.ReadByte();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_MinimumRank);
        }

        public override bool CanActivatePassive()
        {
            TriggeringSpell SeenSpell = Params.SpellCastContext.Trigger.Spell;
            CharacterCombat Combat = Params.BattleContext.Self.Combat;
            return Combat.GetSkillRank(Combat.GetUsableSkill(SpellRecognition.GetTraditionSkill(SeenSpell.Tradition))) >= _MinimumRank;
        }

        public override BaseSkillRequirement Copy()
        {
            TriggeringSpellSkillRankRequirement NewRequirement = new TriggeringSpellSkillRankRequirement(Params);
            NewRequirement._MinimumRank = _MinimumRank;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            TriggeringSpellSkillRankRequirement CopyRequirement = (TriggeringSpellSkillRankRequirement)Copy;
            _MinimumRank = CopyRequirement._MinimumRank;
        }

        #region Properties

        [Category("Spell")]
        [Description("The lowest rank in the skill.")]
        [DefaultValue(Proficiency.ProficiencyRanks.Master)]
        public Proficiency.ProficiencyRanks MinimumRank
        {
            get
            {
                return _MinimumRank;
            }

            set
            {
                _MinimumRank = value;
            }
        }

        #endregion
    }
}
