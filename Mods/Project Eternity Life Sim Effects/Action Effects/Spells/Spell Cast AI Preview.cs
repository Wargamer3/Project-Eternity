using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The estimate the AI makes of a spell, shared by the effects that cast one, such as Cast Spell and Cast Item Spell.
    public static class SpellCastAIPreview
    {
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
            LifeSimSpellCastContext SpellCastContext = SpellToCast.Prepare(SpellToCast.GetCastRank(), ActionCost, AimTarget);
            if (SpellCastContext.Shield.IsRequested)
            {
                Params.AIActionPreview.GivesShield = true;
                Params.AIActionPreview.RaisesShield = SpellCastContext.Shield.RaisedOnCast;
                return true;
            }

            if (SpellCastContext.LastingSpell.SustainRules.MovesOnCast)
            {
                PreviewMovedZoneAI(Params, Encounter, SpellToCast, SpellCastContext);
                return true;
            }

            int AverageHealing = CastableSpell.GetAverageHealing(SpellCastContext);
            int AverageDamage = CastableSpell.GetAverageDamage(SpellCastContext);
            bool GivesConditions = SpellCastContext.ListCondition.Count > 0;
            ActiveSpell PreviewSpell = SpellCastContext.LastingSpell;
            if (PreviewSpell.ListZone.Count > 0)
            {
                // A zone hurts the creatures in it as their turns start. The estimate counts one of those turns.
                AverageDamage += CastableSpell.GetAverageDamage(SpellToCast.PrepareMoment(PreviewSpell, AimTarget, LifeSimRequirement.SpellZoneTurnStartRequirementName));
            }

            // A spell that makes a target that isn't invisible yet invisible, such as invisibility: the hostiles that can strike it this round need the DC 11 flat check
            // of a hidden creature instead of the one they need now.
            if (MakesInvisible(SpellCastContext) && !ConditionRules.IsInvisible(AimTarget) && !Encounter.Fight.Relations.IsHostile(SpellUser, AimTarget))
            {
                Params.AIActionPreview.ExpectedDamageAvoided = GetAIDamageAvoidedUnseen(Encounter, AimTarget);
                Params.AIActionPreview.EndsOnTargetHostileAction = SpellCastContext.LastingSpell.EndsOnHostileAction;
                return true;
            }

            bool IsAimed = !SpellToCast.HasArea(ActionCost);
            if (SpellCastContext.Outcome.MakesMeleeStrike)
            {
                // The Strike comes with the cast: it is worth its own damage, with what the spell adds to it.
                PreviewMeleeStrikeAI(Params, Encounter, SpellUser, AimTarget, PreviewSpell);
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

            if (AverageHealing > 0)
            {
                int ExpectedHealing = Math.Min(AimTarget.MaxHP - AimTarget.CurrentHP, AverageHealing);
                if (IsAimed)
                {
                    ExpectedHealing = FlatCheckAI.ScaleAIEstimate(Encounter.Fight, SpellUser, AimTarget, ExpectedHealing);
                }

                Params.AIActionPreview.ExpectedHealing = ExpectedHealing;
                return true;
            }

            if (AverageDamage <= 0)
            {
                // A spell that only gives what lasts, such as a bonus, helps the creatures it affects: it is worth nothing aimed at a hostile creature.
                // Aimed at another one, no preview value describes it, so an order to cast it on an ally is carried out. No AI behavior picks it on its own yet.
                if (!GivesConditions && PreviewSpell.HasLastingEffects())
                {
                    return Encounter.Fight.Relations.IsHostile(SpellUser, AimTarget);
                }

                return EncounterManeuverAI.PreviewAIManeuver(Params, Maneuver);
            }

            List<PlayerCharacter> ListAffected = SpellToCast.GetAffectedCreatures(Encounter.Fight, ListAITarget, SpellCastContext);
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

        private static void PreviewMeleeStrikeAI(LifeSimCharacterParams Params, OverworldEncounter Encounter, PlayerCharacter SpellUser, PlayerCharacter AimTarget, ActiveSpell PreviewSpell)
        {
            Weapon Attack = SpellOutcomeRules.GetMeleeStrikeAttack(SpellUser);
            int StrikeDamage = WeaponStrikeEstimate.GetAverageHitDamage(SpellUser, Attack, 0)
                + SpellStrikeEstimate.GetAIAddedTurnDamage(Encounter.Fight, PreviewSpell, SpellUser, Attack, AimTarget);
            Params.AIActionPreview.ExpectedHostileTargetCount = 1;
            Params.AIActionPreview.ExpectedDamage = FlatCheckAI.ScaleAIEstimate(Encounter.Fight, SpellUser, AimTarget, StrikeDamage);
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
            Params.AIActionPreview.ExpectedDamage = Section.Barrier.GetDamageTaken(Section.Section, DicAverageByType, SpellCastContext.Outcome.IgnoredHardness, out LeavesNothing);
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
            foreach (RollCondition GivenCondition in SpellCastContext.ListCondition)
            {
                BattleCondition.Ensure(GivenCondition);
                if (BattleCondition.Listed(GivenCondition.Flag, EncounterSight.InvisibleFlag))
                {
                    return true;
                }
            }

            return SpellCastContext.LastingSpell.InvisibleUntilMoveAction;
        }

        // The average damage the creature would not take this round once unseen: two Strikes from each hostile that detects it and reaches it with a Stride,
        // scaled by the flat check it needs now, less the same Strikes scaled by the DC 11 flat check against a hidden creature.
        // A hostile that sees invisible creatures, or a creature a revealing light outlines, avoids nothing.
        private static int GetAIDamageAvoidedUnseen(OverworldEncounter Encounter, PlayerCharacter Creature)
        {
            Skirmish Fight = Encounter.Fight;
            int DamageAvoided = 0;
            if (Creature.Combat.HasFlag(EncounterSight.RevealedFlag))
            {
                return DamageAvoided;
            }

            foreach (PlayerCharacter Hostile in Fight.Bodies)
            {
                Weapon HostileWeapon = OverworldEncounter.GetEncounterStrikeWeapon(Hostile);
                if (Hostile.CurrentHP <= 0 || HostileWeapon == null || !Fight.Relations.IsHostile(Hostile, Creature) || !EncounterAwareness.CanTarget(Fight, Hostile, Creature)
                    || Hostile.ActiveSpells.SeesInvisible())
                {
                    continue;
                }

                if (CombatFrame.Distance(Hostile, Creature) <= Encounter.GetStrikeReachUnits(Hostile, Creature, HostileWeapon) + PracticeMath.StrideUnits(Hostile))
                {
                    int IncomingDamage = 2 * WeaponStrikeEstimate.GetAverageHitDamage(Hostile, HostileWeapon, 0);
                    DamageAvoided += FlatCheckAI.ScaleAIEstimate(Fight, Hostile, Creature, IncomingDamage) - IncomingDamage / 2;
                }
            }

            return DamageAvoided;
        }
    }
}
