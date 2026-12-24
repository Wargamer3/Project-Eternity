using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // When the Strike fails, and doesn't critically fail, it deals what a hit with the other of the two melee weapons its attacker wields would, without any of its dice. Runs
    // at the Before Strike Roll moment.
    public sealed class StrikeFailureOtherWeaponDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Failure Other Weapon Damage";

        public StrikeFailureOtherWeaponDamageEffect()
            : base(Name, false)
        {
        }

        public StrikeFailureOtherWeaponDamageEffect(LifeSimCharacterParams Params)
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
            return Params.BattleContext.Self.Combat.CombatEncounter != null && Params.BattleContext.Opponent != null;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Striker = Params.BattleContext.Self;
            PlayerCharacter StruckCreature = Params.BattleContext.Opponent;
            StrikeRoll Roll = Params.BattleContext.Roll;
            foreach (Weapon PairedWeapon in WeaponGrip.GetMeleePair(Striker))
            {
                if (PairedWeapon != Roll.Weapon)
                {
                    PairedWeapon.EnsureTraits();
                    Roll.ListFailureDamage.AddRange(Striker.Combat.CombatEncounter.Fight.Strikes.GetFlatHitDamage(Striker, StruckCreature, PairedWeapon));
                }
            }

            // The hit of the other weapon was a roll of its own.
            Params.BattleContext.Self = Striker;
            Params.BattleContext.Opponent = StruckCreature;
            Params.BattleContext.Roll = Roll;
            return "Grazes with the other weapon";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeFailureOtherWeaponDamageEffect NewEffect = new StrikeFailureOtherWeaponDamageEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
