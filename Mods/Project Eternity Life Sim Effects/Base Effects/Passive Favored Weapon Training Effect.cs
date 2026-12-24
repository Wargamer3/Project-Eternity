using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character has at least the rank with the weapons its deity favors, or the rank of another proficiency when that one is better. Runs at the Refresh Passive Bonuses
    // moment.
    public sealed class PassiveFavoredWeaponTrainingEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Favored Weapon Training";

        private Proficiency.ProficiencyRanks _Rank = Proficiency.ProficiencyRanks.Trained;
        private string _ProficiencySource = "";

        public PassiveFavoredWeaponTrainingEffect()
            : base(Name, false)
        {
        }

        public PassiveFavoredWeaponTrainingEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Rank = (Proficiency.ProficiencyRanks)BR.ReadByte();
            _ProficiencySource = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Rank);
            BW.Write(_ProficiencySource);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Devotee = Params.BattleContext.Self;
            Proficiency.ProficiencyRanks TrainingRank = _Rank;
            ProficiencyLink SourceProficiency;
            if (Devotee.DicProficiencyLevelByName.TryGetValue(_ProficiencySource, out SourceProficiency) && SourceProficiency.ProficiencyRank > TrainingRank)
            {
                TrainingRank = SourceProficiency.ProficiencyRank;
            }

            Devotee.Combat.AddWeaponTraining(new WeaponTraining(Devotee.Deity, TrainingRank));

            return "Favored weapon training " + TrainingRank;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveFavoredWeaponTrainingEffect NewEffect = new PassiveFavoredWeaponTrainingEffect(Params);

            NewEffect._Rank = _Rank;
            NewEffect._ProficiencySource = _ProficiencySource;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveFavoredWeaponTrainingEffect CopyEffect = (PassiveFavoredWeaponTrainingEffect)Copy;

            _Rank = CopyEffect._Rank;
            _ProficiencySource = CopyEffect._ProficiencySource;
        }

        #region Properties

        [Category("Weapon Training")]
        [Description("Lowest rank of the character with the weapons its deity favors.")]
        [DefaultValue(Proficiency.ProficiencyRanks.Trained)]
        public Proficiency.ProficiencyRanks Rank
        {
            get
            {
                return _Rank;
            }
            set
            {
                _Rank = value;
            }
        }

        [Category("Weapon Training")]
        [Description("Proficiency whose rank also applies to those weapons when it is better, such as Martial. Empty for none.")]
        [DefaultValue("")]
        public string ProficiencySource
        {
            get
            {
                return _ProficiencySource;
            }
            set
            {
                _ProficiencySource = value;
            }
        }

        #endregion
    }
}
