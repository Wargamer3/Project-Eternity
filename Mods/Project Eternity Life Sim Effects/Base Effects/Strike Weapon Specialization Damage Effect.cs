using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Adds damage to the Strike from the proficiency rank of the character with its weapon. Only the highest specialization applies.
    public sealed class StrikeWeaponSpecializationDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Weapon Specialization Damage";

        private byte _ExpertDamage = 0;
        private byte _MasterDamage = 0;
        private byte _LegendaryDamage = 0;

        public StrikeWeaponSpecializationDamageEffect()
            : base(Name, false)
        {
        }

        public StrikeWeaponSpecializationDamageEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ExpertDamage = BR.ReadByte();
            _MasterDamage = BR.ReadByte();
            _LegendaryDamage = BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ExpertDamage);
            BW.Write(_MasterDamage);
            BW.Write(_LegendaryDamage);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            StrikeRoll Roll = Params.BattleContext.Roll;
            // Printed damage, as a battle form's, is the full damage: the character's specialization is not added to it.
            if (Roll.Weapon != null && Roll.Weapon.HasPrintedAttackBonus)
            {
                return "Weapon specialization 0";
            }

            int Damage = 0;
            switch (PracticeMath.GetWeaponProficiencyRank(Roll.Who, Roll.Weapon))
            {
                case Proficiency.ProficiencyRanks.Expert:
                    Damage = _ExpertDamage;
                    break;

                case Proficiency.ProficiencyRanks.Master:
                    Damage = _MasterDamage;
                    break;

                case Proficiency.ProficiencyRanks.Legendary:
                    Damage = _LegendaryDamage;
                    break;
            }

            Roll.WeaponSpecializationDamage = Math.Max(Roll.WeaponSpecializationDamage, Damage);

            return "Weapon specialization " + Damage;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeWeaponSpecializationDamageEffect NewEffect = new StrikeWeaponSpecializationDamageEffect(Params);

            NewEffect._ExpertDamage = _ExpertDamage;
            NewEffect._MasterDamage = _MasterDamage;
            NewEffect._LegendaryDamage = _LegendaryDamage;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeWeaponSpecializationDamageEffect CopyEffect = (StrikeWeaponSpecializationDamageEffect)Copy;

            _ExpertDamage = CopyEffect._ExpertDamage;
            _MasterDamage = CopyEffect._MasterDamage;
            _LegendaryDamage = CopyEffect._LegendaryDamage;
        }

        #region Properties

        [Category("Strike")]
        [Description("Additional damage with an Expert weapon or unarmed attack.")]
        [DefaultValue(typeof(byte), "0")]
        public byte ExpertDamage
        {
            get
            {
                return _ExpertDamage;
            }
            set
            {
                _ExpertDamage = value;
            }
        }

        [Category("Strike")]
        [Description("Additional damage with a Master weapon or unarmed attack.")]
        [DefaultValue(typeof(byte), "0")]
        public byte MasterDamage
        {
            get
            {
                return _MasterDamage;
            }
            set
            {
                _MasterDamage = value;
            }
        }

        [Category("Strike")]
        [Description("Additional damage with a Legendary weapon or unarmed attack.")]
        [DefaultValue(typeof(byte), "0")]
        public byte LegendaryDamage
        {
            get
            {
                return _LegendaryDamage;
            }
            set
            {
                _LegendaryDamage = value;
            }
        }

        #endregion
    }
}
