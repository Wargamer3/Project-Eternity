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
            PlayerCharacter Attacker = Params.BattleContext.Self;
            int Strength = Attacker.STR - Attacker.Combat.StatusPenalty("STR");
            // A negative modifier applies in full.
            if (Strength < 0)
            {
                Params.BattleContext.Roll.DamageAbility = Strength;
            }
            else
            {
                Params.BattleContext.Roll.DamageAbility = Strength / 2;
            }

            return "Half Strength on the damage";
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
