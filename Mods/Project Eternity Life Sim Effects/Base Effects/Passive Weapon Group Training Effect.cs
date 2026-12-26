using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character uses the simple and martial weapons of some groups as well as the weapons it is best with.
    public sealed class PassiveWeaponGroupTrainingEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Weapon Group Training";

        private string _WeaponGroups = "Bomb|Firearm";

        public PassiveWeaponGroupTrainingEffect()
            : base(Name, false)
        {
        }

        public PassiveWeaponGroupTrainingEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _WeaponGroups = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_WeaponGroups);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter WeaponUser = Params.BattleContext.Self;
            List<Weapon.WeaponCategories> ListWeaponCategory = new List<Weapon.WeaponCategories>();
            ListWeaponCategory.Add(Weapon.WeaponCategories.Simple);
            ListWeaponCategory.Add(Weapon.WeaponCategories.Martial);
            Proficiency.ProficiencyRanks BestRank = PracticeMath.GetBestWeaponRank(WeaponUser);
            foreach (Weapon.WeaponGroups TrainedGroup in WeaponFamiliarity.ReadGroups(_WeaponGroups))
            {
                WeaponUser.Combat.AddWeaponTraining(new WeaponTraining(ListWeaponCategory, TrainedGroup, new List<string>(), BestRank));
            }

            return "Weapon group training " + BestRank;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveWeaponGroupTrainingEffect NewEffect = new PassiveWeaponGroupTrainingEffect(Params);
            NewEffect._WeaponGroups = _WeaponGroups;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveWeaponGroupTrainingEffect CopyEffect = (PassiveWeaponGroupTrainingEffect)Copy;
            _WeaponGroups = CopyEffect._WeaponGroups;
        }

        #region Properties

        [Category("Weapon")]
        [Description("The groups, separated by |.")]
        [DefaultValue("Bomb|Firearm")]
        public string WeaponGroups
        {
            get
            {
                return _WeaponGroups;
            }

            set
            {
                _WeaponGroups = value;
            }
        }

        #endregion
    }
}
