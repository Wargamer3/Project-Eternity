using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The attacker adds its Dexterity modifier to the damage instead of its Strength modifier when it is higher. Runs at the Before Strike Roll moment.
    public sealed class StrikeDexterityDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Dexterity Damage";

        public StrikeDexterityDamageEffect()
            : base(Name, false)
        {
        }

        public StrikeDexterityDamageEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void Save(BinaryWriter BW)
        {
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            StrikeRoll Roll = Params.BattleContext.Roll;
            int Dexterity = Params.BattleContext.Self.DEX;
            if (Dexterity > Roll.DamageAbility)
            {
                Roll.DamageAbility = Dexterity;
                Roll.AddsDexterityToDamage = true;
            }

            return "Dexterity on the damage";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeDexterityDamageEffect NewEffect = new StrikeDexterityDamageEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
