using System;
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
                    if (!GivenAttack.Rules.ReplacesFist && !GivenAttack.Rules.StrikesOnlyWithSpell && !GivenAttack.IsLost
                        && (!GivenAttack.Rules.NeedsFreeHand || Character.Combat.GetFreeHandCount() > 0))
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

        // The attacks the character can Trip and make its Strike reactions with: those it can Strike with, and those it Strikes with only as part of a spell.
        public List<Weapon> GetReactionWeapons()
        {
            List<Weapon> ListAttack = GetWeapons();
            foreach (ActiveSpell AffectingSpell in Character.ActiveSpells.GetAffectingSpells())
            {
                foreach (GivenUnarmedAttack GivenAttack in AffectingSpell.ListUnarmedAttack)
                {
                    if (GivenAttack.Rules.StrikesOnlyWithSpell && !GivenAttack.IsLost && Character.Combat.AllowsStrike(GivenAttack.AttackWeapon))
                    {
                        ListAttack.Add(GivenAttack.AttackWeapon);
                    }
                }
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

        // The attacks one of its spells gives the character get a trait, for as long as they last.
        public void AddTraitToSpellAttacks(string SpellPath, string TraitPath)
        {
            foreach (ActiveSpell AffectingSpell in Character.ActiveSpells.GetAffectingSpells())
            {
                if (!string.Equals(AffectingSpell.CastSpell.RelativePath, SpellPath, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                foreach (GivenUnarmedAttack GivenAttack in AffectingSpell.ListUnarmedAttack)
                {
                    GivenAttack.AttackWeapon.AddTrait(TraitPath);
                }
            }
        }

        // The attacks lost until the start of the character's turn, as it starts.
        public void RecoverLostAttacks()
        {
            foreach (ActiveSpell AffectingSpell in Character.ActiveSpells.GetAffectingSpells())
            {
                foreach (GivenUnarmedAttack GivenAttack in AffectingSpell.ListUnarmedAttack)
                {
                    GivenAttack.IsLost = false;
                }
            }
        }

        // The spell attack modifier the Strikes with the attack are rolled with: that of the spell that gives it.
        private static int GetSpellAttackBonus(ActiveSpell GivingSpell)
        {
            return GivingSpell.SpellUser.Combat.SpellAttackModifier(GivingSpell.SourceCastableSpell.GetSourceName());
        }

        // Null for an attack no spell gives.
        public GivenUnarmedAttack GetGivenAttack(Weapon Attack)
        {
            foreach (ActiveSpell AffectingSpell in Character.ActiveSpells.GetAffectingSpells())
            {
                foreach (GivenUnarmedAttack GivenAttack in AffectingSpell.ListUnarmedAttack)
                {
                    if (GivenAttack.AttackWeapon == Attack)
                    {
                        return GivenAttack;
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

            foreach (ActiveSpell AffectingSpell in Character.ActiveSpells.GetAffectingSpells())
            {
                foreach (GivenUnarmedAttack GivenAttack in AffectingSpell.ListUnarmedAttack)
                {
                    if (GivenAttack.AttackWeapon == Roll.Weapon)
                    {
                        Roll.IsMagical = true;
                        GivenAttack.Rules.AddExtraDamage(Roll.Packets, 1);
                        if (GivenAttack.Rules.IsSpellAttack)
                        {
                            Roll.MakeSpellAttack(GetSpellAttackBonus(AffectingSpell), 0);
                        }
                    }
                }
            }
        }

        public bool IsSpellAttack(Weapon Attack)
        {
            return GetGivenAttack(Attack) != null;
        }

        public bool UsesBestProficiency(Weapon Attack)
        {
            GivenUnarmedAttack SpellAttack = GetGivenAttack(Attack);
            return SpellAttack != null && SpellAttack.Rules.UsesBestProficiency;
        }

        // After a hit with an attack that grabs, the character can hold the creature it hit.
        public void AddHitFollowUps(Skirmish Fight, PlayerCharacter StruckCreature, StrikeRoll Roll, List<EncounterSequence> ListFollowUpSequence)
        {
            GivenUnarmedAttack SpellAttack = GetGivenAttack(Roll.Weapon);
            if (SpellAttack != null && SpellAttack.Rules.OffersGrab && Roll.Activity.Length == 0)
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
