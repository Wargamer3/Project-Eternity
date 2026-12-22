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
        private readonly PlayerCharacter Attacker;
        private readonly Weapon Attack;
        private readonly bool Ranged;
        private readonly StrikeRoll Roll;
        private readonly string AttackSource;
        private int StatusPenalty;
        private StrikeDegree Degree;

        // Distance: from the attacker to the thing, in world units.
        public ObjectStrike(PlayerCharacter Attacker, Weapon Attack, float Distance)
        {
            this.Attacker = Attacker;
            this.Attack = Attack;
            Attack.EnsureTraits();
            Ranged = Attack.WeaponType == Weapon.WeaponTypes.Range;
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
            AttackRoll.AddStrikeMaterial(Attack.Material);
            AttackRoll.UseLethalDamage = true;
            AttackRoll.IsMagical = Attacker.BattleForm.IsFormWeapon(Attack);
            Attacker.BattleForm.AddAttackDamage(Attack, AttackRoll.Packets);
            AttackRoll.Distance = Distance;
            AttackRoll.StrikesAlreadyMade = Attacker.Combat.StrikesThisTurn;
            StrikeRoll Prepared = PracticeMath.Prepare(Attacker, Attack, Attacker.Combat.StrikesThisTurn, Attacker.Combat.StrikesThisTurn, false, Distance);
            AttackRoll.AttackAbility = Prepared.AttackAbility;
            AttackRoll.DamageAbility = Prepared.DamageAbility;
            AttackRoll.DiceCount = Prepared.DiceCount;
            AttackRoll.DiceFaces = Prepared.DiceFaces;
            AttackRoll.FlatBonus = Prepared.FlatBonus;
            AttackRoll.UntypedPenalty = Prepared.UntypedPenalty;
            FightRoll.RunTraits(Attack.ListTraits, AttackRoll);
            FightRoll.RunTraits(Attacker.Combat.ListCombatTrait, AttackRoll);
            FightRoll.RunFeats(Attacker.ListFeat, AttackRoll);
            FightRoll.RunTraits(Attacker.Class.ListTraits, AttackRoll);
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
            }
            else
            {
                int StrengthPenalty = Attacker.Combat.StatusPenalty("STR");
                StatusPenalty = Math.Max(StatusPenalty, StrengthPenalty);
                Roll.DamageAbility -= StrengthPenalty;
            }

            if (Ranged && Attack.FarRange > 0f)
            {
                Roll.RaiseCircumstancePenalty(PracticeMath.RangeCircumstancePenalty(Distance, Attack.FarRange / PracticeMath.FeetToMeters, Attacker.Combat.FarShot));
            }

            Roll.RaiseCircumstancePenalty(Attacker.Combat.CircumstancePenalty("Attack"));
            Roll.StatusDamageBonus = Attacker.ActiveSpells.GetBonus("Status", "Damage");
            Roll.Packets.AddRange(Attacker.ActiveSpells.GetStrikeDamage(AttackSource, null));
            StatusPenalty = Math.Max(StatusPenalty, ConditionRules.GetSameAttackPenalty(Attacker, AttackSource));
        }

        // Rolls the attack against the Armor Class, counts it for the multiple attack penalty and as a hostile action, and reports it. True on a hit.
        public bool RollAttack(Skirmish Fight, string ObjectName, int ArmorClass, int Natural)
        {
            int Bonus = PracticeMath.AttackBonus(Attacker, Attack, Roll.AttackAbility) + Attacker.DayAttackBonus + Attacker.ActiveSpells.GetAttackBonus("Status", AttackSource);
            int KeptNatural = KeepNatural(Fight, Natural);
            int AttackBonus = Bonus + Roll.CircumstanceBonus;
            int AttackPenalty = Roll.UntypedPenalty + StatusPenalty + Roll.CircumstancePenalty;
            Degree = PracticeMath.Degree(KeptNatural, AttackBonus, AttackPenalty, ArmorClass);
            ConditionRules.EndConditionsAfterAttackRoll(Attacker);
            Attacker.ActiveSpells.EndSpellsForAttack(AttackSource);
            Attacker.ActiveSpells.NoteHostileAction();
            FightRoll.OfferCheckResult(new CheckEvent(Attacker, CheckEvent.CheckKinds.Attack, "", Degree));
            Attacker.Combat.StrikesThisTurn++;
            Attacker.Combat.Attacked = true;
            if (Ranged && Attack.Reload > 0)
            {
                Attacker.Combat.Loaded = false;
            }

            Fight.Report(new CombatLogLine().AddCombatant(Attacker).AddText(" used ").AddAction(Attack.Name).AddText(" on ").AddAction(ObjectName).AddText(": ").AddDegree(Degree)
                .AddText(" (").AddNumber(KeptNatural + AttackBonus - AttackPenalty).AddText(" vs AC ").AddNumber(ArmorClass).AddText(")."));
            return Degree == StrikeDegree.Success || Degree == StrikeDegree.CriticalSuccess;
        }

        // The natural the attack keeps: the attacker's fortune on its own turn, then a misfortune of its conditions, which cancels a fortune that changed the roll.
        private int KeepNatural(Skirmish Fight, int Natural)
        {
            int KeptNatural = Natural;
            bool UsesFortune = false;
            if (Fight.Acting == Attacker)
            {
                KeptNatural = Attacker.Combat.ApplyStrikeFortune(Natural, !Attacker.Combat.Attacked);
                UsesFortune = KeptNatural != Natural;
            }

            if (FightRoll.EndMisfortuneConditions(Attacker, CheckEvent.GetRollName(CheckEvent.CheckKinds.Attack, "")))
            {
                KeptNatural = FightRoll.RollWithMisfortune(Attacker, KeptNatural, Natural, UsesFortune);
            }

            return KeptNatural;
        }

        // The damage of the attack that hit, by type. A critical hit deals no more to a thing immune to it, and precision damage none to one immune to it.
        public Dictionary<string, int> RollDamage(bool ImmuneToCriticalHits, bool ImmuneToPrecision)
        {
            Roll.Hit = true;
            Roll.Critical = Degree == StrikeDegree.CriticalSuccess && !ImmuneToCriticalHits;
            FightRoll.RunDamage(Attack.ListTraits, Roll);
            FightRoll.RunDamage(Attacker.Combat.ListCombatTrait, Roll);
            FightRoll.RunFeatDamage(Attacker.ListFeat, Roll);
            FightRoll.RunDamage(Attacker.Class.ListTraits, Roll);
            if (ImmuneToPrecision)
            {
                Roll.PrecisionDiceCount = 0;
            }

            Dictionary<string, int> DicDamageByType = new Dictionary<string, int>();
            DicDamageByType[Attack.DamageType] = PracticeMath.ResolveDamage(Roll, null, null);
            foreach (DamagePacket ExtraPacket in Roll.Packets)
            {
                FightRoll.AddDamage(DicDamageByType, ExtraPacket.Type, FightRoll.PacketAmount(ExtraPacket, 0, Roll.Critical));
            }

            return DicDamageByType;
        }
    }
}
