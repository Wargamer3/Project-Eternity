using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SelfDamageBeforeAttackEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Self Damage Before Attack";

        private int _Percent = 30;
        private bool _UntilEnchantRemoved;

        public SelfDamageBeforeAttackEffect()
            : base(Name, false)
        {
        }

        public SelfDamageBeforeAttackEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            Percent = BR.ReadInt32();
            UntilEnchantRemoved = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(Percent);
            BW.Write(UntilEnchantRemoved);
        }

        public override bool CanActivate()
        {
            return Percent >= 0;
        }

        protected override string DoExecuteEffect()
        {
            CreatureCard Creature = LocalContext.SelfCreature.Creature;
            Enchant SourceEnchant = null;
            if (UntilEnchantRemoved)
            {
                SourceEnchant = Creature.Enchant;
            }
            SetSelfDamageBeforeAttackModifier(Creature, LocalContext.EffectActivationPhase, Percent, SourceEnchant);
            return "Self damage before attack: " + Percent + "%";
        }

        public static void SetSelfDamageBeforeAttackModifier(CreatureCard Creature, SorcererStreetBattleContext.EffectActivationPhases Phase, int Percent, Enchant SourceEnchant)
        {
            CardAbilities Abilities = Creature.GetCurrentAbilities(Phase);
            Abilities.SelfDamageBeforeAttackPercent = Percent;
            Abilities.SelfDamageBeforeAttackSource = SourceEnchant;
        }

        protected override BaseEffect DoCopy()
        {
            return new SelfDamageBeforeAttackEffect(Params) { Percent = Percent, UntilEnchantRemoved = UntilEnchantRemoved };
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SelfDamageBeforeAttackEffect Source = (SelfDamageBeforeAttackEffect)Copy;
            Percent = Source.Percent;
            UntilEnchantRemoved = Source.UntilEnchantRemoved;
        }

        #region Properties

        [Category("Effect"), Description("Percentage of non-scroll damage inflicted on the attacker before its attack lands.")]
        [DefaultValue(30)]
        public int Percent
        {
            get
            {
                return _Percent;
            }
            set
            {
                _Percent = value;
            }
        }

        [Category("Effect"), Description("End this modifier when the creature's current enchant is removed or replaced.")]
        [DefaultValue(false)]
        public bool UntilEnchantRemoved
        {
            get
            {
                return _UntilEnchantRemoved;
            }
            set
            {
                _UntilEnchantRemoved = value;
            }
        }

        #endregion
    }
}
