using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class PreparedSpellCast
    {
        internal PlayerCharacter Caster;
        internal PlayerCharacter Target;
        internal StrikeRoll Roll;
        internal Trait Spell;
        internal string Name;
        internal int Actions;
        internal int Rank;
        internal bool Cantrip;
        internal bool Stationary;
        internal float RangeFeet;

        internal bool InRange(Vector3? Origin = null)
        {
            bool IsSpellTargetInRange = Target == null || RangeFeet <= 0f;

            if (!IsSpellTargetInRange)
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
            
                IsSpellTargetInRange = Vector3.Distance(OriginOrDefault, Target.Position) <= PracticeMath.ToUnits(RangeFeet);
            }

            return IsSpellTargetInRange;
        }
    }

    public class Spellcast
    {
        readonly Skirmish Field;

        public Spellcast(Skirmish Field)
        {
            this.Field = Field;
        }

        public static PlayerCharacter Unlisted(string Name)
        {
            PlayerCharacter Who = new PlayerCharacter(null, null, Vector3.Zero);
            Who.Name = Name;
            Who.Level = 1;
            CharacterAncestry Ancestry = new CharacterAncestry();
            Ancestry.Name = Name;
            Ancestry.BaseHP = 6;
            Ancestry.Speed = 25;
            Trait Kind = new Trait();
            Kind.Name = Name;
            Ancestry.ListTraits.Add(Kind);
            Who.Ancestry = Ancestry;
            CharacterClass Class = new CharacterClass();
            Class.Name = Name;
            Class.BaseHP = 2;
            Who.Class = Class;
            Weapon Strike = new Weapon();
            Strike.Name = "Strike";
            Strike.Damage = "1d6";
            Strike.ListTraits = new List<Trait>();
            Strike.FarRange = 5f * PracticeMath.FeetToMeters;
            Who.Combat.Equip(Strike);
            return Who.Combat.PrepareForFight();
        }

        public int Cast(PlayerCharacter Caster, SpellCard Card, PlayerCharacter Target, int Natural, int Rank, int DieFace)
        {
            return Cast(Caster, Card, Target, null, Natural, Rank, DieFace);
        }

        public int Cast(PlayerCharacter Caster, SpellCard Card, PlayerCharacter Target, PlayerCharacter Second, int Natural, int Rank, int DieFace)
        {
            if (!TryPrepare(Caster, Card, Target, Rank, true, out PreparedSpellCast Prepared))
            {
                return 0;
            }

            Commit(Prepared, true);
            return Resolve(Prepared, Second, Natural, DieFace);
        }

        internal bool TryPrepare(PlayerCharacter Caster, SpellCard Card, PlayerCharacter Target, int Rank, bool SpendActions, out PreparedSpellCast Prepared, Vector3? Origin = null)
        {
            Prepared = null;
            Field.LastDamage = 0;
            if (Caster == null || Caster.CurrentHP <= 0 || Card == null || Card.Spell == null || (Target != null && Target.Combat.Dead))
            {
                Field.LastResult = "Cannot cast that spell now.";
                return false;
            }

            if (Card.Actions < 1 || Card.Actions > 3 || Card.BaseRank < 1 || Card.BaseRank > 10 || !float.IsFinite(Card.RangeFeet) || Card.RangeFeet < 0f)
            {
                throw new ArgumentException("Spell cards require one to three actions, rank one to ten, and a finite non-negative range.", nameof(Card));
            }

            int Use;
            if (Rank < Card.BaseRank)
            {
                Use = Card.BaseRank;
            }
            else
            {
                Use = Rank;
            }
            if (Card.Cantrip)
            {
                Use = PracticeMath.CantripRank(Caster.Level);
            }

            if (SpendActions && Caster.Combat.ActionsLeft < Card.Actions)
            {
                Field.LastResult = "No actions left.";
                return false;
            }

            if (!Card.Cantrip)
            {
                if (Use < 0 || Use >= Caster.Combat.Slots.Length || Caster.Combat.Slots[Use] <= 0)
                {
                    Field.LastResult = "No slot.";
                    return false;
                }
            }

            StrikeRoll Roll = new StrikeRoll();
            Roll.Who = Caster;
            Roll.SpellRank = Use;
            Roll.Trigger = "Cast";
            if (Target == null)
            {
                Roll.TargetTrait = "";
            }
            else
            {
                Roll.TargetTrait = Target.Combat.CreatureTrait;
            }
            FightRoll.RunTraits(new List<Trait> { Card.Spell }, Roll);
            if (Roll.PerAction > 0)
            {
                Roll.AutomaticCount *= Card.Actions;
            }

            float RangeFeet = Card.RangeFeet;
            if (Roll.IsSpellAttack)
            {
                float SpellAttackRange;
                if (Roll.RangeFeet <= 0f)
                {
                    SpellAttackRange = 30f;
                }
                else
                {
                    SpellAttackRange = Roll.RangeFeet;
                }
                if (RangeFeet <= 0f || SpellAttackRange < RangeFeet)
                {
                    RangeFeet = SpellAttackRange;
                }
            }

            bool NeedsRangeCheck = Target != null && RangeFeet > 0f;

            if (NeedsRangeCheck)
            {
                Vector3? Origin3 = Origin;
                Vector3 OriginOrDefault2;
                if (Origin3 != null)
                {
                    OriginOrDefault2 = Origin3.Value;
                }
                else
                {
                    OriginOrDefault2 = Caster.Position;
                }
            
                NeedsRangeCheck = Vector3.Distance(OriginOrDefault2, Target.Position) > PracticeMath.ToUnits(RangeFeet);
            }

            if (NeedsRangeCheck)
            {
                Field.LastResult = "Out of reach.";
                return false;
            }

            Prepared = new PreparedSpellCast
            {
                Caster = Caster, Target = Target, Roll = Roll, Spell = Card.Spell, Name = Card.Name,
                Actions = Card.Actions, Rank = Use, Cantrip = Card.Cantrip,
                Stationary = Card.StationaryCasting, RangeFeet = RangeFeet,
            };
            return true;
        }

        internal void Commit(PreparedSpellCast Prepared, bool SpendActions)
        {
            if (SpendActions)
            {
                Prepared.Caster.Combat.ActionsLeft -= Prepared.Actions;
            }

            if (!Prepared.Cantrip)
            {
                Prepared.Caster.Combat.Slots[Prepared.Rank]--;
            }
        }

        internal int Resolve(PreparedSpellCast Prepared, PlayerCharacter Second, int Natural, int DieFace)
        {
            PlayerCharacter Caster = Prepared.Caster;
            PlayerCharacter Target = Prepared.Target;
            StrikeRoll Roll = Prepared.Roll;
            Field.LastDegree = null;
            Field.LastDamage = 0;
            if (FightRoll.FailsCastCheck(Field, Caster))
            {
                Field.LastResult = "The spell is disrupted.";
                return 0;
            }

            if (Roll.ClearDying && Target != null && !Roll.IsZone && !Target.Combat.Dead)
            {
                FightRoll.RecoverFromDying(Target);
                if (Target.CurrentHP <= 0)
                {
                    Target.Combat.KnockedOut = true;
                    Target.Orders.EnterIncapacitated();
                }
            }

            if (Roll.LeapFeet > 0)
            {
                Caster.Combat.LeapFeet += Roll.LeapFeet;
            }

            if (!string.IsNullOrEmpty(Roll.SummonEntry))
            {
                Summon(Caster, Roll.SummonEntry, Target);
            }

            if (Roll.Sacrifice)
            {
                Sacrifice(Caster, Target, Roll, DieFace);
            }

            if (!string.IsNullOrEmpty(Roll.FormName))
            {
                for (int F = 0; F < Field.Forms.Count; F++)
                {
                    if (Field.Forms[F].Name == Roll.FormName)
                    {
                        Caster.Combat.Form = Field.Forms[F];
                    }
                }
            }

            if (!Roll.IsZone)
            {
                ApplyGrants(Caster, Target, Roll);
            }

            if (Roll.IsZone)
            {
                SkirmishZone Zone = new SkirmishZone();
                Zone.Owner = Caster;
                if (Target == null)
                {
                    Zone.Position = Caster.Position;
                }
                else
                {
                    Zone.Position = Target.Position;
                }
                Zone.Feet = Roll.ZoneFeet;
                Zone.Effect = Prepared.Spell;
                Zone.Rank = Prepared.Rank;
                Zone.AutomaticCount = Math.Max(1, Roll.AutomaticCount);
                Zone.HalveHeal = Roll.HalveHeal;
                Zone.Renewed = true;
                Field.Zones.Add(Zone);
                AffectZone(Zone, DieFace, Natural, false, Target);
            }

            int Damage = 0;
            if (!string.IsNullOrEmpty(Roll.Save) && Target != null && !Roll.IsZone)
            {
                if (Roll.AreaFeet > 0f)
                {
                    Damage += ResolveAreaSave(Caster, Target, Roll, Natural, DieFace);
                }
                else
                {
                    Damage += ResolveSave(Caster, Target, Roll, Natural, DieFace);
                }
            }

            if (Roll.Automatic && Target != null && !Roll.IsZone)
            {
                int AutomaticDamage = FightRoll.SumWhenWithResistance(Target, Roll, "Hit", DieFace, 2, Math.Max(1, Roll.AutomaticCount));
                Damage += AutomaticDamage;
                FightRoll.ApplyHurt(Target, AutomaticDamage, FightRoll.IsNonlethal(Roll, "Hit", null, 2));
            }

            if (Roll.IsSpellAttack && Target != null)
            {
                float Range;
                if (Roll.RangeFeet <= 0f)
                {
                    Range = 30f;
                }
                else
                {
                    Range = Roll.RangeFeet;
                }
                int First = SpellStrike(Caster, Target, Range, Roll, Natural, DieFace, Second == null);
                Damage += First;
                if (Second != null && Roll.HoldPenalty && Caster.Combat.HandsFree >= 2)
                {
                    Damage += SpellStrike(Caster, Second, Range, Roll, Natural, DieFace, true);
                    Caster.Combat.StrikesThisTurn++;
                }
            }

            if (Damage > 0)
            {
                Field.LastDamage = Damage;
            }

            if (Target != null && !Roll.IsZone)
            {
                ApplyHealing(Target, Roll, Natural);
            }

            if (Target != null && !Roll.IsZone && string.IsNullOrEmpty(Roll.Save) && !Roll.IsSpellAttack)
            {
                FightRoll.ApplyConditions(Target, Roll, StrikeDegree.Success, Caster);
            }

            Field.LastResult = Caster.Name + " casts " + Prepared.Name + ".";
            return Damage;
        }

        public void Sustain(PlayerCharacter Caster, int Natural, int DieFace)
        {
            if (Caster == null || Caster.Combat.ActionsLeft < 1)
            {
                return;
            }

            Caster.Combat.ActionsLeft--;
            for (int Z = 0; Z < Field.Zones.Count; Z++)
            {
                if (Field.Zones[Z].Owner == Caster)
                {
                    Field.Zones[Z].Renewed = true;
                    AffectZone(Field.Zones[Z], DieFace, Natural, true);
                }
            }
        }

        public void DismissGlee(PlayerCharacter Caster, PlayerCharacter Ally, PlayerCharacter Target, int DieFace)
        {
            if (Caster == null || Caster.CurrentHP <= 0 || Ally == null || Ally.Combat.Dead || !Field.SpendReaction(Caster, "Dismiss"))
            {
                return;
            }

            int Heal = 4;
            if (DieFace > 0)
            {
                Heal = DieFace;
            }

            Ally.CurrentHP = Math.Min(Ally.MaxHP, Ally.CurrentHP + Heal);
            if (Ally.CurrentHP > 0)
            {
                Ally.Combat.KnockedOut = false;
                FightRoll.RecoverFromDying(Ally);
                Ally.Orders.RecoverFromIncapacitation();
            }

            if (Target != null)
            {
                Target.Combat.FrightenedFloor = 0;
                Target.Combat.Frightened = 0;
            }

            Field.LastResult = "Dismiss. " + Heal + " healed.";
        }

        int SpellStrike(PlayerCharacter Caster, PlayerCharacter Target, float RangeFeet, StrikeRoll Roll, int Natural, int DieFace, bool Count)
        {
            float Distance = Vector3.Distance(Caster.Position, Target.Position);
            if (RangeFeet > 0f && Distance > PracticeMath.ToUnits(RangeFeet))
            {
                Field.LastResult = "Out of reach.";
                return 0;
            }

            if (FightRoll.FailsFlatCheck(Field, Caster, Target))
            {
                Field.LastResult = Caster.Name + " spell vs " + Target.Name + ". Flat check failed.";
                if (Count)
                {
                    Caster.Combat.StrikesThisTurn++;
                }

                return 0;
            }

            int Defense = Field.OfferDefense(Target, "Ranged");
            int Armor = Field.ArmorOf(Target, Roll.IgnoreCircumstance, Defense);
            int AttackPenalty = Caster.Combat.StatusPenalty("Attack");
            int SpellPenalty = Caster.Combat.StatusPenalty("Spell");
            int BonusAdjustment;

            if (SpellPenalty > AttackPenalty)
            {
                BonusAdjustment = SpellPenalty;
            }
            else
            {
                BonusAdjustment = AttackPenalty;
            }

            int Bonus = SpellBonus(Caster) - (BonusAdjustment);
            int BonusBeforeSelection = Bonus + Roll.CircumstanceBonus;

            int SelectedPenalty;

            if (Caster.Combat.StrikesThisTurn == 0)
            {
                SelectedPenalty = 0;
            }
            else
            {
                SelectedPenalty = PracticeMath.MapPenalty(Caster.Combat.StrikesThisTurn);
            }

            StrikeDegree Degree = PracticeMath.Degree(Natural, BonusBeforeSelection, SelectedPenalty, Armor);
            Field.LastDegree = Degree;
            Roll.Critical = Degree == StrikeDegree.CriticalSuccess;
            Roll.Hit = Degree == StrikeDegree.Success || Degree == StrikeDegree.CriticalSuccess;
            int Damage = FightRoll.SumSpellAttackWithResistance(Target, Roll, Degree, DieFace);
            string DamageWhen;
            if (Degree == StrikeDegree.Failure)
            {
                DamageWhen = "Failure";
            }
            else
 if (Roll.Hit)
                {
                    DamageWhen = "Hit";
                }
                else
                {
                    DamageWhen = null;
                }
            string AdditionalDamageWhen;
            if (Degree == StrikeDegree.CriticalSuccess)
            {
                AdditionalDamageWhen = "Critical";
            }
            else
            {
                AdditionalDamageWhen = null;
            }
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
            FightRoll.RememberPersistent(Target, Roll, Degree == StrikeDegree.CriticalSuccess);
            FightRoll.ApplyConditions(Target, Roll, Degree, Caster);
            if (Count)
            {
                Caster.Combat.StrikesThisTurn++;
            }

            Field.LastDamage = Damage;
            Field.LastResult = Caster.Name + " spell vs " + Target.Name + ". " + FightRoll.DegreeName(Degree) + ". " + Damage + ".";
            return Damage;
        }

        int ResolveSave(PlayerCharacter Caster, PlayerCharacter Target, StrikeRoll Roll, int Natural, int DieFace)
        {
            int Bonus = SaveBonus(Target, Roll.Save);
            int DC = 10 + SpellBonus(Caster);
            StrikeDegree Degree = PracticeMath.Degree(Natural, Bonus, 0, DC);
            Field.LastDegree = Degree;
            string PacketWhen = "Hit";
            if (Roll.UseSustain && FightRoll.HasWhen(Roll, "Sustain"))
            {
                PacketWhen = "Sustain";
            }

            int Damage = FightRoll.SumSaveWithResistance(Target, Roll, PacketWhen, DieFace, Degree);
            int BasicMode;
            if (Roll.Basic || FightRoll.HasBasic(Roll))
            {
                BasicMode = 1;
            }
            else
            {
                BasicMode = 0;
            }
            FightRoll.ApplyHurt(Target, Damage, FightRoll.IsNonlethal(Roll, PacketWhen, null, BasicMode));
            FightRoll.RememberPersistent(Target, Roll, Degree == StrikeDegree.CriticalFailure);
            FightRoll.ApplyConditions(Target, Roll, Degree, Caster);
            Field.LastDamage = Damage;
            Field.LastResult = Target.Name + " " + Roll.Save + " " + FightRoll.DegreeName(Degree) + ". " + Damage + ".";
            return Damage;
        }

        int ResolveAreaSave(PlayerCharacter Caster, PlayerCharacter Center, StrikeRoll Roll, int Natural, int DieFace)
        {
            int Damage = ResolveSave(Caster, Center, Roll, Natural, DieFace);
            float AreaReach = PracticeMath.ToUnits(Roll.AreaFeet);
            for (int B = 0; B < Field.Bodies.Count; B++)
            {
                PlayerCharacter Body = Field.Bodies[B];
                if (Body == null || Body == Center || Body.CurrentHP <= 0 || Vector3.Distance(Body.Position, Center.Position) > AreaReach)
                {
                    continue;
                }

                Damage += ResolveSave(Caster, Body, Roll, RandomHelper.Next(20) + 1, DieFace);
            }

            return Damage;
        }

        void Summon(PlayerCharacter Caster, string Name, PlayerCharacter Near)
        {
            PlayerCharacter Template = null;
            for (int S = 0; S < Field.Summoned.Count; S++)
            {
                if (Field.Summoned[S].Name == Name || Field.Summoned[S].Combat.CreatureTrait == Name)
                {
                    Template = Field.Summoned[S];
                }
            }

            PlayerCharacter Body;
            if (Template == null)
            {
                Body = Unlisted(Name);
            }
            else
            {
                Body = Template.Copy();
            }
            Body.Combat.Side = Caster.Combat.Side;
            Body.Combat.Owner = Caster;
            Body.Combat.SkipTurn = true;
            if (Near == null)
            {
                Body.Position = Caster.Position;
            }
            else
            {
                Body.Position = Near.Position;
            }
            Field.Add(Body);
            Field.LastResult = "Summoned " + Body.Name + ".";
        }

        void Sacrifice(PlayerCharacter Caster, PlayerCharacter Target, StrikeRoll Roll, int DieFace)
        {
            PlayerCharacter Minion = null;
            for (int B = 0; B < Field.Bodies.Count; B++)
            {
                if (Field.Bodies[B].Combat.Owner == Caster && Field.Bodies[B].CurrentHP > 0)
                {
                    Minion = Field.Bodies[B];
                }
            }

            if (Minion == null)
            {
                return;
            }

            Minion.CurrentHP = 0;
            if (Target != null)
            {
                int Damage = FightRoll.SumWhen(Roll, "Hit", DieFace, false, 1);
                int Bonus = Target.Combat.Reflex;
                StrikeDegree Degree = PracticeMath.Degree(10, Bonus, 0, 10 + SpellBonus(Caster));
                Damage = FightRoll.BasicAmount(Damage, Degree);
                FightRoll.ApplyHurt(Target, Damage);
                Field.LastDamage = Damage;
            }
        }

        void ApplyGrants(PlayerCharacter Caster, PlayerCharacter Target, StrikeRoll Roll)
        {
            PlayerCharacter Who;
            if (Target == null)
            {
                Who = Caster;
            }
            else
            {
                Who = Target;
            }
            if (Roll.GrantItem > 0)
            {
                Who.Combat.ItemArmor += Roll.GrantItem;
                Who.Combat.PrintedArmor = false;
            }

            if (Roll.GrantArmor > 0)
            {
                if (Who.Combat.CircumstanceArmor < Roll.GrantArmor)
                {
                    Who.Combat.CircumstanceArmor = Roll.GrantArmor;
                }

                Who.Combat.RaisedShield = true;
            }

            if (Roll.GrantHardness > 0)
            {
                Who.Combat.BlockHardness = Roll.GrantHardness;
                Who.Combat.ShieldHardness = Roll.GrantHardness;
            }

            if (Roll.GrantImages > 0)
            {
                Who.Combat.Images = Roll.GrantImages;
            }

            if (!string.IsNullOrEmpty(Roll.ResistanceType))
            {
                if (Roll.GrantResistance > 0)
                {
                    Who.Combat.RaiseResistance(Roll.ResistanceType, Roll.GrantResistance);
                }

                if (Roll.GrantWeakness > 0)
                {
                    Who.Combat.RaiseWeakness(Roll.ResistanceType, Roll.GrantWeakness);
                }

                if (Roll.GrantImmune)
                {
                    Who.Combat.SetImmune(Roll.ResistanceType, true);
                }
            }

            for (int P = 0; P < Roll.Packets.Count; P++)
            {
                if (Roll.Packets[P].When == "Break")
                {
                    Who.Combat.BreakPackets.Add(Roll.Packets[P]);
                }
            }

            if (Roll.HalveHeal)
            {
                Who.Combat.HealHalved = true;
            }
        }

        void AffectZone(SkirmishZone Zone, int DieFace, int Natural, bool Sustaining, PlayerCharacter RollTarget = null)
        {
            if (Zone == null || Zone.Effect == null)
            {
                return;
            }

            for (int B = 0; B < Field.Bodies.Count; B++)
            {
                PlayerCharacter Body = Field.Bodies[B];
                if (Body == Zone.Owner)
                {
                    continue;
                }

                if (Vector3.Distance(Body.Position, Zone.Position) > PracticeMath.ToUnits(Zone.Feet))
                {
                    continue;
                }

                StrikeRoll Roll = new StrikeRoll();
                Roll.SpellRank = Zone.Rank;
                Roll.Trigger = "Cast";
                Roll.UseSustain = Sustaining;
                FightRoll.RunTraits(new List<Trait> { Zone.Effect }, Roll);
                if (Body.CurrentHP <= 0 && (!Field.Relations.IsAlliedForSupport(Zone.Owner, Body) || !OverworldSpellTargeting.CanTargetAtZeroHP(Body, Roll)))
                {
                    continue;
                }

                if (Zone.HalveHeal || Roll.HalveHeal)
                {
                    Body.Combat.HealHalved = true;
                }

                if (!string.IsNullOrEmpty(Roll.Save))
                {
                    int SaveNatural;
                    if (Body == RollTarget)
                    {
                        SaveNatural = Natural;
                    }
                    else
                    {
                        SaveNatural = RandomHelper.Next(20) + 1;
                    }
                    ResolveSave(Zone.Owner, Body, Roll, SaveNatural, DieFace);
                }
                else
                {
                    if (Roll.Automatic)
                    {
                        if (Roll.PerAction > 0)
                        {
                            Roll.AutomaticCount = Zone.AutomaticCount;
                        }

                        int Damage = FightRoll.SumWhenWithResistance(Body, Roll, "Hit", DieFace, 2, Math.Max(1, Roll.AutomaticCount));
                        FightRoll.ApplyHurt(Body, Damage, FightRoll.IsNonlethal(Roll, "Hit", null, 2));
                    }

                    FightRoll.ApplyConditions(Body, Roll, StrikeDegree.Success, Zone.Owner);
                }

                if (Roll.ClearDying)
                {
                    FightRoll.RecoverFromDying(Body);
                    if (Body.CurrentHP <= 0)
                    {
                        Body.Combat.KnockedOut = true;
                        Body.Orders.EnterIncapacitated();
                    }
                }

                ApplyGrants(Zone.Owner, Body, Roll);
                ApplyHealing(Body, Roll, Natural);

                if (Roll.Conditions.Count == 0 && Roll.SpeedPenaltyFeet > 0)
                {
                    Body.Combat.SpeedPenaltyFeet = Roll.SpeedPenaltyFeet;
                }
            }
        }

        void ApplyHealing(PlayerCharacter Target, StrikeRoll Roll, int Natural)
        {
            if (Target == null || Target.Combat.Dead || Roll == null)
            {
                return;
            }

            if (Roll.HealAmount > 0)
            {
                int Heal;
                if (Target.Combat.HealHalved)
                {
                    Heal = Roll.HealAmount / 2;
                }
                else
                {
                    Heal = Roll.HealAmount;
                }
                if (Roll.TemporaryHeal)
                {
                    Target.Combat.TempHP += Heal;
                }
                else
                {
                    Target.CurrentHP = Math.Min(Target.MaxHP, Target.CurrentHP + Heal);
                }

                if (Target.CurrentHP > 0)
                {
                    Target.Combat.KnockedOut = false;
                    FightRoll.RecoverFromDying(Target);
                    Target.Orders.RecoverFromIncapacitation();
                }

                Field.LastDamage = Heal;
            }

            if (!string.IsNullOrEmpty(Roll.RecoverPersistent))
            {
                FightRoll.TryPersistentRecovery(Target, Roll.RecoverPersistent, Natural);
            }
        }

        internal void TickZones(PlayerCharacter Who)
        {
            for (int Z = 0; Z < Field.Zones.Count; Z++)
            {
                if (Vector3.Distance(Who.Position, Field.Zones[Z].Position) <= PracticeMath.ToUnits(Field.Zones[Z].Feet))
                {
                    if (Field.Zones[Z].HalveHeal)
                    {
                        Who.Combat.HealHalved = true;
                    }
                }
            }
        }

        internal int SpellBonus(PlayerCharacter Caster)
        {
            if (Caster == null)
            {
                return 0;
            }

            return Caster.Combat.CastingAbility + Caster.Level + Caster.Combat.SpellProficiency;
        }

        int SaveBonus(PlayerCharacter Target, string Save)
        {
            if (Target == null)
            {
                return 0;
            }

            int Bonus = Target.Combat.Fortitude;
            if (Save == "Reflex")
            {
                Bonus = Target.Combat.Reflex;
                if (Target.Combat.RaisedShield && Field.Actions.HasActivity(Target, "Reflexive Shield"))
                {
                    Bonus += Target.Combat.ShieldBonus;
                }
            }
            else if (Save == "Will")
            {
                Bonus = Target.Combat.Will;
            }

            int Penalty = Target.Combat.StatusPenalty(Save);
            int AnySave = Target.Combat.StatusPenalty("Save");
            int BonusAdjustment2;

            if (AnySave > Penalty)
            {
                BonusAdjustment2 = AnySave;
            }
            else
            {
                BonusAdjustment2 = Penalty;
            }

            Bonus -= BonusAdjustment2;
            return Bonus;
        }

    }
}
