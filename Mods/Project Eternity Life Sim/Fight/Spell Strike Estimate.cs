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
        // The Strikes of a turn spent on Strikes alone.
        private const int StrikesPerTurn = 3;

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

        // The average damage the spell adds to the Strike it has its user make, when it hits.
        public static int GetAIMadeStrikeAddedDamage(Skirmish Fight, SpellStrike MadeStrike, PlayerCharacter Striker, Weapon Attack, PlayerCharacter StruckCreature)
        {
            StrikeRoll UsualRoll = CreateAIRoll(Striker, Attack, true);
            StrikeRoll SpellRoll = CreateAIRoll(Striker, Attack, true);
            SpellRoll.MakingSpell = MadeStrike.MakingSpell;
            if (MadeStrike.Rules.UsesSpellAttack)
            {
                SpellRoll.MakeSpellAttack(MadeStrike.SpellAttackBonus, MadeStrike.SpellcastingModifier);
            }

            PlayAIMoment(Fight, null, StruckCreature, UsualRoll, LifeSimRequirement.BeforeStrikeRollRequirementName);
            PlayAIMoment(Fight, null, StruckCreature, UsualRoll, LifeSimRequirement.BeforeStrikeDamageRequirementName);
            PlayAIMoment(Fight, MadeStrike.MakingSpell, StruckCreature, SpellRoll, LifeSimRequirement.BeforeStrikeRollRequirementName);
            PlayAIMoment(Fight, MadeStrike.MakingSpell, StruckCreature, SpellRoll, LifeSimRequirement.BeforeStrikeDamageRequirementName);
            return Convert.ToInt32(GetAverageDamage(SpellRoll) - GetAverageDamage(UsualRoll));
        }

        // The average damage the Strikes of a turn gain against a foe the striker marks with the spell, as a prey: what its features do against such a target counts. 0 when it
        // is marked already.
        public static int GetAIMarkTurnDamage(Skirmish Fight, ActiveSpell PreviewSpell, PlayerCharacter Striker, Weapon Attack, PlayerCharacter MarkedFoe)
        {
            double AddedDamage = 0;
            for (int S = 0; S < StrikesPerTurn; S++)
            {
                AddedDamage += GetAIMarkedStrikeValue(Fight, PreviewSpell, Striker, Attack, MarkedFoe, S) - GetAIMarkedStrikeValue(Fight, null, Striker, Attack, MarkedFoe, S);
            }

            return Convert.ToInt32(AddedDamage);
        }

        // The average damage the Strikes of a turn of the creature gain against a foe when another creature shares one of its lasting casts with it, as its prey. 0 when it
        // shares it already.
        public static int GetAISharedTurnDamage(Skirmish Fight, CastShare GivenShare, PlayerCharacter Striker, Weapon Attack, PlayerCharacter MarkedFoe)
        {
            foreach (CastShare ActiveShare in Striker.ActiveSpells.GetCastShares())
            {
                if (ActiveShare.CastUser == GivenShare.CastUser && ActiveShare.SpellPath == GivenShare.SpellPath)
                {
                    return 0;
                }
            }

            double UsualDamage = 0;
            for (int S = 0; S < StrikesPerTurn; S++)
            {
                UsualDamage += GetAIMarkedStrikeValue(Fight, null, Striker, Attack, MarkedFoe, S);
            }

            Striker.ActiveSpells.AddCastShare(GivenShare);
            double SharedDamage = 0;
            for (int S = 0; S < StrikesPerTurn; S++)
            {
                SharedDamage += GetAIMarkedStrikeValue(Fight, null, Striker, Attack, MarkedFoe, S);
            }

            Striker.ActiveSpells.RemoveCastShare(GivenShare);
            return Convert.ToInt32(SharedDamage - UsualDamage);
        }

        // What a Strike of the turn that hits is worth with its penalties, after the Strikes made and hit before it. MarkingSpell: null for the foe as it is now.
        private static double GetAIMarkedStrikeValue(Skirmish Fight, ActiveSpell MarkingSpell, PlayerCharacter Striker, Weapon Attack, PlayerCharacter MarkedFoe, int StrikesMade)
        {
            float Distance = CombatFrame.Distance(Striker, MarkedFoe);
            StrikeRoll Roll = PracticeMath.Prepare(Striker, Attack, StrikesMade, StrikesMade, false, Distance);
            Roll.Attacker = Striker;
            Roll.AIPreviewedSpell = MarkingSpell;
            Roll.EarlierHitsOnTarget = StrikesMade;
            FightRoll.PlayStrikeMoment(Fight, MarkedFoe, Roll, LifeSimRequirement.BeforeStrikeRollRequirementName);
            FightRoll.PlayStrikeMoment(Fight, MarkedFoe, Roll, LifeSimRequirement.BeforeStrikeDamageRequirementName);
            int Penalty = Roll.UntypedPenalty + Roll.ActionPenalty;
            if (Attack.WeaponType == Weapon.WeaponTypes.Range)
            {
                Penalty += PracticeMath.RangeCircumstancePenalty(Distance, Attack.FarRange / PracticeMath.FeetToMeters, Striker.Combat.FarShot, Roll.LastUnpenalizedIncrement);
            }

            return GetAverageDamage(Roll) * Math.Max(0.0, 1.0 - Penalty * DamagePerAttackBonus);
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

        // The average damage two Strikes in one turn gain with the strongest attack of the form the spell gives, the only ones the creature can Strike with then. Negative
        // when its usual attack is stronger, and 0 for a spell without a form.
        public static int GetAIFormAttackDamage(Skirmish Fight, ActiveSpell PreviewSpell, PlayerCharacter Striker, Weapon UsualAttack, PlayerCharacter StruckCreature)
        {
            if (PreviewSpell.Form == null)
            {
                return 0;
            }

            double BestValue = 0;
            foreach (Weapon FormAttack in Striker.BattleForm.CreateWeapons(PreviewSpell.Form))
            {
                BestValue = Math.Max(BestValue, GetAIStrikeValue(Fight, Striker, FormAttack, StruckCreature));
            }

            return Convert.ToInt32(2.0 * (BestValue - GetAIStrikeValue(Fight, Striker, UsualAttack, StruckCreature)));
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
            return GetAIHitDamage(Roll) * (1.0 + Roll.Potency * DamagePerAttackBonus);
        }

        // The average damage of the prepared Strike when it hits.
        public static double GetAIHitDamage(StrikeRoll Roll)
        {
            if (Roll.DealsNoDamage)
            {
                return 0d;
            }

            double AverageDamage = GetAverageDice(Roll.DiceCount, Roll.DiceFaces);
            if (Roll.DealsMaximumDamage)
            {
                AverageDamage = Roll.DiceCount * Roll.DiceFaces;
            }

            foreach (AddedPrecisionDice DealtDice in Roll.GetPrecisionDice())
            {
                if (Roll.DealsMaximumDamage)
                {
                    AverageDamage += DealtDice.DiceCount * DealtDice.DiceFaces;
                }
                else
                {
                    AverageDamage += GetAverageDice(DealtDice.DiceCount, DealtDice.DiceFaces);
                }
            }

            AverageDamage += Roll.DamageAbility + Roll.FlatBonus + Roll.WeaponSpecializationDamage + Roll.ExtraDamage + Roll.StatusDamageBonus + Roll.CircumstanceDamageBonus;
            foreach (int WeaknessDamage in Roll.DicWeaknessDamageByName.Values)
            {
                AverageDamage += WeaknessDamage;
            }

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

            return AverageDamage;
        }

        private static double GetAverageDice(int Count, int Faces)
        {
            return Count * (Faces + 1) / 2.0;
        }
    }
}
