using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An attack at a square of a spell's zone that damage clears, as a Strike that cuts a web: it is aimed at a space no creature stands in, and rolls against the
    // Armor Class of the squares.
    public static class SquareAttack
    {
        // True when the attack hits.
        public static bool Strike(Skirmish Fight, PlayerCharacter Attacker, SpellZoneSquareTarget Target, Weapon Attack, StrikeChoice Choice, float Distance, int Natural)
        {
            SpellZone AttackedZone = Target.Zone;
            Attacker.Combat.SpendStealthyEncounterActions(1, Attacker.Combat.CanSpendQuickenedStrike(Attack));
            Fight.Awareness.RevealActing(Fight, Attacker);
            ObjectStrike SquareStrike = new ObjectStrike(Fight, Attacker, Attack, Choice, Distance);
            if (!SquareStrike.RollAttack(AttackedZone.SourceSpell.CastSpell.Name, AttackedZone.Squares.Rules.ArmorClass, Natural))
            {
                return false;
            }

            SpellZoneClearing.DamageSquare(Fight, Target, SquareStrike.RollDamage(false, false));
            return true;
        }

        // The spell attack counts for the multiple attack penalty and as a hostile action, as one at a creature.
        public static void CastAtSquare(Skirmish Fight, PlayerCharacter SpellUser, string SpellName, LifeSimSpellCastContext SpellCastContext, SpellZoneSquareTarget Target, int Natural)
        {
            int ArmorClass = Target.Zone.Squares.Rules.ArmorClass;
            int MultipleAttackPenalty = 0;
            if (SpellUser.Combat.StrikesThisTurn > 0)
            {
                MultipleAttackPenalty = PracticeMath.MapPenalty(SpellUser.Combat.StrikesThisTurn);
            }

            StrikeDegree Degree = PracticeMath.Degree(Natural, SpellCastContext.AttackBonus, MultipleAttackPenalty, ArmorClass);
            SpellUser.ActiveSpells.NoteHostileAction();
            SpellUser.Combat.StrikesThisTurn++;
            Fight.LastDegree = Degree;
            Fight.LastDamage = 0;
            Fight.Report(new CombatLogLine().AddCombatant(SpellUser).AddText(" casts ").AddAction(SpellName).AddText(" at ").AddAction(Target.Zone.SourceSpell.CastSpell.Name).AddText(": ")
                .AddDegree(Degree).AddText(" (").AddNumber(Natural + SpellCastContext.AttackBonus - MultipleAttackPenalty).AddText(" vs AC ").AddNumber(ArmorClass).AddText(")."));
            if (Degree != StrikeDegree.Success && Degree != StrikeDegree.CriticalSuccess)
            {
                return;
            }

            StrikeRoll Roll = new StrikeRoll();
            Roll.Who = SpellUser;
            Roll.IsMagical = true;
            Roll.Packets.AddRange(SpellCastContext.ListDamage);
            SpellZoneClearing.DamageSquare(Fight, Target, FightRoll.GetSpellAttackDamageByType(Roll, Degree, 0));
        }
    }
}
