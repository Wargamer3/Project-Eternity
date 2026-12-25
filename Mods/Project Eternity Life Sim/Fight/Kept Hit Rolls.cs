using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The hit rolls the AI prepared to estimate damage while it plans one action: nothing in the fight changes in between, and it asks for the same ones many times.
    public sealed class KeptHitRolls
    {
        private readonly Dictionary<PlayerCharacter, Dictionary<Weapon, StrikeRoll>> DicRollByWeaponByAttacker;
        private bool IsKeeping;

        public KeptHitRolls()
        {
            DicRollByWeaponByAttacker = new Dictionary<PlayerCharacter, Dictionary<Weapon, StrikeRoll>>();
        }

        public void StartKeeping()
        {
            DicRollByWeaponByAttacker.Clear();
            IsKeeping = true;
        }

        public void StopKeeping()
        {
            DicRollByWeaponByAttacker.Clear();
            IsKeeping = false;
        }

        // Null when it was not prepared during this plan.
        public StrikeRoll GetRoll(PlayerCharacter Attacker, Weapon StrikeWeapon)
        {
            Dictionary<Weapon, StrikeRoll> DicRollByWeapon;
            StrikeRoll KeptRoll;
            if (DicRollByWeaponByAttacker.TryGetValue(Attacker, out DicRollByWeapon) && DicRollByWeapon.TryGetValue(StrikeWeapon, out KeptRoll))
            {
                return KeptRoll;
            }

            return null;
        }

        public void Keep(PlayerCharacter Attacker, Weapon StrikeWeapon, StrikeRoll PreparedRoll)
        {
            if (!IsKeeping)
            {
                return;
            }

            if (!DicRollByWeaponByAttacker.ContainsKey(Attacker))
            {
                DicRollByWeaponByAttacker.Add(Attacker, new Dictionary<Weapon, StrikeRoll>());
            }

            DicRollByWeaponByAttacker[Attacker][StrikeWeapon] = PreparedRoll;
        }
    }
}
