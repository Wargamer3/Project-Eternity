using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class DamageAbilityCreatureEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Damage Ability Creature";

        private const long GoldPerHP = 2;

        private int _Damage = 20;

        public DamageAbilityCreatureEffect()
            : this(null)
        {
        }

        public DamageAbilityCreatureEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Damage = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Damage);
        }

        public override bool CanActivate()
        {
            return true;
        }

        public override bool PreviewForAI()
        {
            AIEffectPreview Preview = Params.AIEffectPreview;
            if (Preview.SpellContext == null)
            {
                return false;
            }

            TerritoryAbilitySource TerritoryAbility = Preview.SpellContext.TerritoryAbility;
            long HPLossGoldEstimate = _Damage * GoldPerHP;
            if (TerritoryAbility.AbilityCreature.CurrentHP <= _Damage)
            {
                HPLossGoldEstimate = Math.Max(TerritoryAbility.Terrain.BaseValue, TerritoryAbility.Terrain.CurrentValue);
            }

            Preview.SpellWideEstimates.SetSourceLossGoldEstimate(HPLossGoldEstimate);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            CreatureCard AbilityCreature = LocalContext.SpellContext.TerritoryAbility.AbilityCreature;
            AbilityCreature.CurrentHP -= _Damage;
            if (AbilityCreature.CurrentHP <= 0)
            {
                AbilityCreature.SacrificeAfterSpell = true;
            }

            return "HP-" + _Damage;
        }

        protected override BaseEffect DoCopy()
        {
            DamageAbilityCreatureEffect NewEffect = new DamageAbilityCreatureEffect(Params);
            NewEffect.DoCopyMembers(this);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            DamageAbilityCreatureEffect SourceEffect = (DamageAbilityCreatureEffect)Copy;
            _Damage = SourceEffect._Damage;
        }

        #region Properties

        [Category("Effects")]
        [Description("HP lost by the creature that uses the territory ability.")]
        [DefaultValue(20)]
        public int Damage
        {
            get
            {
                return _Damage;
            }
            set
            {
                _Damage = value;
            }
        }

        #endregion
    }
}
