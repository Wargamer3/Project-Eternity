using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class CombatSpellUtility
    {
        readonly Skirmish Fight;
        readonly Func<PlayerCharacter, PlayerCharacter, bool> IsHostile;
        readonly Func<PlayerCharacter, PlayerCharacter, bool> IsAllied;
        readonly Func<Vector3, Vector3, bool> AreaVisible;

        internal CombatSpellUtility(Skirmish Fight, Func<PlayerCharacter, PlayerCharacter, bool> IsHostile = null, Func<PlayerCharacter, PlayerCharacter, bool> IsAllied = null, Func<Vector3, Vector3,
            bool> AreaVisible = null)
        {
            this.Fight = Fight;
            if (IsHostile != null)
            {
                this.IsHostile = IsHostile;
            }
            else
            {
                this.IsHostile = Fight.Relations.IsHostile;
            }
            if (IsAllied != null)
            {
                this.IsAllied = IsAllied;
            }
            else
            {
                this.IsAllied = Fight.Relations.IsAllied;
            }
            this.AreaVisible = AreaVisible;
        }

        internal float ScoreSpellTarget(PlayerCharacter Caster, SpellCard Card, PlayerCharacter Target, StrikeRoll Probe, bool Hostile, CombatTaste Taste, float WeaponRangeFeet,
            Vector3? Origin = null, bool CheckRange = true)
        {
            Vector3? Origin2 = Origin;

            Vector3 OriginOrDefault;

            if (Origin2 != null)
            {
                OriginOrDefault = Origin2.Value;
            }
            else
            {
                OriginOrDefault = Caster.Position;
            }

            float Distance = Vector3.Distance(OriginOrDefault, Target.Position);
            float RangeFeet = Card.RangeFeet;
            if (Probe.IsSpellAttack)
            {
                float SpellAttackRange;
                if (Probe.RangeFeet <= 0f)
                {
                    SpellAttackRange = 30f;
                }
                else
                {
                    SpellAttackRange = Probe.RangeFeet;
                }
                if (RangeFeet <= 0f || SpellAttackRange < RangeFeet)
                {
                    RangeFeet = SpellAttackRange;
                }
            }

            if (CheckRange && RangeFeet > 0f && Distance > PracticeMath.ToUnits(RangeFeet))
            {
                return 0f;
            }

            if (Probe.IsZone || (!string.IsNullOrEmpty(Probe.Save) && Probe.AreaFeet > 0f))
            {
                float AreaFeet;
                if (Probe.IsZone)
                {
                    AreaFeet = Probe.ZoneFeet;
                }
                else
                {
                    AreaFeet = Probe.AreaFeet;
                }
                return ScoreAreaSpell(Caster, Target, Probe, AreaFeet, Probe.IsZone, Origin);
            }

            float Value = 0f;
            if (Hostile)
            {
                if (!string.IsNullOrEmpty(Probe.Save))
                {
                    Value += ExpectedSaveValue(Caster, Target, Probe, Hostile, !Hostile);
                }
                else
 if (Probe.IsSpellAttack)
                    {
                        Value += ExpectedSpellAttackValue(Caster, Target, Probe);
                    }
                    else
                    {
                        Value += ExpectedSpellDamage(Probe, Target);
                        if (string.IsNullOrEmpty(Probe.Save) && !Probe.IsSpellAttack)
                        {
                            Value += DirectConditionValue(Target, Probe, Hostile, !Hostile);
                        }
                    }

                if (Taste == CombatTaste.Snipe && Probe.IsSpellAttack && RangeFeet > WeaponRangeFeet && Distance > PracticeMath.ToUnits(WeaponRangeFeet))
                {
                    Value += 1f;
                }

                if (Taste == CombatTaste.BehindTheirLines && Probe.Conditions.Count > 0 && Value > 0f)
                {
                    Value += 0.5f;
                }
            }
            else
            {
                if (Probe.ClearDying && Target.Combat.Dying)
                {
                    Value += 8f;
                }

                int MissingHP = Math.Max(0, Target.MaxHP - Target.CurrentHP);
                if (Probe.HealAmount > 0 && MissingHP > 0)
                {
                    int UsefulHealing;
                    if (Probe.TemporaryHeal)
                    {
                        UsefulHealing = Probe.HealAmount;
                    }
                    else
                    {
                        UsefulHealing = Math.Min(MissingHP, Probe.HealAmount);
                    }
                    Value += UsefulHealing * 1.5f;
                }

                if (Probe.GrantArmor > Target.Combat.CircumstanceArmor && !Target.Combat.RaisedShield)
                {
                    Value += (Probe.GrantArmor - Target.Combat.CircumstanceArmor) * 2f;
                }

                if (Probe.GrantResistance > Target.Combat.Resistance(Probe.ResistanceType) && !string.IsNullOrEmpty(Probe.ResistanceType))
                {
                    Value += (Probe.GrantResistance - Target.Combat.Resistance(Probe.ResistanceType)) * 1.5f;
                }

                if (Probe.GrantImages > Target.Combat.Images)
                {
                    Value += (Probe.GrantImages - Target.Combat.Images) * 2f;
                }

                if (Probe.GrantHardness > Target.Combat.BlockHardness)
                {
                    Value += (Probe.GrantHardness - Target.Combat.BlockHardness) * 0.5f;
                }

                if (!string.IsNullOrEmpty(Probe.RecoverPersistent) && HasPersistentDamage(Target, Probe.RecoverPersistent))
                {
                    Value += 4f;
                }

                if (string.IsNullOrEmpty(Probe.Save) && !Probe.IsSpellAttack)
                {
                    Value += DirectConditionValue(Target, Probe, Hostile, !Hostile);
                }

                if (Taste == CombatTaste.Hide && Target == Caster && Value > 0f)
                {
                    Value += 0.5f;
                }
            }

            return Value;
        }

        private float ScoreAreaSpell(PlayerCharacter Caster, PlayerCharacter Center, StrikeRoll Probe, float AreaFeet, bool ExcludeCaster, Vector3? Origin)
        {
            float Value = 0f;
            float AreaReach = PracticeMath.ToUnits(AreaFeet);
            foreach (PlayerCharacter ActiveBody in Fight.Bodies)
            {
                if (ActiveBody == null)
                {
                    continue;
                }

                Vector3 Position;
                if (ActiveBody == Caster)
                {
                    if (Origin != null)
                    {
                        Position = Origin.Value;
                    }
                    else
                    {
                        Position = Caster.Position;
                    }
                }
                else
                {
                    Position = ActiveBody.Position;
                }
                if ((ExcludeCaster && ActiveBody == Caster) || ActiveBody.CurrentHP <= 0 || Vector3.Distance(Position, Center.Position) > AreaReach || AreaVisible != null
                    && !AreaVisible(Center.Position, Position))
                {
                    continue;
                }

                bool Hostile = IsHostile(Caster, ActiveBody);
                bool Allied = IsAllied(Caster, ActiveBody);
                if (!string.IsNullOrEmpty(Probe.Save))
                {
                    Value += ExpectedSaveValue(Caster, ActiveBody, Probe, Hostile, Allied);
                }
                else
                {
                    float DamageValue = ExpectedSpellDamage(Probe, ActiveBody);
                    float ValueAdjustment;

                    if (Hostile)
                    {
                        ValueAdjustment = DamageValue;
                    }
                    else
                    {
                        ValueAdjustment = -DamageValue;
                    }

                    Value += ValueAdjustment;
                    Value += DirectConditionValue(ActiveBody, Probe, Hostile, Allied);
                }

                float SupportValue = ScoreSupportEffects(ActiveBody, Probe);
                float ValueAdjustment3;

                if (Allied)
                {
                    ValueAdjustment3 = SupportValue;
                }
                else
                {
                    ValueAdjustment3 = -SupportValue;
                }

                Value += ValueAdjustment3;
                if (Probe.HalveHeal)
                {
                    float ValueAdjustment2;

                    if (Allied)
                    {
                        ValueAdjustment2 = -1f;
                    }
                    else
                    {
                        ValueAdjustment2 = 1f;
                    }

                    Value += ValueAdjustment2;
                }
            }

            return Value;
        }

        private static float ScoreSupportEffects(PlayerCharacter Target, StrikeRoll Probe)
        {
            float Value = 0f;
            int MissingHP = Math.Max(0, Target.MaxHP - Target.CurrentHP);
            if (Probe.HealAmount > 0 && MissingHP > 0)
            {
                int UsefulHealing;
                if (Probe.TemporaryHeal)
                {
                    UsefulHealing = Probe.HealAmount;
                }
                else
                {
                    UsefulHealing = Math.Min(MissingHP, Probe.HealAmount);
                }
                Value += UsefulHealing * 1.5f;
            }

            if (Probe.GrantArmor > Target.Combat.CircumstanceArmor && !Target.Combat.RaisedShield)
            {
                Value += (Probe.GrantArmor - Target.Combat.CircumstanceArmor) * 2f;
            }

            if (Probe.GrantResistance > Target.Combat.Resistance(Probe.ResistanceType) && !string.IsNullOrEmpty(Probe.ResistanceType))
            {
                Value += (Probe.GrantResistance - Target.Combat.Resistance(Probe.ResistanceType)) * 1.5f;
            }

            if (Probe.GrantImages > Target.Combat.Images)
            {
                Value += (Probe.GrantImages - Target.Combat.Images) * 2f;
            }

            if (Probe.GrantHardness > Target.Combat.BlockHardness)
            {
                Value += (Probe.GrantHardness - Target.Combat.BlockHardness) * 0.5f;
            }

            if (!string.IsNullOrEmpty(Probe.RecoverPersistent) && HasPersistentDamage(Target, Probe.RecoverPersistent))
            {
                Value += 4f;
            }

            return Value;
        }

        private static float DirectConditionValue(PlayerCharacter Target, StrikeRoll Probe, bool Hostile, bool Allied)
        {
            float Value = 0f;
            foreach (RollCondition ActiveCondition in Probe.Conditions)
            {
                if (FightRoll.ConditionMatches(ActiveCondition.When, StrikeDegree.Success))
                {
                    Value += CombatConditionUtility(Target, ActiveCondition, Hostile, Allied);
                }
            }

            return Value;
        }

        private static float CombatConditionUtility(PlayerCharacter Target, RollCondition Condition, bool Hostile, bool Allied)
        {
            float Utility = ConditionUtility(Target, Condition);
            bool Beneficial = Condition.Help || Condition.Scope == "Sight";
            if (Beneficial)
            {
                if (Allied)
                {
                    return Utility;
                }
                else
                {
                    return -Utility;
                }
            }
            else
 if (Hostile)
                {
                    return Utility;
                }
                else
                {
                    return -Utility;
                }
        }

        private float ExpectedSpellAttackValue(PlayerCharacter Caster, PlayerCharacter Target, StrikeRoll Probe)
        {
            int DefenseBonus = Fight.EstimateDefenseBonus(Target, "Ranged");
            int ArmorClass = Fight.ArmorOf(Target, Probe.IgnoreCircumstance, DefenseBonus);
            int AttackStatus = Caster.Combat.StatusPenalty("Attack");
            int SpellStatus = Caster.Combat.StatusPenalty("Spell");
            int AttackBonusAdjustment;

            if (SpellStatus > AttackStatus)
            {
                AttackBonusAdjustment = SpellStatus;
            }
            else
            {
                AttackBonusAdjustment = AttackStatus;
            }

            int AttackBonus = Caster.Combat.CastingAbility + Caster.Level + Caster.Combat.SpellProficiency - (AttackBonusAdjustment) + Probe.CircumstanceBonus;
            int MultipleAttackPenalty;
            if (Caster.Combat.StrikesThisTurn == 0)
            {
                MultipleAttackPenalty = 0;
            }
            else
            {
                MultipleAttackPenalty = PracticeMath.MapPenalty(Caster.Combat.StrikesThisTurn);
            }
            float ExpectedValue = 0f;
            for (int N = 1; N <= 20; N++)
            {
                StrikeDegree Degree = PracticeMath.Degree(N, AttackBonus, MultipleAttackPenalty, ArmorClass);
                float RemainingHealth = Math.Max(0, Target.CurrentHP) + Target.Combat.TempHP;
                ExpectedValue += ExpectedSpellAttackDamage(Probe, Target, Degree, out float ImmediateDamage);
                if (ImmediateDamage < RemainingHealth)
                {
                    foreach (RollCondition ActiveCondition in Probe.Conditions)
                    {
                        if (ActiveCondition.Scope == "Target" && FightRoll.ConditionMatches(ActiveCondition.When, Degree))
                        {
                            ExpectedValue += ConditionUtility(Target, ActiveCondition);
                        }
                    }
                }
            }

            return ExpectedValue / 20f;
        }

        private static float ExpectedSpellAttackDamage(StrikeRoll Probe, PlayerCharacter Target, StrikeDegree Degree, out float ImmediateDamage)
        {
            float Damage = FightRoll.ExpectedSpellAttackWithResistance(Target, Probe, Degree);

            float RemainingHealth = Math.Max(0, Target.CurrentHP) + Target.Combat.TempHP;
            Damage = Math.Min(Damage, RemainingHealth);
            ImmediateDamage = Damage;
            float ExpectedPersistentDamage2;

            if (Degree == StrikeDegree.CriticalSuccess)
            {
                ExpectedPersistentDamage2 = ExpectedPersistentDamage(Probe, Target, RemainingHealth - Damage);
            }
            else
            {
                ExpectedPersistentDamage2 = 0f;
            }

            return Damage + (ExpectedPersistentDamage2);
        }

        private static float ExpectedPersistentDamage(StrikeRoll Probe, PlayerCharacter Target, float RemainingHealth)
        {
            if (RemainingHealth <= 0f)
            {
                return 0f;
            }

            const float RecoveryChance = 6f / 20f;
            float ExpectedTicks = 1f / RecoveryChance;
            List<DamagePacket> ListBestPacketsByType = new List<DamagePacket>();
            foreach (DamagePacket ActivePacket in Probe.Packets)
            {
                if (ActivePacket.When != "Persistent")
                {
                    continue;
                }

                int ActiveScore = ActivePacket.Count * Math.Max(1, ActivePacket.Faces) + ActivePacket.Flat;
                bool FoundType = false;
                for (int B = 0; B < ListBestPacketsByType.Count; B++)
                {
                    DamagePacket ExistingPacket = ListBestPacketsByType[B];
                    if (ExistingPacket.Type != ActivePacket.Type)
                    {
                        continue;
                    }

                    FoundType = true;
                    int ExistingScore = ExistingPacket.Count * Math.Max(1, ExistingPacket.Faces) + ExistingPacket.Flat;
                    if (ActiveScore > ExistingScore)
                    {
                        ListBestPacketsByType[B] = ActivePacket;
                    }

                    break;
                }

                if (!FoundType)
                {
                    ListBestPacketsByType.Add(ActivePacket);
                }
            }

            float Value = 0f;
            foreach (DamagePacket ActivePacket in ListBestPacketsByType)
            {
                bool ReplacesExisting = true;
                foreach (DamagePacket ExistingPacket in Target.Combat.Persistent)
                {
                    if (ExistingPacket.Type == ActivePacket.Type)
                    {
                        int ActiveScore = ActivePacket.Count * Math.Max(1, ActivePacket.Faces) + ActivePacket.Flat;
                        int ExistingScore = ExistingPacket.Count * Math.Max(1, ExistingPacket.Faces) + ExistingPacket.Flat;
                        ReplacesExisting = ActiveScore > ExistingScore;
                        break;
                    }
                }

                if (!ReplacesExisting)
                {
                    continue;
                }

                float PacketDamage = ActivePacket.Count * (ActivePacket.Faces + 1f) * 0.5f + ActivePacket.Flat;
                int Resistance = FightRoll.EstimateResistance(Target, ActivePacket.Type);
                if (Resistance > 0)
                {
                    PacketDamage = Math.Max(0f, PacketDamage - Resistance);
                }

                Value += PacketDamage * ExpectedTicks;
            }

            return Math.Min(Value, RemainingHealth);
        }

        private static float ExpectedSpellDamage(StrikeRoll Probe, PlayerCharacter Target)
        {
            if (!Probe.Automatic)
            {
                return 0f;
            }

            float Damage = FightRoll.ExpectedWhenWithResistance(Target, Probe, "Hit", 2, Math.Max(1, Probe.AutomaticCount));

            return Math.Min(Damage, Math.Max(0, Target.CurrentHP) + Target.Combat.TempHP);
        }

        private static float ExpectedSaveValue(PlayerCharacter Caster, PlayerCharacter Target, StrikeRoll Probe, bool Hostile, bool Allied)
        {
            int SaveBonus = Target.Combat.Fortitude;
            if (Probe.Save == "Reflex")
            {
                SaveBonus = Target.Combat.Reflex;
            }
            else if (Probe.Save == "Will")
            {
                SaveBonus = Target.Combat.Will;
            }

            int SaveStatus = Target.Combat.StatusPenalty(Probe.Save);
            int AnySave = Target.Combat.StatusPenalty("Save");
            int SaveBonusAdjustment;

            if (AnySave > SaveStatus)
            {
                SaveBonusAdjustment = AnySave;
            }
            else
            {
                SaveBonusAdjustment = SaveStatus;
            }

            SaveBonus -= SaveBonusAdjustment;
            int DifficultyClass = 10 + Caster.Combat.CastingAbility + Caster.Level + Caster.Combat.SpellProficiency;
            float ExpectedValue = 0f;
            for (int N = 1; N <= 20; N++)
            {
                StrikeDegree Degree = PracticeMath.Degree(N, SaveBonus, 0, DifficultyClass);
                float OutcomeValue = 0f;
                float DamageValue = ExpectedSaveDamage(Probe, Target, Degree);

                float RemainingHealth = Math.Max(0, Target.CurrentHP) + Target.Combat.TempHP;
                DamageValue = Math.Min(DamageValue, RemainingHealth);
                float DamageUtility = DamageValue;
                if (Degree == StrikeDegree.CriticalFailure)
                {
                    DamageUtility += ExpectedPersistentDamage(Probe, Target, RemainingHealth - DamageValue);
                }

                float OutcomeValueAdjustment;

                if (Hostile)
                {
                    OutcomeValueAdjustment = DamageUtility;
                }
                else
                {
                    OutcomeValueAdjustment = -DamageUtility;
                }

                OutcomeValue += OutcomeValueAdjustment;
                if (DamageValue < RemainingHealth)
                {
                    foreach (RollCondition ActiveCondition in Probe.Conditions)
                    {
                        if ((ActiveCondition.Scope == "Target" || ActiveCondition.Scope == "Sight") && FightRoll.ConditionMatches(ActiveCondition.When, Degree))
                        {
                            OutcomeValue += CombatConditionUtility(Target, ActiveCondition, Hostile, Allied);
                        }
                    }
                }

                ExpectedValue += OutcomeValue;
            }

            return ExpectedValue / 20f;
        }

        private static float ExpectedSaveDamage(StrikeRoll Probe, PlayerCharacter Target, StrikeDegree Degree)
        {
            return FightRoll.ExpectedSaveWithResistance(Target, Probe, "Hit", Degree);
        }

        private static float ConditionValue(PlayerCharacter Target, RollCondition Condition)
        {
            if (Condition.Scope == "Sight")
            {
                if (Condition.Name == "Concealed" && !Target.Combat.SeesConcealed)
                {
                    return 1.5f;
                }
                else
                {
                    return 0f;
                }
            }

            if (Condition.Scope != "Target")
            {
                return 0f;
            }

            float TriggerProbability;
            switch (Condition.When)
            {
                case "Always":
                    TriggerProbability = 1f;
                    break;

                case "Failure":
                    TriggerProbability = 0.45f;
                    break;

                case "CriticalFailure":
                    TriggerProbability = 0.05f;
                    break;

                case "Critical":
                    TriggerProbability = 0.05f;
                    break;

                case "Hit":
                default:
                    TriggerProbability = 0.55f;
                    break;
            }

            return ConditionUtility(Target, Condition) * TriggerProbability;
        }

        private static float ConditionUtility(PlayerCharacter Target, RollCondition Condition)
        {
            BattleCondition.Ensure(Condition);
            float Weight;
            if (Condition.Weight > 0f)
            {
                Weight = Condition.Weight;
            }
            else
            {
                Weight = 2f;
            }
            if (Condition.Scope == "Sight")
            {
                if (Condition.Help && !Target.Combat.SeesConcealed)
                {
                    return Weight;
                }
                else
                {
                    return 0f;
                }
            }

            if (Condition.Scope != "Target" || Target == null)
            {
                return 0f;
            }

            ActiveCondition Have = Target.Combat.FindCondition(Condition.Name);
            if (Condition.Speed > 0 && Condition.Speed <= Target.Combat.SpeedPenaltyFeet && (Have == null || Condition.Value <= Have.Value))
            {
                return 0f;
            }

            if (Have == null)
            {
                return Weight;
            }

            if (Condition.Value > Have.Value)
            {
                return Weight;
            }

            if (Condition.Floor > Have.Floor)
            {
                return 1f;
            }

            if (!string.IsNullOrEmpty(Condition.Flag) && Have.Flag != Condition.Flag)
            {
                return Weight;
            }

            return 0f;
        }

        private static bool HasPersistentDamage(PlayerCharacter Target, string DamageTypes)
        {
            string[] ArrayRequestedTypes = DamageTypes.Split(',');
            foreach (DamagePacket ActivePacket in Target.Combat.Persistent)
            {
                foreach (string ActiveType in ArrayRequestedTypes)
                {
                    if (string.Equals(ActivePacket.Type, ActiveType.Trim(), StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        internal static float StrikeValueForActions(PlayerCharacter Character, PlayerCharacter Target, int Actions)
        {
            Weapon Attack = Character.Combat.CurrentWeapon();
            if (Attack == null || Target == null)
            {
                return 0f;
            }

            DamageExpression Damage = PracticeMath.ParseDamage(Attack.Damage);
            float AverageDamage = Damage.Count * (Damage.Faces + 1f) * 0.5f + Damage.Bonus;
            AverageDamage += PracticeMath.AbilityModifier(Character, Attack);
            if (AverageDamage <= 0f)
            {
                return 0f;
            }

            float Value = 0f;
            for (int A = 0; A < Actions; A++)
            {
                int MultipleAttackPenalty = PracticeMath.MapPenalty(Character.Combat.StrikesThisTurn + A);
                float HitChance = Math.Max(0.1f, 0.55f - MultipleAttackPenalty * 0.05f);
                Value += AverageDamage * HitChance;
            }

            return Value;
        }

    }
}
