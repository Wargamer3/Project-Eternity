using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The estimate the AI makes of a spell, shared by the effects that cast one, such as Cast Spell and Cast Item Spell.
    public static class SpellCastAIPreview
    {
        // The average damage of a cantrip at level 1, about, which grows by 1 for each level.
        private const int LeastReadiedDamage = 4;
        // The squares a creature walks in a zone before it is out of it, or stops.
        private const int WalkedSquares = 2;
        // How near its user a creature must be to use an action a spell shares.
        private const int SharedActionFeet = 5;

        /// <summary>
        /// Tells the AI, for a spell cast with the actions given, the average damage the spell deals to hostile creatures, or the Hit Points it restores to its target, up to the Hit Points the target is missing.
        /// A spell that would also damage a creature that is not hostile is worth nothing.
        /// A spell that only gives conditions counts its hostile target, as any maneuver does. A spell that only gives what lasts, such as a bonus, is worth nothing on a hostile
        /// creature and unknown on another.
        /// A spell without an area is aimed at its targets: what it does to each counts only as often as the flat check to target it succeeds.
        /// </summary>
        public static bool PreviewSpellCastAI(LifeSimCharacterParams Params, CastableSpell SpellToCast, CastSpellManeuver Maneuver, int ActionCost)
        {
            PlayerCharacter SpellUser = Params.Owner;
            PlayerCharacter AimTarget = SpellAimAI.GetTargetAI(Params, SpellToCast, ActionCost);
            OverworldEncounter Encounter = SpellUser.Combat.CombatEncounter;
            if (!Maneuver.CanUse(SpellUser) || (Maneuver.NeedsTarget && !Encounter.IsManeuverTarget(SpellUser, AimTarget, Maneuver)))
            {
                return true;
            }

            // A creature that can only be the second target of the spell isn't one to aim it at.
            if (Maneuver.NeedsTarget && !SpellToCast.FitsChosenTargets(Encounter.Fight, new List<PlayerCharacter>(), AimTarget, ActionCost))
            {
                return true;
            }

            if (SpellToCast.Placement != null)
            {
                PreviewBarrierAI(Params, Encounter, SpellUser, SpellToCast, ActionCost);
                return true;
            }

            if (SpellToCast.SectionTarget != null)
            {
                PreviewSectionAI(Params, Encounter, SpellUser, SpellToCast, ActionCost);
                return true;
            }

            // The targets first: checking each one prepares the cast again.
            List<PlayerCharacter> ListAITarget = Maneuver.GetAITargets(Encounter.Fight, SpellUser, AimTarget);
            SpellToCast = SpellNamingAI.CreateNamedAI(Encounter.Fight, SpellToCast.CreateDrawnAI(ActionCost), AimTarget, ActionCost);
            LifeSimSpellCastContext SpellCastContext = SpellToCast.Prepare(SpellToCast.GetCastRank(), ActionCost, AimTarget);
            Params.AIActionPreview.DiscountedActions = SpellCastContext.Aftermath.DiscountedActions;
            Params.AIActionPreview.ListDiscountedTraitPath.AddRange(SpellCastContext.Aftermath.ListDiscountedTraitPath);
            if (AimTarget == SpellUser && SpellToCast.CastSpell.IsAction() && ReadiesAbilityAI(SpellUser, SpellCastContext))
            {
                Params.AIActionPreview.ExpectedAddedStrikeDamage = LeastReadiedDamage + SpellUser.Level;
                return true;
            }

            if (SpellCastContext.Shield.IsRequested)
            {
                Params.AIActionPreview.GivesShield = true;
                Params.AIActionPreview.RaisesShield = SpellCastContext.Shield.RaisedOnCast;
                return true;
            }

            List<SpellCastShare> ListCastShare = new List<SpellCastShare>(SpellCastContext.Outcome.TimedOutcome.ListCastShare);
            if (ListCastShare.Count > 0 && AimTarget != SpellUser && Encounter.Fight.Relations.IsAllied(SpellUser, AimTarget))
            {
                foreach (SpellCastShare GivenShare in ListCastShare)
                {
                    PreviewShareAI(Params, Encounter.Fight, GivenShare, SpellUser, AimTarget);
                }

                return true;
            }

            if (SpellCastContext.LastingSpell.SustainRules.MovesOnCast)
            {
                PreviewMovedZoneAI(Params, Encounter, SpellToCast, SpellCastContext);
                return true;
            }

            if (SpellCastContext.Incarnate != null)
            {
                PreviewIncarnateAI(Params, Encounter, SpellToCast, SpellCastContext.Incarnate, AimTarget);
                return true;
            }

            if (SpellMoveAI.PreviewMovesAI(Params, AimTarget, SpellCastContext))
            {
                return true;
            }

            int AverageHealing = CastableSpell.GetAverageHealing(SpellCastContext) + TreatmentAI.GetExpectedHealingAI(SpellCastContext, AimTarget);
            AverageHealing += SpellCastContext.Outcome.GetRestHitPoints(AimTarget);
            int AverageDamage = CastableSpell.GetAverageDamage(SpellCastContext);
            bool GivesConditions = SpellCastContext.ListCondition.Count > 0;
            ActiveSpell PreviewSpell = SpellCastContext.LastingSpell;
            if (PreviewSpell.ListZone.Count > 0)
            {
                // A zone hurts the creatures in it as their turns start. The estimate counts one of those turns.
                Params.SpellCasts.BeginNestedCast();
                AverageDamage += CastableSpell.GetAverageDamage(SpellToCast.PrepareMoment(PreviewSpell, AimTarget, LifeSimRequirement.SpellZoneTurnStartRequirementName));
                Params.SpellCasts.EndNestedCast();
            }

            if (PreviewSpell.ListZone.Count > 0 && SpellToCast.HasSkillsForMoment(LifeSimRequirement.SpellZoneTurnEndRequirementName))
            {
                // Others hurt those whose turn ends there, sometimes only once they failed their save.
                PreviewSpell.RememberSaveDegree(AimTarget, StrikeDegree.Failure);
                Params.SpellCasts.BeginNestedCast();
                AverageDamage += CastableSpell.GetAverageDamage(SpellToCast.PrepareMoment(PreviewSpell, AimTarget, LifeSimRequirement.SpellZoneTurnEndRequirementName));
                Params.SpellCasts.EndNestedCast();
            }

            if (PreviewSpell.ListZone.Count > 0)
            {
                AverageDamage += GetWalkDamageAI(Params, SpellToCast, PreviewSpell, AimTarget);
            }

            if (SpellToCast.HasSkillsForMoment(LifeSimRequirement.SpellCreatureReachedRequirementName))
            {
                Params.SpellCasts.BeginNestedCast();
                AverageDamage += CastableSpell.GetAverageDamage(SpellToCast.PrepareMoment(PreviewSpell, AimTarget, LifeSimRequirement.SpellCreatureReachedRequirementName));
                Params.SpellCasts.EndNestedCast();
            }

            if (Encounter.Fight.Relations.IsHostile(SpellUser, AimTarget))
            {
                AverageDamage += SpellTriggerAI.GetAITriggeredDamage(Encounter.Fight, SpellToCast, PreviewSpell, AimTarget);
                if (AverageDamage <= 0)
                {
                    List<PlayerCharacter> ListWardedCreature = SpellToCast.GetAffectedCreatures(Encounter.Fight, ListAITarget, SpellCastContext);
                    int AnswerDamage = SpellWardAI.GetAIAnswerDamage(Encounter.Fight, SpellToCast, PreviewSpell, ListWardedCreature);
                    if (AnswerDamage > 0)
                    {
                        Params.AIActionPreview.ExpectedHostileTargetCount = 1;
                        Params.AIActionPreview.ExpectedDamage = AnswerDamage;
                        return true;
                    }
                }
            }

            // A spell that makes a target that isn't invisible yet invisible, such as invisibility: the hostiles that can strike it this round need the DC 11 flat check
            // of a hidden creature instead of the one they need now.
            if (MakesInvisible(SpellCastContext) && !ConditionRules.IsInvisible(AimTarget) && !Encounter.Fight.Relations.IsHostile(SpellUser, AimTarget))
            {
                Params.AIActionPreview.ExpectedDamageAvoided = GetAIDamageAvoidedUnseen(Encounter, SpellToCast, AimTarget);
                Params.AIActionPreview.EndsOnTargetHostileAction = SpellCastContext.LastingSpell.EndsOnHostileAction;
                return true;
            }

            bool IsAimed = !SpellToCast.HasArea(ActionCost);
            if (SpellCastContext.ListStrike.Count > 0)
            {
                PreviewStrikesAI(Params, Encounter, SpellToCast, SpellCastContext, AimTarget, AverageDamage);
                return true;
            }

            // A condition the spell also gives an ally, as clumsy to one that grows, doesn't keep it from being weighed by what it adds to its Strikes.
            bool WeighsStrikes = PreviewSpell.HasSkillsForStrikes() && (!GivesConditions || !Encounter.Fight.Relations.IsHostile(SpellUser, AimTarget));
            if (AverageHealing <= 0 && AverageDamage <= 0 && WeighsStrikes)
            {
                PreviewStrikeSpellAI(Params, Encounter.Fight, SpellToCast, PreviewSpell, AimTarget);
                if (Params.AIActionPreview.ExpectedAddedStrikeDamage > 0)
                {
                    return true;
                }
            }

            if (AimTarget == SpellUser)
            {
                SpellSelfHelpAI.PreviewSelfHelpAI(Params, Encounter, SpellToCast, SpellCastContext);
                if (SpellToCast.CastSpell.IsAction())
                {
                    Params.AIActionPreview.ExpectedArmorBonus = GetAIAddedArmor(SpellUser, PreviewSpell);
                }

                if (Params.AIActionPreview.ExpectedDamageAvoided > 0 && AverageHealing <= 0)
                {
                    return true;
                }

                if (GivesFlagAI(SpellCastContext, TakenCover.Flag))
                {
                    Params.AIActionPreview.ExpectedArmorBonus = TakenCover.GetAIAddedBonus(Encounter.Fight, SpellUser);
                    return true;
                }
            }

            if (AverageHealing <= 0 && AimTarget != null && !Encounter.Fight.Relations.IsHostile(SpellUser, AimTarget))
            {
                int GrantedHealing = GetAIGrantedHealing(Params, PreviewSpell, IsAimed, AimTarget);
                if (GrantedHealing > 0)
                {
                    Params.AIActionPreview.ExpectedHealing = Math.Min(AimTarget.MaxHP - AimTarget.CurrentHP, GrantedHealing);
                    return true;
                }
            }

            if (AverageHealing > 0)
            {
                if (IsAimed)
                {
                    int ExpectedHealing = Math.Min(AimTarget.MaxHP - AimTarget.CurrentHP, AverageHealing);
                    Params.AIActionPreview.ExpectedHealing = FlatCheckAI.ScaleAIEstimate(Encounter.Fight, SpellUser, AimTarget, ExpectedHealing);
                }
                else
                {
                    Params.AIActionPreview.ExpectedHealing = GetAIAreaHealing(Encounter.Fight, SpellToCast, ListAITarget, SpellCastContext, AverageHealing);
                }

                return true;
            }

            // A cast that only gives conditions or penalties, as a threat, is worth what it takes from its foes. The check of its user against foes it would be wasted on is worth
            // nothing.
            if (AverageDamage <= 0)
            {
                bool Weakens = SpellWeakeningAI.PreviewWeakeningAI(Params, Encounter.Fight, SpellToCast, ActionCost, AimTarget, ListAITarget);
                if (Weakens || (GivesConditions && SpellCastContext.Outcome.UserCheck != null))
                {
                    return true;
                }
            }

            if (AverageDamage <= 0 && SpellCastContext.ListManeuver.Count > 0)
            {
                Params.AIActionPreview.ExpectedHostileTargetCount = ListAITarget.Count;
                List<PlayerCharacter> ListManeuverTarget = ListAITarget;
                if (CastableSpell.HasArea(SpellCastContext.Area))
                {
                    ListManeuverTarget = SpellToCast.GetReachedCreatures(Encounter.Fight, ListAITarget, SpellCastContext);
                }

                Params.AIActionPreview.ExpectedWeakening = GetAIManeuverWeakening(Encounter.Fight, SpellUser, SpellCastContext.ListManeuver, ListManeuverTarget);
                Params.AIActionPreview.FollowsStrikeOnTarget = SpellToCast.FollowedStrike != null && SpellToCast.FollowedStrike.Target == AimTarget;
                return true;
            }

            if (AverageDamage <= 0)
            {
                // A spell that only gives what lasts, such as a bonus, helps the creatures it affects: it is worth nothing aimed at a hostile creature, unless it marks it.
                // Aimed at another one, no preview value describes it, so an order to cast it on an ally is carried out. No AI behavior picks it on its own yet.
                // One that has creatures do something, as to Escape, is weighed the same way.
                if (!GivesConditions && (PreviewSpell.HasLastingEffects() || SpellCastContext.ListFollowUp.Count > 0))
                {
                    bool IsAimedAtFoe = Encounter.Fight.Relations.IsHostile(SpellUser, AimTarget);
                    if (IsAimedAtFoe && PreviewSpell.HelpsUserAgainstTarget())
                    {
                        PreviewMarkAI(Params, Encounter.Fight, PreviewSpell, SpellUser, AimTarget);
                    }
                    else if (IsAimedAtFoe && SpellCastContext.Outcome.TimedOutcome.ListMark.Count > 0)
                    {
                        PreviewKeptMarksAI(Params, Encounter.Fight, SpellCastContext, SpellUser, AimTarget);
                    }

                    if (IsAimedAtFoe)
                    {
                        PreviewHinderedAttacksAI(Params, PreviewSpell, AimTarget);
                    }

                    // What it has an ally do with its reaction, as to Escape, is worth a little, for an action its user has no better use for. A spell that only its user
                    // is touched by does nothing for the ally.
                    bool ReachesOthers = Maneuver.NeedsTarget || CastableSpell.HasArea(SpellCastContext.Area);
                    if (ReachesOthers && !IsAimedAtFoe && AimTarget != SpellUser && SpellCastContext.ListFollowUp.Count > 0 && AimTarget.Combat.ReactionLeft > 0)
                    {
                        Params.AIActionPreview.ExpectedAddedStrikeDamage = GetAIFollowUpHelp(SpellCastContext, AimTarget);
                    }

                    return IsAimedAtFoe;
                }

                return EncounterManeuverAI.PreviewAIManeuver(Params, Maneuver);
            }

            List<PlayerCharacter> ListAffected;
            if (SpellApproachAI.LandsWithArea(SpellCastContext))
            {
                ListAffected = SpellApproachAI.GetLandingTargetsAI(SpellToCast, Encounter.Fight, ListAITarget, SpellCastContext);
            }
            else
            {
                ListAffected = SpellToCast.GetAffectedCreatures(Encounter.Fight, ListAITarget, SpellCastContext);
            }

            ListAffected = GetHurtCreaturesAI(SpellToCast, SpellCastContext, ListAffected);

            foreach (PlayerCharacter AffectedCreature in ListAffected)
            {
                if (!Encounter.Fight.Relations.IsHostile(SpellUser, AffectedCreature))
                {
                    return true;
                }
            }

            int ExpectedDamage = ListAffected.Count * AverageDamage;
            if (IsAimed)
            {
                ExpectedDamage = 0;
                foreach (PlayerCharacter AffectedCreature in ListAffected)
                {
                    ExpectedDamage += FlatCheckAI.ScaleAIEstimate(Encounter.Fight, SpellUser, AffectedCreature, AverageDamage);
                }
            }

            Params.AIActionPreview.ExpectedHostileTargetCount = ListAffected.Count;
            Params.AIActionPreview.ExpectedDamage = ExpectedDamage;
            return true;
        }

        private static int GetAIFollowUpHelp(LifeSimSpellCastContext SpellCastContext, PlayerCharacter Friend)
        {
            int BestHelp = 0;
            foreach (SpellFollowUp CastFollowUp in SpellCastContext.ListFollowUp)
            {
                BestHelp = Math.Max(BestHelp, CastFollowUp.GetAIHelp(Friend));
            }

            return BestHelp;
        }

        // A being is worth what it does as it arrives where the target stands, and some of what it does as it departs.
        private static void PreviewIncarnateAI(LifeSimCharacterParams Params, OverworldEncounter Encounter, CastableSpell SpellToCast, IncarnateRules Rules, PlayerCharacter AimTarget)
        {
            int ExpectedDamage = IncarnateAI.GetExpectedDamage(Encounter.Fight, SpellToCast, Rules, CombatFrame.FrameOf(AimTarget), AimTarget.Position);
            if (ExpectedDamage > 0)
            {
                Params.AIActionPreview.ExpectedHostileTargetCount = 1;
                Params.AIActionPreview.ExpectedDamage = ExpectedDamage;
            }
        }

        // An action that readies an ability again, as a blow that delivers a spell, is worth about what a cantrip adds to the Strike of the next turn.
        private static bool ReadiesAbilityAI(PlayerCharacter SpellUser, LifeSimSpellCastContext SpellCastContext)
        {
            foreach (string ReadiedAbility in SpellCastContext.Outcome.ListReadiedAbility)
            {
                if (SpellUser.Combat.HasAbilityCooldown(ReadiedAbility))
                {
                    return true;
                }
            }

            return false;
        }

        // What an action such as a parry adds to the circumstance bonus to Armor Class its user already has.
        private static int GetAIAddedArmor(PlayerCharacter SpellUser, ActiveSpell PreviewSpell)
        {
            int CurrentBonus = Math.Max(SpellUser.ActiveSpells.GetBonus("Circumstance", "AC"), SpellUser.Combat.GetStanceArmor());
            int BestBonus = CurrentBonus;
            foreach (ActiveSpellModifier GivenModifier in PreviewSpell.ListModifier)
            {
                if (GivenModifier.Kind == "Circumstance" && GivenModifier.Value > BestBonus && BattleCondition.Listed(GivenModifier.Rolls, "AC"))
                {
                    BestBonus = GivenModifier.Value;
                }
            }

            return BestBonus - CurrentBonus;
        }

        // What the first use of the action the spell gives heals the creature, as a draw from a well of light. Nothing while a cast of the spell still gives that action, nor for a
        // creature that is too far from its user, unless the spell is placed where the creature stands.
        private static int GetAIGrantedHealing(LifeSimCharacterParams Params, ActiveSpell PreviewSpell, bool IsAimed, PlayerCharacter AimTarget)
        {
            PlayerCharacter SpellUser = PreviewSpell.SpellUser;
            if (IsAimed && !OverworldEncounter.IsWithinRange(SpellUser, AimTarget, SharedActionFeet))
            {
                return 0;
            }

            int BestHealing = 0;
            foreach (GrantedSpellAction GivenAction in PreviewSpell.ListGrantedAction)
            {
                if (SpellUser.ActiveSpells.GetGrantingSpell(GivenAction.SpellPath) != null)
                {
                    continue;
                }

                CastableSpell GrantedSpell = new CastableSpell(SpellUser, new Spell(GivenAction.SpellPath), PreviewSpell);
                Params.SpellCasts.BeginNestedCast();
                BestHealing = Math.Max(BestHealing, CastableSpell.GetAverageHealing(GrantedSpell.Prepare(PreviewSpell.CastRank, GrantedSpell.CastSpell.MinActions, AimTarget)));
                Params.SpellCasts.EndNestedCast();
            }

            return BestHealing;
        }

        // What a zone deals a creature that walks in it: a zone that hurts for each square is left after some, and one that only hurts those who come in catches half of its foes.
        private static int GetWalkDamageAI(LifeSimCharacterParams Params, CastableSpell SpellToCast, ActiveSpell PreviewSpell, PlayerCharacter AimTarget)
        {
            int WalkDamage = 0;
            if (SpellToCast.HasSkillsForMoment(LifeSimRequirement.SpellZoneSquareEnterRequirementName))
            {
                Params.SpellCasts.BeginNestedCast();
                WalkDamage = WalkedSquares
                    * CastableSpell.GetAverageDamage(SpellToCast.PrepareMoment(PreviewSpell, AimTarget, LifeSimRequirement.SpellZoneSquareEnterRequirementName));
                Params.SpellCasts.EndNestedCast();
            }

            bool HurtsAtTurns = SpellToCast.HasSkillsForMoment(LifeSimRequirement.SpellZoneTurnStartRequirementName)
                || SpellToCast.HasSkillsForMoment(LifeSimRequirement.SpellZoneTurnEndRequirementName);
            if (!HurtsAtTurns && SpellToCast.HasSkillsForMoment(LifeSimRequirement.SpellZoneEnterRequirementName))
            {
                Params.SpellCasts.BeginNestedCast();
                WalkDamage += CastableSpell.GetAverageDamage(SpellToCast.PrepareMoment(PreviewSpell, AimTarget, LifeSimRequirement.SpellZoneEnterRequirementName)) / 2;
                Params.SpellCasts.EndNestedCast();
            }

            return WalkDamage;
        }

        // The creatures the spell reaches, without those that ignore it for one of its traits.
        private static List<PlayerCharacter> GetHurtCreaturesAI(CastableSpell SpellToCast, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            List<PlayerCharacter> ListHurtCreature = new List<PlayerCharacter>();
            foreach (PlayerCharacter ReachedCreature in ListReachedCreature)
            {
                if (!SpellToCast.IsIgnoredBy(ReachedCreature, SpellCastContext))
                {
                    ListHurtCreature.Add(ReachedCreature);
                }
            }

            return ListHurtCreature;
        }

        // The Hit Points a healing area gives back to the creatures of its user's side, less those it gives back to its foes.
        private static int GetAIAreaHealing(Skirmish Fight, CastableSpell SpellToCast, List<PlayerCharacter> ListAITarget, LifeSimSpellCastContext SpellCastContext, int AverageHealing)
        {
            int ExpectedHealing = 0;
            foreach (PlayerCharacter HealedCreature in SpellToCast.GetAffectedCreatures(Fight, ListAITarget, SpellCastContext))
            {
                int GivenHealing = Math.Min(HealedCreature.MaxHP - HealedCreature.CurrentHP, AverageHealing);
                if (SpellCastContext.HealingHarm.Harms(HealedCreature, SpellToCast.CastSpell.RelativePath))
                {
                    continue;
                }

                if (Fight.Relations.IsHostile(SpellToCast.SpellUser, HealedCreature))
                {
                    ExpectedHealing -= GivenHealing;
                }
                else
                {
                    ExpectedHealing += GivenHealing;
                }
            }

            return Math.Max(0, ExpectedHealing);
        }

        // What a spell that strengthens Strikes adds to those of the creature it helps: the holder of the weapon it is cast on, its user when it has no target, or the
        // creature it is cast at when that one isn't an enemy. The foe of a spell that makes it fear the weapon is taken as failing its save.
        private static void PreviewStrikeSpellAI(LifeSimCharacterParams Params, Skirmish Fight, CastableSpell SpellToCast, ActiveSpell PreviewSpell, PlayerCharacter AimTarget)
        {
            // A spell without a target is weighed once, as cast at its user.
            if (SpellToCast.CastSpell.TargetType == Spell.TargetTypes.None && AimTarget != Params.Owner)
            {
                return;
            }

            PlayerCharacter Striker = AimTarget;
            if (PreviewSpell.EnchantedWeapon != null)
            {
                Striker = PreviewSpell.EnchantedWeapon.Holder;
            }

            PlayerCharacter StruckCreature = AimTarget;
            if (Fight.Relations.IsHostile(Params.Owner, AimTarget))
            {
                PreviewSpell.RememberSaveDegree(AimTarget, StrikeDegree.Failure);
            }
            else
            {
                StruckCreature = GetNearestAIFoe(Fight, Striker);
            }

            if (StruckCreature == null || Fight.Relations.IsHostile(Params.Owner, Striker))
            {
                return;
            }

            Weapon StrikeWeapon = SpellStrikeEstimate.GetAIStrongestAttack(Fight, Striker, OverworldEncounter.GetEncounterStrikeWeapon(Striker), StruckCreature);
            int Turns = Math.Min(2, PreviewSpell.RoundsLeft);
            int AddedDamage = SpellStrikeEstimate.GetAIGivenAttackDamage(Fight, PreviewSpell, Striker, StrikeWeapon, StruckCreature);
            if (StrikeWeapon != null)
            {
                AddedDamage = Math.Max(AddedDamage, SpellStrikeEstimate.GetAIAddedTurnDamage(Fight, PreviewSpell, Striker, StrikeWeapon, StruckCreature));
            }

            Params.AIActionPreview.ExpectedAddedStrikeDamage = Turns * AddedDamage;
        }

        // What a mark on a foe, as the prey of a hunter, adds to the Strikes of its user against it. One that only helps other rolls is worth a little, for an action its user
        // has no better use for. The one that marks the foe already adds nothing.
        private static void PreviewMarkAI(LifeSimCharacterParams Params, Skirmish Fight, ActiveSpell PreviewSpell, PlayerCharacter SpellUser, PlayerCharacter MarkedFoe)
        {
            if (SpellUser.ActiveSpells.HasCastAt(PreviewSpell.CastSpell.RelativePath, MarkedFoe))
            {
                return;
            }

            int AddedDamage = 0;
            Weapon StrikeWeapon = SpellStrikeEstimate.GetAIStrongestAttack(Fight, SpellUser, OverworldEncounter.GetEncounterStrikeWeapon(SpellUser), MarkedFoe);
            if (StrikeWeapon != null)
            {
                AddedDamage = Math.Min(2, PreviewSpell.RoundsLeft) * SpellStrikeEstimate.GetAIMarkTurnDamage(Fight, PreviewSpell, SpellUser, StrikeWeapon, MarkedFoe);
            }

            Params.AIActionPreview.ExpectedAddedStrikeDamage = Math.Max(1, FlatCheckAI.ScaleAIEstimate(Fight, SpellUser, MarkedFoe, AddedDamage));
        }

        // A cast that only keeps marks on its foe, for the traits and feats of its user to read, is worth what they add to its Strikes, and nothing when they add nothing.
        private static void PreviewKeptMarksAI(LifeSimCharacterParams Params, Skirmish Fight, LifeSimSpellCastContext SpellCastContext, PlayerCharacter SpellUser, PlayerCharacter MarkedFoe)
        {
            ActiveSpell PreviewSpell = SpellCastContext.LastingSpell;
            foreach (SpellCreatureMark GivenMark in SpellCastContext.Outcome.TimedOutcome.ListMark)
            {
                if (!GivenMark.Removes && GivenMark.IsGivenAt(StrikeDegree.Success))
                {
                    PreviewSpell.ListAIExpectedMark.Add(GivenMark.MarkName);
                }
            }

            Weapon StrikeWeapon = SpellStrikeEstimate.GetAIStrongestAttack(Fight, SpellUser, OverworldEncounter.GetEncounterStrikeWeapon(SpellUser), MarkedFoe);
            if (StrikeWeapon == null || SpellUser.ActiveSpells.HasCastAt(PreviewSpell.CastSpell.RelativePath, MarkedFoe))
            {
                return;
            }

            int AddedDamage = Math.Min(2, PreviewSpell.RoundsLeft) * SpellStrikeEstimate.GetAIMarkTurnDamage(Fight, PreviewSpell, SpellUser, StrikeWeapon, MarkedFoe);
            Params.AIActionPreview.ExpectedAddedStrikeDamage = Math.Max(0, FlatCheckAI.ScaleAIEstimate(Fight, SpellUser, MarkedFoe, AddedDamage));
        }

        // What the casts its user shares with an ally, as its prey, add to the Strikes of a turn of the ally against the foe they are worth the most against.
        private static void PreviewShareAI(LifeSimCharacterParams Params, Skirmish Fight, SpellCastShare GivenShare, PlayerCharacter SpellUser, PlayerCharacter SharingAlly)
        {
            CastShare PreviewShare = new CastShare(SpellUser, GivenShare.SpellPath, GivenShare.TraitPaths, null, GivenShare.StartClock(SharingAlly, SpellUser, Fight));
            int BestDamage = 0;
            foreach (PlayerCharacter Combatant in new List<PlayerCharacter>(Fight.Bodies))
            {
                if (Combatant.CurrentHP <= 0 || !Fight.Relations.IsHostile(SpellUser, Combatant) || !SpellUser.ActiveSpells.HasCastAt(GivenShare.SpellPath, Combatant))
                {
                    continue;
                }

                Weapon StrikeWeapon = SpellStrikeEstimate.GetAIStrongestAttack(Fight, SharingAlly, OverworldEncounter.GetEncounterStrikeWeapon(SharingAlly), Combatant);
                if (StrikeWeapon != null)
                {
                    int AddedDamage = SpellStrikeEstimate.GetAISharedTurnDamage(Fight, PreviewShare, SharingAlly, StrikeWeapon, Combatant);
                    BestDamage = Math.Max(BestDamage, FlatCheckAI.ScaleAIEstimate(Fight, SharingAlly, Combatant, AddedDamage));
                }
            }

            Params.AIActionPreview.ExpectedAddedStrikeDamage = Math.Max(Params.AIActionPreview.ExpectedAddedStrikeDamage, BestDamage);
        }

        private static PlayerCharacter GetNearestAIFoe(Skirmish Fight, PlayerCharacter Striker)
        {
            PlayerCharacter NearestFoe = null;
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant.CurrentHP > 0 && Fight.Relations.IsHostile(Striker, Combatant)
                    && (NearestFoe == null || CombatFrame.Distance(Striker, Combatant) < CombatFrame.Distance(Striker, NearestFoe)))
                {
                    NearestFoe = Combatant;
                }
            }

            return NearestFoe;
        }

        // The Strikes come with the cast: each is worth its own damage, with what the spell adds to it and to the later ones, and what the spell deals besides, to the
        // creature struck or to those in its area, comes on top. A spell that would hurt a creature that isn't hostile in its area is worth nothing.
        private static void PreviewStrikesAI(LifeSimCharacterParams Params, OverworldEncounter Encounter, CastableSpell SpellToCast, LifeSimSpellCastContext SpellCastContext,
            PlayerCharacter AimTarget, int AverageDamage)
        {
            Skirmish Fight = Encounter.Fight;
            PlayerCharacter SpellUser = SpellToCast.SpellUser;
            bool HasArea = CastableSpell.HasArea(SpellCastContext.Area);
            int ExpectedDamage = 0;
            List<PlayerCharacter> ListStruckCreature = new List<PlayerCharacter>();
            foreach (SpellStrikeRules MadeStrikeRules in SpellCastContext.ListStrike)
            {
                List<PlayerCharacter> ListStrikeTarget = SpellStrikeTargets.GetTargets(SpellToCast, SpellCastContext, MadeStrikeRules, AimTarget, ListStruckCreature);
                if (ListStrikeTarget.Count == 0)
                {
                    // Its user can move to one first.
                    PlayerCharacter ApproachedFoe = SpellApproachAI.GetApproachedFoeAI(SpellUser, AimTarget, SpellCastContext);
                    if (ApproachedFoe == null || ListStruckCreature.Contains(ApproachedFoe))
                    {
                        continue;
                    }

                    ListStrikeTarget.Add(ApproachedFoe);
                }

                SpellStrikeTargets.PutWeakestFirst(ListStrikeTarget);
                int StruckCount = 1;
                if (MadeStrikeRules.StrikesEveryTarget())
                {
                    StruckCount = ListStrikeTarget.Count;
                }

                for (int T = 0; T < StruckCount; T++)
                {
                    PlayerCharacter StruckCreature = ListStrikeTarget[T];
                    if (!Fight.Relations.IsHostile(SpellUser, StruckCreature))
                    {
                        // A Strike made against every creature in an area would hit an ally.
                        return;
                    }

                    int StrikeDamage = GetAIStrikeDamage(Fight, SpellUser, SpellCastContext, MadeStrikeRules, StruckCreature);
                    if (MadeStrikeRules.NeedsPreviousHit)
                    {
                        // It is made about half of the time.
                        StrikeDamage /= 2;
                    }

                    if (!HasArea)
                    {
                        StrikeDamage += AverageDamage;
                    }

                    ExpectedDamage += FlatCheckAI.ScaleAIEstimate(Fight, SpellUser, StruckCreature, StrikeDamage);
                    ListStruckCreature.Add(StruckCreature);
                }
            }

            if (ListStruckCreature.Count == 0)
            {
                return;
            }

            if (HasArea)
            {
                List<PlayerCharacter> ListAimTarget = new List<PlayerCharacter>();
                ListAimTarget.Add(AimTarget);
                foreach (PlayerCharacter AffectedCreature in SpellToCast.GetAffectedCreatures(Fight, ListAimTarget, SpellCastContext))
                {
                    if (!Fight.Relations.IsHostile(SpellUser, AffectedCreature))
                    {
                        return;
                    }

                    ExpectedDamage += AverageDamage;
                }
            }

            Params.AIActionPreview.ExpectedHostileTargetCount = ListStruckCreature.Count;
            Params.AIActionPreview.ExpectedDamage = ExpectedDamage;
        }

        // What one of those Strikes deals when it hits, with what the spell adds to it.
        private static int GetAIStrikeDamage(Skirmish Fight, PlayerCharacter SpellUser, LifeSimSpellCastContext SpellCastContext, SpellStrikeRules MadeStrikeRules, PlayerCharacter StruckCreature)
        {
            Weapon Attack = MadeStrikeRules.GetAttack(SpellUser, SpellCastContext.LastingSpell);
            return WeaponStrikeEstimate.GetAverageHitDamage(SpellUser, Attack, 0)
                + SpellStrikeEstimate.GetAIMadeStrikeAddedDamage(Fight, new SpellStrike(SpellCastContext, MadeStrikeRules, null), SpellUser, Attack, StruckCreature)
                + SpellStrikeEstimate.GetAIAddedTurnDamage(Fight, SpellCastContext.LastingSpell, SpellUser, Attack, StruckCreature);
        }

        // A spell whose zone moves as it is cast acts on the hostiles the best move reaches, and is worth nothing when it reaches as many creatures the AI spares.
        private static void PreviewMovedZoneAI(LifeSimCharacterParams Params, OverworldEncounter Encounter, CastableSpell SpellToCast, LifeSimSpellCastContext SpellCastContext)
        {
            ActiveSpell PreviewSpell = SpellCastContext.LastingSpell;
            PreviewSpell.RangeFeet = SpellCastContext.RangeFeet;
            if (PreviewSpell.ListZone.Count == 0)
            {
                return;
            }

            int HostileCount = Math.Max(0, MovingZoneRules.GetAIMoveValue(Encounter.Fight, PreviewSpell));
            int AverageDamage = CastableSpell.GetAverageDamage(SpellToCast.PrepareMoment(PreviewSpell, null, LifeSimRequirement.SpellZoneMovedRequirementName));
            Params.AIActionPreview.ExpectedHostileTargetCount = HostileCount;
            Params.AIActionPreview.ExpectedDamage = HostileCount * AverageDamage;
        }

        // A spell cast at a section of a barrier deals it its average damage through the section's immunities, weakness and Hardness, when the section is in its reach.
        private static void PreviewSectionAI(LifeSimCharacterParams Params, OverworldEncounter Encounter, PlayerCharacter SpellUser, CastableSpell SpellToCast, int ActionCost)
        {
            LifeSimSpellCastContext SpellCastContext = SpellToCast.Prepare(SpellToCast.GetCastRank(), ActionCost, null);
            BarrierSectionTarget Section = SpellToCast.SectionTarget;
            if (BarrierSpellCast.GetReachError(Encounter.Fight, SpellUser, Section, SpellCastContext.RangeFeet).Length > 0)
            {
                return;
            }

            Dictionary<string, int> DicAverageByType = new Dictionary<string, int>();
            foreach (DamagePacket ActivePacket in SpellCastContext.ListDamage)
            {
                int KnownDamage;
                DicAverageByType.TryGetValue(ActivePacket.Type, out KnownDamage);
                DicAverageByType[ActivePacket.Type] = KnownDamage + ActivePacket.Count * (ActivePacket.Faces + 1) / 2 + ActivePacket.Flat;
            }

            bool LeavesNothing;
            Params.AIActionPreview.ExpectedDamage = Section.Barrier.GetDamageTaken(Section.Section, DicAverageByType, SpellCastContext.Outcome.IgnoredHardness, 0, out LeavesNothing);
        }

        // A barrier keeps the damage of the hostiles it stops from the spell user this round. One whose zone hurts the creatures standing on it, as a wall of fire,
        // deals its damage to each of them, and is worth nothing when one isn't hostile.
        private static void PreviewBarrierAI(LifeSimCharacterParams Params, OverworldEncounter Encounter, PlayerCharacter SpellUser, CastableSpell SpellToCast, int ActionCost)
        {
            LifeSimSpellCastContext BarrierContext = SpellToCast.Prepare(SpellToCast.GetCastRank(), ActionCost, null);
            SpellBarrierForm Form = BarrierContext.Barrier.Copy();
            ActiveSpell PreparedSpell = BarrierContext.LastingSpell;
            Params.AIActionPreview.ExpectedDamageAvoided = BarrierPlacementAI.GetAIDamageAvoided(Encounter, SpellUser, Form, SpellToCast.Placement);
            if (!BarrierPlacementAI.HasStandingZone(PreparedSpell))
            {
                return;
            }

            BarrierPlacementAI.PlaceOnPreparedSpellAI(PreparedSpell, Form, SpellToCast.Placement);
            int ExpectedDamage = 0;
            int HostileCount = 0;
            foreach (PlayerCharacter CreatureOnBarrier in BarrierPlacementAI.GetCreaturesOnBarrierAI(Encounter.Fight, Form, SpellToCast.Placement))
            {
                if (!Encounter.Fight.Relations.IsHostile(SpellUser, CreatureOnBarrier))
                {
                    return;
                }

                ExpectedDamage += BarrierPlacementAI.GetAIZoneDamage(SpellToCast, PreparedSpell, CreatureOnBarrier);
                HostileCount++;
            }

            Params.AIActionPreview.ExpectedHostileTargetCount = HostileCount;
            Params.AIActionPreview.ExpectedDamage = ExpectedDamage;
        }

        // True when the cast gives its targets the invisible condition, or keeps them invisible until they move, as embrace nothingness.
        // A condition given by name, such as invisible, takes the rules of its content first, as it does when the cast gives it.
        private static bool MakesInvisible(LifeSimSpellCastContext SpellCastContext)
        {
            return GivesFlagAI(SpellCastContext, EncounterSight.InvisibleFlag) || SpellCastContext.LastingSpell.InvisibleUntilMoveAction;
        }

        private static bool GivesFlagAI(LifeSimSpellCastContext SpellCastContext, string Flag)
        {
            foreach (RollCondition GivenCondition in SpellCastContext.ListCondition)
            {
                BattleCondition.Ensure(GivenCondition);
                if (BattleCondition.Listed(GivenCondition.Flag, Flag))
                {
                    return true;
                }
            }

            return false;
        }

        // What the maneuvers of the cast would take from the foes they reach, less what they would take from the others.
        private static int GetAIManeuverWeakening(Skirmish Fight, PlayerCharacter SpellUser, List<EncounterManeuver> ListManeuver, List<PlayerCharacter> ListTarget)
        {
            int Weakening = 0;
            foreach (EncounterManeuver MadeManeuver in ListManeuver)
            {
                foreach (PlayerCharacter ReachedCreature in ListTarget)
                {
                    int CreatureWeakening = MadeManeuver.GetAIWeakening(Fight, SpellUser, ReachedCreature);
                    if (Fight.Relations.IsHostile(SpellUser, ReachedCreature))
                    {
                        Weakening += CreatureWeakening;
                    }
                    else
                    {
                        Weakening -= CreatureWeakening;
                    }
                }
            }

            return Math.Max(0, Weakening);
        }

        // What a penalty the foe would have to attack the creature it attacked last is worth, as the ally of the one that challenges it. Nothing once such a cast affects it.
        private static void PreviewHinderedAttacksAI(LifeSimCharacterParams Params, ActiveSpell PreviewSpell, PlayerCharacter Foe)
        {
            PlayerCharacter AttackedCreature = Foe.Combat.RoundStrikes.LastAttackedCreature;
            if (AttackedCreature == null || Foe.ActiveSpells.IsAffectedBy(PreviewSpell.CastSpell.RelativePath))
            {
                return;
            }

            foreach (ActiveSpellPenaltyAgainst GivenPenalty in PreviewSpell.ListPenaltyAgainst)
            {
                if (GivenPenalty.Hinders(PreviewSpell, Foe, AttackedCreature, RollNames.Attack))
                {
                    WeakenedCreatureAI WeakenedFoe = new WeakenedCreatureAI(Params.Owner.Combat.CombatEncounter.Fight, Params.Owner, Foe);
                    WeakenedFoe.AddModifier(new ActiveSpellModifier("Status", -Math.Abs(GivenPenalty.Value), RollNames.Attack), PreviewSpell.RoundsLeft);
                    WeakenedFoe.AddDegree(AIDegreeOdds.NaturalCount);
                    Params.AIActionPreview.ExpectedHostileTargetCount = 1;
                    Params.AIActionPreview.ExpectedWeakening = WeakenedFoe.GetWorth();
                    return;
                }
            }
        }

        // The average damage the creature would not take this round once unseen: two Strikes from each hostile that detects it and reaches it with a Stride,
        // scaled by the flat check it needs now, less the same Strikes scaled by the DC 11 flat check against a hidden creature.
        // A hostile that sees invisible creatures or that the spell names, as the only one it doesn't hide its user from, or a creature a revealing light outlines, avoids nothing.
        private static int GetAIDamageAvoidedUnseen(OverworldEncounter Encounter, CastableSpell SpellToCast, PlayerCharacter Creature)
        {
            Skirmish Fight = Encounter.Fight;
            int DamageAvoided = 0;
            if (Creature.Combat.HasFlag(EncounterSight.RevealedFlag))
            {
                return DamageAvoided;
            }

            foreach (PlayerCharacter Hostile in Fight.Bodies)
            {
                int IncomingDamage = SpellSelfHelpAI.GetAIIncomingDamage(Encounter, Hostile, Creature);
                if (IncomingDamage > 0 && !Hostile.ActiveSpells.SeesInvisible() && !SpellToCast.Naming.ListCreature.Contains(Hostile))
                {
                    DamageAvoided += FlatCheckAI.ScaleAIEstimate(Fight, Hostile, Creature, IncomingDamage) - IncomingDamage / 2;
                }
            }

            return DamageAvoided;
        }
    }
}
