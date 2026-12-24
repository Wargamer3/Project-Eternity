using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the attacker has the proficiency rank with the weapon of the Strike, or a better one.
    public sealed class StrikeWeaponProficiencyRankRequirement : LifeSimRequirement
    {
        private Proficiency.ProficiencyRanks _MinimumRank = Proficiency.ProficiencyRanks.Expert;

        public StrikeWeaponProficiencyRankRequirement()
            : this(null)
        {
        }

        public StrikeWeaponProficiencyRankRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Weapon Proficiency Rank", Params)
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
            StrikeRoll Roll = Params.BattleContext.Roll;

            return PracticeMath.GetWeaponProficiencyRank(Roll.Who, Roll.Weapon) >= _MinimumRank;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeWeaponProficiencyRankRequirement NewRequirement = new StrikeWeaponProficiencyRankRequirement(Params);

            NewRequirement._MinimumRank = _MinimumRank;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            StrikeWeaponProficiencyRankRequirement CopyRequirement = (StrikeWeaponProficiencyRankRequirement)Copy;

            _MinimumRank = CopyRequirement._MinimumRank;
        }

        #region Properties

        [Category("Strike")]
        [Description("Lowest rank of the attacker with the weapon.")]
        [DefaultValue(Proficiency.ProficiencyRanks.Expert)]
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
