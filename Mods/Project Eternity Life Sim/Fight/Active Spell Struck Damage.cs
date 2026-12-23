using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The damage added to the Strikes that hit a creature an active spell affects, as those of a terror that makes each wound hurt more.
    public sealed class ActiveSpellStruckDamage
    {
        // Hit for damage each hit adds, Persistent for persistent damage. Its type is empty for the type of the Strike.
        public readonly DamagePacket AddedDamage;
        public readonly ActiveSpellMarkModifier.Beneficiaries Striker;
        // The condition the creature must have for the damage to be added, as one only a failed save gives. Empty for none.
        public readonly string NeededConditionName;
        // The least damage the Strike must deal, and the types, separated by |, one of which it must deal. Empty for any.
        public readonly int MinimumDamage;
        public readonly string StrikeDamageTypes;
        public readonly bool OncePerRound;
        // The spell ends for the creature once a Strike added the damage.
        public readonly bool EndsSpell;
        private int LastRound;

        public ActiveSpellStruckDamage(DamagePacket AddedDamage, ActiveSpellMarkModifier.Beneficiaries Striker, string NeededConditionName, int MinimumDamage, string StrikeDamageTypes, bool OncePerRound, bool EndsSpell)
        {
            this.AddedDamage = AddedDamage;
            this.Striker = Striker;
            this.NeededConditionName = NeededConditionName;
            this.MinimumDamage = MinimumDamage;
            this.StrikeDamageTypes = StrikeDamageTypes;
            this.OncePerRound = OncePerRound;
            this.EndsSpell = EndsSpell;
            LastRound = 0;
        }

        public bool AddsTo(PlayerCharacter SpellUser, PlayerCharacter Attacker, PlayerCharacter Target, int Damage, string DamageType, int Round)
        {
            if (Damage < MinimumDamage || (OncePerRound && LastRound == Round) || !ActiveSpellMarkModifier.Helps(Striker, SpellUser, Attacker))
            {
                return false;
            }

            if (NeededConditionName.Length > 0 && Target.Combat.FindCondition(NeededConditionName) == null)
            {
                return false;
            }

            return StrikeDamageTypes.Length == 0 || DamageTypeGroups.CoversAny(StrikeDamageTypes, DamageType);
        }

        public void NoteAdded(int Round)
        {
            LastRound = Round;
        }

        // The damage for a Strike of the type.
        public DamagePacket CreateDamage(string DamageType)
        {
            DamagePacket StruckDamage = AddedDamage.CopyDice();
            if (StruckDamage.Type.Length == 0)
            {
                StruckDamage.Type = DamageType;
            }

            return StruckDamage;
        }
    }
}
