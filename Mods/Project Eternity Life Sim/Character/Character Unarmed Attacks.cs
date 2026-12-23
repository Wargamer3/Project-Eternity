using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The attacks a creature makes with its body besides the weapons it holds: those its spells give it, as claws of ice, its fist or the attack that replaces it, and
    // those of its ancestry or its traits, as jaws. In a battle form, only the form's attacks count (CharacterBattleForm).
    public sealed class CharacterUnarmedAttacks
    {
        private readonly PlayerCharacter Character;

        public CharacterUnarmedAttacks(PlayerCharacter Character)
        {
            this.Character = Character;
        }

        // The attacks the character can Strike with now.
        public List<Weapon> GetWeapons()
        {
            List<Weapon> ListAttack = new List<Weapon>();
            if (Character.BattleForm.HasForm())
            {
                return ListAttack;
            }

            foreach (ActiveSpell AffectingSpell in Character.ActiveSpells.GetAffectingSpells())
            {
                foreach (GivenUnarmedAttack GivenAttack in AffectingSpell.ListUnarmedAttack)
                {
                    if (!GivenAttack.Rules.ReplacesFist && (!GivenAttack.Rules.NeedsFreeHand || Character.Combat.GetFreeHandCount() > 0))
                    {
                        AddAttack(ListAttack, GivenAttack.AttackWeapon);
                    }
                }
            }

            if (Character.Combat.UnarmedAttack != null)
            {
                AddAttack(ListAttack, Character.Combat.UnarmedAttack);
            }

            foreach (NaturalAttack OwnedAttack in Character.ListNaturalAttack)
            {
                AddAttack(ListAttack, OwnedAttack.GetWeapon());
            }

            return ListAttack;
        }

        // The attacks the AI weighs against the weapon it uses: a plain fist is only for a creature that holds none.
        public List<Weapon> GetAIWeapons()
        {
            List<Weapon> ListAttack = GetWeapons();
            if (Character.Combat.UnarmedAttack != null && !IsSpellAttack(Character.Combat.UnarmedAttack))
            {
                ListAttack.Remove(Character.Combat.UnarmedAttack);
            }

            return ListAttack;
        }

        // A companion holds its natural attacks as weapons: they aren't listed twice.
        private void AddAttack(List<Weapon> ListAttack, Weapon AddedAttack)
        {
            if (!FightRoll.WeaponsOf(Character).Contains(AddedAttack) && Character.Combat.AllowsStrike(AddedAttack))
            {
                ListAttack.Add(AddedAttack);
            }
        }

        // Null for an attack no spell gives.
        private SpellUnarmedAttack GetSpellAttack(Weapon Attack)
        {
            foreach (ActiveSpell AffectingSpell in Character.ActiveSpells.GetAffectingSpells())
            {
                foreach (GivenUnarmedAttack GivenAttack in AffectingSpell.ListUnarmedAttack)
                {
                    if (GivenAttack.AttackWeapon == Attack)
                    {
                        return GivenAttack.Rules;
                    }
                }
            }

            return null;
        }

        // The Strikes a spell gives, those of a battle form included, are magical and deal the extra damage of their attack.
        public void AddSpellDamage(StrikeRoll Roll)
        {
            if (Character.BattleForm.IsFormWeapon(Roll.Weapon))
            {
                Roll.IsMagical = true;
                Character.BattleForm.AddAttackDamage(Roll.Weapon, Roll.Packets);
                return;
            }

            SpellUnarmedAttack SpellAttack = GetSpellAttack(Roll.Weapon);
            if (SpellAttack != null)
            {
                Roll.IsMagical = true;
                SpellAttack.AddExtraDamage(Roll.Packets, 1);
            }
        }

        public bool IsSpellAttack(Weapon Attack)
        {
            return GetSpellAttack(Attack) != null;
        }

        public bool UsesBestProficiency(Weapon Attack)
        {
            SpellUnarmedAttack SpellAttack = GetSpellAttack(Attack);
            return SpellAttack != null && SpellAttack.UsesBestProficiency;
        }

        // After a hit with an attack that grabs, the character can hold the creature it hit.
        public void AddHitFollowUps(Skirmish Fight, PlayerCharacter StruckCreature, StrikeRoll Roll, List<EncounterSequence> ListFollowUpSequence)
        {
            SpellUnarmedAttack SpellAttack = GetSpellAttack(Roll.Weapon);
            if (SpellAttack != null && SpellAttack.OffersGrab && Roll.Activity.Length == 0)
            {
                ListFollowUpSequence.Add(new EncounterGrabOffer(Fight, Character, StruckCreature, Roll.Weapon));
            }
        }

        // An attack a spell turned the character's fist into takes its place for everything that uses it, as a Flurry of Blows.
        public void ReplaceFist()
        {
            foreach (ActiveSpell AffectingSpell in Character.ActiveSpells.GetAffectingSpells())
            {
                foreach (GivenUnarmedAttack GivenAttack in AffectingSpell.ListUnarmedAttack)
                {
                    if (GivenAttack.Rules.ReplacesFist)
                    {
                        Character.Combat.UnarmedAttack = GivenAttack.AttackWeapon;
                    }
                }
            }
        }
    }
}
