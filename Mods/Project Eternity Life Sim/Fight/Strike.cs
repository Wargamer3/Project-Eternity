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
            StrikeContext Context = PrepareStrike(Attacker, Target, Attack, Natural, DieFace, ActionCost, Activity, Hold, new StrikeChoice(UseLethalDamage, string.Empty), null, null);
            if (Context == null)
            {
                return 0;
            }

            return StartEncounterStrike(Context, false).DamageDealt;
        }

        // A Strike with a swing: its rolls are made at once, and its damage once the swing reaches the target, when the target flinches.
        internal int MakeWithContact(PlayerCharacter Attacker, PlayerCharacter Target, Weapon Attack, int Natural, int ActionCost, string Activity, StrikeChoice Choice,
            StrikeContact Contact)
        {
            StrikeContext Context = PrepareStrike(Attacker, Target, Attack, Natural, 0, ActionCost, Activity, false, Choice, null, null);
            if (Context == null)
            {
                return 0;
            }

            return StartEncounterStrike(Context, true, Contact).DamageDealt;
        }

        // A swung Strike at a space the attacker guessed, at the creature it can't detect found there (EncounterGuessedSpace).
        internal int MakeAtGuessedSpace(PlayerCharacter Attacker, PlayerCharacter Target, Weapon Attack, int Natural, StrikeChoice Choice, StrikeContact Contact)
        {
            StrikeContext Context = PrepareStrike(Attacker, Target, Attack, Natural, 0, 1, string.Empty, false, Choice, null, null, false, null, null, 0f, 0, false, true);
            if (Context == null)
            {
                return 0;
            }

            return StartEncounterStrike(Context, true, Contact).DamageDealt;
        }

        // A Strike at a guessed space with no creature in it, whose cost is paid: it counts for the multiple attack penalty and as a hostile action, and the attacker shows where
        // it is. The log says only that it missed.
        public void MissGuessedSpace(PlayerCharacter Attacker, Weapon Attack, StrikeChoice Choice)
        {
            Field.LastDamage = 0;
            Field.LastDegree = StrikeDegree.Failure;
            Attacker.ActiveSpells.NoteHostileAction();
            Field.Awareness.RevealActing(Field, Attacker);
            Attacker.Combat.StrikesThisTurn++;
            Attacker.Combat.Attacked = true;
            if (Field.Acting == Attacker)
            {
                Attacker.Combat.RecordStrikeMiss(Attack);
            }

            if (Attack.WeaponType == Weapon.WeaponTypes.Range)
            {
                Attack.Load.Fire(Choice.FiresAllBarrels);
            }

            Field.Report(EncounterGuessedSpace.CreateMissLine(Attacker, Attack.Name));
        }

        // Starts a Strike whose attacker swings, shoots or throws once it is rolled: its damage lands when that reaches the target.
        private EncounterStrike StartSwungStrike(StrikeContext Context)
        {
            EncounterStrike StartedStrike = new EncounterStrike(Field, Context);
            Field.StartSequence(StartedStrike, Context.Target);
            return StartedStrike;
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
            StrikeContext Context = PrepareStrike(Creature, Creature, Attack, Natural, 0, 0, "", false, new StrikeChoice(), null, null);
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
            StrikeAugmentation Augmentation, bool UseLethalDamage)
        {
            StrikeContext Context = PrepareStrike(Attacker, Target, Attack, Natural, 0, 0, Activity, false, new StrikeChoice(UseLethalDamage, string.Empty), Augmentation, null);
            if (Context == null)
            {
                return null;
            }

            return StartSwungStrike(Context);
        }

        /// <summary>
        /// Starts one of the Strikes of an activity that count toward the multiple attack penalty once all are made: the activity counts them then. Null when the Strike cannot
        /// be made: LastResult says why.
        /// </summary>
        public EncounterStrike StartHeldStrike(PlayerCharacter Attacker, PlayerCharacter Target, Weapon Attack, int Natural, string Activity)
        {
            StrikeContext Context = PrepareStrike(Attacker, Target, Attack, Natural, 0, 0, Activity, true, new StrikeChoice(), null, null);
            if (Context == null)
            {
                return null;
            }

            return StartSwungStrike(Context);
        }

        /// <summary>
        /// Prepares the Strike of a blow that touches its target in an action fight (ActionBlow): it costs no action and doesn't count toward the multiple attack penalty.
        /// Null when it cannot be made: LastResult says why.
        /// </summary>
        public StrikeContext PrepareActionBlow(PlayerCharacter Attacker, PlayerCharacter Target, Weapon Attack, StrikeChoice Choice)
        {
            return PrepareStrike(Attacker, Target, Attack, RandomHelper.Next(20) + 1, 0, 0, string.Empty, true, Choice, null, null);
        }

        // Rolls the prepared blow and deals its damage at once: its swing has already reached the target.
        public EncounterStrike PlayActionBlow(StrikeContext Context)
        {
            return StartEncounterStrike(Context, true);
        }

        /// <summary>
        /// Starts a Strike a spell has its user make, by the rules of the spell: an activity of the spell's name. Null when the Strike cannot be made: LastResult says why.
        /// </summary>
        public EncounterStrike StartSpellStrike(PlayerCharacter SpellUser, PlayerCharacter Target, Weapon Attack, int Natural, SpellStrike MadeStrike)
        {
            SpellStrikeRules StrikeRules = MadeStrike.Rules;
            EncounterWeaponFlight HurledWeapon = null;
            if (StrikeRules.HurlsWeapon)
            {
                HurledWeapon = new EncounterWeaponFlight(SpellUser, Attack, StrikeRules.ReachFeet, false, true);
            }

            StrikeChoice Choice = StrikeRules.GetChoice(SpellUser, Attack);
            if (MadeStrike.Group != null && HurledWeapon == null)
            {
                HurledWeapon = MadeStrike.Group.GetFlight(Attack, Choice);
            }

            // Outside its own turn the spell user rolls as if it had made no Strike yet, and the Strike does not count as one.
            int PreviousStrikeCount = SpellUser.Combat.StrikesThisTurn;
            bool OnOwnTurn = Field.IsActing(SpellUser);
            if (!OnOwnTurn)
            {
                SpellUser.Combat.StrikesThisTurn = 0;
            }

            StrikeContext Context = PrepareStrike(SpellUser, Target, Attack, Natural, 0, 0, MadeStrike.MakingSpell.CastSpell.Name, MadeStrike.Group != null || !OnOwnTurn, Choice,
                new StrikeAugmentation(MadeStrike), null, false, null, HurledWeapon, StrikeRules.GetFixedReachFeet(SpellUser, Attack), 0,
                MadeStrike.UsesFortune(), false, MadeStrike.IsReaction);
            if (!OnOwnTurn)
            {
                SpellUser.Combat.StrikesThisTurn = PreviousStrikeCount;
            }

            if (Context == null)
            {
                return null;
            }

            // The projectile an earlier Strike shot goes on: nothing is shot again.
            if (HurledWeapon == null && MadeStrike.Group != null && MadeStrike.Group.FollowsShot())
            {
                return StartEncounterStrike(Context, true);
            }

            return StartSwungStrike(Context);
        }

        public int ApplyWeaponImpact(PlayerCharacter Attacker, PlayerCharacter Target, Weapon Attack)
        {
            StrikeRoll Roll = PrepareHitRoll(Attacker, Target, Attack);
            int Damage = FightRoll.ApplyResistance(Target, Roll.DamageType, GetHitDamage(Roll, StrikeDegree.Success, 0), Roll);
            bool Nonlethal = Roll.NonlethalStrike || FightRoll.IsNonlethal(Roll, "Hit", null, 2);
            return Field.Hurt(Target, Damage, Nonlethal, Attacker);
        }

        // The damage a hit with the weapon would deal without any of its dice, by type.
        public List<DamagePacket> GetFlatHitDamage(PlayerCharacter Attacker, PlayerCharacter Target, Weapon Attack)
        {
            StrikeRoll Roll = PrepareHitRoll(Attacker, Target, Attack);
            DamagePacket WeaponDamage = new DamagePacket();
            WeaponDamage.Type = Roll.DamageType;
            WeaponDamage.Flat = Roll.FlatBonus + Roll.DamageAbility + Roll.ExtraDamage + Roll.WeaponSpecializationDamage + Roll.CircumstanceDamageBonus + Roll.StatusDamageBonus;
            List<DamagePacket> ListFlatDamage = new List<DamagePacket>();
            ListFlatDamage.Add(WeaponDamage);
            foreach (DamagePacket HitDamage in Roll.Packets)
            {
                if (HitDamage.When == "Hit" && HitDamage.Flat > 0)
                {
                    DamagePacket FlatDamage = new DamagePacket();
                    FlatDamage.Type = HitDamage.Type;
                    FlatDamage.Flat = HitDamage.Flat;
                    ListFlatDamage.Add(FlatDamage);
                }
            }

            return ListFlatDamage;
        }

        // The damage a hit with the weapon would deal, its dice included, by type.
        public List<DamagePacket> GetHitDamage(PlayerCharacter Attacker, PlayerCharacter Target, Weapon Attack)
        {
            StrikeRoll Roll = PrepareHitRoll(Attacker, Target, Attack);
            DamagePacket WeaponDamage = new DamagePacket();
            WeaponDamage.Type = Roll.DamageType;
            WeaponDamage.Count = Roll.DiceCount;
            WeaponDamage.Faces = Roll.DiceFaces;
            WeaponDamage.Flat = Roll.FlatBonus + Roll.DamageAbility + Roll.ExtraDamage + Roll.WeaponSpecializationDamage + Roll.CircumstanceDamageBonus + Roll.StatusDamageBonus;
            List<DamagePacket> ListHitDamage = new List<DamagePacket>();
            ListHitDamage.Add(WeaponDamage);
            foreach (DamagePacket AddedDamage in Roll.Packets)
            {
                if (AddedDamage.When == "Hit")
                {
                    ListHitDamage.Add(AddedDamage);
                }
            }

            return ListHitDamage;
        }

        // True when the target is off-guard to an attacker it can't see.
        private bool IsHiddenFrom(PlayerCharacter Target, PlayerCharacter Attacker)
        {
            return EncounterSight.GetFlatCheckDifficulty(Field, Target, Attacker, true) >= EncounterSight.HiddenDifficulty && !Target.Combat.DeniesAdvantageOf(Attacker);
        }

        // The roll of a hit with the weapon that isn't a Strike, once what the attacker has to say about it did.
        private StrikeRoll PrepareHitRoll(PlayerCharacter Attacker, PlayerCharacter Target, Weapon Attack)
        {
            StrikeRoll Roll = PracticeMath.Prepare(Attacker, Attack, 0, 0, false, CombatFrame.Distance(Attacker, Target));
            Roll.Attacker = Attacker;
            Attacker.UnarmedAttacks.AddSpellDamage(Roll);
            Roll.RaiseStatusDamageBonus(Attacker.ActiveSpells.GetBonus("Status", "Damage"));
            Roll.TargetTrait = Target.Combat.CreatureTrait;
            FightRoll.PlayStrikeMoment(Field, Target, Roll, LifeSimRequirement.BeforeStrikeRollRequirementName);
            if (Attack.WeaponType != Weapon.WeaponTypes.Range)
            {
                Roll.DamageAbility -= Roll.GetDamagePenalty(Attacker);
            }

            Roll.Hit = true;
            FightRoll.PlayStrikeMoment(Field, Target, Roll, LifeSimRequirement.BeforeStrikeDamageRequirementName);
            return Roll;
        }

        /// <summary>
        /// Starts a Strike made as a reaction. Null when the Strike cannot be made: LastResult says why.
        /// The Strike may still wait for the target: read its context once IsComplete is set.
        /// </summary>
        public EncounterReactionStrike StartReactionStrike(PlayerCharacter Attacker, PlayerCharacter Target, Weapon Attack, int Natural, string Activity,
            int AttackPenalty, bool TriggeredByMovement)
        {
            return StartReactionStrike(Attacker, Target, Attack, Natural, Activity, AttackPenalty, TriggeredByMovement, 0f);
        }

        // ReachFeet: how far a melee Strike reaches when that isn't the reach of its attack. 0 otherwise.
        public EncounterReactionStrike StartReactionStrike(PlayerCharacter Attacker, PlayerCharacter Target, Weapon Attack, int Natural, string Activity,
            int AttackPenalty, bool TriggeredByMovement, float ReachFeet)
        {
            // Outside its own turn the attacker rolls as if it had made no Strike yet, and the reaction does not count as one.
            int PreviousStrikeCount = Attacker.Combat.StrikesThisTurn;
            bool OnOwnTurn = Field.Acting == Attacker;
            if (!OnOwnTurn)
            {
                Attacker.Combat.StrikesThisTurn = 0;
            }

            StrikeContext Context = PrepareStrike(Attacker, Target, Attack, Natural, 0, 0, Activity, !OnOwnTurn, new StrikeChoice(), null, null, TriggeredByMovement, null, null, ReachFeet,
                AttackPenalty, false, false, true);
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
        /// Applies rolled Strikes against one target with their damage combined against its resistances and the reactions to that damage. Each Strike reports its own result.
        /// A null entry is a Strike with nothing left to apply. Returns the damage dealt.
        /// </summary>
        public int ApplyCombinedDamage(PlayerCharacter Target, List<StrikeContext> ListContext, DamageReactions Reactions)
        {
            int[] ArrayDamage = GetCombinedDamage(Target, ListContext, Reactions).GetDamageByStrike(Target, ListContext.Count, Reactions);
            int TotalDamage = 0;
            for (int C = 0; C < ListContext.Count; C++)
            {
                StrikeContext CombinedStrike = ListContext[C];
                if (CombinedStrike != null)
                {
                    TotalDamage += ApplyStrike(CombinedStrike, ArrayDamage[C], Reactions);
                }
            }

            return TotalDamage;
        }

        // The damage the rolled Strikes deal to the target together, by type, before its resistances: what the reactions to that damage are asked about.
        public Dictionary<string, int> GetCombinedDamageByType(PlayerCharacter Target, List<StrikeContext> ListContext)
        {
            return GetCombinedDamage(Target, ListContext, new DamageReactions()).GetDamageByType();
        }

        private static StrikeDamageByType GetCombinedDamage(PlayerCharacter Target, List<StrikeContext> ListContext, DamageReactions Reactions)
        {
            StrikeDamageByType CombinedDamage = new StrikeDamageByType();
            for (int C = 0; C < ListContext.Count; C++)
            {
                if (ListContext[C] != null)
                {
                    AddStrikeDamage(CombinedDamage, C, ListContext[C], Reactions.IgnoresPrecision(Target));
                }
            }

            return CombinedDamage;
        }

        /// <summary>Prepares one Strike of a Strike pair, which already paid its cost. Null when the Strike cannot be made: LastResult says why.</summary>
        public StrikeContext PreparePairedStrike(PlayerCharacter Attacker, PlayerCharacter Target, Weapon Attack, int Natural, int DieFace, string Activity, bool UseLethalDamage,
            StrikeAugmentation Augmentation, SpellResistanceBypass ResistanceBypass)
        {
            return PrepareStrike(Attacker, Target, Attack, Natural, DieFace, 0, Activity, false, new StrikeChoice(UseLethalDamage, string.Empty), Augmentation, null, false, ResistanceBypass);
        }

        /// <summary>Applies the two hits of a Strike pair on one target. Damage of the same type is combined before the resistances of the target.</summary>
        public void ApplyPairedHits(StrikeContext First, StrikeContext Second, DamageReactions Reactions, out int FirstDamage, out int SecondDamage)
        {
            List<StrikeContext> ListPair = new List<StrikeContext>();
            ListPair.Add(First);
            ListPair.Add(Second);
            int[] ArrayDamage = GetCombinedDamage(First.Target, ListPair, Reactions).GetDamageByStrike(First.Target, 2, Reactions);
            FirstDamage = ApplyStrike(First, ArrayDamage[0], Reactions);
            SecondDamage = ApplyStrike(Second, ArrayDamage[1], Reactions);
        }

        // Adds the damage of a rolled Strike to the damage its target takes by type: its weapon damage, without its precision damage when a reaction has the target
        // ignore it, the damage of its augmentation and of the spell it delivers, its extra packets, and what the reactions to it add to its hit.
        private static void AddStrikeDamage(StrikeDamageByType TargetDamage, int StrikeIndex, StrikeContext Context, bool IgnoresPrecision)
        {
            StrikeRoll Roll = Context.Roll;
            string WeaponDamageType = Roll.DamageType;
            List<string> ListDamageTrait = Roll.GetDamageTraits();
            string IgnoredStrikeName = GetIgnoredStrikeName(Context, ListDamageTrait);
            if (IgnoredStrikeName.Length > 0)
            {
                TargetDamage.Add(StrikeIndex, WeaponDamageType, 0, 0);
                TargetDamage.IgnoreStrike(IgnoredStrikeName);
                return;
            }

            int WeaponDamage = Context.Damage;
            int PrecisionDamage = Math.Min(WeaponDamage, Roll.PrecisionDamage);
            if (IgnoresPrecision)
            {
                WeaponDamage -= PrecisionDamage;
                PrecisionDamage = 0;
            }

            if (Roll.IgnoresPrecisionDefenses)
            {
                // It counts as the damage of the weapon then.
                PrecisionDamage = 0;
            }

            TargetDamage.AddDamageTraits(ListDamageTrait);
            TargetDamage.AddWeaknesses(Roll.DicWeaknessDamageByName);
            TargetDamage.Add(StrikeIndex, WeaponDamageType, FightRoll.GetWeakestDefenseType(Context.Target, Roll), WeaponDamage, PrecisionDamage, Roll.GetMaterials(),
                Roll.GetResistanceBypass(WeaponDamageType));
            if (Context.AugmentedDamage != null)
            {
                TargetDamage.Add(StrikeIndex, Context.AugmentedDamage.Type, Context.AugmentedAmount, Roll.GetResistanceBypass(Context.AugmentedDamage.Type));
            }

            for (int E = 0; E < Context.ListExtraDamage.Count; E++)
            {
                DamagePacket ExtraDamage = Context.ListExtraDamage[E];
                TargetDamage.Add(StrikeIndex, ExtraDamage.Type, Context.ListExtraAmount[E], Roll.GetResistanceBypass(ExtraDamage.Type));
            }

            // The damage the reactions to the Strike add to its hit, as a cry that rings with an ally's critical blow.
            if (Roll.Hit)
            {
                foreach (DamagePacket ReactionDamage in Context.Reactions.GetExtraDamage())
                {
                    TargetDamage.Add(StrikeIndex, ReactionDamage.Type, ReactionDamage.Flat, Roll.GetResistanceBypass(ReactionDamage.Type));
                }
            }
        }

        // The immunity that has the target take nothing from a Strike that hits it, as one to nonlethal attacks. Empty for none.
        private static string GetIgnoredStrikeName(StrikeContext Context, List<string> ListDamageTrait)
        {
            if (!Context.Roll.Hit)
            {
                return string.Empty;
            }

            if (Context.Nonlethal && Context.Target.Combat.IsImmune(DamageTypeGroups.NonlethalAttacks))
            {
                return DamageTypeGroups.NonlethalAttacks;
            }

            if (DamageTypeGroups.HasTrait(ListDamageTrait, DamageTypeGroups.NonmagicalAttacks) && Context.Target.Combat.IsImmune(DamageTypeGroups.NonmagicalAttacks))
            {
                return DamageTypeGroups.NonmagicalAttacks;
            }

            return string.Empty;
        }

        // The packets of the weapon Strike that apply on its degree, rolled, doubled on a critical hit except the ones that apply only then.
        private static bool IsPersistentBleed(DamagePacket StrikePacket)
        {
            return StrikePacket.When == "Persistent" && StrikePacket.Type == "Bleed";
        }

        // The spells affecting the target can add damage to the Strike that hits it, persistent damage included.
        private void AddStruckDamage(StrikeContext Context, int Damage, StrikeDegree Degree, int DieFace)
        {
            List<DamagePacket> ListStruckDamage = Context.Target.ActiveSpells.TakeStruckDamage(Context.Attacker, Damage, Context.Roll.DamageType, Field.Round);
            foreach (DamagePacket StruckDamage in ListStruckDamage)
            {
                if (StruckDamage.When == "Persistent")
                {
                    Context.Roll.Packets.Add(StruckDamage);
                }
            }

            AddExtraDamage(Context, ListStruckDamage, Degree, DieFace);
        }

        // The target takes the splash of the Strike with its weapon damage, of the same type. The creatures around it take it once it is hit (DamageSplash).
        private static void AddSplashDamage(StrikeContext Context)
        {
            StrikeRoll Roll = Context.Roll;
            if (Roll.SplashDamage <= 0)
            {
                return;
            }

            DamagePacket SplashPacket = new DamagePacket();
            SplashPacket.Flat = Roll.SplashDamage;
            SplashPacket.Type = Roll.DamageType;
            Context.ListExtraDamage.Add(SplashPacket);
            Context.ListExtraAmount.Add(Roll.SplashDamage);
        }

        private static void AddExtraDamage(StrikeContext Context, List<DamagePacket> ListAddedDamage, StrikeDegree Degree, int DieFace)
        {
            bool DoublesDamage = Degree == StrikeDegree.CriticalSuccess && !Context.Roll.TargetIgnoresCriticalHits;
            foreach (DamagePacket ExtraDamage in ListAddedDamage)
            {
                if (ExtraDamage.When == "Hit" || (ExtraDamage.When == "Critical" && Degree == StrikeDegree.CriticalSuccess))
                {
                    bool DoublesExtraDamage = ExtraDamage.When == "Hit" && DoublesDamage && !ExtraDamage.IsWeakness;
                    Context.ListExtraDamage.Add(ExtraDamage);
                    Context.ListExtraAmount.Add(FightRoll.PacketAmount(ExtraDamage, DieFace, DoublesExtraDamage, Context.Roll.ListDamageDetail, Context.Roll.SharedDice));
                }
            }
        }

        // Applies a rolled Strike against its target's resistances and the reactions to its damage.
        public int ApplyWithResistance(StrikeContext Context, DamageReactions Reactions)
        {
            List<StrikeContext> ListStrike = new List<StrikeContext>();
            ListStrike.Add(Context);
            if (Context.Augmentation == null || Context.Augmentation.MadeStrike == null || Context.Augmentation.MadeStrike.ListCombinedHit == null || !Context.Roll.Hit)
            {
                return ApplyCombinedDamage(Context.Target, ListStrike, Reactions);
            }

            List<StrikeContext> ListEarlierHit = new List<StrikeContext>();
            foreach (StrikeContext CombinedHit in Context.Augmentation.MadeStrike.ListCombinedHit)
            {
                if (CombinedHit.Target == Context.Target)
                {
                    ListEarlierHit.Add(CombinedHit);
                }
            }

            Context.Augmentation.MadeStrike.ListCombinedHit.Add(Context);
            StrikeDamageByType EarlierDamage = GetCombinedDamage(Context.Target, ListEarlierHit, new DamageReactions());
            return ApplyStrike(Context, GetCombinedDamage(Context.Target, ListStrike, Reactions).GetAddedDamage(Context.Target, EarlierDamage, Reactions), Reactions);
        }

        /// <summary>
        /// A block takes the Strike's hit in the target's place, as a wooden double: the target takes only the damage the block can't hold, without the hit's other
        /// effects. The Strike counts as made. Returns the damage dealt.
        /// </summary>
        public int ApplyAbsorbedStrike(StrikeContext Context, AttackAbsorber Absorber, DamageReactions Reactions)
        {
            int RolledDamage = 0;
            foreach (int TypeDamage in GetDamageByType(Context).Values)
            {
                RolledDamage += TypeDamage;
            }

            int Damage = Reactions.Hurt(Field, new HurtEvent(Context.Target, Context.Attacker, Absorber.GetExcessDamage(RolledDamage), false, 1, 1, true, false));
            AdvanceStrike(Context);
            Field.LastDegree = Context.Degree;
            Field.LastDamage = Damage;
            Field.Report(new CombatLogLine().AddCombatant(Context.Attacker).AddText(" used ").AddAction(Context.Attack.Name).AddText(" on ").AddCombatant(Context.Target).AddText(": ")
                .AddDegree(Context.Degree).AddText("."));
            Field.ReportOutcome(new CombatLogLine().AddText("The " + Absorber.Name + " takes the blow: ").AddNumber(RolledDamage - Damage).AddText(" held, ").AddCombatant(Context.Target)
                .AddText(" takes ").AddNumber(Damage).AddText(", ").AddNumber(Context.Target.CurrentHP).AddText(" HP left."));
            return Damage;
        }

        // The damage a rolled Strike deals to its target by type, before its resistances.
        public Dictionary<string, int> GetDamageByType(StrikeContext Context)
        {
            List<StrikeContext> ListStrike = new List<StrikeContext>();
            ListStrike.Add(Context);
            return GetCombinedDamageByType(Context.Target, ListStrike);
        }

        /// <summary>
        /// A Strike that delivers a spell, carrying its augmentation. False when the Strike cannot be made: LastResult says why.
        /// </summary>
        internal bool MakeSpellStrike(PlayerCharacter Attacker, PlayerCharacter Target, Weapon Attack, int Natural, int ActionCost, string Activity, bool UseLethalDamage,
            StrikeAugmentation Augmentation, CastableSpell StrikeSpell)
        {
            StrikeContext Context = PrepareStrike(Attacker, Target, Attack, Natural, 0, ActionCost, Activity, false, new StrikeChoice(UseLethalDamage, string.Empty), Augmentation, StrikeSpell);
            if (Context == null)
            {
                return false;
            }

            // The spell is the whole action. Its Strike is a part of it, and the hostile action.
            Context.ActionScope = CreatureAction.Scopes.Part;
            Field.StartAction(StrikeSpell.CreateCastActionWithoutFoe(), new EncounterStrike(Field, Context));
            return true;
        }

        internal bool MakeThrownStrike(EncounterWeaponFlight Flight, PlayerCharacter Target, int Natural, StrikeChoice Choice)
        {
            return MakeThrownStrike(Flight, Target, Natural, Choice, false);
        }

        // AtGuessedSpace throws the weapon at a creature the thrower can't detect, at the space it guessed.
        public bool MakeThrownStrike(EncounterWeaponFlight Flight, PlayerCharacter Target, int Natural, StrikeChoice Choice, bool AtGuessedSpace)
        {
            int ActionsBefore = Flight.Thrower.Combat.EncounterActionsLeft;
            StrikeContext Context = PrepareStrike(Flight.Thrower, Target, Flight.Weapon, Natural, 0, 1, string.Empty, false, Choice, null, null, false, null, Flight, 0f, 0, false,
                AtGuessedSpace);
            if (Context != null)
            {
                StartSwungStrike(Context);
            }

            return Flight.Thrower.Combat.EncounterActionsLeft < ActionsBefore;
        }

        // Starts a Strike made as one of the basic actions of an activity, which paid its cost: the first one is the whole action, the ones after it are parts of it.
        public void StartActivityStrike(PlayerCharacter Attacker, PlayerCharacter Target, Weapon Attack, int Natural, string Activity, bool UseLethalDamage, CreatureAction.Scopes Scope)
        {
            StrikeContext Context = PrepareStrike(Attacker, Target, Attack, Natural, 0, 0, Activity, false, new StrikeChoice(UseLethalDamage, string.Empty), null, null);
            if (Context != null)
            {
                Context.ActionScope = Scope;
                StartSwungStrike(Context);
            }
        }

        /// <summary>
        /// Starts one Strike of an area, which reaches every target inside it. Null when the Strike cannot be made: LastResult says why.
        /// The Strike does not count toward the attack penalty: the area counts its Strikes once they are all made.
        /// </summary>
        public EncounterStrike StartAreaStrike(PlayerCharacter Attacker, PlayerCharacter Target, Weapon Attack, int Natural, string Activity, float AreaReachFeet, bool UseLethalDamage)
        {
            StrikeContext Context = PrepareStrike(Attacker, Target, Attack, Natural, 0, 0, Activity, true, new StrikeChoice(UseLethalDamage, string.Empty), null, null, false, null, null,
                AreaReachFeet);
            if (Context == null)
            {
                return null;
            }

            return StartSwungStrike(Context);
        }

        /// <summary>
        /// Starts a Strike of an action that lets its weapon reach farther than usual for this Strike, as one that stretches. Null when the Strike cannot be made:
        /// LastResult says why.
        /// </summary>
        public EncounterStrike StartExtendedStrike(PlayerCharacter Attacker, PlayerCharacter Target, Weapon Attack, int Natural, string Activity, float ReachFeet)
        {
            StrikeContext Context = PrepareStrike(Attacker, Target, Attack, Natural, 0, 0, Activity, false, new StrikeChoice(), null, null, false, null, null, ReachFeet);
            if (Context == null)
            {
                return null;
            }

            return StartSwungStrike(Context);
        }

        /// <summary>Checks that the Strike can be made, spends its cost and prepares its roll. Null when the Strike cannot be made: LastResult says why.</summary>
        private StrikeContext PrepareStrike(PlayerCharacter Attacker, PlayerCharacter Target, Weapon Attack, int Natural, int DieFace, int ActionCost,
            string Activity, bool Hold, StrikeChoice Choice, StrikeAugmentation Augmentation, CastableSpell StrikeSpell, bool TriggeredByMovement = false, SpellResistanceBypass ResistanceBypass = null,
            EncounterWeaponFlight ThrownWeapon = null, float AreaReachFeet = 0f, int ExtraAttackPenalty = 0, bool UsesFortune = false, bool AtGuessedSpace = false,
            bool IsReaction = false)
        {
            Field.LastDamage = 0;
            Field.LastDegree = null;
            Field.LastPenalty = 0;
            if (Attacker == null || Target == null || Attack == null || Attacker.CurrentHP <= 0 || Target.CurrentHP <= 0)
            {
                Field.LastResult = "No target.";
                return null;
            }

            // A creature the attacker can't detect is struck only at a space the attacker guessed.
            if (!AtGuessedSpace && !EncounterAwareness.CanTarget(Field, Attacker, Target))
            {
                Field.LastResult = "No target you can detect.";
                return null;
            }

            // A Strike action, not one inside an activity or a spell, uses the extra action of a quickened condition that allows Strikes first.
            bool UsesQuickenedAction = ActionCost == 1 && string.IsNullOrEmpty(Activity) && StrikeSpell == null && Attacker.Combat.CanSpendQuickenedStrike(Attack);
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
            if (ThrownWeapon == null && WeaponThrow.IsThrow(Attacker, Attack, Choice))
            {
                ThrownWeapon = WeaponThrow.CreateFlight(Attacker, Attack);
            }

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

            SpellStrike MadeStrike = null;
            if (Augmentation != null)
            {
                MadeStrike = Augmentation.MadeStrike;
            }

            if (MadeStrike != null)
            {
                ReachFeet *= MadeStrike.Rules.RangeIncrementMultiplier;
            }

            float Distance = Vector3.Distance(Origin, CombatFrame.PositionIn(Target, OriginFrame));
            if (Ranged)
            {
                Distance = Field.GetShotDistance(Attacker, Target, Distance);
            }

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

            // The same reach the encounter offers the target at, diagonal creatures and larger spaces included. An area or a weapon that stretches reaches farther.
            float MeleeReachUnits = OverworldEncounter.GetMeleeReachUnits(Attacker, Target, Attack);
            if (AreaReachFeet > 0f)
            {
                MeleeReachUnits = Math.Max(MeleeReachUnits, OverworldEncounter.GetReachUnits(Attacker, Target, AreaReachFeet));
            }

            if (!Ranged && Distance > MeleeReachUnits)
            {
                Field.LastResult = "Out of reach.";
                return null;
            }

            if (!Ranged && Field.IsEffectBlockedByBarrier(Attacker, Target))
            {
                Field.LastResult = "A barrier stands in the way.";
                return null;
            }

            if (Ranged && ThrownWeapon == null && !Attack.Load.IsReady())
            {
                Field.LastResult = "Not loaded.";
                return null;
            }

            if (Choice.FiresAllBarrels && !Attack.Load.CanFireAllBarrels())
            {
                Field.LastResult = "Every barrel must be loaded.";
                return null;
            }

            RangedCover Cover = new RangedCover();
            if (Ranged)
            {
                if (ThrownWeapon != null)
                {
                    Cover = RangedCover.Measure(Attacker, Target, Origin, OriginFrame, ThrownWeapon.OriginCreature, null);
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

                if (Cover.StopsAmmunition && ThrownWeapon == null)
                {
                    Field.LastResult = "A barrier stops the ammunition on the way.";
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
                // A creature that Strikes from hiding stays unseen until the Strike is rolled (RollStrikeAttack).
                Attacker.Combat.SpendStealthyEncounterActions(ActionCost, UsesQuickenedAction);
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
            Roll.DamageType = Attack.DamageType;
            // What the weapon is made of counts for the Strike, as a metal blade a field of magnetism repels.
            Roll.AddStrikeMaterial(Attack.Material);
            Roll.ResistanceBypass = ResistanceBypass;
            Roll.IgnoresConcealment = Attack.IgnoresConcealment;
            if (MadeStrike != null)
            {
                Roll.MakingSpell = MadeStrike.MakingSpell;
                Roll.PreviousSpellStrike = MadeStrike.PreviousStrike;
            }

            SpellStrikeGroup StrikeGroup = null;
            if (MadeStrike != null)
            {
                StrikeGroup = MadeStrike.Group;
            }

            if (StrikeGroup != null && StrikeGroup.SharedDice != null)
            {
                StrikeGroup.SharedDice.StartStrike();
                Roll.SharedDice = StrikeGroup.SharedDice;
            }

            Roll.Activity = Activity;
            Roll.UseLethalDamage = Choice.UseLethalDamage;
            Roll.RequestedType = Choice.DamageType;
            Roll.IsThrown = ThrownWeapon != null || (MadeStrike != null && MadeStrike.Rules.ThrownObject != null);
            Roll.FiresAllBarrels = Choice.FiresAllBarrels;
            Attacker.UnarmedAttacks.AddSpellDamage(Roll);
            Roll.TargetTrait = Target.Combat.CreatureTrait;
            Roll.Distance = Distance;
            int EarlierAttacks = Attacker.Combat.StrikesThisTurn;
            if (MadeStrike != null)
            {
                EarlierAttacks = MadeStrike.Rules.GetEarlierAttacks(EarlierAttacks);
            }

            Roll.StrikesAlreadyMade = EarlierAttacks;
            bool OnOwnTurn = Field.Acting == Attacker;
            Roll.MissedWithThisWeapon = OnOwnTurn && Attacker.Combat.UseStrikeMiss(Attack);
            if (OnOwnTurn)
            {
                Attacker.Combat.RecordWeaponStrike(Attack, Target, Roll);
            }

            // One swing at several creatures: a weapon that sweeps counts them for all its Strikes, the first one too.
            Roll.AttackedAnotherTargetWithThisWeapon |= StrikeGroup != null && StrikeGroup.Rules.SharesAttackRoll;
            Attacker.Combat.RoundStrikes.Count(Roll, Target);
            SpellConjuredWeapon.HurtHandler(Field, Attacker, Attack);
            bool StrikeOpening = !Ranged && Target.Combat.UseStrikeOpening(Attacker, Attack);
            StrikeOpening |= IsHiddenFrom(Target, Attacker);
            Roll.OffGuard = StrikeOpening || Field.TargetOffGuard(Attacker, Target, Ranged);
            if (Who != null)
            {
                StrikeRoll Prepared = PracticeMath.Prepare(Who, Attack, EarlierAttacks, EarlierAttacks, false, Distance);
                Roll.AttackAbility = Prepared.AttackAbility;
                Roll.DamageAbility = Prepared.DamageAbility;
                Roll.SetWeaponDice(Prepared);
                Roll.UntypedPenalty = Prepared.UntypedPenalty;
            }
            else
            {
                DamageExpression Dice = PracticeMath.ParseDamage(Attack.Damage);
                Roll.DiceCount = Dice.Count;
                Roll.DiceFaces = Dice.Faces;
                Roll.FlatBonus = Dice.Bonus;
                Roll.UntypedPenalty = PracticeMath.MapPenalty(EarlierAttacks);
            }

            if (ThrownWeapon != null)
            {
                Roll.AttackAbility = Attacker.DEX;
                Roll.DamageAbility = Attacker.STR;
            }

            if (MadeStrike != null && MadeStrike.Rules.UsesSpellAttack)
            {
                Roll.MakeSpellAttack(MadeStrike.SpellAttackBonus, MadeStrike.SpellcastingModifier);
            }

            Roll.IsReaction = IsReaction;
            FightRoll.PlayStrikeMoment(Field, Target, Roll, LifeSimRequirement.BeforeStrikeRollRequirementName);
            if (Roll.MakesTargetOffGuard)
            {
                StrikeOpening = true;
                Roll.OffGuard = true;
            }

            if (MadeStrike != null)
            {
                Roll.ActionPenalty += MadeStrike.Rules.GetRollPenalty(Attack);
            }

            bool ForcesLethalStrikes = Attacker.ActiveSpells.ForcesLethalStrikes();
            if (ForcesLethalStrikes)
            {
                Roll.NonlethalStrike = false;
            }
            Roll.RaiseCircumstancePenalty(WeaponGripPenalty);
            if (ThrownWeapon != null)
            {
                Roll.RaiseCircumstancePenalty(Cover.ThrownWeaponPenalty);
            }
            if (Ranged)
            {
                Roll.RaiseCircumstancePenalty(Cover.WeaponShotPenalty);
            }
            Roll.RaiseCircumstanceDamageBonus(Attacker.ActiveSpells.GetBonus("Circumstance", "Damage"));
            Roll.CircumstanceDamageBonus -= ConditionRules.GetCircumstancePenaltyAgainst(Attacker, Target, "Damage");
            Roll.RaiseStatusDamageBonus(Math.Max(Attacker.ActiveSpells.GetBonus("Status", "Damage"), Attacker.ActiveSpells.GetBonusAgainst("Status", "Damage", Target)));
            Roll.RaiseCircumstanceBonus(Attacker.ActiveSpells.GetBonus("Circumstance", "Attack"));
            Roll.ApplyLethalCircumstancePenalty();
            int StatusPenalty = 0;
            if (Roll.IsSpellAttack)
            {
                StatusPenalty = Attacker.Combat.StatusPenalty("Spell");
            }
            else if (Ranged || (Roll.AttackAbility == Attacker.DEX && Attacker.DEX > Attacker.STR))
            {
                StatusPenalty = Attacker.Combat.StatusPenalty("DEX");
                if (!Ranged || ThrownWeapon != null)
                {
                    Roll.DamageAbility -= Roll.GetDamagePenalty(Attacker);
                }
            }
            else
            {
                StatusPenalty = Attacker.Combat.StatusPenalty("STR");
                Roll.DamageAbility -= Roll.GetDamagePenalty(Attacker);
            }

            StrikeContext Context = new StrikeContext(Attacker, Target, Attack, Roll);
            Context.ThrownWeapon = ThrownWeapon;
            Context.AtGuessedSpace = AtGuessedSpace;
            Context.Natural = Natural;
            Context.DieFace = DieFace;
            Context.Hold = Hold;
            Context.UseLethalDamage = Choice.UseLethalDamage;
            Context.Augmentation = Augmentation;
            Context.TriggeredByMovement = TriggeredByMovement;
            Context.ExtraAttackPenalty = ExtraAttackPenalty;
            Context.UsesFortune = UsesFortune;
            Context.Ranged = Ranged;
            Context.ReachFeet = ReachFeet;
            Context.FixedRangeFeet = FixedRangeFeet;
            Context.Distance = Distance;
            Context.CoverArmorBonus = Cover.ArmorBonus;
            if (StrikeGroup != null && StrikeGroup.Rules.SharesProjectile)
            {
                Context.SharesProjectile = true;
                Context.CoverArmorBonus = Cover.FixedArmorBonus;
            }
            Context.StrikeOpening = StrikeOpening;
            Context.OnOwnTurn = OnOwnTurn;
            Context.ActionScope = GetActionScope(ActionCost, IsReaction);
            Context.StatusPenalty = StatusPenalty;
            Context.ListSpellStrikeDamage.AddRange(Attacker.ActiveSpells.GetStrikeDamage(ReactionTrigger.GetAttackSource(Attack.Name, Ranged), Target));
            Context.ForcesLethalStrikes = ForcesLethalStrikes;
            foreach (PlayerCharacter Combatant in Field.Bodies)
            {
                Combatant.Combat.WithdrawImpalingWeapon(Attacker, Attack);
            }

            return Context;
        }

        // A Strike that costs actions is an action of its own. One without a cost is made as part of another action, or with a reaction.
        private static CreatureAction.Scopes GetActionScope(int ActionCost, bool IsReaction)
        {
            if (IsReaction)
            {
                return CreatureAction.Scopes.Reaction;
            }

            if (ActionCost > 0)
            {
                return CreatureAction.Scopes.Whole;
            }

            return CreatureAction.Scopes.Part;
        }

        // Whether the attack of a Strike can reach another creature than its target.
        public static bool ReachesWithAttack(PlayerCharacter Attacker, PlayerCharacter OtherTarget, Weapon Attack, bool IsRanged)
        {
            float Distance = CombatFrame.Distance(Attacker, OtherTarget);
            if (!IsRanged)
            {
                return Distance <= OverworldEncounter.GetMeleeReachUnits(Attacker, OtherTarget, Attack);
            }

            float RangeFeet = Attack.FarRange / PracticeMath.FeetToMeters;
            if (Attack.WeaponType != Weapon.WeaponTypes.Range)
            {
                RangeFeet = WeaponThrow.GetRangeFeet(Attacker, Attack);
            }
            else if (Attack.MaximumStrikeRangeFeet > 0f)
            {
                return Distance <= PracticeMath.ToUnits(Attack.MaximumStrikeRangeFeet) + .01f;
            }

            return Distance <= PracticeMath.MaximumRangeUnits(RangeFeet, Attacker.Combat.FarShot);
        }

        // The attack of a Strike that missed, rolled again against another creature with the same penalties, as one a nimble target steps aside from.
        public EncounterStrike CreateRedirectedStrike(StrikeContext MissedStrike, PlayerCharacter NewTarget)
        {
            StrikeRoll Roll = MissedStrike.Roll;
            StrikeContext Context = new StrikeContext(MissedStrike.Attacker, NewTarget, MissedStrike.Attack, Roll);
            Context.IsRedirected = true;
            Context.Hold = true;
            Context.SharesProjectile = true;
            Context.Natural = RandomHelper.Next(20) + 1;
            Context.DieFace = MissedStrike.DieFace;
            Context.UseLethalDamage = MissedStrike.UseLethalDamage;
            Context.Augmentation = MissedStrike.Augmentation;
            Context.TriggeredByMovement = MissedStrike.TriggeredByMovement;
            // The penalty of the action is added again with the roll.
            Context.ExtraAttackPenalty = MissedStrike.ExtraAttackPenalty - Roll.ActionPenalty;
            Context.Ranged = MissedStrike.Ranged;
            Context.ReachFeet = MissedStrike.ReachFeet;
            Context.FixedRangeFeet = MissedStrike.FixedRangeFeet;
            Context.Distance = CombatFrame.Distance(MissedStrike.Attacker, NewTarget);
            Context.OnOwnTurn = MissedStrike.OnOwnTurn;
            Context.ActionScope = CreatureAction.Scopes.Part;
            Context.StatusPenalty = MissedStrike.StatusPenalty;
            Context.ListSpellStrikeDamage.AddRange(MissedStrike.ListSpellStrikeDamage);
            Context.ForcesLethalStrikes = MissedStrike.ForcesLethalStrikes;
            RedirectStrike(Context, NewTarget);
            return new EncounterStrike(Field, Context, true, null);
        }

        /// <summary>
        /// Resolves a prepared Strike against another creature, as a target that swapped places with it before the attack: what depends on the target is read again,
        /// its traits and whether it is off-guard. The new creature stands where the target stood.
        /// </summary>
        public void RedirectStrike(StrikeContext Context, PlayerCharacter NewTarget)
        {
            PlayerCharacter Attacker = Context.Attacker;
            StrikeRoll Roll = Context.Roll;
            Context.Target = NewTarget;
            Roll.TargetTrait = NewTarget.Combat.CreatureTrait;
            Context.StrikeOpening = IsHiddenFrom(NewTarget, Attacker);
            Roll.OffGuard = Context.StrikeOpening || Field.TargetOffGuard(Attacker, NewTarget, Context.Ranged);
            Field.Report(new CombatLogLine().AddCombatant(Attacker).AddText("'s attack is redirected to ").AddCombatant(NewTarget).AddText("."));
        }

        /// <summary>
        /// Adds the status penalties of the attacker to a Strike about to be rolled: those to its attacks, those against its target and those to this action. They are read
        /// that late because what answers the start of a Strike, or takes the place of its target, can change them.
        /// </summary>
        public void AddStatusPenalties(StrikeContext Context, CreatureAction StrikeAction)
        {
            PlayerCharacter Attacker = Context.Attacker;
            Context.StatusPenalty = Math.Max(Context.StatusPenalty, StrikeAction.GetStatusPenalty());
            Context.StatusPenalty = Math.Max(Context.StatusPenalty, Attacker.Combat.StatusPenalty("Attack"));
            Context.StatusPenalty = Math.Max(Context.StatusPenalty, ConditionRules.GetStatusPenaltyAgainst(Attacker, Context.Target, "Attack"));
            Context.Roll.StatusDamageBonus -= ConditionRules.GetStatusPenaltyAgainst(Attacker, Context.Target, "Damage");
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
                Attacker.ActiveSpells.NoteHostileAction();
            }

            // The target of a creature that Strikes from hiding stays off-guard against this Strike, set as it was prepared. The attacker is observed after it.
            Field.Awareness.RevealActing(Field, Attacker);
            if (!Context.Reactions.IgnoresHindrances() && FightRoll.FailsAttackFlatCheck(Field, Attacker, Target, Roll, Context.Ranged))
            {
                if (!Context.Hold && !Roll.HoldPenalty)
                {
                    Attacker.Combat.StrikesThisTurn++;
                }

                // The shot is spent even when it never had a chance to hit.
                if (Context.Ranged && !Context.SharesProjectile)
                {
                    Attack.Load.Fire(Roll.FiresAllBarrels);
                }

                Attacker.Combat.Attacked = true;
                if (Context.OnOwnTurn)
                {
                    Attacker.Combat.LastStrike = Context;
                    Attacker.Combat.RecordStrikeMiss(Attack);
                }
                if (Context.AtGuessedSpace)
                {
                    Field.Report(EncounterGuessedSpace.CreateMissLine(Attacker, Attack.Name));
                }
                else
                {
                    Field.Report(new CombatLogLine().AddCombatant(Attacker).AddText(" used ").AddAction(Attack.Name).AddText(" on ").AddCombatant(Target).AddText(": ").AddCondition("flat check failed").AddText("."));
                }

                ConditionRules.EndConditionsAfterAttackRoll(Attacker);
                ConditionRules.EndConditionsAfterAttackAgainst(Attacker, Target);
                if (!Context.Ranged)
                {
                    Target.ActiveSpells.PlayStoppedAttackMoments(Field, Attacker);
                }

                return false;
            }

            if (Context.Ranged && Context.ReachFeet > 0f && Context.FixedRangeFeet <= 0f)
            {
                int Band = PracticeMath.RangeCircumstancePenalty(Context.Distance, Context.ReachFeet, Attacker.Combat.FarShot, Roll.LastUnpenalizedIncrement,
                    WeaponThrow.GetIncrementPenalty(Attacker, Roll.IsThrown));
                Roll.RaiseCircumstancePenalty(Math.Max(0, Band - Roll.RangePenaltyReduction));
            }

            // The attacker's conditions count as the attack is rolled, after the reactions to it, which can give it a penalty to this attack or to the attacks
            // with the same weapon, as a recoil does. The target's are read again too: a reaction can leave it off-guard against this attack.
            Roll.RaiseCircumstancePenalty(Attacker.Combat.CircumstancePenalty("Attack"));
            Roll.RaiseCircumstancePenalty(ConditionRules.GetCircumstancePenaltyAgainst(Attacker, Target, "Attack"));
            string AttackSource = ReactionTrigger.GetAttackSource(Attack.Name, Context.Ranged);
            Roll.RaiseCircumstancePenalty(ConditionRules.GetSameAttackCircumstancePenalty(Attacker, AttackSource));
            int SameAttackPenalty = ConditionRules.GetSameAttackPenalty(Attacker, AttackSource);
            Context.StatusPenalty = Math.Max(Context.StatusPenalty, Math.Max(Attacker.Combat.StatusPenalty("Attack"), SameAttackPenalty));
            Roll.OffGuard = Roll.OffGuard || Field.TargetOffGuard(Attacker, Target, Context.Ranged);
            Context.TargetArmorAgainstAttacker = Target.ActiveSpells.GetBonusAgainst("Circumstance", "AC", Attacker);
            Context.Armor = GetStrikeArmor(Context, Context.Reactions.GetCircumstanceArmor());
            int Bonus = 0;
            if (Roll.IsSpellAttack)
            {
                Bonus = Roll.SpellAttackBonus;
            }
            else
            {
                if (Roll.Who != null)
                {
                    Bonus = PracticeMath.AttackBonus(Roll.Who, Attack, Roll.AttackAbility);
                }

                Bonus += Attacker.DayAttackBonus + Roll.Potency;
            }

            Roll.RaiseCircumstanceBonus(Math.Max(Attacker.ActiveSpells.GetBonus("Circumstance", "Attack"), Attacker.ActiveSpells.GetBonusAgainst("Circumstance", "Attack", Target)));
            int AttackStatusBonus = Math.Max(Attacker.ActiveSpells.GetAttackBonus("Status", AttackSource), Attacker.ActiveSpells.GetBonusAgainst("Status", "Attack", Target));
            AttackStatusBonus = Math.Max(AttackStatusBonus, Roll.StatusBonus);
            if (Augmentation != null)
            {
                AttackStatusBonus = Math.Max(AttackStatusBonus, Augmentation.StatusBonus);
            }

            Bonus += AttackStatusBonus;

            Context.ExtraAttackPenalty += Roll.ActionPenalty;
            Field.LastPenalty = Roll.UntypedPenalty + Context.StatusPenalty + Context.ExtraAttackPenalty;
            Context.RolledNatural = Context.Natural;
            if (Context.OnOwnTurn && !Context.UsesFortune)
            {
                Context.Natural = Attacker.Combat.ApplyStrikeFortune(Context.Natural, !Attacker.Combat.Attacked);
                Context.UsesFortune = Context.Natural != Context.RolledNatural;
            }
            bool HasMisfortune = FightRoll.EndMisfortuneConditions(Attacker, CheckEvent.GetRollName(CheckEvent.CheckKinds.Attack, ""));
            if (Context.Reactions.ImposesMisfortune())
            {
                HasMisfortune = true;
            }

            // A spell can have the attacker's next attack ignore its circumstance penalties, and give it a fortune, which ends the spell.
            if (Attacker.ActiveSpells.IgnoresAttackHindrances() || Context.Reactions.IgnoresHindrances())
            {
                Roll.CircumstancePenalty = 0;
            }

            bool HasSpellFortune = !Context.UsesFortune && (Context.Reactions.GivesFortune() || Attacker.ActiveSpells.UseRollFortune(RollNames.Attack, HasMisfortune)
                || Attacker.ActiveSpells.UseTurnFate(Target));
            if (HasMisfortune != (Context.UsesFortune || HasSpellFortune))
            {
                FateTwist Twist = FateTwist.Offer(Attacker, HasMisfortune);
                Roll.RaiseCircumstanceBonus(Twist.CircumstanceBonus);
                if (Twist.IsDisrupted)
                {
                    // The roll had its fortune: nothing else changes it.
                    Context.Natural = Context.RolledNatural;
                    Context.UsesFortune = true;
                    HasMisfortune = false;
                    HasSpellFortune = false;
                }
            }

            if (HasMisfortune)
            {
                Context.Natural = FightRoll.RollWithMisfortune(Attacker, Context.Natural, Context.RolledNatural, Context.UsesFortune || HasSpellFortune);
                Context.UsesFortune = false;
            }
            else if (HasSpellFortune)
            {
                Context.Natural = FightRoll.RollWithFortune(Attacker, Context.Natural);
                Context.UsesFortune = true;
            }

            Context.AttackBonus = Bonus + Roll.CircumstanceBonus;
            Context.AttackPenalty = Field.LastPenalty + Roll.CircumstancePenalty;
            if (!HasMisfortune && !Context.UsesFortune && Context.GetDegree() < StrikeDegree.Success)
            {
                SpellReroll Reroll = Attacker.ActiveSpells.RerollNumber(RollNames.Attack, Context.Natural);
                if (Reroll != null)
                {
                    Context.Natural = Reroll.Natural;
                    Context.FailsCritically = Reroll.IsCriticalFailure;
                    Context.UsesFortune = true;
                }
            }

            Context.Natural = Attacker.ActiveSpells.LimitNatural(RollNames.Attack, Context.Natural);
            Context.NaturalBeforeDefense = Context.Natural;
            Context.Degree = Context.GetDegree();
            ConditionRules.EndConditionsAfterAttackRoll(Attacker);
            Attacker.ActiveSpells.EndSpellsForAttack(AttackSource);
            Attacker.ActiveSpells.EndSpellsForRoll(RollNames.Attack);
            Attacker.ActiveSpells.UseNextRollModifiers(RollNames.Attack, Target);
            Target.ActiveSpells.UseNextRollModifiers("AC", Attacker);
            return true;
        }

        // A Strike that fails gains the bonus of a spell that nudges fate when it improves its degree, which ends the spell.
        public void NudgeAttack(StrikeContext Context)
        {
            CharacterActiveSpells AttackerSpells = Context.Attacker.ActiveSpells;
            StrikeDegree RolledDegree = Context.GetDegree();
            int Nudge = AttackerSpells.GetRollNudge(RollNames.Attack);
            if (RolledDegree >= StrikeDegree.Success || Nudge <= 0)
            {
                return;
            }

            Context.AttackBonus += Nudge;
            if (Context.GetDegree() > RolledDegree)
            {
                AttackerSpells.SpendRollNudge(RollNames.Attack);
            }
            else
            {
                Context.AttackBonus -= Nudge;
            }
        }

        // The Armor Class the Strike is rolled against: the target's, with the highest circumstance bonus among its defenses, the reactions used against the Strike
        // and its cover.
        private int GetStrikeArmor(StrikeContext Context, int ReactionArmor)
        {
            int ReplacementArmor = Context.Reactions.GetReplacementArmor();
            if (ReplacementArmor > 0)
            {
                return ReplacementArmor;
            }

            int Defense = Math.Max(Field.GetDefenseBonus(Context.Target, Context.Ranged, Context.TriggeredByMovement), ReactionArmor);
            if (!Context.Attack.IgnoresCover)
            {
                int CoverBonus = Context.CoverArmorBonus;
                if (Context.Ranged)
                {
                    CoverBonus = Math.Max(CoverBonus, Context.Target.ActiveSpells.GetBonus("Circumstance", CharacterActiveSpells.RangedCoverRoll));
                }

                CoverBonus = Math.Max(CoverBonus, TakenCover.GetArmorBonus(Field, Context.Target, Context.Ranged));
                int DegreesRemoved = Math.Max(Context.Roll.CoverDegreesRemoved, Context.Target.ActiveSpells.GetCoverDegreesRemoved());
                CoverBonus = RangedCover.GetLoweredBonus(CoverBonus, DegreesRemoved);
                CoverBonus = TakenCover.GetExposedBonus(Context.Target, CoverBonus);
                if (!Context.Roll.IgnoresLesserCover || CoverBonus > RangedCover.LesserCoverBonus)
                {
                    Defense = Math.Max(Defense, CoverBonus);
                }
            }

            if (Context.Ranged && DamageTypeGroups.Covers(DamageTypeGroups.Physical, Context.Roll.DamageType))
            {
                Defense = Math.Max(Defense, Context.Target.ActiveSpells.GetBonus("Circumstance", CharacterActiveSpells.PhysicalRangedArmorRoll));
            }

            Defense = Math.Max(Defense, Context.TargetArmorAgainstAttacker);
            int ExtraStatusArmor = Context.Target.ActiveSpells.GetExtraBonusAgainst("Status", "AC", Context.Attacker);
            return Field.ArmorOfStrike(Context.Target, Context.Roll.IgnoreCircumstance, Defense, Context.StrikeOpening) + ExtraStatusArmor;
        }

        /// <summary>Works out the Armor Class of a rolled Strike again once the reactions to its hit raised it, as a repelling field does. The damage roll reads the degree from it.</summary>
        public void ApplyReactionArmor(StrikeContext Context)
        {
            // The shape shed under the blow doesn't change whether it lands.
            if (!Context.Reactions.LowersCriticalHit())
            {
                Context.Armor = GetStrikeArmor(Context, Context.Reactions.GetCircumstanceArmor());
            }
        }

        /// <summary>The lowest circumstance bonus to Armor Class a reaction can give the target that would make the degree of the Strike worse. 0 when none would.</summary>
        public int GetArmorThatHelps(StrikeContext Context)
        {
            for (int A = 1; A <= AttackReactions.HighestCircumstanceArmor; A++)
            {
                if (Context.GetDegreeAgainst(GetStrikeArmor(Context, A)) < Context.GetDegree())
                {
                    return A;
                }
            }

            return 0;
        }

        /// <summary>
        /// Sends a Strike that missed back at its attacker, as a repelling field does: the attacker compares the same attack roll to its own Armor Class and takes
        /// the Strike's damage on a hit. The Strike was already counted. Returns the damage dealt.
        /// </summary>
        public int ReflectMissedStrike(StrikeContext Context)
        {
            PlayerCharacter Attacker = Context.Attacker;
            Field.Report(new CombatLogLine().AddCombatant(Attacker).AddText("'s Strike is sent back at it."));
            Context.Target = Attacker;
            Context.Roll.TargetTrait = Attacker.Combat.CreatureTrait;
            Context.StrikeOpening = false;
            Context.Roll.OffGuard = Field.TargetOffGuard(Attacker, Attacker, Context.Ranged);
            Context.Armor = Field.ArmorOfStrike(Attacker, Context.Roll.IgnoreCircumstance, Field.GetDefenseBonus(Attacker, Context.Ranged, false), false);
            RollStrikeDamage(Context);
            Context.CountStrike = false;
            Context.ExpendsLoadedShot = false;
            return ApplyWithResistance(Context, new DamageReactions());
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
            if (Target.Combat.TakesLeastDamageFrom(Attacker))
            {
                DieFace = 1;
            }

            StrikeDegree Degree = Context.GetDegree();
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
            Roll.IsCriticalByRoll = Roll.Critical && Context.IsCriticalByRoll();
            Roll.TargetIgnoresCriticalHits = Target.Combat.IsImmune(DamageTypeGroups.CriticalHits);
            Roll.Natural = Context.Natural;
            Roll.AttackTotal = Context.Natural + Context.AttackBonus - Context.AttackPenalty;
            Roll.Hit = Hit;
            Attacker.Combat.LastStrike = null;
            if (Context.OnOwnTurn)
            {
                Attacker.Combat.LastStrike = Context;
            }

            if (!Hit && Context.OnOwnTurn)
            {
                Attacker.Combat.RecordStrikeMiss(Attack);
            }

            int Damage = 0;
            Context.ListExtraDamage.Clear();
            Context.ListExtraAmount.Clear();
            if (Hit)
            {
                Attacker.Combat.RoundStrikes.CountHit(Roll, Target);
                FightRoll.PlayStrikeMoment(Field, Target, Roll, LifeSimRequirement.BeforeStrikeDamageRequirementName);
                if (Roll.DealsMaximumDamage)
                {
                    // Every die shows its highest face.
                    DieFace = int.MaxValue;
                }

                if (Augmentation != null)
                {
                    FightRoll.RunDamage(Augmentation.DamageTrait, Roll);
                    if (Augmentation.MadeStrike != null && Augmentation.MadeStrike.HasAddedPrecision(Target))
                    {
                        Roll.ClearPrecisionDice();
                    }
                }
                DamageWhen = "Hit";
                if (Degree == StrikeDegree.CriticalSuccess)
                {
                    AdditionalDamageWhen = "Critical";
                }

                if (Roll.DealsNoDamage)
                {
                    Roll.Packets.Clear();
                }
                else
                {
                    Damage = GetHitDamage(Roll, Degree, DieFace);
                    if (!Roll.DealsOnlyPackets())
                    {
                        AddExtraDamage(Context, Roll.Packets, Degree, DieFace);
                    }

                    AddExtraDamage(Context, Context.ListSpellStrikeDamage, Degree, DieFace);
                    AddStruckDamage(Context, Damage, Degree, DieFace);
                    AddSplashDamage(Context);
                }
            }
            else if (Degree == StrikeDegree.Failure)
            {
                DamageWhen = "Failure";
                Damage = FightRoll.SumWhen(Roll, "Failure", DieFace, false, 2);
                foreach (DamagePacket FailureDamage in Roll.ListFailureDamage)
                {
                    Context.ListExtraDamage.Add(FailureDamage);
                    Context.ListExtraAmount.Add(FailureDamage.Flat);
                }

                if (Roll.FailurePrecision != null && (Roll.IgnoresPrecisionDefenses || !Target.Combat.IsImmune(DamageTypeGroups.Precision)))
                {
                    DamagePacket FailurePrecision = Roll.FailurePrecision.CreatePacket(Roll.DamageType, DieFace);
                    Context.ListExtraDamage.Add(FailurePrecision);
                    Context.ListExtraAmount.Add(FailurePrecision.Flat);
                }
            }

            DamagePacket AugmentedDamage = null;
            int AugmentedAmount = 0;
            if (Hit && Augmentation != null)
            {
                AugmentedDamage = Augmentation.ExtraDamage;
                AugmentedAmount = FightRoll.PacketAmount(AugmentedDamage, DieFace, Roll.DoublesDamage());
            }

            bool Nonlethal = !Context.UseLethalDamage && (Roll.NonlethalStrike || FightRoll.IsNonlethal(Roll, DamageWhen, AdditionalDamageWhen, 2));
            if (Context.ForcesLethalStrikes)
            {
                Nonlethal = false;
            }

            if (Attacker.Combat.HasFlag(ConditionRules.HarmlessStrikesFlag))
            {
                Nonlethal = true;
                Roll.Packets.RemoveAll(IsPersistentBleed);
            }

            Context.Degree = Degree;
            Context.Damage = Damage;
            Context.AugmentedDamage = AugmentedDamage;
            Context.AugmentedAmount = AugmentedAmount;
            Context.Nonlethal = Nonlethal;
            bool HoldsPenalty = Roll.HoldPenalty || (Roll.HoldsPenaltyOnFailure && Degree == StrikeDegree.Failure);
            Context.CountStrike = !Context.Hold && !HoldsPenalty;
            Context.ExpendsLoadedShot = Context.Ranged && !Context.SharesProjectile;
            ConditionRules.EndConditionsAfterAttackAgainst(Attacker, Target);
            if (Roll.Critical)
            {
                Target.Combat.Breath.NoteCriticalHit(Field);
            }
        }

        // A Strike without weapon dice deals the damage of its packets. A weapon Strike deals its weapon damage: its packets of other types are added apart, each against
        // the target's resistance to its type, and its persistent packets are given after the hit.
        private static int GetHitDamage(StrikeRoll Roll, StrikeDegree Degree, int DieFace)
        {
            if (Roll.DealsOnlyPackets())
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
        // The blow of a rolled Strike reached nobody: the Strike is made and deals nothing.
        public void LoseBlow(StrikeContext Context, string LostBlowReason)
        {
            Context.Roll.Hit = false;
            Context.Roll.Critical = false;
            AdvanceStrike(Context);
            Field.LastDamage = 0;
            Field.LastDegree = StrikeDegree.Failure;
            Field.Report(OverworldEncounter.CreateLostBlowLine(Context.Attacker, Context.Attack.Name, Context.Target, LostBlowReason));
        }

        public static void AdvanceStrike(StrikeContext Context)
        {
            if (Context.ExpendsLoadedShot)
            {
                WeaponLoad Load = Context.Attack.Load;
                Load.Fire(Context.Roll.FiresAllBarrels);
                // A reaction can load the weapon again once the shot is made, as an ally's quick reload.
                if (Context.Reactions.ReloadsWeapon())
                {
                    Load.FinishReload();
                }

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
            Field.AddResultDetail("  Bonus " + Context.AttackBonus + ": " + (Context.AttackBonus - Roll.CircumstanceBonus - Roll.Potency) + " attack, " + Roll.Potency + " item, "
                + Roll.CircumstanceBonus + " circumstance");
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

        // The Strike's outcome goes to the creature that takes the hit: the target, or one a reaction put in its place, which takes it without its own defenses
        // once the target's applied.
        private int ApplyStrike(StrikeContext Context, int Damage, DamageReactions Reactions)
        {
            PlayerCharacter Attacker = Context.Attacker;
            PlayerCharacter Target = Context.Target;
            PlayerCharacter HitTaker = Target;
            if (Context.Roll.Hit && Context.Reactions.GetHitTaker() != null)
            {
                HitTaker = Context.Reactions.GetHitTaker();
            }

            StrikeDegree Degree = Context.Degree;
            int RolledDamage = Damage;
            int HPBefore = Target.CurrentHP;
            BlockedHit Hit = new BlockedHit(Context.Roll.DamageType, true, !Context.Ranged, Context.Attack.WeaponCategory == Weapon.WeaponCategories.Unarmed,
                Context.Attack.ListTraitsRelativePath, Context.Roll.ObjectDamage);

            Damage = Reactions.BlockDamage(Field, Target, Damage, Attacker, Hit);
            Damage = Reactions.ReduceDamage(Field, Target, Damage);
            Damage = Reactions.RedirectDamage(Field, Target, Damage);
            int DyingIncrease = 1;
            if (Degree == StrikeDegree.CriticalSuccess)
            {
                DyingIncrease = 2;
            }

            Damage = Reactions.Hurt(Field, new HurtEvent(HitTaker, Attacker, Damage, Context.Nonlethal, DyingIncrease, Context.Roll.HardnessDivisor, !Context.SkipsDamageFlatCheck,
                false));
            if (Damage > 0)
            {
                ConditionRules.SickenOnDamagingSource(Attacker, HitTaker);
            }
            FightRoll.ApplyConditions(HitTaker, Context.Roll, Degree, Attacker);
            int StrikesBefore = Attacker.Combat.StrikesThisTurn;
            AdvanceStrike(Context);
            Field.LastDamage = Damage;
            AddStrikeDetails(Context, StrikesBefore, RolledDamage, Damage, HPBefore);
            if (Context.AtGuessedSpace && !Context.Roll.Hit)
            {
                Field.Report(EncounterGuessedSpace.CreateMissLine(Attacker, Context.Attack.Name));
            }
            else
            {
                Field.Report(new CombatLogLine().AddCombatant(Attacker).AddText(" used ").AddAction(Context.Attack.Name).AddText(" on ").AddCombatant(Target).AddText(": ").AddDegree(Degree).AddText("."));
                if (Context.AtGuessedSpace)
                {
                    Field.Awareness.NoteFound(Attacker, Target, EncounterAwareness.DetectionStates.Hidden);
                }
            }
            // A misfortune that changed the roll told it already.
            if (Context.UsesFortune && Context.RolledNatural != Context.NaturalBeforeDefense)
            {
                Field.ReportOutcome(new CombatLogLine().AddAction("Fortune").AddText(" changed the roll from ").AddNumber(Context.RolledNatural).AddText(" to ").AddNumber(Context.NaturalBeforeDefense).AddText("."));
            }
            if (Context.NaturalBeforeDefense != Context.Natural)
            {
                Field.ReportOutcome(new CombatLogLine().AddAction("Defensive reroll").AddText(" changed the roll from ").AddNumber(Context.NaturalBeforeDefense).AddText(" to ").AddNumber(Context.Natural).AddText("."));
            }
            if (HitTaker != Target)
            {
                Field.ReportOutcome(new CombatLogLine().AddCombatant(HitTaker).AddText(" takes the hit in ").AddCombatant(Target).AddText("'s place."));
            }
            if (Damage > 0)
            {
                Field.ReportOutcome(new CombatLogLine().AddCombatant(HitTaker).AddText(" was hit for ").AddNumber(Damage).AddText(" damage, ").AddNumber(HitTaker.CurrentHP).AddText(" HP left."));
            }
            Reactions.ReportDefenses(Field, Target);
            if (Context.Roll.Hit)
            {
                Context.Roll.DamageDealt = Damage;
                FightRoll.PlayStrikeMoment(Field, HitTaker, Context.Roll, LifeSimRequirement.AfterStrikeHitRequirementName);
                FightRoll.RememberPersistent(HitTaker, Context.Roll, !HitTaker.Combat.Dead);
                if (Context.Roll.Critical)
                {
                    StrikeDamageArc.AddArcs(Field, Context, HitTaker, Reactions.ListFollowUpSequence);
                }

                DamageSplash.AddStrikeSplash(Field, Context, HitTaker, Reactions.ListFollowUpSequence);

                Attacker.ActiveSpells.AddHitFollowUps(Field, HitTaker, Context.Roll, Damage, Reactions.ListFollowUpSequence);
                HitTaker.ActiveSpells.AddStruckFollowUps(Field, Context.Roll, Reactions.ListFollowUpSequence);
                Attacker.UnarmedAttacks.AddHitFollowUps(Field, HitTaker, Context.Roll, Reactions.ListFollowUpSequence);
                EncounterStrikeHitReactionOffer.AddWeaponOffers(Field, HitTaker, Context.Roll, Reactions.ListFollowUpSequence);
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

                foreach (BaseAutomaticSkill ActiveSkill in HitTaker.GetTraitSkills())
                {
                    LifeSimBattleContext BattleContext = LifeSimCharacterParams.GlobalParams.BattleContext;
                    BattleContext.Self = HitTaker;
                    BattleContext.Opponent = Attacker;
                    BattleContext.Roll = Context.Roll;
                    BattleContext.Fight = Field;
                    BattleContext.TraitWeapon = null;
                    ActiveSkill.AddSkillEffectsToTarget(LifeSimRequirement.AfterStrikeReceivedRequirementName);
                }
            }
            else
            {
                Context.Roll.FailedCritically = Degree == StrikeDegree.CriticalFailure;
                FightRoll.PlayStrikeMoment(Field, Target, Context.Roll, LifeSimRequirement.AfterStrikeMissedRequirementName);
            }
            return Damage;
        }
    }
}
