using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a lasting spell adds to the Strikes of a creature, for the AI that weighs casting it against striking, and which of its attacks is the strongest.
    public static class SpellStrikeEstimate
    {
        // Persistent damage is counted for the two turns it lasts on average before the flat check that ends it.
        private const int PersistentTurns = 2;
        // Each point of an attack bonus turns a miss into a hit or a hit into a critical hit once in 10 rolls, about.
        private const double DamagePerAttackBonus = .1;

        // The average damage the spell adds to two Strikes that hit in one turn, the first of the round and a later one. 0 when such a spell acts on them already.
        // PreviewSpell: the spell as its cast was just prepared, not cast.
        public static int GetAIAddedTurnDamage(Skirmish Fight, ActiveSpell PreviewSpell, PlayerCharacter Striker, Weapon Attack, PlayerCharacter StruckCreature)
        {
            if (!PreviewSpell.ActsOnStrikesWith(Attack) || Striker.ActiveSpells.HasSpellOnStrikes(PreviewSpell.CastSpell, Attack))
            {
                return 0;
            }

            double AddedDamage = GetAIAddedDamage(Fight, PreviewSpell, Striker, Attack, StruckCreature, true) + GetAIAddedDamage(Fight, PreviewSpell, Striker, Attack, StruckCreature, false);
            return Convert.ToInt32(AddedDamage);
        }

        // The average damage two Strikes in one turn gain when the spell gives the creature an attack, or a weapon, stronger than the one it uses, which another cast can
        // have given it. 0 when it gives none that is.
        public static int GetAIGivenAttackDamage(Skirmish Fight, ActiveSpell PreviewSpell, PlayerCharacter Striker, Weapon UsualAttack, PlayerCharacter StruckCreature)
        {
            double UsualValue = 0;
            if (UsualAttack != null)
            {
                UsualValue = GetAIStrikeValue(Fight, Striker, UsualAttack, StruckCreature);
            }

            double BestValue = UsualValue;
            foreach (GivenUnarmedAttack GivenAttack in PreviewSpell.ListUnarmedAttack)
            {
                StrikeRoll GivenRoll = CreateAIRoll(Striker, GivenAttack.AttackWeapon, true);
                GivenAttack.Rules.AddExtraDamage(GivenRoll.Packets, 1);
                BestValue = Math.Max(BestValue, GetAISpellStrikeValue(Fight, PreviewSpell, StruckCreature, GivenRoll));
            }

            if (PreviewSpell.ConjuredWeapon != null)
            {
                StrikeRoll GivenRoll = CreateAIRoll(Striker, PreviewSpell.ConjuredWeapon.CreateWeapon(), true);
                BestValue = Math.Max(BestValue, GetAISpellStrikeValue(Fight, PreviewSpell, StruckCreature, GivenRoll));
            }

            return Convert.ToInt32(2.0 * (BestValue - UsualValue));
        }

        // PreviewSpell: null to count only the spells already on the creature.
        private static double GetAISpellStrikeValue(Skirmish Fight, ActiveSpell PreviewSpell, PlayerCharacter StruckCreature, StrikeRoll Roll)
        {
            PlayAIMoment(Fight, PreviewSpell, StruckCreature, Roll, LifeSimRequirement.BeforeStrikeRollRequirementName);
            PlayAIMoment(Fight, PreviewSpell, StruckCreature, Roll, LifeSimRequirement.BeforeStrikeDamageRequirementName);
            return GetAverageDamage(Roll) * (1.0 + PracticeMath.AttackBonus(Roll.Attacker, Roll.Weapon) * DamagePerAttackBonus);
        }

        // The usual weapon of the creature, or an attack of its body whose Strikes are worth more. StruckCreature is null when the AI has yet to choose one.
        public static Weapon GetAIStrongestAttack(Skirmish Fight, PlayerCharacter Striker, Weapon UsualWeapon, PlayerCharacter StruckCreature)
        {
            Weapon StrongestAttack = UsualWeapon;
            foreach (Weapon BodyAttack in Striker.UnarmedAttacks.GetAIWeapons())
            {
                if (IsStrongerAIAttack(Fight, Striker, BodyAttack, StrongestAttack, StruckCreature))
                {
                    StrongestAttack = BodyAttack;
                }
            }

            return StrongestAttack;
        }

        // True when a Strike with the attack is worth more than one with the other weapon, or there is no other.
        public static bool IsStrongerAIAttack(Skirmish Fight, PlayerCharacter Striker, Weapon Attack, Weapon OtherWeapon, PlayerCharacter StruckCreature)
        {
            return OtherWeapon == null || GetAIStrikeValue(Fight, Striker, Attack, StruckCreature) > GetAIStrikeValue(Fight, Striker, OtherWeapon, StruckCreature);
        }

        // What a Strike with the attack is worth, with what the spells on the creature add to it.
        private static double GetAIStrikeValue(Skirmish Fight, PlayerCharacter Striker, Weapon Attack, PlayerCharacter StruckCreature)
        {
            return GetAISpellStrikeValue(Fight, null, StruckCreature, CreateAIRoll(Striker, Attack, true));
        }

        private static double GetAIAddedDamage(Skirmish Fight, ActiveSpell PreviewSpell, PlayerCharacter Striker, Weapon Attack, PlayerCharacter StruckCreature, bool IsFirstStrike)
        {
            StrikeRoll UsualRoll = CreateAIRoll(Striker, Attack, IsFirstStrike);
            PlayAIMoment(Fight, null, StruckCreature, UsualRoll, LifeSimRequirement.BeforeStrikeRollRequirementName);
            PlayAIMoment(Fight, null, StruckCreature, UsualRoll, LifeSimRequirement.BeforeStrikeDamageRequirementName);
            StrikeRoll SpellRoll = CreateAIRoll(Striker, Attack, IsFirstStrike);
            foreach (ActiveSpellModifier GivenModifier in PreviewSpell.ListModifier)
            {
                if (GivenModifier.Kind == "Status" && BattleCondition.Listed(GivenModifier.Rolls, "Damage"))
                {
                    SpellRoll.RaiseStatusDamageBonus(GivenModifier.Value);
                }
                else if (GivenModifier.Kind == "Circumstance" && BattleCondition.Listed(GivenModifier.Rolls, "Damage"))
                {
                    SpellRoll.RaiseCircumstanceDamageBonus(GivenModifier.Value);
                }
            }

            PlayAIMoment(Fight, PreviewSpell, StruckCreature, SpellRoll, LifeSimRequirement.BeforeStrikeRollRequirementName);
            PlayAIMoment(Fight, PreviewSpell, StruckCreature, SpellRoll, LifeSimRequirement.BeforeStrikeDamageRequirementName);
            double AddedDamage = GetAverageDamage(SpellRoll) - GetAverageDamage(UsualRoll);
            if (PreviewSpell.SourceCastableSpell.HasSkillsForMoment(LifeSimRequirement.SpellTargetStrikeDamageRequirementName))
            {
                AddedDamage += CastableSpell.GetAverageDamage(PreviewSpell.SourceCastableSpell.PrepareStrikeMoment(PreviewSpell, StruckCreature,
                    LifeSimRequirement.SpellTargetStrikeDamageRequirementName, SpellRoll));
            }

            return AddedDamage;
        }

        private static StrikeRoll CreateAIRoll(PlayerCharacter Striker, Weapon Attack, bool IsFirstStrike)
        {
            StrikeRoll Roll = PracticeMath.Prepare(Striker, Attack, 0, 0, false, 0f);
            Roll.Attacker = Striker;
            Striker.UnarmedAttacks.AddSpellDamage(Roll);
            Roll.IsFirstWeaponStrikeOfRound = IsFirstStrike && Attack.WeaponCategory != Weapon.WeaponCategories.Unarmed;
            Roll.IsFirstStrikeOfRoundWithWeapon = IsFirstStrike;
            Roll.RaiseStatusDamageBonus(Striker.ActiveSpells.GetBonus("Status", "Damage"));
            Roll.RaiseCircumstanceDamageBonus(Striker.ActiveSpells.GetBonus("Circumstance", "Damage"));
            return Roll;
        }

        // The spells on the striker act on the roll, with the one weighed when there is one, then the traits they gave the weapon.
        private static void PlayAIMoment(Skirmish Fight, ActiveSpell PreviewSpell, PlayerCharacter StruckCreature, StrikeRoll Roll, string MomentRequirementName)
        {
            Roll.Attacker.ActiveSpells.PlayStrikeMoment(Fight, StruckCreature, Roll, MomentRequirementName);
            if (PreviewSpell != null)
            {
                PreviewSpell.SourceCastableSpell.PlayStrikeMoment(Fight, PreviewSpell, StruckCreature, Roll, MomentRequirementName);
            }

            FightRoll.PlayTraitStrikeMoment(Roll.ListAddedTrait, Fight, StruckCreature, Roll, MomentRequirementName);
        }

        private static double GetAverageDamage(StrikeRoll Roll)
        {
            double AverageDamage = GetAverageDice(Roll.DiceCount, Roll.DiceFaces) + GetAverageDice(Roll.PrecisionDiceCount, Roll.PrecisionFaces);
            AverageDamage += Roll.DamageAbility + Roll.FlatBonus + Roll.ExtraDamage + Roll.StatusDamageBonus + Roll.CircumstanceDamageBonus;
            foreach (DamagePacket AddedDamage in Roll.Packets)
            {
                if (AddedDamage.When == "Hit")
                {
                    AverageDamage += GetAverageDice(AddedDamage.Count, AddedDamage.Faces) + AddedDamage.Flat;
                }
                else if (AddedDamage.When == "Persistent")
                {
                    AverageDamage += PersistentTurns * (GetAverageDice(AddedDamage.Count, AddedDamage.Faces) + AddedDamage.Flat);
                }
            }

            return AverageDamage * (1.0 + Roll.Potency * DamagePerAttackBonus);
        }

        private static double GetAverageDice(int Count, int Faces)
        {
            return Count * (Faces + 1) / 2.0;
        }
    }
}
