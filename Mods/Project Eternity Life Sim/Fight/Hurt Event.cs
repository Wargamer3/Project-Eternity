using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A loss of Hit Points a creature takes in a fight, as from damage: what it would do while the creatures are asked about it (EncounterHurt), which their
    /// reactions can change, and once taken, what it did.
    /// </summary>
    public sealed class HurtEvent
    {
        public readonly PlayerCharacter Target;
        // The creature the hurt comes from. Null for a hurt from no creature, as a fall.
        public readonly PlayerCharacter Source;
        public readonly bool Nonlethal;
        // How much the dying condition goes up when the hurt brings the creature to 0 Hit Points or hurts it there, as 2 for a critical hit.
        public readonly int DyingIncrease;
        public readonly int HardnessDivisor;
        // False for a hurt that gives no flat check to end conditions such as confused.
        public readonly bool AllowsDamageFlatCheck;
        // A creature the hurt brings to 0 Hit Points dies, as from a death effect.
        public readonly bool KillsAtZeroHitPoints;
        // The spell the hurt comes from. Null for any other.
        public ActiveSpell SourceSpell;
        // The hurt ignores the creature's Hardness when it is no more than this, as a jet that pierces it. 0 for none.
        public int IgnoredHardness;
        // The damage still to take: a reaction can give part of it to another creature.
        public int Damage;
        // The Hit Points a reaction leaves the creature at least, as 1. 0 when none does.
        public int MinimumHitPoints;
        // The part of another creature's hurt a spell has its user take: no spell shares it further.
        public bool IsShared;
        // What each type of the damage left the creature after its resistances. Empty for a hurt without a type, as a fall.
        public Dictionary<string, int> DicDamageByType;
        // The Hit Points the creature regains once it took the hurt.
        public readonly List<HurtHealing> ListHealing;
        // What spells give it for a time then.
        public readonly List<HurtLateOutcome> ListLateOutcome;
        // Once taken: the damage it dealt past the creature's hardness, whether it brought the creature to 0 Hit Points, and what would kill it.
        public bool IsTaken;
        public int DamageDealt;
        // The damage it couldn't deal because of the Hit Points a reaction left the creature.
        public int AbsorbedDamage;
        public bool ReducedToZeroHitPoints;
        public CreatureDeath.DeathCauses DeathCause;

        public HurtEvent(PlayerCharacter Target, PlayerCharacter Source, int Damage, bool Nonlethal, int DyingIncrease, int HardnessDivisor, bool AllowsDamageFlatCheck,
            bool KillsAtZeroHitPoints)
        {
            this.Target = Target;
            this.Source = Source;
            this.Damage = Damage;
            this.Nonlethal = Nonlethal;
            this.DyingIncrease = DyingIncrease;
            this.HardnessDivisor = HardnessDivisor;
            this.AllowsDamageFlatCheck = AllowsDamageFlatCheck;
            this.KillsAtZeroHitPoints = KillsAtZeroHitPoints;
            DeathCause = CreatureDeath.DeathCauses.None;
            DicDamageByType = new Dictionary<string, int>();
            ListHealing = new List<HurtHealing>();
            ListLateOutcome = new List<HurtLateOutcome>();
        }

        // The damage the hurt deals past the creature's hardness: what it dealt once taken, what it would deal while the creatures are still asked about it.
        public int GetDamageDealt()
        {
            if (IsTaken)
            {
                return DamageDealt;
            }

            return FightRoll.GetDamageAfterHardness(this);
        }
    }
}
