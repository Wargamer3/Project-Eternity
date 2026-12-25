using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Adds the damage of a weapon specialization to the Strike: how much for each proficiency rank is up to the rules of the world. Only the highest specialization applies.
    public sealed class StrikeWeaponSpecializationDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Weapon Specialization Damage";

        private bool _IsGreater = false;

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
            _IsGreater = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_IsGreater);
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

            int Damage = LifeSimCharacterParams.Rules.GetSpecializationDamage(PracticeMath.GetWeaponProficiencyRank(Roll.Who, Roll.Weapon), _IsGreater);
            Roll.WeaponSpecializationDamage = Math.Max(Roll.WeaponSpecializationDamage, Damage);

            return "Weapon specialization " + Damage;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeWeaponSpecializationDamageEffect NewEffect = new StrikeWeaponSpecializationDamageEffect(Params);

            NewEffect._IsGreater = _IsGreater;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeWeaponSpecializationDamageEffect CopyEffect = (StrikeWeaponSpecializationDamageEffect)Copy;

            _IsGreater = CopyEffect._IsGreater;
        }

        #region Properties

        [Category("Strike")]
        [Description("The damage of the greater specialization instead of the first one.")]
        [DefaultValue(false)]
        public bool IsGreater
        {
            get
            {
                return _IsGreater;
            }

            set
            {
                _IsGreater = value;
            }
        }

        #endregion
    }
}
