using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The spell rules of a fight. A capability effect decides what its spell does and calls the rule that applies it.
    /// </summary>
    public class Spellcast
    {
        // How close to its master a companion stands to come along with its teleportation.
        private const int CompanionFeet = 5;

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
            Strike.NearRange = 5f * PracticeMath.FeetToMeters;
            Strike.FarRange = 5f * PracticeMath.FeetToMeters;
            Who.Combat.Equip(Strike);
            return Who.Combat.PrepareForFight();
        }

        /// <summary>
        /// Casts a spell that one creature saves against. A spell that targets the creature needs the flat check against its concealment; a zone it stands in does not.
        /// </summary>
        public EncounterSequence CastSaveSpell(PlayerCharacter SpellUser, PlayerCharacter Target, CombatLogLine OpeningLine, string SpellName, IReadOnlyList<string> ListSpellTraitPath, string Save,
            int SaveDifficulty, List<DamagePacket> ListSaveDamage, List<RollCondition> ListSaveCondition, SpellOutcomeRules Outcome, int Natural, bool TargetsCreature)
        {
            Field.LastDegree = null;
            Field.LastDamage = 0;
            if (TargetsCreature && Target != SpellUser && FightRoll.FailsFlatCheck(Field, SpellUser, Target))
            {
                Field.Report(new CombatLogLine().AddCombatant(SpellUser).AddText(" cast a spell at ").AddCombatant(Target).AddText(": ").AddCondition("flat check failed").AddText("."));
                return null;
            }

            StrikeRoll Roll = CreateSaveRoll(SpellUser, ListSpellTraitPath, Save, SaveDifficulty, ListSaveDamage, ListSaveCondition);
            Roll.TakeSpellOutcome(Outcome);
            EncounterSpellSave SpellSave = new EncounterSpellSave(Field, SpellUser, Target, OpeningLine, SpellName, Roll, Natural);
            if (EncounterAvoidableSave.CanAvoid(Field, Target, Outcome.ActionsToAvoidSave))
            {
                EncounterAvoidableSave AvoidableSave = new EncounterAvoidableSave(Field, Target, SpellSave, SpellName, Save, Outcome.ActionsToAvoidSave);
                Field.StartSequence(AvoidableSave, SpellUser);
                return AvoidableSave;
            }

            Field.StartSequence(SpellSave, SpellUser);
            return SpellSave;
        }

        /// <summary>
        /// Casts a spell that affects every creature in its area.
        /// The damage is rolled once and each creature rolls its own save against it. It also reaches the sections of the barriers and the squares of the zones in the
        /// area, except those of the lasting spell the cast raised. DicContextByCreature: what the spell does besides to some of the creatures, prepared for each.
        /// </summary>
        public EncounterSequence CastSaveArea(PlayerCharacter SpellUser, CombatLogLine OpeningLine, string SpellName, IReadOnlyList<string> ListSpellTraitPath, string Save,
            int SaveDifficulty, SpellDamageArea DamageArea, List<PlayerCharacter> ListAreaTarget, List<DamagePacket> ListSaveDamage, List<RollCondition> ListSaveCondition, SpellOutcomeRules Outcome,
            Dictionary<PlayerCharacter, LifeSimSpellCastContext> DicContextByCreature, int Natural)
        {
            Field.LastDegree = null;
            Field.LastDamage = 0;
            StrikeRoll Roll = CreateSaveRoll(SpellUser, ListSpellTraitPath, Save, SaveDifficulty, ListSaveDamage, ListSaveCondition);
            Roll.TakeSpellOutcome(Outcome);
            Roll.SpellOutcome.Area = DamageArea;
            Roll.SpellOutcome.MovementArea = DamageArea;
            Roll.SpellOutcome.GiveHitPointsPerCreature(SpellUser, ListAreaTarget, Field);
            Dictionary<string, int> DicAreaDamage = RollSpellSaveDamage(Roll);
            BarrierAreaDamage.DamageSectionsInArea(Field, SpellName, DamageArea, DicAreaDamage, Outcome.SourceSpell);
            SpellZoneClearing.DamageSquaresInArea(Field, SpellName, DamageArea, DicAreaDamage, Outcome.SourceSpell);
            EncounterSpellAreaSaves AreaSaves = new EncounterSpellAreaSaves(Field, SpellUser, OpeningLine, SpellName, Roll, DamageArea, DicAreaDamage, ListAreaTarget,
                CreateCreatureRolls(Roll, DicAreaDamage, DicContextByCreature), Natural);
            Field.StartSequence(AreaSaves, SpellUser);
            return AreaSaves;
        }

        /// <summary>
        /// Casts a spell at several creatures that each save against it. The damage is rolled once, and each target needs the flat check against its concealment.
        /// </summary>
        public EncounterSequence CastSaveTargets(PlayerCharacter SpellUser, CombatLogLine OpeningLine, string SpellName, IReadOnlyList<string> ListSpellTraitPath, string Save,
            int SaveDifficulty, List<PlayerCharacter> ListTarget, List<DamagePacket> ListSaveDamage, List<RollCondition> ListSaveCondition, SpellOutcomeRules Outcome, Dictionary<PlayerCharacter, LifeSimSpellCastContext> DicContextByCreature,
            int Natural)
        {
            Field.LastDegree = null;
            Field.LastDamage = 0;
            StrikeRoll Roll = CreateSaveRoll(SpellUser, ListSpellTraitPath, Save, SaveDifficulty, ListSaveDamage, ListSaveCondition);
            Roll.TakeSpellOutcome(Outcome);
            Dictionary<string, int> DicDamage = RollSpellSaveDamage(Roll);
            EncounterSpellAreaSaves TargetSaves = new EncounterSpellAreaSaves(Field, SpellUser, OpeningLine, SpellName, Roll, null, DicDamage, ListTarget,
                CreateCreatureRolls(Roll, DicDamage, DicContextByCreature), Natural);
            Field.StartSequence(TargetSaves, SpellUser);
            return TargetSaves;
        }

        // The roll of each creature the spell does something more to: the roll of every creature with the damage, the conditions and the other rules prepared for
        // this one, and its damage by type, with the added damage rolled.
        private static Dictionary<PlayerCharacter, SpellCreatureRoll> CreateCreatureRolls(StrikeRoll SharedRoll, Dictionary<string, int> DicSharedDamage,
            Dictionary<PlayerCharacter, LifeSimSpellCastContext> DicContextByCreature)
        {
            Dictionary<PlayerCharacter, SpellCreatureRoll> DicRollByCreature = new Dictionary<PlayerCharacter, SpellCreatureRoll>();
            foreach (KeyValuePair<PlayerCharacter, LifeSimSpellCastContext> CreatureContext in DicContextByCreature)
            {
                LifeSimSpellCastContext AddedContext = CreatureContext.Value;
                List<DamagePacket> ListDamage = new List<DamagePacket>(SharedRoll.Packets);
                ListDamage.AddRange(AddedContext.ListDamage);
                List<RollCondition> ListCondition = new List<RollCondition>(SharedRoll.Conditions);
                ListCondition.AddRange(AddedContext.ListCondition);
                StrikeRoll CreatureRoll = CreateSaveRoll(SharedRoll.Who, SharedRoll.ListSpellTraitPath, AddedContext.Defense.ToString(), SharedRoll.SaveDifficulty, ListDamage, ListCondition);
                SpellOutcomeRules CreatureOutcome = SharedRoll.SpellOutcome.Copy();
                CreatureOutcome.AddCreatureRules(AddedContext.Outcome);
                CreatureRoll.TakeSpellOutcome(CreatureOutcome);
                StrikeRoll AddedRoll = new StrikeRoll();
                AddedRoll.Packets.AddRange(AddedContext.ListDamage);
                Dictionary<string, int> DicDamage = new Dictionary<string, int>(DicSharedDamage);
                foreach (KeyValuePair<string, int> AddedDamage in FightRoll.RollSaveDamage(AddedRoll, "Hit", 0))
                {
                    FightRoll.AddDamage(DicDamage, AddedDamage.Key, AddedDamage.Value);
                }

                DicRollByCreature.Add(CreatureContext.Key, new SpellCreatureRoll(CreatureRoll, DicDamage));
            }

            return DicRollByCreature;
        }

        /// <summary>
        /// Casts a spell that rolls a spell attack against the Armor Class of one creature.
        /// The damage and conditions say on which degree of the attack they apply. The multiple attack penalty counts the strikes already made, as the cast began.
        /// An attack at a guessed space is at a creature the spell user can't detect: a miss is told without its reason or the creature.
        /// A ranged spell attack is rolled against the target's cover. An attack a barrier makes, as the limbs of a bulwark (AttackingBarrier, null for none),
        /// reaches from the barrier, which its zone already checked, and the cover the barrier itself gives doesn't count.
        /// </summary>
        public EncounterSequence CastSpellAttack(PlayerCharacter SpellUser, PlayerCharacter Target, int SpellAttackBonus, float RangeFeet, List<DamagePacket> ListAttackDamage,
            List<RollCondition> ListAttackCondition, SpellOutcomeRules Outcome, int Natural, int StrikesAlreadyMade, bool AtGuessedSpace, string SpellName,
            IReadOnlyList<string> ListSpellTraitPath, SpellBarrier AttackingBarrier)
        {
            Field.LastDegree = null;
            Field.LastDamage = 0;
            if (SpellUser.Combat.IsRestrained())
            {
                Field.LastResult = "Cannot make a spell attack while restrained.";
                return null;
            }

            if (AttackingBarrier == null && !OverworldEncounter.IsWithinRange(Outcome.GetOrigin(SpellUser), Target, RangeFeet))
            {
                Field.LastResult = "Out of reach.";
                return null;
            }

            string IgnoredTraitName = EffectImmunity.GetIgnoredTraitName(Target, ListSpellTraitPath, ListAttackDamage);
            if (IgnoredTraitName.Length > 0 && !AtGuessedSpace)
            {
                Field.Report(new CombatLogLine().AddCombatant(SpellUser).AddText(" used ").AddAction(SpellName).AddText(" on ").AddCombatant(Target).AddText("."));
                EffectImmunity.ReportIgnoredEffect(Field, Target, IgnoredTraitName);
                SpellUser.Combat.CountAttack(Target);
                return null;
            }

            StrikeRoll Roll = CreateSpellAttackRoll(SpellUser, ListAttackDamage, ListAttackCondition, Outcome, StrikesAlreadyMade, ListSpellTraitPath);
            // A spell attack of touch range is a melee attack, and any other a ranged one.
            EncounterSpellAttack SpellAttack = new EncounterSpellAttack(Field, SpellUser, Target, Roll, SpellAttackBonus, Natural, AtGuessedSpace, SpellName,
                RangeFeet > 5f && !Outcome.AttacksInMelee, AttackingBarrier);
            Field.StartSequence(SpellAttack, SpellUser);
            return SpellAttack;
        }

        private static StrikeRoll CreateSpellAttackRoll(PlayerCharacter SpellUser, List<DamagePacket> ListAttackDamage, List<RollCondition> ListAttackCondition, SpellOutcomeRules Outcome,
            int StrikesAlreadyMade, IReadOnlyList<string> ListSpellTraitPath)
        {
            StrikeRoll Roll = new StrikeRoll();
            Roll.Who = SpellUser;
            Roll.IsMagical = true;
            Roll.StrikesAlreadyMade = StrikesAlreadyMade;
            Roll.Packets.AddRange(ListAttackDamage);
            Roll.Conditions.AddRange(ListAttackCondition);
            Roll.ListSpellTraitPath.AddRange(ListSpellTraitPath);
            Roll.TakeSpellOutcome(Outcome);
            return Roll;
        }

        // The ranged attack of a creature that sends back at its attacker the spell whose attack missed it: it does what the attack of the spell would have done.
        public EncounterSpellAttack CreateReturnedSpellAttack(PlayerCharacter ReturningCreature, PlayerCharacter Attacker, StrikeRoll MissedRoll, int AttackBonus)
        {
            SpellOutcomeRules Outcome = MissedRoll.SpellOutcome.Copy();
            Outcome.CastingSpell = null;
            Outcome.AttacksInMelee = false;
            StrikeRoll Roll = CreateSpellAttackRoll(ReturningCreature, MissedRoll.Packets, MissedRoll.Conditions, Outcome, 0, MissedRoll.ListSpellTraitPath);
            return new EncounterSpellAttack(Field, ReturningCreature, Attacker, Roll, AttackBonus, RandomHelper.Next(20) + 1, false, Outcome.SourceSpell.CastSpell.Name, true, null);
        }

        /// <summary>
        /// Heals a creature. A creature brought above 0 Hit Points wakes up and stops dying.
        /// </summary>
        /// <summary>
        /// Casts a spell that deals its damage without an attack roll or a save, such as Force Barrage. Each damage type is rolled and resisted once,
        /// once the creatures of the fight were asked about it (EncounterAutomaticDamage). DealsAreaDamage: the target takes it for being in the area of the spell.
        /// </summary>
        public EncounterSequence CastAutomaticDamage(PlayerCharacter SpellUser, PlayerCharacter Target, string SpellName, IReadOnlyList<string> ListSpellTraitPath, CombatLogLine OpeningLine,
            List<DamagePacket> ListDamage, bool DealsAreaDamage)
        {
            Field.LastDegree = null;
            Field.LastDamage = 0;
            bool Nonlethal = false;
            foreach (DamagePacket ActivePacket in ListDamage)
            {
                Nonlethal |= ActivePacket.Nonlethal;
            }

            StrikeRoll AutomaticRoll = CreateAutomaticDamageRoll();
            AutomaticRoll.ListSpellTraitPath.AddRange(ListSpellTraitPath);
            AutomaticRoll.SpellOutcome.DealsAreaDamage = DealsAreaDamage;
            EncounterAutomaticDamage AutomaticDamage = new EncounterAutomaticDamage(Field, SpellUser, Target, SpellName, OpeningLine,
                FightRoll.RollDamageByType(ListDamage, SpellUser.ActiveSpells.GetBonus("Status", "Damage") - ConditionRules.GetStatusPenaltyAgainst(SpellUser, Target, "Damage")), Nonlethal,
                AutomaticRoll);
            Field.StartSequence(AutomaticDamage, SpellUser);
            return AutomaticDamage;
        }

        // The damage a spell deals to the creature its user struck for it, on the degree of that Strike. Null when it deals none.
        public EncounterSequence CastStrikeDamage(PlayerCharacter StruckCreature, string SpellName, StrikeRoll OutcomeRoll, StrikeDegree Degree)
        {
            Dictionary<string, int> DicDamageByType = FightRoll.GetSpellAttackDamageByType(OutcomeRoll, Degree, 0);
            int RolledDamage = 0;
            foreach (int TypeDamage in DicDamageByType.Values)
            {
                RolledDamage += TypeDamage;
            }

            if (RolledDamage == 0)
            {
                return null;
            }

            CombatLogLine OpeningLine = new CombatLogLine().AddAction(SpellName).AddText(" from ").AddCombatant(OutcomeRoll.Who).AddText(" affects ").AddCombatant(StruckCreature).AddText(".");
            EncounterAutomaticDamage StrikeDamage = new EncounterAutomaticDamage(Field, OutcomeRoll.Who, StruckCreature, SpellName, OpeningLine, DicDamageByType,
                FightRoll.IsNonlethal(OutcomeRoll, "Hit", "Critical", 2), OutcomeRoll);
            Field.StartSequence(StrikeDamage, OutcomeRoll.Who);
            return StrikeDamage;
        }

        // The roll of a spell that deals its damage without one, for the defenses that count against spells.
        public static StrikeRoll CreateAutomaticDamageRoll()
        {
            StrikeRoll AutomaticRoll = new StrikeRoll();
            AutomaticRoll.DealsSpellDamage = true;
            return AutomaticRoll;
        }

        // Attaches the persistent damage a spell inflicts without a roll.
        public void InflictAutomaticPersistentDamage(PlayerCharacter SpellUser, PlayerCharacter Target, List<DamagePacket> ListDamage)
        {
            StrikeRoll AutomaticRoll = CreateAutomaticDamageRoll();
            AutomaticRoll.Who = SpellUser;
            AutomaticRoll.IsMagical = true;
            AutomaticRoll.Packets.AddRange(ListDamage);
            FightRoll.RememberSpellPersistent(Target, AutomaticRoll, StrikeDegree.Success, "Hit");
        }

        // Applies damage dealt without a roll against the target's defenses and the reactions to it. Returns the damage dealt.
        public int ApplyAutomaticDamage(PlayerCharacter Target, CombatLogLine OpeningLine, Dictionary<string, int> DicDamageByType, bool Nonlethal, StrikeRoll DamageRoll,
            DamageReactions Reactions)
        {
            int TotalDamage = FightRoll.ApplyDamageDefenses(Target, DicDamageByType, DamageRoll, Reactions, 0);
            TotalDamage = Reactions.BlockDamage(Field, Target, TotalDamage, null, new BlockedHit(DicDamageByType, false, false, new List<string>()));
            TotalDamage = Reactions.ReduceDamage(Field, Target, TotalDamage);
            TotalDamage = Reactions.RedirectDamage(Field, Target, TotalDamage);
            TotalDamage = Reactions.Hurt(Field, new HurtEvent(Target, null, TotalDamage, Nonlethal, 1, 1, true, false));
            Field.LastDamage = TotalDamage;
            Field.Report(OpeningLine);
            Field.ReportOutcome(new CombatLogLine().AddCombatant(Target).AddText(" was hit for ").AddNumber(TotalDamage).AddText(" damage, ").AddNumber(Target.CurrentHP).AddText(" HP left."));
            Reactions.ReportDefenses(Field, Target);
            return TotalDamage;
        }

        // True when the target has an effect the spell could counteract.
        public bool HasCounteractTarget(PlayerCharacter SpellUser, PlayerCharacter Target, SpellCounteract Counteract)
        {
            return GetCounteractTargets(SpellUser, Target, Counteract).Count > 0;
        }

        /// <summary>
        /// Casts a spell that restores Hit Points to a creature, such as Heal.
        /// </summary>
        /// <summary>
        /// Attempts to counteract one effect on the target: one check against the DC of each effect it can end, and the strongest effect the check counteracts ends.
        /// A spell ends for the target, and the conditions the effect imposed on it go away.
        /// </summary>
        public void CastCounteract(PlayerCharacter SpellUser, PlayerCharacter Target, CombatLogLine OpeningLine, int CounteractRank, int CheckModifier, SpellCounteract Counteract, int Natural)
        {
            Field.LastDamage = 0;
            Field.LastDegree = null;
            Field.Report(OpeningLine);
            List<CounteractTarget> ListTarget = GetCounteractTargets(SpellUser, Target, Counteract);
            if (ListTarget.Count == 0)
            {
                Field.ReportOutcome(new CombatLogLine().AddText("There is nothing to counteract on ").AddCombatant(Target).AddText("."));
                return;
            }

            CounteractTarget CounteractedTarget = null;
            StrikeDegree CounteractedDegree = StrikeDegree.CriticalFailure;
            StrikeDegree StrongestDegree = StrikeDegree.CriticalFailure;
            CounteractTarget StrongestTarget = ListTarget[0];
            foreach (CounteractTarget ActiveTarget in ListTarget)
            {
                StrikeDegree Degree = GetCounteractDegree(Counteract, Natural, CheckModifier, ActiveTarget);
                if (ActiveTarget.Rank >= StrongestTarget.Rank)
                {
                    StrongestTarget = ActiveTarget;
                    StrongestDegree = Degree;
                }

                if (CounteractRules.Counteracts(Degree, CounteractRank, ActiveTarget.Rank) && (CounteractedTarget == null || ActiveTarget.Rank > CounteractedTarget.Rank))
                {
                    CounteractedTarget = ActiveTarget;
                    CounteractedDegree = Degree;
                }
            }

            if (CounteractedTarget == null)
            {
                Field.LastDegree = StrongestDegree;
                Field.ReportOutcome(new CombatLogLine().AddCombatant(SpellUser).AddText(" fails to counteract ").AddAction(StrongestTarget.Name).AddText(" on ").AddCombatant(Target).AddText(": ")
                    .AddDegree(StrongestDegree).AddText("."));
                return;
            }

            Field.LastDegree = CounteractedDegree;
            Counteract.HasCounteracted = true;
            int ExtraEffectsLeft = Counteract.ExtraEffects;
            foreach (CounteractTarget ActiveTarget in ListTarget)
            {
                StrikeDegree Degree = GetCounteractDegree(Counteract, Natural, CheckModifier, ActiveTarget);
                bool IsExtraEffect = ActiveTarget != CounteractedTarget && (Counteract.CounteractsEveryEffect || ExtraEffectsLeft > 0)
                    && CounteractRules.Counteracts(Degree, CounteractRank, ActiveTarget.Rank);
                if (IsExtraEffect)
                {
                    ExtraEffectsLeft--;
                }

                if (ActiveTarget == CounteractedTarget || IsExtraEffect)
                {
                    if (ActiveTarget.TargetAffliction != null)
                    {
                        Target.Afflictions.Counteract(ActiveTarget.TargetAffliction, Counteract.AfflictionSuspensionHours, Field);
                    }
                    else
                    {
                        EndCounteractedEffect(Target, ActiveTarget, Counteract);
                    }

                    Field.ReportOutcome(new CombatLogLine().AddCombatant(SpellUser).AddText(" counteracts ").AddAction(ActiveTarget.Name).AddText(" on ").AddCombatant(Target).AddText(": ")
                        .AddDegree(Degree).AddText("."));
                }
            }
        }

        private static StrikeDegree GetCounteractDegree(SpellCounteract Counteract, int Natural, int CheckModifier, CounteractTarget ActiveTarget)
        {
            if (Counteract.EndsLowerRanks)
            {
                return StrikeDegree.Failure;
            }

            return PracticeMath.Degree(Natural, CheckModifier, 0, ActiveTarget.Difficulty);
        }

        // The effects on the target the counteract can end. Spell effects: on a foe, the ones cast by its side; on an ally, the ones cast by its foes, including the spells
        // whose conditions remain after they ended. Conditions: the effect behind each condition of the list, except a natural state. Both only with the traits, when given.
        private List<CounteractTarget> GetCounteractTargets(PlayerCharacter SpellUser, PlayerCharacter Target, SpellCounteract Counteract)
        {
            List<CounteractTarget> ListTarget = new List<CounteractTarget>();
            List<ActiveSpell> ListTargetSpell = new List<ActiveSpell>();
            bool TargetsFoe = Field.Relations.IsHostile(SpellUser, Target);
            if (Counteract.CounteractsSpells)
            {
                foreach (ActiveSpell AffectingSpell in Target.ActiveSpells.GetAffectingSpells())
                {
                    if (!AffectingSpell.CastSpell.IsAction() && TargetsFoe != Field.Relations.IsHostile(AffectingSpell.SpellUser, Target)
                        && HasCounteractTrait(AffectingSpell, Counteract) && !ListTargetSpell.Contains(AffectingSpell))
                    {
                        ListTargetSpell.Add(AffectingSpell);
                    }
                }
            }

            List<PlayerCharacter> ListOriginCreature = new List<PlayerCharacter>();
            foreach (ActiveCondition HeldCondition in Target.Combat.Conditions)
            {
                bool IsListed = Counteract.ListConditionName.Contains(HeldCondition.Name);
                if (HeldCondition.OriginSpell != null)
                {
                    bool IsSpellCounteracted = Counteract.CounteractsSpells && !HeldCondition.OriginSpell.CastSpell.IsAction() && TargetsFoe != Field.Relations.IsHostile(HeldCondition.OriginSpell.SpellUser, Target);
                    if ((IsListed || IsSpellCounteracted) && HasCounteractTrait(HeldCondition.OriginSpell, Counteract) && !ListTargetSpell.Contains(HeldCondition.OriginSpell))
                    {
                        ListTargetSpell.Add(HeldCondition.OriginSpell);
                    }
                }
                else if (IsListed && HeldCondition.OriginCreature != null && Counteract.ListTraitPath.Count == 0 && !ListOriginCreature.Contains(HeldCondition.OriginCreature))
                {
                    ListOriginCreature.Add(HeldCondition.OriginCreature);
                    ListTarget.Add(new CounteractTarget(HeldCondition.OriginCreature, HeldCondition.Name));
                }
            }

            foreach (ActiveSpell TargetSpell in ListTargetSpell)
            {
                ListTarget.Add(new CounteractTarget(TargetSpell));
            }

            foreach (ActiveAffliction TargetAffliction in Target.Afflictions.GetAfflictions(Counteract.AfflictionTypes))
            {
                ListTarget.Add(new CounteractTarget(TargetAffliction));
            }

            return ListTarget;
        }

        private static bool HasCounteractTrait(ActiveSpell TargetSpell, SpellCounteract Counteract)
        {
            if (Counteract.ListTraitPath.Count == 0)
            {
                return true;
            }

            foreach (string TraitPath in Counteract.ListTraitPath)
            {
                if (TargetSpell.CastSpell.HasTrait(TraitPath) || TargetSpell.SourceCastableSpell.HasTraitOrTradition(TraitPath))
                {
                    return true;
                }
            }

            return false;
        }

        // A spell stops affecting the target and the conditions it imposed on it go away. An effect without a spell takes away the conditions of the list its creature imposed.
        private static void EndCounteractedEffect(PlayerCharacter Target, CounteractTarget CounteractedTarget, SpellCounteract Counteract)
        {
            if (CounteractedTarget.TargetSpell != null && CounteractedTarget.TargetSpell.ListAffected.Contains(Target))
            {
                CounteractedTarget.TargetSpell.SpellUser.ActiveSpells.EndForCreature(CounteractedTarget.TargetSpell, Target);
            }

            bool SpeedChanged = false;
            for (int C = Target.Combat.Conditions.Count - 1; C >= 0; C--)
            {
                ActiveCondition HeldCondition = Target.Combat.Conditions[C];
                bool IsFromSpell = CounteractedTarget.TargetSpell != null && HeldCondition.OriginSpell == CounteractedTarget.TargetSpell;
                bool IsFromCreature = CounteractedTarget.TargetSpell == null && HeldCondition.OriginSpell == null && HeldCondition.OriginCreature == CounteractedTarget.OriginCreature
                    && Counteract.ListConditionName.Contains(HeldCondition.Name);
                if (IsFromSpell || IsFromCreature)
                {
                    if (HeldCondition.Speed > 0)
                    {
                        SpeedChanged = true;
                    }

                    Target.Combat.Conditions.RemoveAt(C);
                }
            }

            if (SpeedChanged)
            {
                Target.Combat.RefreshSpeed();
            }
        }

        // True when the creature can teleport to the point, in the frame of the spell user's chunk: a space within range of the spell user, that it sees,
        // on the field, not inside a solid, and that no other creature occupies.
        public bool CanTeleportTo(PlayerCharacter SpellUser, PlayerCharacter Mover, Vector3 Destination, int RangeFeet)
        {
            if (Mover == null)
            {
                return false;
            }

            if (Vector3.Distance(SpellUser.Position, Destination) > PracticeMath.ToUnits(RangeFeet) + .01f || !RangedCover.HasClearSight(SpellUser, Destination))
            {
                return false;
            }

            MapInfo Frame = CombatFrame.FrameOf(SpellUser);
            return IsSpaceFree(Destination, Frame, Mover) && LandingSpace.IsOnGround(Mover, CombatFrame.PointForCreature(Mover, Destination, Frame));
        }

        // True when the chooser can take the space at the point, in the frame of its chunk: within the distance of the choice's origin, free of other creatures,
        // on ground that holds who goes there, and seen by the chooser when the choice needs it.
        public bool CanOccupySpace(SpaceChoice Choice, Vector3 Point)
        {
            if (Choice.PointedAction != null)
            {
                return Choice.PointedAction.GetError(Point).Length == 0;
            }

            if (Choice.MovedSpell != null)
            {
                return MovingZoneRules.CanMoveTo(Choice.MovedSpell, Choice.Origin, Point);
            }

            PlayerCharacter Chooser = Choice.Chooser;
            if (Choice.MovedCreature != null && !Choice.IsTeleport)
            {
                Vector3 Destination = Choice.GetDestination(Point);
                return Destination != Choice.Origin && !Choice.IsForbiddenAway(Destination) && IsSpaceFree(Destination, CombatFrame.FrameOf(Chooser), Choice.MovedCreature);
            }

            Vector3 Offset = Point - Choice.Origin;
            Offset.Z = 0f;
            if (Offset.Length() > PracticeMath.ToUnits(Choice.DistanceFeet) + .01f || (Choice.NeedsSight && !RangedCover.HasClearSight(Chooser, Point)))
            {
                return false;
            }

            PlayerCharacter Mover = Choice.GetMover();
            MapInfo Frame = CombatFrame.FrameOf(Chooser);
            return IsSpaceFree(Point, Frame, Mover) && LandingSpace.IsOnGround(Mover, CombatFrame.PointForCreature(Mover, Point, Frame));
        }

        // The space the AI takes for a choice: among the free spaces within the distance, every 5 feet in 16 directions, the one farthest from the creatures hostile
        // to the one that goes there. False when there is none.
        public bool FindAISpace(SpaceChoice Choice, out Vector3 ChosenSpace)
        {
            if (Choice.PointedAction != null)
            {
                return Choice.PointedAction.FindAIPoint(Choice.Origin, out ChosenSpace);
            }

            if (Choice.MovedSpell != null)
            {
                return MovingZoneRules.FindAIDestination(Field, Choice.MovedSpell, out ChosenSpace);
            }

            PlayerCharacter Chooser = Choice.Chooser;
            MapInfo Area = CombatFrame.FrameOf(Chooser);
            ChosenSpace = Choice.Origin;
            bool HasSpace = false;
            float FarthestThreat = -1f;
            for (int F = 5; F <= Choice.DistanceFeet; F += 5)
            {
                for (int A = 0; A < 16; A++)
                {
                    float Angle = A * MathHelper.Pi / 8f;
                    Vector3 Point = Choice.Origin + new Vector3(MathF.Cos(Angle), MathF.Sin(Angle), 0f) * PracticeMath.ToUnits(F);
                    Point.Z = CombatFrame.GetStandingHeight(Area, Point);
                    if (!CanOccupySpace(Choice, Point))
                    {
                        continue;
                    }

                    float NearestThreat = float.MaxValue;
                    foreach (PlayerCharacter Body in Field.Bodies)
                    {
                        if (Body.CurrentHP > 0 && Field.Relations.IsHostile(Choice.GetMover(), Body))
                        {
                            NearestThreat = Math.Min(NearestThreat, Vector3.Distance(CombatFrame.PositionIn(Body, Area), Choice.GetDestination(Point)));
                        }
                    }

                    if (NearestThreat > FarthestThreat)
                    {
                        FarthestThreat = NearestThreat;
                        ChosenSpace = Point;
                        HasSpace = true;
                    }
                }
            }

            return HasSpace;
        }

        private bool IsSpaceFree(Vector3 Point, MapInfo Frame, PlayerCharacter ArrivingCreature)
        {
            return IsSpaceFree(Point, Frame, ArrivingCreature, new List<PlayerCharacter>());
        }

        // No living creature but the arriving one takes the space it would take at the point, in the frame of the chunk given: its own, or a Medium creature's when none is
        // given, as for one summoned. Those that leave at the same time don't count.
        public bool IsSpaceFree(Vector3 Point, MapInfo Frame, PlayerCharacter ArrivingCreature, List<PlayerCharacter> ListLeavingCreature)
        {
            float ArrivingRadius = PracticeMath.ToUnits(2.5f);
            if (ArrivingCreature != null)
            {
                ArrivingRadius = ArrivingCreature.CreatureSize.GetSpaceRadiusUnits();
            }

            foreach (PlayerCharacter Body in Field.Bodies)
            {
                Vector3 BodyPosition = CombatFrame.PositionIn(Body, Frame);
                float HorizontalDistance = Vector2.Distance(new Vector2(BodyPosition.X, BodyPosition.Y), new Vector2(Point.X, Point.Y));
                float Adjacent = Body.CreatureSize.GetSpaceRadiusUnits() + ArrivingRadius - 1f;
                bool TakesSpace = Body != ArrivingCreature && Body.CurrentHP > 0 && !Body.Combat.HasFlag(ConditionRules.TakesNoSpaceFlag) && !ListLeavingCreature.Contains(Body);
                bool IsUnderfoot = Body.Combat.IsUnderfoot && ArrivingCreature != null && !ArrivingCreature.Combat.IsUnderfoot;
                bool IsInTheWay = TakesSpace && !IsUnderfoot && HorizontalDistance < Adjacent && Math.Abs(BodyPosition.Z - Point.Z) < PhysicsManager.CharacterLength;
                if (IsInTheWay && (ArrivingCreature == null || !SpaceSharing.CanShare(Field, ArrivingCreature, Body)))
                {
                    return false;
                }
            }

            return true;
        }

        // A free space beside the spell user, 5 feet away then farther up to the range, that it sees, on the ground of its area.
        public bool GetSummonPosition(PlayerCharacter SpellUser, int RangeFeet, out Vector3 SummonPosition)
        {
            MapInfo Area = SpellUser.SharedMapContex.CurrentMapInfo;
            for (int F = 5; F <= Math.Max(5, RangeFeet); F += 5)
            {
                for (int A = 0; A < 8; A++)
                {
                    float Angle = A * MathHelper.PiOver4;
                    Vector3 Point = SpellUser.Position + new Vector3(MathF.Cos(Angle), MathF.Sin(Angle), 0f) * PracticeMath.ToUnits(F);
                    Point.Z = CombatFrame.GetStandingHeight(Area, Point);
                    if (IsSpaceFree(Point, Area, null) && RangedCover.HasClearSight(SpellUser, Point))
                    {
                        SummonPosition = Point;
                        return true;
                    }
                }
            }

            SummonPosition = SpellUser.Position;
            return false;
        }

        /// <summary>
        /// Teleports the spell user or its target to the destination the spell user chose, or swaps their places. A destination it cannot reach loses the spell.
        /// </summary>
        public void CastTeleport(ActiveSpell TeleportSpell, PlayerCharacter Target, SpellTeleport Teleport, bool HasDestination, Vector3 Destination, int RangeFeet)
        {
            PlayerCharacter SpellUser = TeleportSpell.SpellUser;
            if (Teleport.Mover == SpellTeleport.Movers.Swap)
            {
                if (Target == null || !OverworldEncounter.IsWithinRange(SpellUser, Target, RangeFeet))
                {
                    Field.ReportOutcome(new CombatLogLine().AddText("The swap fails: the target is out of range."));
                    return;
                }

                SwapPlaces(SpellUser, Target, TeleportSpell);
                return;
            }

            List<PlayerCharacter> ListCarriedCompanion = GetCarriedCompanions(SpellUser, Teleport);
            PlayerCharacter Mover = SpellUser;
            if (Teleport.Mover == SpellTeleport.Movers.Target)
            {
                Mover = Target;
            }

            if (!HasDestination || !CanTeleportTo(SpellUser, Mover, Destination, RangeFeet))
            {
                Field.ReportOutcome(new CombatLogLine().AddText("The teleportation fails: the destination cannot be reached."));
                return;
            }

            Vector3 Arrival = LandingSpace.GetRestingPlace(Mover, CombatFrame.PointForCreature(Mover, Destination, CombatFrame.FrameOf(SpellUser)));
            if (PlanarBars.StopsTeleport(Field, Mover, Arrival, TeleportSpell))
            {
                return;
            }

            Mover.Movement.PlaceAt(Arrival);
            Field.ReportOutcome(new CombatLogLine().AddCombatant(Mover).AddText(" teleports."));
            foreach (PlayerCharacter CarriedCompanion in ListCarriedCompanion)
            {
                BringBeside(SpellUser, CarriedCompanion);
            }
        }

        // The companions beside their master that its teleportation takes along.
        private List<PlayerCharacter> GetCarriedCompanions(PlayerCharacter SpellUser, SpellTeleport Teleport)
        {
            List<PlayerCharacter> ListCarriedCompanion = new List<PlayerCharacter>();
            foreach (PlayerCharacter Combatant in Field.Bodies)
            {
                if (Teleport.BringsCompanion && Combatant.Combat.Owner == SpellUser && !Combatant.Combat.Dead && OverworldEncounter.IsWithinRange(SpellUser, Combatant, CompanionFeet))
                {
                    ListCarriedCompanion.Add(Combatant);
                }
            }

            return ListCarriedCompanion;
        }

        public void BringBeside(PlayerCharacter SpellUser, PlayerCharacter Companion)
        {
            Vector3 Place;
            if (GetSummonPosition(SpellUser, CompanionFeet * 2, out Place))
            {
                Companion.Movement.PlaceAt(CombatFrame.PointForCreature(Companion, Place, CombatFrame.FrameOf(SpellUser)));
                Field.ReportOutcome(new CombatLogLine().AddCombatant(Companion).AddText(" comes along."));
            }
        }

        public void SwapPlaces(PlayerCharacter SpellUser, PlayerCharacter Target, ActiveSpell SwapSpell)
        {
            Vector3 TargetPlace = CombatFrame.PositionSeenBy(SpellUser, Target);
            Vector3 SpellUserPlace = CombatFrame.PositionSeenBy(Target, SpellUser);
            if (PlanarBars.StopsTeleport(Field, SpellUser, TargetPlace, SwapSpell) || PlanarBars.StopsTeleport(Field, Target, SpellUserPlace, SwapSpell))
            {
                return;
            }

            SpellUser.Movement.PlaceAt(TargetPlace);
            Target.Movement.PlaceAt(SpellUserPlace);
            Field.ReportOutcome(new CombatLogLine().AddCombatant(SpellUser).AddText(" and ").AddCombatant(Target).AddText(" swap places."));
        }

        // The creature appears up to the distance closer to the destination creature, over what lies between, and no closer than beside it, as a teleporting pull.
        public void TeleportToward(PlayerCharacter Creature, PlayerCharacter Destination, int DistanceFeet, ActiveSpell TeleportSpell)
        {
            Vector3 Toward = CombatFrame.PositionSeenBy(Creature, Destination) - Creature.Position;
            Toward.Z = 0f;
            float Distance = Math.Min(PracticeMath.ToUnits(DistanceFeet), Toward.Length() - OverworldEncounter.GetReachUnits(Creature, Destination, 5f));
            if (Distance <= 0f)
            {
                return;
            }

            Toward.Normalize();
            if (PlanarBars.StopsTeleport(Field, Creature, Creature.Position + Toward * Distance, TeleportSpell))
            {
                return;
            }

            Creature.Movement.PlaceAt(Creature.Position + Toward * Distance);
            Field.ReportOutcome(new CombatLogLine().AddCombatant(Creature).AddText(" teleports ").AddNumber(Convert.ToInt32(Distance / PracticeMath.ToUnits(1f))).AddText(" feet toward ")
                .AddCombatant(Destination).AddText("."));
        }

        /// <summary>
        /// The spell user attempts to Disarm the creature with a melee spell attack against its Reflex DC, with Disarm's degrees: on a critical success, the weapon
        /// it holds is knocked into the spell and kept aside (ActiveSpell.StoredWeapon); on a success, its grip on the weapon weakens; on a critical failure,
        /// the spell user is off-guard.
        /// </summary>
        public void DisarmIntoSpell(PlayerCharacter SpellUser, PlayerCharacter Holder, Weapon HeldWeapon, int AttackBonus, ActiveSpell LastingSpell)
        {
            int DefensePenalty = Math.Max(Holder.Combat.StatusPenalty("Reflex"), Holder.Combat.StatusPenalty("Save")) + Math.Max(Holder.Combat.CircumstancePenalty("Reflex"),
                Holder.Combat.CircumstancePenalty("Save"));
            StrikeDegree Degree = FightRoll.RollCheck(SpellUser, CheckEvent.CheckKinds.Attack, "", RandomHelper.Next(20) + 1, AttackBonus, 0, 10 + Holder.Combat.Reflex - DefensePenalty);
            Field.ReportOutcome(new CombatLogLine().AddCombatant(SpellUser).AddText(" tries to Disarm ").AddCombatant(Holder).AddText("'s ").AddAction(HeldWeapon.Name).AddText(": ")
                .AddDegree(Degree).AddText("."));
            if (Degree == StrikeDegree.CriticalSuccess && WeaponGrip.CanLose(Holder, HeldWeapon))
            {
                Holder.Combat.RemoveHeldWeapon(HeldWeapon);
                LastingSpell.StoredWeapon = HeldWeapon;
                Field.ReportOutcome(new CombatLogLine().AddAction(HeldWeapon.Name).AddText(" vanishes into ").AddCombatant(SpellUser).AddText("'s extradimensional space."));
            }
            else if (Degree == StrikeDegree.Success)
            {
                Holder.Combat.RaiseWeaponGripPenalty(HeldWeapon, 2);
            }
            else if (Degree == StrikeDegree.CriticalFailure)
            {
                SpellUser.Combat.TakeCondition(new RollCondition
                {
                    Name = "Off-guard",
                    Flag = "Off-guard",
                    Circumstance = "AC",
                    CircumstanceValue = 2,
                    Clock = "Source",
                }, SpellUser);
            }
        }

        // The counteract modifier of a spell: the spell attack modifier of its source, or the level DC minus 10 for a creature without a source.
        public int GetCounteractModifier(PlayerCharacter SpellUser, string SourceName)
        {
            if (SpellUser.Combat.HasSpellcastingSource(SourceName))
            {
                return SpellUser.Combat.SpellAttackModifier(SourceName);
            }

            return CounteractRules.GetLevelDifficulty(SpellUser.Level) - 10;
        }

        public void CastHeal(PlayerCharacter Target, CombatLogLine OpeningLine, int HealAmount, HealingSource Source)
        {
            Field.LastDegree = null;
            Field.LastDamage = 0;
            int HitPointsBefore = Target.CurrentHP;
            Field.Report(OpeningLine);
            HealCreature(Target, Target.Vitality.CountOnce(Target, Source.SourceSpell, true, HealingRules.GetRestoredHitPoints(Field, Target, HealAmount, Source)), false);
            if (Target.CurrentHP > HitPointsBefore)
            {
                MagicalHealingMemory.Note(Target, Source);
            }

            Field.ReportOutcome(new CombatLogLine().AddCombatant(Target).AddText(" regained ").AddNumber(Target.CurrentHP - HitPointsBefore).AddText(" HP."));
        }

        public void HealCreature(PlayerCharacter Target, int HealAmount, bool IsTemporary)
        {
            if (Target.Combat.Dead || HealAmount <= 0)
            {
                return;
            }

            if (IsTemporary)
            {
                Field.OfferTemporaryHitPoints(Target, HealAmount, "Spell", false);
            }
            else
            {
                Target.CurrentHP = Math.Min(Target.MaxHP, Target.CurrentHP + HealAmount);
            }

            if (Target.CurrentHP > 0)
            {
                Target.Combat.KnockedOut = false;
                FightRoll.RecoverFromDying(Target);
                Target.Orders.RecoverFromIncapacitation();
                if (Target.Combat.HasBeenDying)
                {
                    Target.Combat.HasBeenDying = false;
                    Field.OfferRegainedConsciousness(Target);
                }
            }

            Field.LastDamage = HealAmount;
        }

        /// <summary>
        /// Adds a summoned creature to the fight on the side of the spell user. The creature does not act on the turn it arrives.
        /// </summary>
        public void SummonCreature(PlayerCharacter SpellUser, PlayerCharacter SummonedCreature, Vector3 SummonPosition)
        {
            SummonedCreature.Combat.Side = SpellUser.Combat.Side;
            SummonedCreature.Combat.Owner = SpellUser;
            SummonedCreature.Combat.SkipTurn = true;
            SummonedCreature.Position = SummonPosition;
            Field.Add(SummonedCreature);
            Field.Report(new CombatLogLine().AddCombatant(SummonedCreature).AddText(" was summoned."));
        }

        public static StrikeRoll CreateSaveRoll(PlayerCharacter SpellUser, IReadOnlyList<string> ListSpellTraitPath, string Save, int SaveDifficulty,
            List<DamagePacket> ListSaveDamage, List<RollCondition> ListSaveCondition)
        {
            StrikeRoll Roll = new StrikeRoll();
            Roll.Who = SpellUser;
            Roll.IsMagical = true;
            Roll.Save = Save;
            Roll.SaveDifficulty = SaveDifficulty;
            Roll.ListSpellTraitPath.AddRange(ListSpellTraitPath);
            Roll.Packets.AddRange(ListSaveDamage);
            Roll.Conditions.AddRange(ListSaveCondition);
            Roll.StatusDamageBonus = SpellUser.ActiveSpells.GetBonus("Status", "Damage");
            return Roll;
        }

        /// <summary>
        /// The effect of a spell its targets save against, which the reactions to their saves read: what damages an area is one the spell user placed with damage.
        /// It has both a critical success and a critical failure outcome when its save is basic or something happens only on a critical failure.
        /// </summary>
        public SaveEffect CreateSpellSaveEffect(PlayerCharacter SpellUser, string SpellName, StrikeRoll Roll, List<PlayerCharacter> ListTarget, DamageReactions Reactions)
        {
            List<string> ListConditionName = new List<string>();
            bool HasCriticalFailureOutcome = false;
            foreach (RollCondition SaveCondition in Roll.Conditions)
            {
                if (!ListConditionName.Contains(SaveCondition.Name))
                {
                    ListConditionName.Add(SaveCondition.Name);
                }

                HasCriticalFailureOutcome |= SaveCondition.When == "CriticalFailure";
            }

            foreach (DamagePacket SaveDamage in Roll.Packets)
            {
                HasCriticalFailureOutcome |= SaveDamage.When == "CriticalFailure";
            }

            SpellOutcomeRules Outcome = Roll.SpellOutcome;
            int IncapacitationRank = 0;
            if (Outcome.HasIncapacitation)
            {
                IncapacitationRank = Outcome.IncapacitationRank;
            }

            TriggeringSpell Spell = Outcome.CastingSpell;
            if (Spell == null)
            {
                Spell = new TriggeringSpell(SpellUser, SpellName, Roll.ListSpellTraitPath, Outcome.CastRank, Roll.SaveDifficulty);
            }

            bool DamagesArea = Outcome.Area != null && Roll.Packets.Count > 0;
            SaveEffect CreatedEffect = new SaveEffect(SpellUser, SpellName, Roll.ListSpellTraitPath, ListConditionName, FightRoll.HasBasic(Roll) || HasCriticalFailureOutcome, DamagesArea,
                ListTarget, IncapacitationRank * 2, Spell, Outcome, true, Reactions);
            foreach (DamagePacket SaveDamage in Roll.Packets)
            {
                CreatedEffect.ListDamageType.Add(SaveDamage.Type);
            }

            CreatedEffect.HasBasicSave = FightRoll.HasBasic(Roll);
            if (SpellUser.Combat.CombatEncounter != null)
            {
                CreatedEffect.CircumstanceBonus = Outcome.SaveCircumstanceBonus;
            }

            if (Outcome.ListAffliction.Count > 0)
            {
                CreatedEffect.AfflictionPath = Outcome.ListAffliction[0].AfflictionPath;
            }

            return CreatedEffect;
        }

        /// <summary>
        /// Starts the save of one creature against a spell (DefensiveSave): the creatures of the fight may react to it, and the save says when it has its result.
        /// </summary>
        public DefensiveSave RollSpellSave(SaveEffect Effect, PlayerCharacter Target, StrikeRoll Roll, int Natural)
        {
            DefensiveSave SpellSave = CreateSpellSave(Effect, Target, Roll, Natural);
            if (!SpellSave.IsComplete)
            {
                Field.StartSequence(SpellSave, Target);
            }

            return SpellSave;
        }

        /// <summary>
        /// The save the creature would attempt against the prepared cast, which is never rolled: the AI reads how likely each of its degrees is.
        /// </summary>
        public DefensiveSave CreateAISave(CastableSpell SpellToCast, PlayerCharacter Target, LifeSimSpellCastContext SpellCastContext)
        {
            StrikeRoll Roll = CreateSaveRoll(SpellToCast.SpellUser, SpellToCast.GetEffectTraits(SpellCastContext), SpellCastContext.Defense.ToString(), SpellCastContext.DifficultyClass,
                SpellCastContext.ListDamage, SpellCastContext.ListCondition);
            Roll.TakeSpellOutcome(SpellCastContext.Outcome);
            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            ListTarget.Add(Target);
            return CreateSpellSave(CreateSpellSaveEffect(SpellToCast.SpellUser, SpellToCast.CastSpell.Name, Roll, ListTarget, null), Target, Roll, 0);
        }

        // The save of the creature with its modifiers, or with its result already known, before anyone is asked about it.
        private DefensiveSave CreateSpellSave(SaveEffect Effect, PlayerCharacter Target, StrikeRoll Roll, int Natural)
        {
            PlayerCharacter SpellUser = Effect.Source;
            int StatusModifier = Target.ActiveSpells.GetSaveStatusModifier(Roll.ListSpellTraitPath);
            int EffectStatusPenalty = Math.Max(Math.Max(0, -StatusModifier), ConditionRules.GetSaveStatusPenaltyAgainst(Target, SpellUser, Roll.Save, Roll.ListSpellTraitPath));
            EffectStatusPenalty = Math.Max(EffectStatusPenalty, Roll.SpellOutcome.SaveStatusPenalty);

            int Bonus = Target.Combat.GetSaveModifier(Roll.Save, EffectStatusPenalty) + Roll.SpellOutcome.GetAlternativeSkillBonus(Target, Roll.Save);
            Bonus += TakenCover.GetSaveBonus(SpellUser, Target, Roll.Save, Roll.SpellOutcome.Area);
            // A spell a creature saves against only once keeps the result of that save.
            if (Roll.SpellOutcome.SourceSpell.HasSaveDegree(Target))
            {
                return new DefensiveSave(Effect, Target, Roll.Save, Roll.SaveDifficulty, new SavingThrowResult(Roll.SpellOutcome.SourceSpell.GetSaveDegree(Target), 1));
            }

            // A creature that isn't hostile to the spell user fails without rolling when the spell says willing creatures do, as one that agrees to swap places.
            if (Roll.SpellOutcome.WillingCreaturesFail && !Field.Relations.IsHostile(SpellUser, Target))
            {
                return new DefensiveSave(Effect, Target, Roll.Save, Roll.SaveDifficulty, new SavingThrowResult(StrikeDegree.Failure, 1));
            }

            // A countermeasure against the cast gives its targets a status bonus to their saves against it.
            int EffectStatusBonus = Math.Max(Math.Max(0, StatusModifier), Effect.Spell.DefenseStatusBonus);
            return new DefensiveSave(Field, Effect, Target, Roll.Save, Natural, Bonus, Roll.SpellOutcome.GetSavePenalty(Target), Roll.SaveDifficulty, EffectStatusBonus);
        }

        /// <summary>
        /// Rolls the damage of a spell with a save, by damage type. A sustained spell rolls its sustain damage when it has some.
        /// </summary>
        public Dictionary<string, int> RollSpellSaveDamage(StrikeRoll Roll)
        {
            return FightRoll.RollSaveDamage(Roll, "Hit", 0);
        }

        /// <summary>
        /// The damage a spell's save deals to a creature by type at the degree of its result, before its defenses: what the reactions to that damage are asked about.
        /// A penalty the spell user has against that creature alone lowers the damage rolled for every creature.
        /// </summary>
        public Dictionary<string, int> GetSavedDamageByType(StrikeRoll Roll, SavingThrowResult SaveResult, Dictionary<string, int> DicDamageByType, PlayerCharacter Target)
        {
            Dictionary<string, int> DicDamageAgainstTarget;
            if (Target.Combat.TakesLeastDamageFrom(Roll.Who))
            {
                DicDamageAgainstTarget = FightRoll.RollSaveDamage(Roll, "Hit", 1);
            }
            else
            {
                DicDamageAgainstTarget = new Dictionary<string, int>(DicDamageByType);
            }

            FightRoll.LowerDamage(DicDamageAgainstTarget, ConditionRules.GetStatusPenaltyAgainst(Roll.Who, Target, "Damage"));
            return FightRoll.GetSavedDamageByType(Roll, DicDamageAgainstTarget, SaveResult);
        }

        /// <summary>
        /// Applies the damage and conditions the degree of its save gives a creature, its saved damage against its defenses and the reactions to it, to the creature
        /// that takes the outcome: the one that saved, or one a reaction put in its place, which takes it without its own defenses. Returns the damage dealt.
        /// </summary>
        public int ApplySpellSave(PlayerCharacter SpellUser, DefensiveSave SpellSave, StrikeRoll Roll, Dictionary<string, int> DicSavedDamage, DamageReactions Reactions)
        {
            PlayerCharacter Target = SpellSave.Defender;
            int Damage = FightRoll.ApplyDamageDefenses(Target, DicSavedDamage, Roll, Reactions, 0);
            return ApplySave(SpellUser, Target, SpellSave.GetAffectedCreature(), Roll, SpellSave.GetResult().Degree, Damage, IsSaveDamageNonlethal(Roll), Reactions);
        }

        /// <summary>
        /// Applies the damage and conditions the degree of its save gives a creature in the area of a spell. Returns the damage dealt.
        /// A creature that can step out of the area as a reaction chooses first: its damage waits for that choice and 0 is returned.
        /// </summary>
        public int ApplyAreaSpellSave(PlayerCharacter SpellUser, DefensiveSave SpellSave, StrikeRoll Roll, Dictionary<string, int> DicSavedDamage, SpellDamageArea DamageArea,
            DamageReactions Reactions)
        {
            PlayerCharacter Target = SpellSave.Defender;
            PlayerCharacter AffectedCreature = SpellSave.GetAffectedCreature();
            SavingThrowResult SaveResult = SpellSave.GetResult();
            int Damage = FightRoll.ApplyDamageDefenses(Target, DicSavedDamage, Roll, Reactions, 0);
            bool Nonlethal = IsSaveDamageNonlethal(Roll);
            OverworldEncounter Encounter = Target.Combat.CombatEncounter;
            if (Damage > 0 && AffectedCreature == Target && DamageArea != null && Encounter != null && Encounter.Fight == Field)
            {
                AreaSaveImpact Impact = new AreaSaveImpact(SpellUser, Target, Roll, SaveResult, DicSavedDamage, Damage, Nonlethal, Reactions);
                if (Encounter.OfferAreaDamageStep(Impact, DamageArea))
                {
                    return 0;
                }
            }

            return ApplySave(SpellUser, Target, AffectedCreature, Roll, SaveResult.Degree, Damage, Nonlethal, Reactions);
        }

        /// <summary>
        /// A creature that shares the outcome of another creature's save takes the same degree, against its own defenses, as one that shoulders an ally's burden.
        /// Returns the damage dealt.
        /// </summary>
        public int ApplySharedSpellSave(PlayerCharacter SpellUser, PlayerCharacter SharingCreature, DefensiveSave SpellSave, StrikeRoll Roll, Dictionary<string, int> DicDamageByType,
            DamageReactions Reactions)
        {
            SavingThrowResult SaveResult = SpellSave.GetResult();
            Dictionary<string, int> DicSharedDamage = GetSavedDamageByType(Roll, SaveResult, DicDamageByType, SharingCreature);
            int Damage = FightRoll.ApplyDamageDefenses(SharingCreature, DicSharedDamage, Roll, Reactions, 0);
            Field.ReportOutcome(new CombatLogLine().AddCombatant(SharingCreature).AddText(" shares ").AddCombatant(SpellSave.Defender).AddText("'s outcome."));
            return ApplySave(SpellUser, SharingCreature, SharingCreature, Roll, SaveResult.Degree, Damage, IsSaveDamageNonlethal(Roll), Reactions);
        }


        private static bool IsSaveDamageNonlethal(StrikeRoll Roll)
        {
            int BasicMode = 0;
            if (FightRoll.HasBasic(Roll))
            {
                BasicMode = 1;
            }

            return FightRoll.IsNonlethal(Roll, "Hit", null, BasicMode);
        }

        // Applies the outcome of the target's save to the creature that takes it: the target, or one a reaction put in its place, which takes it without its own
        // defenses once the target's applied. The target keeps the immunity the spell grants for having saved.
        private int ApplySave(PlayerCharacter SpellUser, PlayerCharacter Target, PlayerCharacter AffectedCreature, StrikeRoll Roll, StrikeDegree Degree, int Damage, bool Nonlethal,
            DamageReactions Reactions)
        {
            Damage = Reactions.BlockDamage(Field, Target, Damage, SpellUser, BlockedHit.FromSpellRoll(Roll, false, false));
            Damage = Reactions.ReduceDamage(Field, Target, Damage);
            Damage = Reactions.RedirectDamage(Field, Target, Damage);
            if (Target != SpellUser)
            {
                ConditionRules.EndOnHostileAction(Target);
                if (!Roll.SpellOutcome.ActsByItself)
                {
                    SpellUser.ActiveSpells.NoteHostileAction();
                }
            }

            Field.LastDegree = Degree;
            Roll.SpellOutcome.SourceSpell.RememberSaveDegree(AffectedCreature, Degree);
            int HitPointsBefore = AffectedCreature.CurrentHP;
            HurtEvent SpellHurt = new HurtEvent(AffectedCreature, SpellUser, Damage, Nonlethal, 1, 1, true, Roll.SpellOutcome.KillsAtZeroHitPoints);
            SpellHurt.IgnoredHardness = Roll.SpellOutcome.IgnoredHardness;
            SpellHurt.SourceSpell = Roll.SpellOutcome.SourceSpell;
            Damage = Reactions.Hurt(Field, SpellHurt);
            Roll.SpellOutcome.SourceSpell.MostDamageDealt = Math.Max(Roll.SpellOutcome.SourceSpell.MostDamageDealt, Damage);
            FightRoll.RememberSpellPersistent(AffectedCreature, Roll, Degree, "CriticalFailure");
            FightRoll.ApplyConditions(AffectedCreature, Roll, Degree, SpellUser);
            ResistedIncapacitation.GiveCondition(SpellUser, AffectedCreature, Roll.SpellOutcome, Degree);
            Roll.SpellOutcome.GrantImmunity(SpellUser, Target, Degree);
            Roll.SpellOutcome.RememberCreature(SpellUser, Target);
            Field.LastDamage = Damage;
            CombatLogLine SaveLine = new CombatLogLine().AddCombatant(Target).AddText(" rolled ").AddAction(Roll.SpellOutcome.GetRolledName(Roll.Save)).AddText(": ").AddDegree(Degree);
            if (AffectedCreature != Target)
            {
                SaveLine.AddText(", ").AddCombatant(AffectedCreature).AddText(" takes it in its place");
            }

            if (Damage > 0)
            {
                SaveLine.AddText(", took ").AddNumber(Damage).AddText(" damage");
            }
            Field.ReportOutcome(SaveLine.AddText("."));
            Reactions.ReportDefenses(Field, Target);
            if (Damage > 0)
            {
                ConditionRules.SickenOnDamagingSource(SpellUser, AffectedCreature);
            }

            Roll.SpellOutcome.GiveRest(AffectedCreature, Field);
            Roll.SpellOutcome.CareFor(SpellUser, AffectedCreature);
            Roll.SpellOutcome.IncreaseConditions(SpellUser, AffectedCreature, Degree, Field);
            Roll.SpellOutcome.GrowZones(Degree);
            Roll.SpellOutcome.RaiseBarriers(AffectedCreature, Degree, Field);
            Roll.SpellOutcome.GiveSpellUserHitPoints(SpellUser, AffectedCreature, Degree, HitPointsBefore - AffectedCreature.CurrentHP, Reactions.GetDamageTakenByType(Target), Field);
            Roll.SpellOutcome.AfflictCreature(SpellUser, AffectedCreature, Degree, Field);
            Roll.SpellOutcome.HelpRecover(AffectedCreature, Degree, Field);
            Roll.SpellOutcome.MoveCreature(SpellUser, AffectedCreature, Roll, Degree);
            Roll.SpellOutcome.AddChosenMovements(SpellUser, AffectedCreature, Roll, Degree, Reactions.ListFollowUpSequence);
            Roll.SpellOutcome.ShareHurt(AffectedCreature, Degree, Field);
            Roll.SpellOutcome.HinderMovement(SpellUser, AffectedCreature, Degree);
            Roll.SpellOutcome.RedirectTargetedAttack(AffectedCreature, Degree);
            Roll.SpellOutcome.HinderTargetedAttack(SpellUser, AffectedCreature, Degree);
            Roll.SpellOutcome.MakeCreatureFall(AffectedCreature, Degree);
            Roll.SpellOutcome.KillCreature(AffectedCreature, Degree, Field);
            Roll.SpellOutcome.BanishCreature(AffectedCreature, Degree, Field);
            Roll.SpellOutcome.DisarmCreature(AffectedCreature, Degree, Field);
            Roll.SpellOutcome.GroundCreature(AffectedCreature, Degree);
            Roll.SpellOutcome.PlaceZones(Degree, Field);
            Roll.SpellOutcome.StrikeItself(AffectedCreature, Degree, Field);
            Roll.SpellOutcome.BlockObservation(SpellUser, AffectedCreature, Degree, Field);
            Roll.SpellOutcome.FlySpellUserAway(SpellUser, AffectedCreature, Degree, Field);
            Roll.SpellOutcome.GiveLastingEffect(AffectedCreature, Degree, Field);
            Roll.SpellOutcome.TieCreature(AffectedCreature, Degree);
            Roll.SpellOutcome.StealBreath(AffectedCreature, Degree, Field);
            Roll.SpellOutcome.GiveTimedOutcome(AffectedCreature, Degree, Field);
            Roll.SpellOutcome.WasteAction(Degree);
            Roll.SpellOutcome.DropHandledWeapon(AffectedCreature, Degree, Field);
            Roll.SpellOutcome.SpareDefender(Degree);
            Roll.SpellOutcome.RaiseSave(Degree);
            Roll.SpellOutcome.EndForCreature(AffectedCreature, Degree);
            Roll.SpellOutcome.ChangeZonesForCreature(AffectedCreature, Degree, Roll.SpellOutcome.GetAlternativeSkillBonus(AffectedCreature, Roll.Save) > 0, Field);
            Roll.SpellOutcome.EndSpell(Degree);
            return Damage;
        }

        /// <summary>
        /// Applies the area damage that waited for the step reaction of its target, then the creatures of the fight are asked about the damage it took.
        /// </summary>
        internal void CompleteAreaSave(AreaSaveImpact Impact, int ReactionResistance)
        {
            int Damage = Impact.Damage;
            if (ReactionResistance > 0)
            {
                Damage = FightRoll.ApplyDamageDefenses(Impact.Target, Impact.DicSavedDamage, Impact.Roll, Impact.Reactions, ReactionResistance);
            }

            int PriorDamage = Field.LastDamage;
            int GatheredFollowUpCount = Impact.Reactions.ListFollowUpSequence.Count;
            int DamageTaken = ApplySave(Impact.SpellUser, Impact.Target, Impact.Target, Impact.Roll, Impact.Save.Degree, Damage, Impact.Nonlethal, Impact.Reactions);
            Field.LastDamage += PriorDamage;
            // The spell already gathered what follows it: what this save adds plays on its own.
            for (int F = GatheredFollowUpCount; F < Impact.Reactions.ListFollowUpSequence.Count; F++)
            {
                Field.StartSequence(Impact.Reactions.ListFollowUpSequence[F], Impact.Target);
            }

            if (DamageTaken > 0)
            {
                Field.StartSequence(new EncounterAfterDamage(Field, new DamageEvent(Impact.SpellUser, Impact.Target, LifeSimDamageContext.DamageKinds.Spell, Impact.DicSavedDamage,
                    Impact.Roll, "spell", Impact.Reactions, Impact.Reactions.GetDamageTakenByType(Impact.Target), DamageTaken,
                    FightRoll.GetSpellPersistentTypes(Impact.Roll, Impact.Save.Degree, "CriticalFailure"))), Impact.Target);
            }
        }
    }
}
