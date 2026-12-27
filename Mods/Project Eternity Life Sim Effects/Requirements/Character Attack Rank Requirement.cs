using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // True for a character with at least a rank with the weapon it fights with, or with its fists.
    public sealed class CharacterAttackRankRequirement : LifeSimRequirement
    {
        private Proficiency.ProficiencyRanks _MinimumRank = Proficiency.ProficiencyRanks.Master;
        private bool _Excluded = false;

        public CharacterAttackRankRequirement()
            : this(null)
        {
        }

        public CharacterAttackRankRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Attack Rank", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MinimumRank = (Proficiency.ProficiencyRanks)BR.ReadByte();
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_MinimumRank);
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            PlayerCharacter Attacker = Params.BattleContext.Self;
            bool HasRank = PracticeMath.GetWeaponProficiencyRank(Attacker, OverworldEncounter.GetEncounterStrikeWeapon(Attacker)) >= _MinimumRank;
            return HasRank != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterAttackRankRequirement NewRequirement = new CharacterAttackRankRequirement(Params);
            NewRequirement._MinimumRank = _MinimumRank;
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterAttackRankRequirement CopyRequirement = (CharacterAttackRankRequirement)Copy;
            _MinimumRank = CopyRequirement._MinimumRank;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Character")]
        [Description("The lowest rank.")]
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

        [Category("Character")]
        [Description("True for a character with a lower rank.")]
        [DefaultValue(false)]
        public bool Excluded
        {
            get
            {
                return _Excluded;
            }

            set
            {
                _Excluded = value;
            }
        }

        #endregion
    }
}
