using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class StrikeHalfStrengthDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Half Strength Damage";

        public StrikeHalfStrengthDamageEffect()
            : base(Name, false)
        {
        }

        public StrikeHalfStrengthDamageEffect(LifeSimCharacterParams Params)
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
            PlayerCharacter Attacker = Params.BattleContext.Self;
            Roll.DamageAbility = GetStrengthDamage(Attacker.STR - Attacker.Combat.StatusPenalty("STR"));
            // Printed bestiary damage already holds the ability. Only what a status penalty takes off is left.
            if (Roll.Weapon.HasPrintedAttackBonus)
            {
                Roll.DamageAbility -= GetStrengthDamage(Attacker.STR);
            }

            return "Half Strength on the damage";
        }

        private static int GetStrengthDamage(int Strength)
        {
            // A negative modifier applies in full.
            if (Strength < 0)
            {
                return Strength;
            }

            return Strength / 2;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeHalfStrengthDamageEffect NewEffect = new StrikeHalfStrengthDamageEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
