using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Damages the creature stationed on the land of the effect.
    /// </summary>
    public sealed class DamageLandCreatureEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Damage Land Creature";

        private int _Damage = 20;

        public DamageLandCreatureEffect()
            : this(null)
        {
        }

        public DamageLandCreatureEffect(SorcererStreetBattleParams Params)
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

        protected override string DoExecuteSorcererStreetEffect()
        {
            TerrainSorcererStreet TargetLand = LocalContext.ActiveTerrain;
            CreatureCard LandCreature = TargetLand.DefendingCreature;
            if (LandCreature == null || LandCreature.IsProtectedFromDamage(LocalContext.EffectActivationPhase))
            {
                return null;
            }

            int Damage = DealDamageEffect.GetSpellDamage(_Damage, Params.Map.GetGlobalCreatureAbilities().SpellDamageReduction);
            LandCreature.CurrentHP = Math.Max(0, LandCreature.CurrentHP - Damage);
            if (LandCreature.CurrentHP == 0)
            {
                Params.Map.KillCreature(TargetLand);
            }

            Params.Map.UpdateTotalMagic();
            return "HP-" + Damage;
        }

        protected override BaseEffect DoCopy()
        {
            DamageLandCreatureEffect NewEffect = new DamageLandCreatureEffect(Params);
            NewEffect.DoCopyMembers(this);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            DamageLandCreatureEffect Source = (DamageLandCreatureEffect)Copy;
            _Damage = Source._Damage;
        }

        #region Properties

        [Category("Effects")]
        [Description("The damage the creature receives.")]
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
