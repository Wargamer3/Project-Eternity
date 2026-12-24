using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The weapons a creature made Strikes with since its last turn started, its reactions included, for what adds to its first Strike each round, and the creatures it
    // attacked and hit. All its unarmed attacks count as one weapon. The last creature it attacked is kept longer, until it attacks another one.
    public sealed class RoundStrikes
    {
        private readonly List<Weapon> ListUsedWeapon;
        private readonly List<PlayerCharacter> ListAttackedCreature;
        private readonly List<CountedHit> ListHit;
        private bool HasUsedUnarmedAttack;
        // The last creature it attacked, kept from one turn to the next. Null while it attacked none.
        public PlayerCharacter LastAttackedCreature;

        public RoundStrikes()
        {
            ListUsedWeapon = new List<Weapon>();
            ListAttackedCreature = new List<PlayerCharacter>();
            ListHit = new List<CountedHit>();
        }

        public void Clear()
        {
            ListUsedWeapon.Clear();
            ListAttackedCreature.Clear();
            ListHit.Clear();
            HasUsedUnarmedAttack = false;
        }

        // An attack other than a Strike, as a spell attack or a Trip, was made against the creature.
        public void NoteAttack(PlayerCharacter AttackedCreature)
        {
            LastAttackedCreature = AttackedCreature;
            if (!ListAttackedCreature.Contains(AttackedCreature))
            {
                ListAttackedCreature.Add(AttackedCreature);
            }
        }

        // Tells the roll how many Strikes hit its target before this one, then counts it.
        public void CountHit(StrikeRoll Roll, PlayerCharacter Target)
        {
            Roll.EarlierHitsOnTarget = 0;
            foreach (CountedHit EarlierHit in ListHit)
            {
                if (EarlierHit.Target == Target)
                {
                    Roll.EarlierHitsOnTarget++;
                }
            }

            ListHit.Add(new CountedHit(Target, Roll.IsRanged()));
        }

        public bool HasAttacked(PlayerCharacter Creature)
        {
            return ListAttackedCreature.Contains(Creature);
        }

        // How many Strikes hit the creature since the attacker's turn started.
        public int GetHits(PlayerCharacter Target, bool RangedOnly)
        {
            int Hits = 0;
            foreach (CountedHit MadeHit in ListHit)
            {
                if (MadeHit.Target == Target && (MadeHit.IsRanged || !RangedOnly))
                {
                    Hits++;
                }
            }

            return Hits;
        }

        // Tells the roll whether its Strike is the first of the round, and the first attack against its target, then counts it.
        public void Count(StrikeRoll Roll, PlayerCharacter Target)
        {
            Roll.IsFirstAttackOnTarget = !ListAttackedCreature.Contains(Target);
            NoteAttack(Target);
            Roll.IsFirstStrikeOfRound = !HasUsedUnarmedAttack && ListUsedWeapon.Count == 0;
            if (Roll.Weapon.WeaponCategory == Weapon.WeaponCategories.Unarmed)
            {
                Roll.IsFirstStrikeOfRoundWithWeapon = !HasUsedUnarmedAttack;
                HasUsedUnarmedAttack = true;
                return;
            }

            Roll.IsFirstWeaponStrikeOfRound = ListUsedWeapon.Count == 0;
            Roll.IsFirstStrikeOfRoundWithWeapon = !ListUsedWeapon.Contains(Roll.Weapon);
            if (Roll.IsFirstStrikeOfRoundWithWeapon)
            {
                ListUsedWeapon.Add(Roll.Weapon);
            }
        }

        private sealed class CountedHit
        {
            public readonly PlayerCharacter Target;
            public readonly bool IsRanged;

            public CountedHit(PlayerCharacter Target, bool IsRanged)
            {
                this.Target = Target;
                this.IsRanged = IsRanged;
            }
        }
    }
}
