using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class Strike
    {
        readonly Skirmish Field;

        public Strike(Skirmish Field)
        {
            this.Field = Field;
        }

        public int Make(PlayerCharacter Attacker, PlayerCharacter Target, Weapon Attack, int Natural, int DieFace)
        {
            return Make(Attacker, Target, Attack, Natural, DieFace, true, "", false);
        }

        public int Make(PlayerCharacter Attacker, PlayerCharacter Target, Weapon Attack, int Natural, int DieFace, bool Spend, string Activity, bool Hold, bool UseLethalDamage = false)
        {
            int ActionCost = Convert.ToInt32(Spend);
            return MakeWithActionCost(Attacker, Target, Attack, Natural, DieFace, ActionCost, Activity, Hold, UseLethalDamage);
        }

        internal int MakeWithActionCost(PlayerCharacter Attacker, PlayerCharacter Target, Weapon Attack, int Natural, int DieFace, int ActionCost,
            string Activity, bool Hold, bool UseLethalDamage)
        {
            StrikeContext Context = PrepareStrike(Attacker, Target, Attack, Natural, DieFace, ActionCost, Activity, Hold, UseLethalDamage, null, null);
            if (Context == null)
            {
                return 0;
            }

            return StartEncounterStrike(Context, false).DamageDealt;
        }

        // A Strike with a swing: its rolls are made at once, and its damage once the swing reaches the target, when the target flinches.
        internal int MakeWithContact(PlayerCharacter Attacker, PlayerCharacter Target, Weapon Attack, int Natural, int ActionCost, string Activity, bool UseLethalDamage,
            StrikeContact Contact)
        {
            StrikeContext Context = PrepareStrike(Attacker, Target, Attack, Natural, 0, ActionCost, Activity, false, UseLethalDamage, null, null);
            if (Context == null)
            {
                return 0;
            }

            return StartEncounterStrike(Context, true, Contact).DamageDealt;
        }

        // Plays the prepared Strike. When the target has a question to answer, the Strike stays with the target's encounter, which plays the rest once the answer is written.
        private EncounterStrike StartEncounterStrike(StrikeContext Context, bool TargetReactsToHit)
        {
            return StartEncounterStrike(Context, TargetReactsToHit, null);
        }

        private EncounterStrike StartEncounterStrike(StrikeContext Context, bool TargetReactsToHit, StrikeContact Contact)
        {
            EncounterStrike StartedStrike = new EncounterStrike(Field, Context, TargetReactsToHit, Contact);
            Field.StartSequence(StartedStrike, Context.Target);
            return StartedStrike;
        }

        // The creature makes a Strike against itself as part of another effect, such as a confusion that drives it to lash out at itself. The damage of this Strike
        // gives it no flat check to end its confusion. Null when it cannot Strike: LastResult says why.
        public EncounterStrike StartSelfStrike(PlayerCharacter Creature, Weapon Attack, int Natural)
        {
            StrikeContext Context = PrepareStrike(Creature, Creature, Attack, Natural, 0, 0, "", false, false, null, null);
            if (Context == null)
            {
                return null;
            }

            Context.SkipsDamageFlatCheck = true;
            return StartEncounterStrike(Context, true);
        }

        /// <summary>
        /// Starts a Strike made as part of another action, which already paid its cost. Null when the Strike cannot be made: LastResult says why.
        /// The Strike may still wait for the target: read its context once IsComplete is set.
        /// </summary>
        public EncounterStrike StartSubordinateStrike(PlayerCharacter Attacker, PlayerCharacter Target, Weapon Attack, int Natural, string Activity,
            StrikeAugmentation Augmentation, bool UseLethalDamage, bool TargetReactsToHit)
        {
            StrikeContext Context = PrepareStrike(Attacker, Target, Attack, Natural, 0, 0, Activity, false, UseLethalDamage, Augmentation, null);
            if (Context == null)
            {
                return null;
            }

            return StartEncounterStrike(Context, TargetReactsToHit);
        }

        public int ApplyWeaponImpact(PlayerCharacter Attacker, PlayerCharacter Target, Weapon Attack)
        {
            StrikeRoll Roll = PracticeMath.Prepare(Attacker, Attack, 0, 0, false, CombatFrame.Distance(Attacker, Target));
            Roll.Attacker = Attacker;
            // The Strikes a polymorph effect gives are magical.
            Roll.IsMagical = Attacker.BattleForm.IsFormWeapon(Attack);
            Attacker.BattleForm.AddAttackDamage(Attack, Roll.Packets);
            Roll.TargetTrait = Target.Combat.CreatureTrait;
            FightRoll.RunTraits(Attack.ListTraits, Roll);
            FightRoll.RunTraits(Attacker.Combat.ListCombatTrait, Roll);
            FightRoll.RunFeats(Attacker.ListFeat, Roll);
            FightRoll.RunTraits(Attacker.Class.ListTraits, Roll);
            if (Roll.AttackAbility != Attacker.DEX || Attacker.DEX <= Attacker.STR)
            {
                Roll.DamageAbility -= Attacker.Combat.StatusPenalty("STR");
            }
            Roll.Hit = true;
            FightRoll.RunDamage(Attack.ListTraits, Roll);
            FightRoll.RunDamage(Attacker.Combat.ListCombatTrait, Roll);
            FightRoll.RunFeatDamage(Attacker.ListFeat, Roll);
            FightRoll.RunDamage(Attacker.Class.ListTraits, Roll);
            int Damage = GetHitDamage(Roll, StrikeDegree.Success, 0);
            int AllDamageReduction = 0;
            Damage = FightRoll.ApplyTypedResistance(Target, Attack.DamageType, Damage, Roll.IsMagical, Roll.ListStrikeMaterial, 0, Roll.GetResistanceBypass(Attack.DamageType), ref AllDamageReduction);
            bool Nonlethal = Roll.NonlethalStrike || FightRoll.IsNonlethal(Roll, "Hit", null, 2);
            return FightRoll.ApplyHurt(Target, Damage - AllDamageReduction, Nonlethal);
        }

        /// <summary>
        /// Starts a Strike made as a reaction. Null when the Strike cannot be made: LastResult says why.
        /// The Strike may still wait for the target: read its context once IsComplete is set.
        /// </summary>
        public EncounterReactionStrike StartReactionStrike(PlayerCharacter Attacker, PlayerCharacter Target, Weapon Attack, int Natural, string Activity,
            int AttackPenalty, bool TriggeredByMovement)
        {
            // Outside its own turn the attacker rolls as if it had made no Strike yet, and the reaction does not count as one.
            int PreviousStrikeCount = Attacker.Combat.StrikesThisTurn;
            bool OnOwnTurn = Field.Acting == Attacker;
            if (!OnOwnTurn)
            {
                Attacker.Combat.StrikesThisTurn = 0;
            }

            StrikeContext Context = PrepareStrike(Attacker, Target, Attack, Natural, 0, 0, Activity, !OnOwnTurn, false, null, null, TriggeredByMovement, null, null, 0f, AttackPenalty);
            if (!OnOwnTurn)
            {
                Attacker.Combat.StrikesThisTurn = PreviousStrikeCount;
            }

            if (Context == null)
            {
                return null;
            }

            EncounterReactionStrike StartedStrike = new EncounterReactionStrike(Field, Context);
            Field.StartSequence(StartedStrike, Target);
            return StartedStrike;
        }

        /// <summary>
        /// Starts several Strikes against one target whose damage is combined against its resistances.
        /// The Strikes may still wait for the target: read their rolls once IsComplete is set.
        /// </summary>
        public EncounterCombinedStrikes StartCombinedStrikes(PlayerCharacter Attacker, PlayerCharacter Target, Weapon Attack, List<int> ListNatural, string Activity,
            int CountForAttackPenalty, int ExtraAttackPenalty, bool UsesFortune)
        {
            EncounterCombinedStrikes StartedStrikes = new EncounterCombinedStrikes(Field, Attacker, Target, Attack, ListNatural, Activity, CountForAttackPenalty, ExtraAttackPenalty, UsesFortune);
            Field.StartSequence(StartedStrikes, Target);
            return StartedStrikes;
        }

        /// <summary>
        /// Prepares one of the Strikes whose damage is combined. It does not count toward the attack penalty: the combined Strikes count once they are all rolled.
        /// Null when the Strike cannot be made: LastResult says why.
        /// </summary>
        public StrikeContext PrepareCombinedStrike(PlayerCharacter Attacker, PlayerCharacter Target, Weapon Attack, int Natural, string Activity, int ExtraAttackPenalty, bool UsesFortune)
        {
            return PrepareStrike(Attacker, Target, Attack, Natural, 0, 0, Activity, true, false, null, null, false, null, null, 0f, ExtraAttackPenalty, UsesFortune);
        }

        /// <summary>
        /// Applies rolled Strikes against one target with their damage combined against its resistances. Each Strike reports its own result.
        /// A null entry is a Strike with nothing left to apply. Returns the damage dealt.
        /// </summary>
        public int ApplyCombinedDamage(List<StrikeContext> ListContext)
        {
            int[] ArrayDamage = GetCombinedWeaponDamage(ListContext);
            AddCombinedFormDamage(ListContext, ArrayDamage);
            int TotalDamage = 0;
            for (int C = 0; C < ListContext.Count; C++)
            {
                StrikeContext CombinedStrike = ListContext[C];
                if (CombinedStrike != null)
                {
                    TotalDamage += ApplyStrike(CombinedStrike, ArrayDamage[C]);
                }
            }

            return TotalDamage;
        }

        /// <summary>Prepares one Strike of a Strike pair, which already paid its cost. Null when the Strike cannot be made: LastResult says why.</summary>
        public StrikeContext PreparePairedStrike(PlayerCharacter Attacker, PlayerCharacter Target, Weapon Attack, int Natural, int DieFace, string Activity, bool UseLethalDamage,
            StrikeAugmentation Augmentation, SpellResistanceBypass ResistanceBypass)
        {
            return PrepareStrike(Attacker, Target, Attack, Natural, DieFace, 0, Activity, false, UseLethalDamage, Augmentation, null, false, ResistanceBypass);
        }

        /// <summary>Applies the two hits of a Strike pair on one target. Damage of the same kind is combined before the resistances of the target.</summary>
        public void ApplyPairedHits(StrikeContext First, StrikeContext Second, out int FirstDamage, out int SecondDamage)
        {
            int AllDamageReduction = 0;
            bool CombinesWeaponDamage = First.Roll.IsMagical == Second.Roll.IsMagical && First.Roll.HasSameStrikeMaterials(Second.Roll);
            int FirstWeaponDamage;
            int SecondWeaponDamage;
            if (CombinesWeaponDamage)
            {
                int CombinedDamage = GetWeaponDamage(First, First.Damage + Second.Damage, ref AllDamageReduction);
                SecondWeaponDamage = Math.Min(Second.Damage, CombinedDamage);
                FirstWeaponDamage = CombinedDamage - SecondWeaponDamage;
            }
            else
            {
                FirstWeaponDamage = GetWeaponDamage(First, First.Damage, ref AllDamageReduction);
                SecondWeaponDamage = GetWeaponDamage(Second, Second.Damage, ref AllDamageReduction);
            }

            int FirstExtra;
            int SecondExtra;
            if (CombinesWeaponDamage && First.AugmentedDamage != null && Second.AugmentedDamage != null && First.AugmentedDamage.Type == Second.AugmentedDamage.Type
                && First.AugmentedDamage.IsMagical == Second.AugmentedDamage.IsMagical)
            {
                int CombinedExtra = GetAugmentedDamage(First, First.AugmentedAmount + Second.AugmentedAmount, ref AllDamageReduction);
                SecondExtra = Math.Min(Second.AugmentedAmount, CombinedExtra);
                FirstExtra = CombinedExtra - SecondExtra;
            }
            else
            {
                FirstExtra = GetAugmentedDamage(First, First.AugmentedAmount, ref AllDamageReduction);
                SecondExtra = GetAugmentedDamage(Second, Second.AugmentedAmount, ref AllDamageReduction);
            }

            int FirstForm;
            int SecondForm;
            if (First.FormDamage != null && Second.FormDamage != null && First.FormDamage.Type == Second.FormDamage.Type)
            {
                int CombinedForm = GetFormDamage(First, First.FormAmount + Second.FormAmount, ref AllDamageReduction);
                SecondForm = Math.Min(Second.FormAmount, CombinedForm);
                FirstForm = CombinedForm - SecondForm;
            }
            else
            {
                FirstForm = GetFormDamage(First, First.FormAmount, ref AllDamageReduction);
                SecondForm = GetFormDamage(Second, Second.FormAmount, ref AllDamageReduction);
            }

            int FirstTotal = FirstWeaponDamage + FirstExtra + FirstForm;
            int FirstReduction = Math.Min(FirstTotal, AllDamageReduction);
            FirstDamage = ApplyStrike(First, FirstTotal - FirstReduction);
            SecondDamage = ApplyStrike(Second, SecondWeaponDamage + SecondExtra + SecondForm - (AllDamageReduction - FirstReduction));
        }

        private static int[] GetCombinedWeaponDamage(List<StrikeContext> ListContext)
        {
            int[] ArrayDamage = new int[ListContext.Count];
            bool[] ArrayCounted = new bool[ListContext.Count];
            for (int R = 0; R < ListContext.Count; R++)
            {
                StrikeContext First = ListContext[R];
                if (First == null || First.Damage <= 0 || ArrayCounted[R])
                {
                    continue;
                }

                List<int> ListGroup = new List<int>();
                int RawDamage = 0;
                for (int G = R; G < ListContext.Count; G++)
                {
                    StrikeContext Context = ListContext[G];
                    if (Context != null && Context.Damage > 0 && First.Roll.IsMagical == Context.Roll.IsMagical && First.Roll.HasSameStrikeMaterials(Context.Roll))
                    {
                        ListGroup.Add(G);
                        RawDamage += Context.Damage;
                        ArrayCounted[G] = true;
                    }
                }

                int AllDamageReduction = 0;
                int RemainingDamage = Math.Max(0, GetWeaponDamage(First, RawDamage, ref AllDamageReduction) - AllDamageReduction);
                for (int G = ListGroup.Count - 1; G > 0; G--)
                {
                    int ResultIndex = ListGroup[G];
                    ArrayDamage[ResultIndex] = Math.Min(ListContext[ResultIndex].Damage, RemainingDamage);
                    RemainingDamage -= ArrayDamage[ResultIndex];
                }
                ArrayDamage[R] = RemainingDamage;
            }
            return ArrayDamage;
        }

        // The packets of the weapon Strike that apply on its degree, rolled, doubled on a critical hit except the ones that apply only then.
        private static void AddExtraDamage(StrikeContext Context, StrikeDegree Degree, int DieFace)
        {
            Context.ListExtraDamage.Clear();
            Context.ListExtraAmount.Clear();
            foreach (DamagePacket ExtraDamage in Context.Roll.Packets)
            {
                if (ExtraDamage.When == "Hit" || (ExtraDamage.When == "Critical" && Degree == StrikeDegree.CriticalSuccess))
                {
                    Context.ListExtraDamage.Add(ExtraDamage);
                    Context.ListExtraAmount.Add(FightRoll.PacketAmount(ExtraDamage, DieFace, ExtraDamage.When == "Hit" && Degree == StrikeDegree.CriticalSuccess, Context.Roll.ListDamageDetail));
                }
            }
        }

        public int ApplyWithResistance(StrikeContext Context)
        {
            int AllDamageReduction = 0;
            int Damage = GetWeaponDamage(Context, Context.Damage, ref AllDamageReduction);
            Damage += GetAugmentedDamage(Context, Context.AugmentedAmount, ref AllDamageReduction);
            Damage += GetFormDamage(Context, Context.FormAmount, ref AllDamageReduction);
            for (int E = 0; E < Context.ListExtraDamage.Count; E++)
            {
                DamagePacket ExtraDamage = Context.ListExtraDamage[E];
                Damage += FightRoll.ApplyTypedResistance(Context.Target, ExtraDamage.Type, Context.ListExtraAmount[E], ExtraDamage.IsMagical, null, 0, Context.Roll.GetResistanceBypass(ExtraDamage.Type),
                    ref AllDamageReduction);
            }

            return ApplyStrike(Context, Damage - AllDamageReduction);
        }

        private static void AddCombinedFormDamage(List<StrikeContext> ListContext, int[] ArrayDamage)
        {
            int FirstIndex = -1;
            int RawDamage = 0;
            for (int R = 0; R < ListContext.Count; R++)
            {
                StrikeContext Context = ListContext[R];
                if (Context != null && Context.FormDamage != null)
                {
                    if (FirstIndex < 0)
                    {
                        FirstIndex = R;
                    }
                    RawDamage += Context.FormAmount;
                }
            }
            if (FirstIndex >= 0)
            {
                int AllDamageReduction = 0;
                int RemainingDamage = GetFormDamage(ListContext[FirstIndex], RawDamage, ref AllDamageReduction) - AllDamageReduction;
                for (int R = ListContext.Count - 1; R > FirstIndex; R--)
                {
                    StrikeContext Context = ListContext[R];
                    if (Context != null)
                    {
                        int Damage = Math.Min(Context.FormAmount, RemainingDamage);
                        ArrayDamage[R] += Damage;
                        RemainingDamage -= Damage;
                    }
                }
                ArrayDamage[FirstIndex] += RemainingDamage;
            }
        }

        private static int GetFormDamage(StrikeContext Context, int Damage, ref int AllDamageReduction)
        {
            if (Context.FormDamage == null)
            {
                return 0;
            }
            string DamageType = Context.FormDamage.Type;
            return FightRoll.ApplyTypedResistance(Context.Target, DamageType, Damage, Context.FormDamage.IsMagical, null, 0,
                Context.Roll.GetResistanceBypass(DamageType), ref AllDamageReduction);
        }

        private static int GetWeaponDamage(StrikeContext Context, int Damage, ref int AllDamageReduction)
        {
            string DamageType = Context.Attack.DamageType;
            return FightRoll.ApplyTypedResistance(Context.Target, DamageType, Damage, Context.Roll.IsMagical, Context.Roll.ListStrikeMaterial, 0,
                Context.Roll.GetResistanceBypass(DamageType), ref AllDamageReduction);
        }

        private static int GetAugmentedDamage(StrikeContext Context, int Damage, ref int AllDamageReduction)
        {
            if (Context.AugmentedDamage == null)
            {
                return 0;
            }
            string DamageType = Context.AugmentedDamage.Type;
            return FightRoll.ApplyTypedResistance(Context.Target, DamageType, Damage, Context.AugmentedDamage.IsMagical, null, 0,
                Context.Roll.GetResistanceBypass(DamageType), ref AllDamageReduction);
        }

        /// <summary>
        /// A Strike that delivers a spell, carrying its augmentation. False when the Strike cannot be made: LastResult says why.
        /// </summary>
        internal bool MakeSpellStrike(PlayerCharacter Attacker, PlayerCharacter Target, Weapon Attack, int Natural, int ActionCost, string Activity, bool UseLethalDamage,
            StrikeAugmentation Augmentation, CastableSpell StrikeSpell)
        {
            StrikeContext Context = PrepareStrike(Attacker, Target, Attack, Natural, 0, ActionCost, Activity, false, UseLethalDamage, Augmentation, StrikeSpell);
            if (Context == null)
            {
                return false;
            }

            StartEncounterStrike(Context, true);
            return true;
        }

        internal bool MakeThrownStrike(EncounterWeaponFlight Flight, PlayerCharacter Target, int Natural, bool UseLethalDamage)
        {
            int ActionsBefore = Flight.Thrower.Combat.EncounterActionsLeft;
            StrikeContext Context = PrepareStrike(Flight.Thrower, Target, Flight.Weapon, Natural, 0, 1, string.Empty, false, UseLethalDamage, null, null, false, null, Flight);
            if (Context != null)
            {
                StartEncounterStrike(Context, true);
            }

            return Flight.Thrower.Combat.EncounterActionsLeft < ActionsBefore;
        }

        /// <summary>
        /// Starts one Strike of an area, which reaches every target inside it. Null when the Strike cannot be made: LastResult says why.
        /// The Strike does not count toward the attack penalty: the area counts its Strikes once they are all made.
        /// </summary>
        public EncounterStrike StartAreaStrike(PlayerCharacter Attacker, PlayerCharacter Target, Weapon Attack, int Natural, string Activity, float AreaReachFeet, bool UseLethalDamage)
        {
            StrikeContext Context = PrepareStrike(Attacker, Target, Attack, Natural, 0, 0, Activity, true, UseLethalDamage, null, null, false, null, null, AreaReachFeet);
            if (Context == null)
            {
                return null;
            }

            return StartEncounterStrike(Context, true);
        }

        /// <summary>Checks that the Strike can be made, spends its cost and prepares its roll. Null when the Strike cannot be made: LastResult says why.</summary>
        private StrikeContext PrepareStrike(PlayerCharacter Attacker, PlayerCharacter Target, Weapon Attack, int Natural, int DieFace, int ActionCost,
            string Activity, bool Hold, bool UseLethalDamage, StrikeAugmentation Augmentation, CastableSpell StrikeSpell, bool TriggeredByMovement = false, SpellResistanceBypass ResistanceBypass = null,
            EncounterWeaponFlight ThrownWeapon = null, float AreaReachFeet = 0f, int ExtraAttackPenalty = 0, bool UsesFortune = false)
        {
            Field.LastDamage = 0;
            Field.LastDegree = null;
            Field.LastPenalty = 0;
            if (Attacker == null || Target == null || Attack == null || Attacker.CurrentHP <= 0 || Target.CurrentHP <= 0)
            {
                Field.LastResult = "No target.";
                return null;
            }

            // A Strike action, not one inside an activity or a spell, uses the extra action of a quickened condition that allows Strikes first.
            bool UsesQuickenedAction = ActionCost == 1 && string.IsNullOrEmpty(Activity) && StrikeSpell == null && Attacker.Combat.CanSpendQuickenedStrike();
            if (ActionCost > 0 && Attacker.Combat.ActionsLeft + Convert.ToInt32(UsesQuickenedAction) < ActionCost)
            {
                Field.LastResult = "No actions left.";
                return null;
            }

            if (Attacker.Combat.IsRestrained())
            {
                Field.LastResult = "Cannot Strike while restrained.";
                return null;
            }

            if (!Attacker.Combat.AllowsStrike(Attack))
            {
                Field.LastResult = "This Strike is unavailable in your current stance.";
                return null;
            }

            if (Attack.Name == "Jaws" && Attacker.Combat.Muzzled)
            {
                Field.LastResult = "Muzzled.";
                return null;
            }

            Attack.EnsureTraits();
            bool Ranged = Attack.WeaponType == Weapon.WeaponTypes.Range || ThrownWeapon != null;
            float ReachFeet = Attack.FarRange / PracticeMath.FeetToMeters;
            Vector3 Origin = Attacker.Position;
            MapInfo OriginFrame = CombatFrame.FrameOf(Attacker);
            if (ThrownWeapon != null)
            {
                ReachFeet = ThrownWeapon.RangeFeet;
                Origin = ThrownWeapon.Origin;
                OriginFrame = ThrownWeapon.OriginFrame;
            }
            float Distance = Vector3.Distance(Origin, CombatFrame.PositionIn(Target, OriginFrame));
            float FixedRangeFeet = AreaReachFeet;
            if (FixedRangeFeet <= 0f && ThrownWeapon == null)
            {
                FixedRangeFeet = Attack.MaximumStrikeRangeFeet;
            }
            if (Ranged && FixedRangeFeet > 0f)
            {
                if (AreaReachFeet <= 0f && Distance > PracticeMath.ToUnits(FixedRangeFeet) + .01f)
                {
                    Field.LastResult = "Out of range.";
                    return null;
                }
            }
            else if (Ranged && ReachFeet > 0f)
            {
                if (Distance > PracticeMath.MaximumRangeUnits(ReachFeet, Attacker.Combat.FarShot))
                {
                    Field.LastResult = "Out of range.";
                    return null;
                }
            }

            // The margin keeps a target exactly at the reach within it despite rounding, as for a fixed range.
            if (!Ranged && Distance > PracticeMath.ToUnits(ReachFeet + Attacker.Combat.ReachBonusFeet) + .01f)
            {
                Field.LastResult = "Out of reach.";
                return null;
            }

            if (Ranged && ThrownWeapon == null && Attack.Reload > 0 && !Attacker.Combat.Loaded)
            {
                Field.LastResult = "Not loaded.";
                return null;
            }

            RangedCover Cover = new RangedCover();
            if (Ranged)
            {
                if (ThrownWeapon != null)
                {
                    Cover = RangedCover.Measure(Attacker, Target, Origin, OriginFrame, ThrownWeapon.OriginCreature);
                }
                else
                {
                    Cover = Field.GetRangedCover(Attacker, Target);
                }
                if (Cover.Blocked)
                {
                    Field.LastResult = "The target has no clear line of effect.";
                    return null;
                }
            }

            if (StrikeSpell != null)
            {
                ResistanceBypass = Attacker.Combat.SpendSpellActions(ActionCost, StrikeSpell.CastSpell.ListTraitsRelativePath, false);
                StrikeSpell.SpendCastResource(StrikeSpell.GetCastRank());
            }
            else if (ActionCost > 0)
            {
                Attacker.Combat.SpendEncounterActions(ActionCost, UsesQuickenedAction);
            }
            int WeaponGripPenalty = Attacker.Combat.GetWeaponGripPenalty(Attack);
            if (ThrownWeapon != null)
            {
                Attacker.Combat.CombatEncounter.CommitThrownStrike(ThrownWeapon, Target);
            }
            PlayerCharacter Who = Attacker;
            StrikeRoll Roll = new StrikeRoll();
            Roll.Who = Who;
            Roll.Attacker = Attacker;
            Roll.Weapon = Attack;
            Roll.ResistanceBypass = ResistanceBypass;
            if (Augmentation != null)
            {
                Roll.IgnoresResistance = Augmentation.IgnoresResistance;
                Roll.HardnessDivisor = Augmentation.HardnessDivisor;
            }
            Roll.Activity = Activity;
            Roll.ActivityActionCost = ActionCost;
            if (Augmentation != null && Augmentation.ActivityActionCost > 0)
            {
                Roll.ActivityActionCost = Augmentation.ActivityActionCost;
            }
            Roll.UseLethalDamage = UseLethalDamage;
            // The Strikes a polymorph effect gives are magical.
            Roll.IsMagical = Attacker.BattleForm.IsFormWeapon(Attack);
            Attacker.BattleForm.AddAttackDamage(Attack, Roll.Packets);
            Roll.TargetTrait = Target.Combat.CreatureTrait;
            Roll.Distance = Distance;
            Roll.StrikesAlreadyMade = Attacker.Combat.StrikesThisTurn;
            bool OnOwnTurn = Field.Acting == Attacker;
            Roll.MissedWithThisWeapon = OnOwnTurn && Attacker.Combat.UseStrikeMiss(Attack);
            if (OnOwnTurn)
            {
                Attacker.Combat.RecordWeaponStrike(Attack, Target, Roll);
            }
            bool StrikeOpening = !Ranged && Target.Combat.UseStrikeOpening(Attacker, Attack);
            StrikeOpening |= EncounterSight.GetFlatCheckDifficulty(Field, Target, Attacker, true) >= EncounterSight.HiddenDifficulty;
            Roll.OffGuard = StrikeOpening || Field.TargetOffGuard(Attacker, Target, Ranged);
            if (Who != null)
            {
                StrikeRoll Prepared = PracticeMath.Prepare(Who, Attack, Attacker.Combat.StrikesThisTurn, Attacker.Combat.StrikesThisTurn, false, Distance);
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
                Roll.UntypedPenalty = PracticeMath.MapPenalty(Attacker.Combat.StrikesThisTurn);
            }

            if (ThrownWeapon != null)
            {
                Roll.AttackAbility = Attacker.DEX;
                Roll.DamageAbility = Attacker.STR;
            }
            FightRoll.RunTraits(Attack.ListTraits, Roll);
            FightRoll.RunTraits(Attacker.Combat.ListCombatTrait, Roll);
            FightRoll.RunFeats(Attacker.ListFeat, Roll);
            FightRoll.RunTraits(Attacker.Class.ListTraits, Roll);
            bool ForcesLethalStrikes = Attacker.ActiveSpells.ForcesLethalStrikes();
            if (ForcesLethalStrikes)
            {
                Roll.NonlethalStrike = false;
            }
            Roll.RaiseCircumstancePenalty(WeaponGripPenalty);
            Roll.RaiseCircumstancePenalty(Attacker.Combat.CircumstancePenalty("Attack"));
            Roll.RaiseCircumstancePenalty(ConditionRules.GetCircumstancePenaltyAgainst(Attacker, Target, "Attack"));
            Roll.CircumstanceDamageBonus -= ConditionRules.GetCircumstancePenaltyAgainst(Attacker, Target, "Damage");
            Roll.RaiseCircumstanceBonus(Attacker.ActiveSpells.GetBonus("Circumstance", "Attack"));
            Roll.ApplyLethalCircumstancePenalty();
            int StatusPenalty = Math.Max(Attacker.Combat.StatusPenalty("Attack"), ConditionRules.GetStatusPenaltyAgainst(Attacker, Target, "Attack"));
            if (Ranged || (Roll.AttackAbility == Attacker.DEX && Attacker.DEX > Attacker.STR))
            {
                StatusPenalty = Math.Max(StatusPenalty, Attacker.Combat.StatusPenalty("DEX"));
                if (ThrownWeapon != null)
                {
                    Roll.DamageAbility -= Attacker.Combat.StatusPenalty("STR");
                }
            }
            else
            {
                int StrengthPenalty = Attacker.Combat.StatusPenalty("STR");
                StatusPenalty = Math.Max(StatusPenalty, StrengthPenalty);
                Roll.DamageAbility -= StrengthPenalty;
            }

            StrikeContext Context = new StrikeContext(Attacker, Target, Attack, Roll);
            Context.Natural = Natural;
            Context.DieFace = DieFace;
            Context.Hold = Hold;
            Context.UseLethalDamage = UseLethalDamage;
            Context.Augmentation = Augmentation;
            Context.TriggeredByMovement = TriggeredByMovement;
            Context.ExtraAttackPenalty = ExtraAttackPenalty;
            Context.UsesFortune = UsesFortune;
            Context.Ranged = Ranged;
            Context.ReachFeet = ReachFeet;
            Context.FixedRangeFeet = FixedRangeFeet;
            Context.Distance = Distance;
            Context.CoverArmorBonus = Cover.ArmorBonus;
            Context.StrikeOpening = StrikeOpening;
            Context.OnOwnTurn = OnOwnTurn;
            Context.StatusPenalty = StatusPenalty;
            Context.SpellStrikeDamage = Attacker.ActiveSpells.GetStrikeDamage();
            Context.ForcesLethalStrikes = ForcesLethalStrikes;
            return Context;
        }

        /// <summary>Rolls the attack against the target's defense and leaves its degree in the context. False when the flat check fails: the Strike ends there.</summary>
        public bool RollStrikeAttack(StrikeContext Context)
        {
            PlayerCharacter Attacker = Context.Attacker;
            PlayerCharacter Target = Context.Target;
            Weapon Attack = Context.Attack;
            StrikeRoll Roll = Context.Roll;
            StrikeAugmentation Augmentation = Context.Augmentation;
            if (Target != Attacker)
            {
                ConditionRules.EndOnHostileAction(Target);
            }

            if (FightRoll.FailsFlatCheck(Field, Attacker, Target, Attack.IgnoresConcealment || (Augmentation != null && Augmentation.IgnoresConcealment)))
            {
                if (!Context.Hold && !Roll.HoldPenalty)
                {
                    Attacker.Combat.StrikesThisTurn++;
                }

                Attacker.Combat.Attacked = true;
                if (Context.OnOwnTurn)
                {
                    Attacker.Combat.RecordStrikeMiss(Attack);
                }
                Field.Report(new CombatLogLine().AddCombatant(Attacker).AddText(" used ").AddAction(Attack.Name).AddText(" on ").AddCombatant(Target).AddText(": ").AddCondition("flat check failed").AddText("."));
                return false;
            }

            if (Context.Ranged && Context.ReachFeet > 0f && Context.FixedRangeFeet <= 0f)
            {
                int Band = PracticeMath.RangeCircumstancePenalty(Context.Distance, Context.ReachFeet, Attacker.Combat.FarShot);
                Roll.RaiseCircumstancePenalty(Band);
            }

            int Defense = Field.GetDefenseBonus(Target, Context.Ranged, Context.TriggeredByMovement);
            if (Context.DefenseReaction != null)
            {
                Defense = Math.Max(Defense, Context.DefenseReaction.CircumstanceArmor);
            }
            if (!Attack.IgnoresCover && (Augmentation == null || !Augmentation.IgnoresCover))
            {
                Defense = Math.Max(Defense, Context.CoverArmorBonus);
            }
            Context.Armor = Field.ArmorOfStrike(Target, Roll.IgnoreCircumstance, Defense, Context.StrikeOpening);
            int Bonus = 0;
            if (Roll.Who != null)
            {
                Bonus = PracticeMath.AttackBonus(Roll.Who, Attack, Roll.AttackAbility);
            }

            Bonus += Attacker.DayAttackBonus;
            int AttackStatusBonus = Attacker.ActiveSpells.GetBonus("Status", "Attack");
            if (Augmentation != null)
            {
                AttackStatusBonus = Math.Max(AttackStatusBonus, Augmentation.StatusBonus);
            }

            Bonus += AttackStatusBonus;

            Field.LastPenalty = Roll.UntypedPenalty + Context.StatusPenalty + Context.ExtraAttackPenalty;
            Context.RolledNatural = Context.Natural;
            if (Context.OnOwnTurn && !Context.UsesFortune)
            {
                Context.Natural = Attacker.Combat.ApplyStrikeFortune(Context.Natural, !Attacker.Combat.Attacked);
                Context.UsesFortune = Context.Natural != Context.RolledNatural;
            }
            Context.AttackBonus = Bonus + Roll.CircumstanceBonus;
            Context.AttackPenalty = Field.LastPenalty + Roll.CircumstancePenalty;
            Context.NaturalBeforeDefense = Context.Natural;
            Context.Degree = PracticeMath.Degree(Context.Natural, Context.AttackBonus, Context.AttackPenalty, Context.Armor);
            return true;
        }

        /// <summary>Reads the degree from the natural roll the target left, then rolls the damage of the Strike into the context.</summary>
        public void RollStrikeDamage(StrikeContext Context)
        {
            PlayerCharacter Attacker = Context.Attacker;
            PlayerCharacter Target = Context.Target;
            Weapon Attack = Context.Attack;
            StrikeRoll Roll = Context.Roll;
            StrikeAugmentation Augmentation = Context.Augmentation;
            int DieFace = Context.DieFace;
            StrikeDegree Degree = PracticeMath.Degree(Context.Natural, Context.AttackBonus, Context.AttackPenalty, Context.Armor);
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
            if (!Hit && Context.OnOwnTurn)
            {
                Attacker.Combat.RecordStrikeMiss(Attack);
            }
            int Damage = 0;
            if (Hit)
            {
                FightRoll.RunDamage(Attack.ListTraits, Roll);
                FightRoll.RunDamage(Attacker.Combat.ListCombatTrait, Roll);
                FightRoll.RunFeatDamage(Attacker.ListFeat, Roll);
                FightRoll.RunDamage(Attacker.Class.ListTraits, Roll);
                if (Augmentation != null)
                {
                    FightRoll.RunDamage(Augmentation.DamageTrait, Roll);
                    Roll.DiceCount += Augmentation.ExtraWeaponDice;
                }
                Attacker.Combat.ApplyStanceHitDamage(Target, Roll);
                DamageWhen = "Hit";
                if (Degree == StrikeDegree.CriticalSuccess)
                {
                    AdditionalDamageWhen = "Critical";
                }

                Damage = GetHitDamage(Roll, Degree, DieFace);
                if (Roll.DiceCount > 0)
                {
                    AddExtraDamage(Context, Degree, DieFace);
                }
            }
            else if (Degree == StrikeDegree.Failure)
            {
                DamageWhen = "Failure";
                Damage = FightRoll.SumWhen(Roll, "Failure", DieFace, false, 2);
            }

            DamagePacket AugmentedDamage = null;
            int AugmentedAmount = 0;
            if (Hit && Augmentation != null)
            {
                AugmentedDamage = Augmentation.ExtraDamage;
                AugmentedAmount = FightRoll.PacketAmount(AugmentedDamage, DieFace, Roll.Critical);
            }

            DamagePacket FormDamage = null;
            int FormAmount = 0;
            if (Hit && Context.SpellStrikeDamage != null)
            {
                FormDamage = Context.SpellStrikeDamage;
                FormAmount = FightRoll.PacketAmount(FormDamage, DieFace, Roll.Critical);
                if (AugmentedDamage != null && FormDamage != null && AugmentedDamage.Type == FormDamage.Type && AugmentedDamage.IsMagical == FormDamage.IsMagical)
                {
                    AugmentedAmount += FormAmount;
                    FormDamage = null;
                    FormAmount = 0;
                }
            }
            bool Nonlethal = !Context.UseLethalDamage && (Roll.NonlethalStrike || FightRoll.IsNonlethal(Roll, DamageWhen, AdditionalDamageWhen, 2));
            if (Context.ForcesLethalStrikes)
            {
                Nonlethal = false;
            }

            Context.Degree = Degree;
            Context.Damage = Damage;
            Context.AugmentedDamage = AugmentedDamage;
            Context.AugmentedAmount = AugmentedAmount;
            Context.FormDamage = FormDamage;
            Context.FormAmount = FormAmount;
            Context.Nonlethal = Nonlethal;
            Context.CountStrike = !Context.Hold && !Roll.HoldPenalty;
            Context.ExpendsLoadedShot = Context.Ranged && Attack.Reload > 0;
        }

        // A Strike without weapon dice deals the damage of its packets. A weapon Strike deals its weapon damage: its packets of other types are added apart, each against
        // the target's resistance to its type, and its persistent packets are given after the hit.
        private static int GetHitDamage(StrikeRoll Roll, StrikeDegree Degree, int DieFace)
        {
            if (Roll.Packets.Count > 0 && Roll.DiceCount == 0)
            {
                return FightRoll.SumPackets(Roll, Degree, DieFace);
            }

            int[] ArrayFaces = null;
            if (DieFace > 0)
            {
                ArrayFaces = new int[] { DieFace };
            }
            return PracticeMath.ResolveDamage(Roll, ArrayFaces, null);
        }

        /// <summary>Counts the Strike as made: the loaded shot is spent and the Strike counts toward the attack penalty. Done once per Strike, when its damage is applied or kept for later.</summary>
        public static void AdvanceStrike(StrikeContext Context)
        {
            if (Context.ExpendsLoadedShot)
            {
                Context.Attacker.Combat.Loaded = false;
                Context.ExpendsLoadedShot = false;
            }

            if (Context.CountStrike)
            {
                Context.Attacker.Combat.StrikesThisTurn++;
                Context.CountStrike = false;
            }

            Context.Attacker.Combat.Attacked = true;
        }

        // The attack roll and the damage of the Strike, step by step, for the fight record.
        private void AddStrikeDetails(StrikeContext Context, int StrikesBefore, int RolledDamage, int DealtDamage, int HPBefore)
        {
            StrikeRoll Roll = Context.Roll;
            Field.AddResultInvolved(Context.Attacker);
            Field.AddResultInvolved(Context.Target);
            string Natural = "d20 " + Context.Natural;
            if (Context.RolledNatural != Context.Natural)
            {
                Natural += " (rolled " + Context.RolledNatural + ")";
            }

            int Total = Context.Natural + Context.AttackBonus - Context.AttackPenalty;
            Field.AddResultDetail("Attack: " + Natural + " + " + Context.AttackBonus + " - " + Context.AttackPenalty + " = " + Total + " vs AC " + Context.Armor + ": "
                + FightRoll.DegreeName(Context.Degree));
            Field.AddResultDetail("  Bonus " + Context.AttackBonus + ": " + (Context.AttackBonus - Roll.CircumstanceBonus) + " attack, " + Roll.CircumstanceBonus + " circumstance");
            Field.AddResultDetail("  Penalty " + Context.AttackPenalty + ": " + Roll.UntypedPenalty + " multiple attack (Strike " + (StrikesBefore + 1) + " this turn), " + Context.StatusPenalty + " status, "
                + Context.ExtraAttackPenalty + " extra, " + Roll.CircumstancePenalty + " circumstance");
            if (Context.CoverArmorBonus > 0)
            {
                Field.AddResultDetail("  Cover: AC uses a defense bonus of at least " + Context.CoverArmorBonus);
            }

            if (Roll.ListDamageDetail.Count > 0)
            {
                Field.AddResultDetail("Damage rolled " + RolledDamage + ":");
                foreach (string DamageDetail in Roll.ListDamageDetail)
                {
                    Field.AddResultDetail(DamageDetail);
                }
            }
            if (Roll.ListDamageDetail.Count > 0 || DealtDamage > 0)
            {
                Field.AddResultDetail("Damage taken " + DealtDamage + " after shield, resistances and hardness. HP " + HPBefore + " -> " + Context.Target.CurrentHP);
            }
        }

        private int ApplyStrike(StrikeContext Context, int Damage)
        {
            PlayerCharacter Attacker = Context.Attacker;
            PlayerCharacter Target = Context.Target;
            StrikeDegree Degree = Context.Degree;
            int RolledDamage = Damage;
            int HPBefore = Target.CurrentHP;
            Damage = Field.OfferBlock(Target, Damage, Attacker);
            int DyingIncrease = 1;
            if (Degree == StrikeDegree.CriticalSuccess)
            {
                DyingIncrease = 2;
            }

            Damage = FightRoll.ApplyHurt(Target, Damage, Context.Nonlethal, DyingIncrease, Context.Roll.HardnessDivisor, !Context.SkipsDamageFlatCheck);
            if (Damage > 0)
            {
                ConditionRules.SickenOnDamagingSource(Attacker, Target);
            }
            FightRoll.ApplyConditions(Target, Context.Roll, Degree, Attacker);
            int StrikesBefore = Attacker.Combat.StrikesThisTurn;
            AdvanceStrike(Context);
            Field.LastDamage = Damage;
            AddStrikeDetails(Context, StrikesBefore, RolledDamage, Damage, HPBefore);
            Field.Report(new CombatLogLine().AddCombatant(Attacker).AddText(" used ").AddAction(Context.Attack.Name).AddText(" on ").AddCombatant(Target).AddText(": ").AddDegree(Degree).AddText("."));
            if (Context.RolledNatural != Context.NaturalBeforeDefense)
            {
                Field.ReportOutcome(new CombatLogLine().AddAction("Fortune").AddText(" changed the roll from ").AddNumber(Context.RolledNatural).AddText(" to ").AddNumber(Context.NaturalBeforeDefense).AddText("."));
            }
            if (Context.NaturalBeforeDefense != Context.Natural)
            {
                Field.ReportOutcome(new CombatLogLine().AddAction("Defensive reroll").AddText(" changed the roll from ").AddNumber(Context.NaturalBeforeDefense).AddText(" to ").AddNumber(Context.Natural).AddText("."));
            }
            if (Damage > 0)
            {
                Field.ReportOutcome(new CombatLogLine().AddCombatant(Target).AddText(" was hit for ").AddNumber(Damage).AddText(" damage, ").AddNumber(Target.CurrentHP).AddText(" HP left."));
            }
            if (Context.Roll.Hit)
            {
                Context.Roll.DamageDealt = Damage;
                FightRoll.RunStrikeHitEffects(Context.Attack.ListTraits, Field, Attacker, Target, Context.Roll);
                FightRoll.RunStrikeHitEffects(Attacker.Combat.ListCombatTrait, Field, Attacker, Target, Context.Roll);
                FightRoll.RunFeatStrikeHitEffects(Attacker.ListFeat, Field, Attacker, Target, Context.Roll);
                FightRoll.RunStrikeHitEffects(Attacker.Class.ListTraits, Field, Attacker, Target, Context.Roll);
                FightRoll.RememberPersistent(Target, Context.Roll, !Target.Combat.Dead);
                foreach (Weapon StanceWeapon in Target.Combat.GetStanceWeapons())
                {
                    if (StanceWeapon.ListTraits != null)
                    {
                        foreach (Trait ActiveTrait in StanceWeapon.ListTraits)
                        {
                            LifeSimBattleContext BattleContext = LifeSimCharacterParams.GlobalParams.BattleContext;
                            foreach (BaseAutomaticSkill ActiveSkill in ActiveTrait.ListActiveSkill)
                            {
                                // Written before each skill: an effect can start another strike.
                                BattleContext.Self = Target;
                                BattleContext.Opponent = Attacker;
                                BattleContext.Roll = Context.Roll;
                                BattleContext.Fight = Field;
                                BattleContext.TraitWeapon = StanceWeapon;
                                ActiveSkill.AddSkillEffectsToTarget(LifeSimRequirement.AfterStrikeReceivedRequirementName);
                            }
                        }
                    }
                }
            }
            return Damage;
        }
    }
}
