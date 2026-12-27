using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A skill DC of the character is higher than its AC as it stands now, against the opponent.
    public sealed class CharacterSkillAboveArmorRequirement : LifeSimRequirement
    {
        private string _SkillName = "Nature";

        public CharacterSkillAboveArmorRequirement()
            : this(null)
        {
        }

        public CharacterSkillAboveArmorRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Skill Above Armor", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SkillName = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_SkillName);
        }

        public override bool CanActivatePassive()
        {
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            LifeSimBattleContext BattleContext = Params.BattleContext;
            PlayerCharacter Self = BattleContext.Self;
            int SkillDifficulty = 10 + Self.Combat.GetSkillCheckModifier(_SkillName) - Self.Combat.CircumstancePenalty(_SkillName);
            int Defense = BattleContext.Fight.GetDefenseBonus(Self, false, false);
            return SkillDifficulty > BattleContext.Fight.ArmorOf(Self, 0, Defense);
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterSkillAboveArmorRequirement NewRequirement = new CharacterSkillAboveArmorRequirement(Params);
            NewRequirement._SkillName = _SkillName;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterSkillAboveArmorRequirement CopyRequirement = (CharacterSkillAboveArmorRequirement)Copy;
            _SkillName = CopyRequirement._SkillName;
        }

        #region Properties

        [Category("Character")]
        [Description("The skill compared, such as Nature.")]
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
