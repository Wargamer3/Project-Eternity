using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The proficiency of the creature with the weapon the spell is cast on is at least the rank, as an object that remembers those who used it. Runs at the Refresh
    // Passive Bonuses moment.
    public sealed class PassiveEnchantedWeaponTrainingEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Enchanted Weapon Training";

        private Proficiency.ProficiencyRanks _Rank = Proficiency.ProficiencyRanks.Trained;

        public PassiveEnchantedWeaponTrainingEffect()
            : base(Name, false)
        {
        }

        public PassiveEnchantedWeaponTrainingEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Rank = (Proficiency.ProficiencyRanks)BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Rank);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            EnchantedWeapon TrainedWeapon = Params.SpellCastContext.LastingSpell.EnchantedWeapon;
            Params.BattleContext.Self.Combat.AddWeaponTraining(new WeaponTraining(TrainedWeapon.HeldWeapon, _Rank));
            return "Weapon training " + _Rank;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveEnchantedWeaponTrainingEffect NewEffect = new PassiveEnchantedWeaponTrainingEffect(Params);
            NewEffect._Rank = _Rank;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveEnchantedWeaponTrainingEffect CopyEffect = (PassiveEnchantedWeaponTrainingEffect)Copy;
            _Rank = CopyEffect._Rank;
        }

        #region Properties

        [Category("Proficiency")]
        [Description("The rank with the weapon, unless the creature has a better one.")]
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

        #endregion
    }
}
