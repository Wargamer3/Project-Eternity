using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class Strike
    {
        readonly Skirmish Field;

        public Strike(Skirmish Field)
        {
            this.Field = Field;
        }

        public int Make(PlayerCharacter Actor, PlayerCharacter Target, Weapon Attack, int Natural, int DieFace)
        {
            return Make(Actor, Target, Attack, Natural, DieFace, true, "", false);
        }

        public int Make(PlayerCharacter Actor, PlayerCharacter Target, Weapon Attack, int Natural, int DieFace, bool Spend, string Activity, bool Hold)
        {
            Field.LastDamage = 0;
            Field.LastDegree = null;
            Field.LastPenalty = 0;
            if (Actor == null || Target == null || Attack == null || Actor.CurrentHP <= 0 || Target.CurrentHP <= 0)
            {
                Field.LastResult = "No target.";
                return 0;
            }

            if (Spend && Actor.Combat.ActionsLeft < 1)
            {
                Field.LastResult = "No actions left.";
                return 0;
            }

            if (Attack.Name == "Jaws" && Actor.Combat.Muzzled)
            {
                Field.LastResult = "Muzzled.";
                return 0;
            }

            bool Ranged = Attack.WeaponType == Weapon.WeaponTypes.Range;
            float ReachFeet = Attack.FarRange / PracticeMath.FeetToMeters;
            float Distance = Vector3.Distance(Actor.Position, Target.Position);
            if (Ranged && ReachFeet > 0f)
            {
                Actor.Combat.FarShot = Actor.Combat.FarShot || Field.Actions.HasActivity(Actor, "Far Shot");
                if (Distance > PracticeMath.MaximumRangeUnits(ReachFeet, Actor.Combat.FarShot))
                {
                    Field.LastResult = "Out of range.";
                    return 0;
                }
            }

            if (!Ranged && Distance > PracticeMath.ToUnits(ReachFeet + Actor.Combat.ReachBonusFeet))
            {
                Field.LastResult = "Out of reach.";
                return 0;
            }

            if (Ranged && Attack.Reload > 0 && !Actor.Combat.Loaded)
            {
                Field.LastResult = "Not loaded.";
                return 0;
            }

            if (Spend)
            {
                Actor.Combat.ActionsLeft--;
            }

            PlayerCharacter Who = Actor;
            if (Actor.Combat.Form != null && Attack == Actor.Combat.Form.Strike && Actor.Combat.Form.Who != null)
            {
                Who = Actor.Combat.Form.Who;
            }

            StrikeRoll Roll = new StrikeRoll();
            Roll.Who = Who;
            Roll.Weapon = Attack;
            Roll.Activity = Activity;
            Roll.Trigger = "Strike";
            Roll.TargetTrait = Target.Combat.CreatureTrait;
            Roll.StrikesAlreadyMade = Actor.Combat.StrikesThisTurn;
            Roll.OffGuard = Field.TargetOffGuard(Actor, Target, Ranged);
            if (Who != null)
            {
                StrikeRoll Prepared = PracticeMath.Prepare(Who, Attack, Actor.Combat.StrikesThisTurn, Actor.Combat.StrikesThisTurn, false, Distance);
                Roll.AttackAbility = Prepared.AttackAbility;
                Roll.DamageAbility = Prepared.DamageAbility;
                Roll.DiceCount = Prepared.DiceCount;
                Roll.DiceFaces = Prepared.DiceFaces;
                Roll.FlatBonus = Prepared.FlatBonus;
                Roll.UntypedPenalty = Prepared.UntypedPenalty;
            }
            else
            {
                DamageExpression Dice = PracticeMath.ParseDamage(Attack.Damage);
                Roll.DiceCount = Dice.Count;
                Roll.DiceFaces = Dice.Faces;
                Roll.FlatBonus = Dice.Bonus;
                Roll.UntypedPenalty = PracticeMath.MapPenalty(Actor.Combat.StrikesThisTurn);
            }

            FightRoll.RunTraits(Attack.ListTraits, Roll);
            FightRoll.RunTraits(Actor.Combat.Feats, Roll);
            Roll.UntypedPenalty += Actor.Combat.StatusPenalty("Attack");
            if (Ranged || (Roll.AttackAbility == Actor.DEX && Actor.DEX > Actor.STR))
            {
                Roll.AttackAbility -= Actor.Combat.StatusPenalty("DEX");
            }
            else
            {
                Roll.AttackAbility -= Actor.Combat.StatusPenalty("STR");
                Roll.DamageAbility -= Actor.Combat.StatusPenalty("STR");
            }

            if (FightRoll.FailsFlatCheck(Field, Actor, Target))
            {
                if (!Hold && !Roll.HoldPenalty)
                {
                    Actor.Combat.StrikesThisTurn++;
                }

                Actor.Combat.Attacked = true;
                Field.LastResult = Actor.Name + " " + Attack.Name + " vs " + Target.Name + ". Flat check failed.";
                return 0;
            }

            if (Ranged && ReachFeet > 0f)
            {
                int Band = PracticeMath.RangeCircumstancePenalty(Distance, ReachFeet, Actor.Combat.FarShot);
                Roll.RaiseCircumstancePenalty(Band);
            }

            if (Roll.AimPenalty > 0)
            {
                Roll.RaiseCircumstancePenalty(Roll.AimPenalty);
            }

            string SelectedTrigger;

            if (Ranged)
            {
                SelectedTrigger = "Ranged";
            }
            else
            {
                SelectedTrigger = "Targeted";
            }

            int Defense = Field.OfferDefense(Target, SelectedTrigger);
            int Armor = Field.ArmorOf(Target, Roll.IgnoreCircumstance, Defense);
            int Bonus = 0;
            if (Who != null)
            {
                Bonus = PracticeMath.AttackBonus(Who, Attack, Roll.AttackAbility);
            }

            Bonus += Actor.DayAttackBonus;

            string Group;
            if (string.IsNullOrEmpty(Attack.GroupName))
            {
                Group = Attack.WeaponGroup.ToString();
            }
            else
            {
                Group = Attack.GroupName;
            }
            if (!string.IsNullOrEmpty(Actor.Combat.NextDamageGroup) && Group == Actor.Combat.NextDamageGroup)
            {
                Roll.FlatBonus += Actor.Combat.NextDamage;
                Actor.Combat.NextDamage = 0;
            }

            Roll.FlatBonus += Roll.AimDamage;
            Field.LastPenalty = Roll.UntypedPenalty;
            StrikeDegree Degree = PracticeMath.Degree(Natural, Bonus + Roll.CircumstanceBonus, Field.LastPenalty + Roll.CircumstancePenalty, Armor);
            Field.LastDegree = Degree;
            bool Hit = Degree == StrikeDegree.Success || Degree == StrikeDegree.CriticalSuccess;
            string DamageWhen = null;
            string AdditionalDamageWhen = null;
            if (Hit && Target.Combat.Images > 0)
            {
                Target.Combat.Images--;
                Hit = false;
                Degree = StrikeDegree.Failure;
                Field.LastResult = "An image takes the blow.";
            }

            Roll.Critical = Degree == StrikeDegree.CriticalSuccess;
            Roll.Hit = Hit;
            int Damage = 0;
            if (Hit)
            {
                FightRoll.RunDamage(Attack.ListTraits, Roll);
                FightRoll.RunDamage(Actor.Combat.Feats, Roll);
                DamageWhen = "Hit";
                if (Degree == StrikeDegree.CriticalSuccess)
                {
                    AdditionalDamageWhen = "Critical";
                }

                if (Roll.Packets.Count > 0)
                {
                    Damage = FightRoll.SumPackets(Roll, Degree, DieFace);
                }
                else
                {
                    int[] ArrayFaces;
                    if (DieFace > 0)
                    {
                        ArrayFaces = new int[]
                        {
                            DieFace
                        };
                    }
                    else
                    {
                        ArrayFaces = null;
                    }
                    Damage = PracticeMath.ResolveDamage(Roll, ArrayFaces, null);
                }
            }
            else if (Degree == StrikeDegree.Failure)
            {
                DamageWhen = "Failure";
                Damage = FightRoll.SumWhen(Roll, "Failure", DieFace, false, 2);
            }

            Damage = FightRoll.ApplyResistance(Target, Attack.DamageType, Damage);
            Damage = Field.OfferBlock(Target, Damage, Actor);
            bool Nonlethal = Damage > 0 && FightRoll.IsNonlethal(Roll, DamageWhen, AdditionalDamageWhen, 2);
            int SelectedDyingIncrease;

            if (Degree == StrikeDegree.CriticalSuccess)
            {
                SelectedDyingIncrease = 2;
            }
            else
            {
                SelectedDyingIncrease = 1;
            }

            FightRoll.ApplyHurt(Target, Damage, Nonlethal, SelectedDyingIncrease);
            FightRoll.ApplyConditions(Target, Roll, Degree, Actor);
            if (Ranged && Attack.Reload > 0)
            {
                Actor.Combat.Loaded = false;
            }

            if (!Hold && !Roll.HoldPenalty)
            {
                Actor.Combat.StrikesThisTurn++;
            }

            Actor.Combat.Attacked = true;
            if (Degree == StrikeDegree.CriticalFailure)
            {
                Field.OfferStrikeBack(Target, Actor, DieFace);
            }

            Field.LastDamage = Damage;
            Field.LastResult = Actor.Name + " " + Attack.Name + " vs " + Target.Name + ". " + FightRoll.DegreeName(Degree) + ". " + Damage + " damage. " + Target.CurrentHP + " HP.";
            return Damage;
        }

    }
}
