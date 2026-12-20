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
        public void CastSaveSpell(PlayerCharacter SpellUser, PlayerCharacter Target, CombatLogLine OpeningLine, IReadOnlyList<string> ListSpellTraitPath, string Save, int SaveDifficulty,
            List<DamagePacket> ListSaveDamage, List<RollCondition> ListSaveCondition, SpellOutcomeRules Outcome, int Natural, bool TargetsCreature)
        {
            Field.LastDegree = null;
            Field.LastDamage = 0;
            if (TargetsCreature && Target != SpellUser && FightRoll.FailsFlatCheck(Field, SpellUser, Target))
            {
                Field.Report(new CombatLogLine().AddCombatant(SpellUser).AddText(" cast a spell at ").AddCombatant(Target).AddText(": ").AddCondition("flat check failed").AddText("."));
                return;
            }

            StrikeRoll Roll = CreateSaveRoll(SpellUser, ListSpellTraitPath, Save, SaveDifficulty, ListSaveDamage, ListSaveCondition);
            Roll.TakeSpellOutcome(Outcome);
            DefensiveSave SpellSave = RollSpellSave(SpellUser, Target, Roll, Natural);
            Field.StartSequence(new EncounterSpellSave(Field, SpellUser, Target, OpeningLine, Roll, SpellSave), SpellUser);
        }

        /// <summary>
        /// Casts a spell that affects every creature in its area.
        /// The damage is rolled once and each creature rolls its own save against it.
        /// </summary>
        public void CastSaveArea(PlayerCharacter SpellUser, string SpellName, IReadOnlyList<string> ListSpellTraitPath, string Save, int SaveDifficulty, SpellDamageArea DamageArea,
            List<PlayerCharacter> ListAreaTarget, List<DamagePacket> ListSaveDamage, List<RollCondition> ListSaveCondition, SpellOutcomeRules Outcome, int Natural)
        {
            Field.LastDegree = null;
            Field.LastDamage = 0;
            StrikeRoll Roll = CreateSaveRoll(SpellUser, ListSpellTraitPath, Save, SaveDifficulty, ListSaveDamage, ListSaveCondition);
            Roll.TakeSpellOutcome(Outcome);
            Roll.SpellOutcome.Area = DamageArea;
            Field.StartSequence(new EncounterSpellAreaSaves(Field, SpellUser, SpellName, Roll, DamageArea, RollSpellSaveDamage(Roll), ListAreaTarget, Natural), SpellUser);
        }

        /// <summary>
        /// Casts a spell at several creatures that each save against it. The damage is rolled once, and each target needs the flat check against its concealment.
        /// </summary>
        public void CastSaveTargets(PlayerCharacter SpellUser, string SpellName, IReadOnlyList<string> ListSpellTraitPath, string Save, int SaveDifficulty, List<PlayerCharacter> ListTarget,
            List<DamagePacket> ListSaveDamage, List<RollCondition> ListSaveCondition, SpellOutcomeRules Outcome, int Natural)
        {
            Field.LastDegree = null;
            Field.LastDamage = 0;
            StrikeRoll Roll = CreateSaveRoll(SpellUser, ListSpellTraitPath, Save, SaveDifficulty, ListSaveDamage, ListSaveCondition);
            Roll.TakeSpellOutcome(Outcome);
            Field.StartSequence(new EncounterSpellAreaSaves(Field, SpellUser, SpellName, Roll, null, RollSpellSaveDamage(Roll), ListTarget, Natural), SpellUser);
        }

        /// <summary>
        /// Casts a spell that rolls a spell attack against the Armor Class of one creature.
        /// The damage and conditions say on which degree of the attack they apply. The multiple attack penalty counts the strikes already made, as the cast began.
        /// An attack at a guessed space is at a creature the spell user can't detect: a miss is told without its reason or the creature.
        /// </summary>
        public void CastSpellAttack(PlayerCharacter SpellUser, PlayerCharacter Target, int SpellAttackBonus, float RangeFeet, List<DamagePacket> ListAttackDamage,
            List<RollCondition> ListAttackCondition, SpellOutcomeRules Outcome, int Natural, int StrikesAlreadyMade, bool AtGuessedSpace, string SpellName)
        {
            Field.LastDegree = null;
            Field.LastDamage = 0;
            if (SpellUser.Combat.IsRestrained())
            {
                Field.LastResult = "Cannot make a spell attack while restrained.";
                return;
            }

            if (!OverworldEncounter.IsWithinRange(SpellUser, Target, RangeFeet))
            {
                Field.LastResult = "Out of reach.";
                return;
            }

            StrikeRoll Roll = new StrikeRoll();
            Roll.Who = SpellUser;
            Roll.IsMagical = true;
            Roll.StrikesAlreadyMade = StrikesAlreadyMade;
            Roll.Packets.AddRange(ListAttackDamage);
            Roll.Conditions.AddRange(ListAttackCondition);
            Roll.TakeSpellOutcome(Outcome);
            // A spell attack of touch range is a melee attack, and any other a ranged one.
            Field.StartSequence(new EncounterSpellAttack(Field, SpellUser, Target, Roll, SpellAttackBonus, Natural, AtGuessedSpace, SpellName, RangeFeet > 5f), SpellUser);
        }

        /// <summary>
        /// Heals a creature. A creature brought above 0 Hit Points wakes up and stops dying.
        /// </summary>
        /// <summary>
        /// Casts a spell that deals its damage without an attack roll or a save, such as Force Barrage. Each damage type is rolled and resisted once,
        /// once the creatures of the fight were asked about it (EncounterAutomaticDamage).
        /// </summary>
        public void CastAutomaticDamage(PlayerCharacter SpellUser, PlayerCharacter Target, string SpellName, CombatLogLine OpeningLine, List<DamagePacket> ListDamage)
        {
            Field.LastDegree = null;
            Field.LastDamage = 0;
            bool Nonlethal = false;
            foreach (DamagePacket ActivePacket in ListDamage)
            {
                Nonlethal |= ActivePacket.Nonlethal;
            }

            Field.StartSequence(new EncounterAutomaticDamage(Field, SpellUser, Target, SpellName, OpeningLine, FightRoll.RollDamageByType(ListDamage), Nonlethal), SpellUser);
        }

        // Applies damage dealt without a roll against the target's defenses and the reactions to it. Returns the damage dealt.
        public int ApplyAutomaticDamage(PlayerCharacter Target, CombatLogLine OpeningLine, Dictionary<string, int> DicDamageByType, bool Nonlethal, DamageReactions Reactions)
        {
            int TotalDamage = FightRoll.ApplyDamageDefenses(Target, DicDamageByType, new StrikeRoll(), Reactions, 0);
            TotalDamage = Reactions.RedirectDamage(Field, Target, TotalDamage);
            FightRoll.ApplyHurt(Target, TotalDamage, Nonlethal);
            Field.LastDamage = TotalDamage;
            Field.Report(OpeningLine);
            Field.ReportOutcome(new CombatLogLine().AddCombatant(Target).AddText(" was hit for ").AddNumber(TotalDamage).AddText(" damage, ").AddNumber(Target.CurrentHP).AddText(" HP left."));
            return TotalDamage;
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
                StrikeDegree Degree = PracticeMath.Degree(Natural, CheckModifier, 0, ActiveTarget.Difficulty);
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
            foreach (CounteractTarget ActiveTarget in ListTarget)
            {
                StrikeDegree Degree = PracticeMath.Degree(Natural, CheckModifier, 0, ActiveTarget.Difficulty);
                if (ActiveTarget == CounteractedTarget || (Counteract.CounteractsEveryEffect && CounteractRules.Counteracts(Degree, CounteractRank, ActiveTarget.Rank)))
                {
                    EndCounteractedEffect(Target, ActiveTarget, Counteract);
                    Field.ReportOutcome(new CombatLogLine().AddCombatant(SpellUser).AddText(" counteracts ").AddAction(ActiveTarget.Name).AddText(" on ").AddCombatant(Target).AddText(": ")
                        .AddDegree(Degree).AddText("."));
                }
            }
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
                    if (TargetsFoe != Field.Relations.IsHostile(AffectingSpell.SpellUser, Target) && HasCounteractTrait(AffectingSpell, Counteract) && !ListTargetSpell.Contains(AffectingSpell))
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
                    bool IsSpellCounteracted = Counteract.CounteractsSpells && TargetsFoe != Field.Relations.IsHostile(HeldCondition.OriginSpell.SpellUser, Target);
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
                if (TargetSpell.CastSpell.HasTrait(TraitPath))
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

            return IsSpaceFree(Destination, CombatFrame.FrameOf(SpellUser), Mover);
        }

        // No living creature but the one given takes the space a creature arriving at the point, in the frame of the chunk given, would take:
        // the given one's, or a Medium creature's for one summoned.
        private bool IsSpaceFree(Vector3 Point, MapInfo Frame, PlayerCharacter IgnoredCreature)
        {
            float ArrivingRadius = PracticeMath.ToUnits(2.5f);
            if (IgnoredCreature != null)
            {
                ArrivingRadius = IgnoredCreature.CreatureSize.GetSpaceRadiusUnits();
            }

            foreach (PlayerCharacter Body in Field.Bodies)
            {
                Vector3 BodyPosition = CombatFrame.PositionIn(Body, Frame);
                float HorizontalDistance = Vector2.Distance(new Vector2(BodyPosition.X, BodyPosition.Y), new Vector2(Point.X, Point.Y));
                float Adjacent = Body.CreatureSize.GetSpaceRadiusUnits() + ArrivingRadius - 1f;
                if (Body != IgnoredCreature && Body.CurrentHP > 0 && HorizontalDistance < Adjacent && Math.Abs(BodyPosition.Z - Point.Z) < PhysicsManager.CharacterLength)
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
                    if (Area != null && Area.Heights != null)
                    {
                        Point.Z = HeightField.Stand(Area, Point.X, Point.Y);
                    }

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
        public void CastTeleport(PlayerCharacter SpellUser, PlayerCharacter Target, SpellTeleport Teleport, bool HasDestination, Vector3 Destination, int RangeFeet)
        {
            if (Teleport.Mover == SpellTeleport.Movers.Swap)
            {
                if (Target == null || !OverworldEncounter.IsWithinRange(SpellUser, Target, RangeFeet))
                {
                    Field.ReportOutcome(new CombatLogLine().AddText("The swap fails: the target is out of range."));
                    return;
                }

                SwapPlaces(SpellUser, Target);
                return;
            }

            PlayerCharacter Mover = SpellUser;
            if (Teleport.Mover == SpellTeleport.Movers.Target)
            {
                Mover = Target;
            }

            if (!HasDestination || !CanTeleportTo(SpellUser, Mover, Destination, RangeFeet)
                || !Mover.Movement.TeleportThroughSolids(CombatFrame.PointForCreature(Mover, Destination, CombatFrame.FrameOf(SpellUser)), RangeFeet))
            {
                Field.ReportOutcome(new CombatLogLine().AddText("The teleportation fails: the destination cannot be reached."));
                return;
            }

            Field.ReportOutcome(new CombatLogLine().AddCombatant(Mover).AddText(" teleports."));
        }

        public void SwapPlaces(PlayerCharacter SpellUser, PlayerCharacter Target)
        {
            Vector3 TargetPlace = CombatFrame.PositionSeenBy(SpellUser, Target);
            Vector3 SpellUserPlace = CombatFrame.PositionSeenBy(Target, SpellUser);
            SpellUser.Movement.SetPosition(TargetPlace);
            Target.Movement.SetPosition(SpellUserPlace);
            Field.ReportOutcome(new CombatLogLine().AddCombatant(SpellUser).AddText(" and ").AddCombatant(Target).AddText(" swap places."));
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

        public void CastHeal(PlayerCharacter Target, CombatLogLine OpeningLine, int HealAmount)
        {
            Field.LastDegree = null;
            Field.LastDamage = 0;
            int HitPointsBefore = Target.CurrentHP;
            HealCreature(Target, HealAmount, false);
            Field.Report(OpeningLine);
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

            return Roll;
        }

        /// <summary>
        /// Rolls the save of one creature against a spell. The creature may have a reroll to choose: the save says when it has its result.
        /// </summary>
        public DefensiveSave RollSpellSave(PlayerCharacter SpellUser, PlayerCharacter Target, StrikeRoll Roll, int Natural)
        {
            int StatusModifier = Target.ActiveSpells.GetSaveStatusModifier(Roll.ListSpellTraitPath);
            int EffectStatusPenalty = Math.Max(Math.Max(0, -StatusModifier), ConditionRules.GetSaveStatusPenaltyAgainst(Target, SpellUser, Roll.Save, Roll.ListSpellTraitPath));

            int Bonus = Target.Combat.GetSaveModifier(Roll.Save, EffectStatusPenalty);
            // A creature that isn't hostile to the spell user fails without rolling when the spell says willing creatures do, as one that agrees to swap places.
            if (Roll.SpellOutcome.WillingCreaturesFail && !Field.Relations.IsHostile(SpellUser, Target))
            {
                return new DefensiveSave(Target, Roll.Save, Natural, Bonus, Roll.SpellOutcome.GetSavePenalty(Target), Roll.SaveDifficulty, Math.Max(0, StatusModifier),
                    new SavingThrowResult(StrikeDegree.Failure, 1), null);
            }

            return Field.RollDefensiveSave(SpellUser, Target, Roll.Save, Natural, Bonus, Roll.SpellOutcome.GetSavePenalty(Target), Roll.SaveDifficulty, Math.Max(0, StatusModifier));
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
        /// </summary>
        public Dictionary<string, int> GetSavedDamageByType(PlayerCharacter Target, StrikeRoll Roll, SavingThrowResult RolledResult, Dictionary<string, int> DicDamageByType)
        {
            return FightRoll.GetSavedDamageByType(Roll, DicDamageByType, Roll.SpellOutcome.GetSaveResult(Target, RolledResult));
        }

        /// <summary>
        /// Applies the damage and conditions the degree of its save gives a creature, its saved damage against its defenses and the reactions to it.
        /// Returns the damage dealt.
        /// </summary>
        public int ApplySpellSave(PlayerCharacter SpellUser, PlayerCharacter Target, StrikeRoll Roll, SavingThrowResult RolledResult, Dictionary<string, int> DicSavedDamage,
            DamageReactions Reactions)
        {
            SavingThrowResult SaveResult = Roll.SpellOutcome.GetSaveResult(Target, RolledResult);
            int Damage = FightRoll.ApplyDamageDefenses(Target, DicSavedDamage, Roll, Reactions, 0);
            return ApplySave(SpellUser, Target, Roll, SaveResult.Degree, Damage, IsSaveDamageNonlethal(Roll), Reactions);
        }

        /// <summary>
        /// Applies the damage and conditions the degree of its save gives a creature in the area of a spell. Returns the damage dealt.
        /// A creature that can step out of the area as a reaction chooses first: its damage waits for that choice and 0 is returned.
        /// </summary>
        public int ApplyAreaSpellSave(PlayerCharacter SpellUser, PlayerCharacter Target, StrikeRoll Roll, SavingThrowResult RolledResult, Dictionary<string, int> DicSavedDamage,
            SpellDamageArea DamageArea, DamageReactions Reactions)
        {
            SavingThrowResult SaveResult = Roll.SpellOutcome.GetSaveResult(Target, RolledResult);
            int Damage = FightRoll.ApplyDamageDefenses(Target, DicSavedDamage, Roll, Reactions, 0);
            bool Nonlethal = IsSaveDamageNonlethal(Roll);
            OverworldEncounter Encounter = Target.Combat.CombatEncounter;
            if (Damage > 0 && DamageArea != null && Encounter != null && Encounter.Fight == Field)
            {
                AreaSaveImpact Impact = new AreaSaveImpact(SpellUser, Target, Roll, SaveResult, DicSavedDamage, Damage, Nonlethal, Reactions);
                if (Encounter.OfferAreaDamageStep(Impact, DamageArea))
                {
                    return 0;
                }
            }

            return ApplySave(SpellUser, Target, Roll, SaveResult.Degree, Damage, Nonlethal, Reactions);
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

        private int ApplySave(PlayerCharacter SpellUser, PlayerCharacter Target, StrikeRoll Roll, StrikeDegree Degree, int Damage, bool Nonlethal, DamageReactions Reactions)
        {
            Damage = Reactions.RedirectDamage(Field, Target, Damage);
            if (Target != SpellUser)
            {
                ConditionRules.EndOnHostileAction(Target);
                SpellUser.ActiveSpells.NoteHostileAction();
            }

            Field.LastDegree = Degree;
            int HitPointsBefore = Target.CurrentHP;
            Damage = FightRoll.ApplyHurt(Target, Damage, Nonlethal);
            FightRoll.RememberSpellPersistent(Target, Roll, Degree, "CriticalFailure");
            FightRoll.ApplyConditions(Target, Roll, Degree, SpellUser);
            Roll.SpellOutcome.GrantImmunity(SpellUser, Target, Degree);
            Field.LastDamage = Damage;
            CombatLogLine SaveLine = new CombatLogLine().AddCombatant(Target).AddText(" rolled ").AddAction(Roll.Save).AddText(": ").AddDegree(Degree);
            if (Damage > 0)
            {
                SaveLine.AddText(", took ").AddNumber(Damage).AddText(" damage");
            }
            Field.ReportOutcome(SaveLine.AddText("."));
            if (Damage > 0)
            {
                ConditionRules.SickenOnDamagingSource(SpellUser, Target);
            }

            Roll.SpellOutcome.KillIfDropped(Target, Field);
            Roll.SpellOutcome.Nourish(Target);
            Roll.SpellOutcome.GiveSpellUserTemporaryHitPoints(SpellUser, Target, Degree, HitPointsBefore - Target.CurrentHP, Field);
            Roll.SpellOutcome.AfflictCreature(SpellUser, Target, Degree, Field);
            Roll.SpellOutcome.MoveCreature(SpellUser, Target, Roll, Degree);
            Roll.SpellOutcome.HinderMovement(SpellUser, Target, Degree);
            Roll.SpellOutcome.RedirectTargetedAttack(Target, Degree);
            Roll.SpellOutcome.HinderTargetedAttack(SpellUser, Target, Degree);
            Roll.SpellOutcome.MakeCreatureFall(Target, Degree);
            Roll.SpellOutcome.GroundCreature(Target, Degree);
            Roll.SpellOutcome.PlaceZones(Degree, Field);
            Roll.SpellOutcome.StrikeItself(Target, Degree, Field);
            return Damage;
        }

        /// <summary>
        /// Applies the area damage that waited for the step reaction of its target.
        /// </summary>
        internal void CompleteAreaSave(AreaSaveImpact Impact, int ReactionResistance)
        {
            int Damage = Impact.Damage;
            if (ReactionResistance > 0)
            {
                Damage = FightRoll.ApplyDamageDefenses(Impact.Target, Impact.DicSavedDamage, Impact.Roll, Impact.Reactions, ReactionResistance);
            }

            int PriorDamage = Field.LastDamage;
            ApplySave(Impact.SpellUser, Impact.Target, Impact.Roll, Impact.Save.Degree, Damage, Impact.Nonlethal, Impact.Reactions);
            Field.LastDamage += PriorDamage;
        }
    }
}
