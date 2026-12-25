using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strike deals the damage type that harms its target the most, its own or one of these, as an attack of two energies.
    public sealed class StrikeBestDamageTypeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Best Damage Type";

        private string _DamageTypes = "Fire";

        public StrikeBestDamageTypeEffect()
            : base(Name, false)
        {
        }

        public StrikeBestDamageTypeEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageTypes = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageTypes);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            StrikeRoll Roll = Params.BattleContext.Roll;
            CharacterCombat TargetCombat = Params.BattleContext.Opponent.Combat;
            string BestType = Roll.DamageType;
            foreach (string DamageType in _DamageTypes.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (GetAddedDamage(TargetCombat, DamageType) > GetAddedDamage(TargetCombat, BestType))
                {
                    BestType = DamageType;
                }
            }

            Roll.DamageType = BestType;
            return BestType + " damage";
        }

        // What the weakness of the creature to the type adds, less what its resistance takes. An immunity takes everything.
        private static int GetAddedDamage(CharacterCombat TargetCombat, string DamageType)
        {
            if (TargetCombat.IsImmune(DamageType))
            {
                return int.MinValue;
            }

            return TargetCombat.Weakness(DamageType) - TargetCombat.Resistance(DamageType);
        }

        protected override BaseEffect DoCopy()
        {
            StrikeBestDamageTypeEffect NewEffect = new StrikeBestDamageTypeEffect(Params);
            NewEffect._DamageTypes = _DamageTypes;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeBestDamageTypeEffect CopyEffect = (StrikeBestDamageTypeEffect)Copy;
            _DamageTypes = CopyEffect._DamageTypes;
        }

        #region Properties

        [Category("Damage")]
        [Description("Damage types the attack can also deal, separated by |.")]
        [DefaultValue("Fire")]
        public string DamageTypes
        {
            get
            {
                return _DamageTypes;
            }

            set
            {
                _DamageTypes = value;
            }
        }

        #endregion
    }
}
