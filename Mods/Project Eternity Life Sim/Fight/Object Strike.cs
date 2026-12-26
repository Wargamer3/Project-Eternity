using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A Strike against a thing with an Armor Class instead of a creature, as a section of a wall or a square of a web: the same attack and damage as a Strike against
    /// a creature, from the attacker's weapon, traits and feats. The thing has no reactions and is never off-guard or concealed.
    /// </summary>
    public sealed class ObjectStrike
    {
        private readonly Skirmish Fight;
        private readonly PlayerCharacter Attacker;
        private readonly Weapon Attack;
        private readonly StrikeChoice Choice;
        private readonly bool Ranged;
        private readonly StrikeRoll Roll;
        private readonly string AttackSource;
        private int StatusPenalty;
        private StrikeDegree Degree;
        // A fortune or a misfortune applied to the attack: no other fortune does.
        private bool RolledWithFate;

        // Distance: from the attacker to the thing, in world units.
        public ObjectStrike(Skirmish Fight, PlayerCharacter Attacker, Weapon Attack, StrikeChoice Choice, float Distance)
        {
            this.Fight = Fight;
            this.Attacker = Attacker;
            this.Attack = Attack;
            this.Choice = Choice;
            Attack.EnsureTraits();
            Ranged = Attack.IsRangedStrike(Choice);
            AttackSource = ReactionTrigger.GetAttackSource(Attack.Name, Ranged);
            Roll = CreateRoll(Distance);
            AddPenalties(Distance);
        }

        // The attack roll of the Strike, from the attacker's weapon, its traits and feats, as a Strike against a creature makes it, with no target to read.
        private StrikeRoll CreateRoll(float Distance)
        {
            StrikeRoll AttackRoll = new StrikeRoll();
            AttackRoll.Who = Attacker;
            AttackRoll.Attacker = Attacker;
            AttackRoll.Weapon = Attack;
            AttackRoll.DamageType = Attack.DamageType;
            AttackRoll.AddStrikeMaterial(Attack.Material);
            AttackRoll.UseLethalDamage = true;
            AttackRoll.RequestedType = Choice.DamageType;
            AttackRoll.IsThrown = WeaponThrow.IsThrow(Attacker, Attack, Choice);
            AttackRoll.FiresAllBarrels = Choice.FiresAllBarrels;
            Attacker.UnarmedAttacks.AddSpellDamage(AttackRoll);
            AttackRoll.Distance = Distance;
            AttackRoll.StrikesAlreadyMade = Attacker.Combat.StrikesThisTurn;
            StrikeRoll Prepared = PracticeMath.Prepare(Attacker, Attack, Attacker.Combat.StrikesThisTurn, Attacker.Combat.StrikesThisTurn, false, Distance);
            AttackRoll.AttackAbility = Prepared.AttackAbility;
            AttackRoll.DamageAbility = Prepared.DamageAbility;
            AttackRoll.SetWeaponDice(Prepared);
            AttackRoll.UntypedPenalty = Prepared.UntypedPenalty;
            if (AttackRoll.IsThrown)
            {
                AttackRoll.AttackAbility = Attacker.DEX;
                AttackRoll.DamageAbility = Attacker.STR;
            }

            FightRoll.PlayStrikeMoment(Fight, null, AttackRoll, LifeSimRequirement.BeforeStrikeRollRequirementName);
            AttackRoll.RaiseCircumstancePenalty(Attacker.Combat.GetWeaponGripPenalty(Attack));
            AttackRoll.RaiseCircumstanceBonus(Attacker.ActiveSpells.GetBonus("Circumstance", "Attack"));
            AttackRoll.ApplyLethalCircumstancePenalty();
            return AttackRoll;
        }

        private void AddPenalties(float Distance)
        {
            StatusPenalty = Attacker.Combat.StatusPenalty("Attack");
            if (Ranged || (Roll.AttackAbility == Attacker.DEX && Attacker.DEX > Attacker.STR))
            {
                StatusPenalty = Math.Max(StatusPenalty, Attacker.Combat.StatusPenalty("DEX"));
                if (!Ranged || Roll.IsThrown)
                {
                    Roll.DamageAbility -= Roll.GetDamagePenalty(Attacker);
                }
            }
            else
            {
                StatusPenalty = Math.Max(StatusPenalty, Attacker.Combat.StatusPenalty("STR"));
                Roll.DamageAbility -= Roll.GetDamagePenalty(Attacker);
            }

            float RangeFeet = Attack.FarRange / PracticeMath.FeetToMeters;
            if (Roll.IsThrown)
            {
                RangeFeet = WeaponThrow.GetRangeFeet(Attacker, Attack);
            }

            if (Ranged && RangeFeet > 0f)
            {
                int IncrementPenalty = WeaponThrow.GetIncrementPenalty(Attacker, Roll.IsThrown);
                int Band = PracticeMath.RangeCircumstancePenalty(Distance, RangeFeet, Attacker.Combat.FarShot, Roll.LastUnpenalizedIncrement, IncrementPenalty);
                Roll.RaiseCircumstancePenalty(Math.Max(0, Band - Roll.RangePenaltyReduction));
            }

            Roll.RaiseCircumstancePenalty(Attacker.Combat.CircumstancePenalty("Attack"));
            Roll.RaiseStatusDamageBonus(Attacker.ActiveSpells.GetBonus("Status", "Damage"));
            Roll.RaiseCircumstanceDamageBonus(Attacker.ActiveSpells.GetBonus("Circumstance", "Damage"));
            Roll.Packets.AddRange(Attacker.ActiveSpells.GetStrikeDamage(AttackSource, null));
            StatusPenalty = Math.Max(StatusPenalty, ConditionRules.GetSameAttackPenalty(Attacker, AttackSource));
        }

        // Rolls the attack against the Armor Class, counts it for the multiple attack penalty and as a hostile action, and reports it. True on a hit.
        public bool RollAttack(string ObjectName, int ArmorClass, int Natural)
        {
            int Bonus = PracticeMath.AttackBonus(Attacker, Attack, Roll.AttackAbility) + Attacker.DayAttackBonus + Roll.Potency;
            Bonus += Math.Max(Attacker.ActiveSpells.GetAttackBonus("Status", AttackSource), Roll.StatusBonus);
            int KeptNatural = KeepNatural(Natural);
            int AttackBonus = Bonus + Roll.CircumstanceBonus;
            int AttackPenalty = Roll.UntypedPenalty + StatusPenalty + Roll.CircumstancePenalty;
            Degree = Roll.GetDegree(KeptNatural, AttackBonus, AttackPenalty, ArmorClass);
            if (!RolledWithFate && Degree < StrikeDegree.Success)
            {
                SpellReroll Reroll = Attacker.ActiveSpells.RerollNumber(RollNames.Attack, KeptNatural);
                if (Reroll != null)
                {
                    KeptNatural = Reroll.Natural;
                    Degree = Roll.GetDegree(KeptNatural, AttackBonus, AttackPenalty, ArmorClass);
                    if (Reroll.IsCriticalFailure)
                    {
                        Degree = StrikeDegree.CriticalFailure;
                    }
                }
            }

            ConditionRules.EndConditionsAfterAttackRoll(Attacker);
            Attacker.ActiveSpells.EndSpellsForAttack(AttackSource);
            Attacker.ActiveSpells.EndSpellsForRoll(RollNames.Attack);
            Attacker.ActiveSpells.NoteHostileAction();
            FightRoll.OfferCheckResult(new CheckEvent(Attacker, CheckEvent.CheckKinds.Attack, "", Degree));
            Attacker.Combat.StrikesThisTurn++;
            Attacker.Combat.Attacked = true;
            if (Attack.WeaponType == Weapon.WeaponTypes.Range)
            {
                Attack.Load.Fire(Choice.FiresAllBarrels);
            }

            Fight.Report(new CombatLogLine().AddCombatant(Attacker).AddText(" used ").AddAction(Attack.Name).AddText(" on ").AddAction(ObjectName).AddText(": ").AddDegree(Degree)
                .AddText(" (").AddNumber(KeptNatural + AttackBonus - AttackPenalty).AddText(" vs AC ").AddNumber(ArmorClass).AddText(")."));
            return Degree == StrikeDegree.Success || Degree == StrikeDegree.CriticalSuccess;
        }

        // The natural the attack keeps: the attacker's fortune on its own turn or from a spell, then a misfortune of its conditions, which cancels a fortune that changed
        // the roll.
        private int KeepNatural(int Natural)
        {
            int KeptNatural = Natural;
            bool UsesFortune = false;
            if (Fight.Acting == Attacker)
            {
                KeptNatural = Attacker.Combat.ApplyStrikeFortune(Natural, !Attacker.Combat.Attacked);
                UsesFortune = KeptNatural != Natural;
            }

            bool HasMisfortune = FightRoll.EndMisfortuneConditions(Attacker, RollNames.Attack);
            bool HasSpellFortune = !UsesFortune && Attacker.ActiveSpells.UseRollFortune(RollNames.Attack, HasMisfortune);
            if (HasMisfortune)
            {
                KeptNatural = FightRoll.RollWithMisfortune(Attacker, KeptNatural, Natural, UsesFortune || HasSpellFortune);
            }
            else if (HasSpellFortune)
            {
                KeptNatural = FightRoll.RollWithFortune(Attacker, KeptNatural);
            }

            RolledWithFate = HasMisfortune || UsesFortune || HasSpellFortune;
            return KeptNatural;
        }

        // How much of the thing's Hardness the damage ignores, known once it is rolled.
        public int GetIgnoredHardness()
        {
            return Roll.IgnoredObjectHardness;
        }

        // The damage of the attack that hit, by type. A critical hit deals no more to a thing immune to it, and precision damage none to one immune to it.
        public Dictionary<string, int> RollDamage(bool ImmuneToCriticalHits, bool ImmuneToPrecision)
        {
            Roll.Hit = true;
            Roll.Critical = Degree == StrikeDegree.CriticalSuccess && !ImmuneToCriticalHits;
            FightRoll.PlayStrikeMoment(Fight, null, Roll, LifeSimRequirement.BeforeStrikeDamageRequirementName);
            if (ImmuneToPrecision)
            {
                Roll.ClearPrecisionDice();
            }

            Dictionary<string, int> DicDamageByType = new Dictionary<string, int>();
            DicDamageByType[Roll.DamageType] = PracticeMath.ResolveDamage(Roll, null, null) + Roll.ObjectDamage + Roll.SplashDamage;
            foreach (DamagePacket ExtraPacket in Roll.Packets)
            {
                // A thing takes no persistent damage, and the damage added by a critical hit only on one.
                bool IsHitDamage = ExtraPacket.When == "Hit";
                if (IsHitDamage || (ExtraPacket.When == "Critical" && Roll.Critical))
                {
                    FightRoll.AddDamage(DicDamageByType, ExtraPacket.Type, FightRoll.PacketAmount(ExtraPacket, 0, IsHitDamage && Roll.Critical));
                }
            }

            return DicDamageByType;
        }
    }
}
