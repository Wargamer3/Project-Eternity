using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SelfDamageAfterHitEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Self Damage After Hit";

        private int _Percent = 30;
        private bool _UntilEnchantRemoved;

        public SelfDamageAfterHitEffect()
            : base(Name, false)
        {
        }

        public SelfDamageAfterHitEffect(SorcererStreetBattleParams Params)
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

        protected override string DoExecuteSorcererStreetEffect()
        {
            CreatureCard Creature = LocalContext.SelfCreature.Creature;
            Enchant SourceEnchant = null;
            if (UntilEnchantRemoved)
            {
                SourceEnchant = Creature.Enchant;
            }
            SetSelfDamageAfterHitModifier(Creature, LocalContext.EffectActivationPhase, Percent, SourceEnchant);
            return "Self damage after hit: " + Percent + "%";
        }

        public static void SetSelfDamageAfterHitModifier(CreatureCard Creature, SorcererStreetBattleContext.EffectActivationPhases Phase, int Percent, Enchant SourceEnchant)
        {
            CardAbilities Abilities = Creature.GetCurrentAbilities(Phase);
            Abilities.SelfDamageAfterHitPercent = Percent;
            Abilities.SelfDamageAfterHitSource = SourceEnchant;
        }

        protected override BaseEffect DoCopy()
        {
            return new SelfDamageAfterHitEffect(Params) { Percent = Percent, UntilEnchantRemoved = UntilEnchantRemoved };
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SelfDamageAfterHitEffect Source = (SelfDamageAfterHitEffect)Copy;
            Percent = Source.Percent;
            UntilEnchantRemoved = Source.UntilEnchantRemoved;
        }

        #region Properties

        [Category("Effect")]
        [Description("Percentage of the non-scroll damage it dealt that the attacker takes after its hit and any reflection.")]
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

        [Category("Effect")]
        [Description("End this modifier when the creature's current enchant is removed or replaced.")]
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
