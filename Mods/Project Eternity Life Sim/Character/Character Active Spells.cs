using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spells that last during an encounter: those the character cast, and those that affect it with what they give it.
    public sealed class CharacterActiveSpells
    {
        // The roll a spell modifier names to add to the Hit Points its creature regains from healing.
        public const string HealingReceivedRoll = "Healing Received";
        public const string HardnessRoll = "Hardness";

        private readonly PlayerCharacter Character;
        // The spells the character cast that still last. Their rounds pass on its turns.
        private readonly List<ActiveSpell> ListCastSpell;
        // The resistances spells give the character for a turn, each ending at the start or end of a creature's turn. Not saved: they last no longer than an encounter.
        private readonly List<TimedResistance> ListTimedResistance;
        // The spells whose effects the character gets, cast by itself or by another creature.
        private readonly List<ActiveSpell> ListAffectingSpell;
        // The spell that summoned the character, which ends when it is reduced to 0 Hit Points. Null for a creature that was not summoned.
        public ActiveSpell SummoningSpell;

        public CharacterActiveSpells(PlayerCharacter Character)
        {
            this.Character = Character;
            ListCastSpell = new List<ActiveSpell>();
            ListTimedResistance = new List<TimedResistance>();
            ListAffectingSpell = new List<ActiveSpell>();
        }

        // Starts a spell the character cast on the creatures it affects. Casting a spell again on one of them ends the one already active.
        public void Add(ActiveSpell AddedSpell)
        {
            for (int S = ListCastSpell.Count - 1; S >= 0; S--)
            {
                ActiveSpell OwnSpell = ListCastSpell[S];
                if (OwnSpell.CastSpell.RelativePath != AddedSpell.CastSpell.RelativePath)
                {
                    continue;
                }

                foreach (PlayerCharacter AffectedCreature in AddedSpell.ListAffected)
                {
                    if (OwnSpell.ListAffected.Contains(AffectedCreature))
                    {
                        End(OwnSpell);
                        break;
                    }
                }
            }

            ListCastSpell.Add(AddedSpell);
            foreach (PlayerCharacter AffectedCreature in AddedSpell.ListAffected)
            {
                StartAffecting(AddedSpell, AffectedCreature);
            }

            // A spell that grants an action gives its user the capability that casts it while it lasts (PlayerCharacter.GetEncounterCapabilities).
            if (AddedSpell.GrantedCapabilityPath.Length > 0)
            {
                AddedSpell.GrantedCapability = new CharacterCapability(AddedSpell.GrantedCapabilityPath, null);
                Character.EquipCapability(AddedSpell.GrantedCapability);
            }
        }

        // Gives a spell the character cast to a creature that comes to be affected by it, such as an ally that enters its emanation.
        public void AddAffectedCreature(ActiveSpell OwnSpell, PlayerCharacter AffectedCreature)
        {
            OwnSpell.ListAffected.Add(AffectedCreature);
            StartAffecting(OwnSpell, AffectedCreature);
        }

        // A spell the character cast gives what lasts to a creature whose result says so. With a zone that affects the creatures inside, the creature gets it while it
        // stands there.
        public void GiveLastingEffect(ActiveSpell OwnSpell, PlayerCharacter EffectBearer, Skirmish Fight)
        {
            if (!OwnSpell.ListEffectBearer.Contains(EffectBearer))
            {
                OwnSpell.ListEffectBearer.Add(EffectBearer);
            }

            if (OwnSpell.ListAffected.Contains(EffectBearer))
            {
                return;
            }

            bool HasAffectingZone = false;
            foreach (SpellZone OwnZone in OwnSpell.ListZone)
            {
                if (OwnZone.AffectsCreaturesInside)
                {
                    HasAffectingZone = true;
                    if (OwnZone.Contains(Fight, EffectBearer))
                    {
                        AddAffectedCreature(OwnSpell, EffectBearer);
                        return;
                    }
                }
            }

            if (!HasAffectingZone)
            {
                AddAffectedCreature(OwnSpell, EffectBearer);
            }
        }

        // Takes a spell the character cast from a creature it affects, such as an ally that leaves its emanation. The spell lasts for the others.
        public void RemoveAffectedCreature(ActiveSpell OwnSpell, PlayerCharacter AffectedCreature)
        {
            OwnSpell.ListAffected.Remove(AffectedCreature);
            StopAffecting(OwnSpell, AffectedCreature);
        }

        // The creature loses what a spell the character cast gives it for now, as the penalty of churning sand it keeps its balance on, but keeps the conditions the
        // spell put on it. It gets the rest back with AddAffectedCreature.
        public void SpareAffectedCreature(ActiveSpell OwnSpell, PlayerCharacter SparedCreature)
        {
            OwnSpell.ListAffected.Remove(SparedCreature);
            SparedCreature.ActiveSpells.ListAffectingSpell.Remove(OwnSpell);
        }

        // The skills of the spell act on the creature as the spell ends for it, in an encounter.
        private static void ApplyEndMoment(ActiveSpell EndedSpell, PlayerCharacter AffectedCreature)
        {
            OverworldEncounter Encounter = AffectedCreature.Combat.CombatEncounter;
            if (EndedSpell.ActsOnEnd && Encounter != null && AffectedCreature.CurrentHP > 0)
            {
                EndedSpell.SourceCastableSpell.ApplyMoment(Encounter.Fight, EndedSpell, AffectedCreature, LifeSimRequirement.SpellEndRequirementName, true);
            }
        }

        // True when a spell that affects the character is anchored to a condition.
        public bool HasAnchoredSpell()
        {
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.AnchorCondition.Length > 0)
                {
                    return true;
                }
            }

            return false;
        }

        // The spells whose effects the character gets, such as the ones a counteract check can end.
        public List<ActiveSpell> GetAffectingSpells()
        {
            return new List<ActiveSpell>(ListAffectingSpell);
        }

        // A counteracted spell the character cast stops affecting the creature, and the cage it holds the creature in falls. It ends when it affects no creature
        // and leaves no area nor barrier.
        public void EndForCreature(ActiveSpell OwnSpell, PlayerCharacter AffectedCreature)
        {
            ApplyEndMoment(OwnSpell, AffectedCreature);
            RemoveAffectedCreature(OwnSpell, AffectedCreature);
            for (int B = OwnSpell.ListBarrier.Count - 1; B >= 0; B--)
            {
                if (OwnSpell.ListBarrier[B].CagedCreature == AffectedCreature)
                {
                    OwnSpell.ListBarrier.RemoveAt(B);
                }
            }

            if (OwnSpell.ListAffected.Count == 0 && OwnSpell.ListZone.Count == 0 && OwnSpell.ListBarrier.Count == 0)
            {
                End(OwnSpell);
            }
        }

        // The creature gets what the spell gives, and its Temporary Hit Points when they are more than those it has.
        private static void StartAffecting(ActiveSpell AffectingSpell, PlayerCharacter AffectedCreature)
        {
            AffectedCreature.ActiveSpells.ListAffectingSpell.Add(AffectingSpell);
            if (AffectingSpell.Form != null && AffectingSpell.AnchorCondition.Length == 0)
            {
                AffectedCreature.BattleForm.Start(AffectingSpell);
            }
            if (AffectingSpell.TemporaryHitPoints > AffectedCreature.Combat.TempHP)
            {
                AffectedCreature.Combat.SetTemporaryHitPoints(AffectingSpell.TemporaryHitPoints, false);
            }
        }

        // The spell whose shield the character can raise, as a shield of fire, while it isn't destroyed. Null when no spell gives it one.
        public ActiveSpell GetSpellShieldSpell()
        {
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.Shield != null && !AffectingSpell.Shield.IsDestroyed)
                {
                    return AffectingSpell;
                }
            }

            return null;
        }

        // The armor with the highest item bonus the spells affecting the character put on it. Null when none does.
        public SpellArmor GetSpellArmor()
        {
            SpellArmor BestArmor = null;
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.Armor != null && (BestArmor == null || AffectingSpell.Armor.ItemBonus > BestArmor.ItemBonus))
                {
                    BestArmor = AffectingSpell.Armor;
                }
            }

            return BestArmor;
        }

        // Ends the spells the character cast and those that affect it.
        public void Clear()
        {
            for (int S = ListCastSpell.Count - 1; S >= 0; S--)
            {
                End(ListCastSpell[S]);
            }

            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                Character.BattleForm.End(AffectingSpell);
            }

            ListAffectingSpell.Clear();
        }

        // Ends a spell the character cast for every creature it affects.
        private void End(ActiveSpell EndedSpell)
        {
            foreach (PlayerCharacter AffectedCreature in new List<PlayerCharacter>(EndedSpell.ListAffected))
            {
                ApplyEndMoment(EndedSpell, AffectedCreature);
            }

            ListCastSpell.Remove(EndedSpell);
            // Its flight ends with it, even when the spell ends at the end of a turn with rounds left, as one that lasts until then, on whichever creature it lifted.
            EndedSpell.RoundsLeft = 0;
            Character.Combat.AdvanceFlights();
            foreach (PlayerCharacter AffectedCreature in EndedSpell.ListAffected)
            {
                AffectedCreature.Combat.AdvanceFlights();
            }

            foreach (PlayerCharacter AffectedCreature in EndedSpell.ListAffected)
            {
                StopAffecting(EndedSpell, AffectedCreature);
            }

            foreach (PlayerCharacter ConditionBearer in EndedSpell.ListConditionBearer)
            {
                ReleaseSpellConditions(ConditionBearer, EndedSpell);
                GrantEndImmunity(EndedSpell, ConditionBearer);
            }

            foreach (PlayerCharacter SummonedCreature in EndedSpell.ListSummoned)
            {
                if (SummonedCreature.Combat.CombatEncounter != null)
                {
                    SummonedCreature.Combat.CombatEncounter.Banish(SummonedCreature);
                }
            }

            EndedSpell.ListSummoned.Clear();
            ReleaseHeldBack(EndedSpell);
        }

        // What the spell held back until it ended comes now: the consequence of a delayed attack plays, and a weapon kept aside falls at the spell user's feet.
        private void ReleaseHeldBack(ActiveSpell EndedSpell)
        {
            OverworldEncounter Encounter = Character.Combat.CombatEncounter;
            if (EndedSpell.DelayedConsequence != null && Encounter != null && !Encounter.HasEnded)
            {
                EncounterSequence Consequence = EndedSpell.DelayedConsequence;
                EndedSpell.DelayedConsequence = null;
                Encounter.Fight.StartSequence(Consequence, Character);
            }

            if (EndedSpell.StoredWeapon != null)
            {
                CombatFrame.FrameOf(Character).AddDroppedWeapon(EndedSpell.StoredWeapon, Character.Position);
                EndedSpell.StoredWeapon = null;
            }
        }

        public void AddTimedResistance(TimedResistance AddedResistance)
        {
            ListTimedResistance.Add(AddedResistance);
        }

        // The highest resistance the timed resistances give the character against the damage type, which a Strike of an excepted material ignores.
        public int GetTimedResistance(string DamageType, List<string> ListStrikeMaterial)
        {
            int Amount = 0;
            foreach (TimedResistance ActiveResistance in ListTimedResistance)
            {
                Amount = Math.Max(Amount, ActiveResistance.GetResistance(DamageType, ListStrikeMaterial));
            }

            return Amount;
        }

        // At the start or the end of a creature's turn, the timed resistances that last until then end.
        public void EndTimedResistances(PlayerCharacter TurnCreature, bool AtTurnStart)
        {
            for (int R = ListTimedResistance.Count - 1; R >= 0; R--)
            {
                if (ListTimedResistance[R].EndTurnCreature == TurnCreature && ListTimedResistance[R].EndsAtTurnStart == AtTurnStart)
                {
                    ListTimedResistance.RemoveAt(R);
                }
            }
        }

        // The spell of the character that grants the spell at the path, as its breath of smoke. Null when none does.
        public ActiveSpell GetGrantingSpell(string SpellPath)
        {
            foreach (ActiveSpell OwnSpell in ListCastSpell)
            {
                if (OwnSpell.GrantedSpellPath == SpellPath)
                {
                    return OwnSpell;
                }
            }

            return null;
        }

        // The capabilities that cast the spells the character's spells grant while they last, as a breath of smoke after eating fire.
        public List<CharacterCapability> GetGrantedCapabilities()
        {
            List<CharacterCapability> ListGrantedCapability = new List<CharacterCapability>();
            foreach (ActiveSpell OwnSpell in ListCastSpell)
            {
                if (OwnSpell.GrantedCapability != null)
                {
                    ListGrantedCapability.Add(OwnSpell.GrantedCapability);
                }
            }

            return ListGrantedCapability;
        }

        // True when a spell on the character makes it seem dead to its enemies.
        public bool FeignsDeath()
        {
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.FeignsDeath)
                {
                    return true;
                }
            }

            return false;
        }

        // The lasting spells that act when the character deals damage: those on it, as a curse that blinds it to the creature it damages, then those it cast,
        // as a wheel that gains thermal energy when its user deals cold damage.
        public List<ActiveSpell> GetSpellsActingOnDealtDamage()
        {
            List<ActiveSpell> ListMomentSpell = new List<ActiveSpell>();
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.ActsOnDamageDealtByTarget)
                {
                    ListMomentSpell.Add(AffectingSpell);
                }
            }

            foreach (ActiveSpell OwnSpell in ListCastSpell)
            {
                if (OwnSpell.ActsOnDamageDealtByUser)
                {
                    ListMomentSpell.Add(OwnSpell);
                }
            }

            return ListMomentSpell;
        }

        // The spells given, taken before the damage was dealt, act on it while they last: a spell cast as a reaction to that damage doesn't act on it.
        // The damaged creature is the threatened creature of their moments.
        public void PlayDealtDamageMoments(Skirmish Fight, DamageEvent Damage, List<ActiveSpell> ListMomentSpell)
        {
            LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
            Damage.WriteContext(Params.DamageContext);
            foreach (ActiveSpell MomentSpell in ListMomentSpell)
            {
                if (MomentSpell.ActsOnDamageDealtByTarget && ListAffectingSpell.Contains(MomentSpell))
                {
                    PlayNestedMoment(Fight, MomentSpell, Damage.Target, LifeSimRequirement.SpellTargetDealtDamageRequirementName, null);
                }

                if (MomentSpell.ActsOnDamageDealtByUser && ListCastSpell.Contains(MomentSpell))
                {
                    PlayNestedMoment(Fight, MomentSpell, Damage.Target, LifeSimRequirement.SpellUserDealtDamageRequirementName, null);
                }
            }
        }

        // The spells the character cast act on a spell it casts now, once it passed its checks, as a wheel of thermal energy that adds cold damage to a fire spell.
        public void PlayUserCastMoments(Skirmish Fight, LifeSimSpellCastContext CastingSpellContext)
        {
            foreach (ActiveSpell OwnSpell in new List<ActiveSpell>(ListCastSpell))
            {
                if (OwnSpell.ActsOnUserCast)
                {
                    PlayNestedMoment(Fight, OwnSpell, CastingSpellContext.Target, LifeSimRequirement.SpellUserCastsSpellRequirementName, CastingSpellContext);
                }
            }
        }

        // A moment of a lasting spell played while something else resolves, with a spell context of its own: the character is the creature it acts on, and the
        // other creature, as the one damaged, the threatened creature of its requirements.
        private void PlayNestedMoment(Skirmish Fight, ActiveSpell LastingSpell, PlayerCharacter OtherCreature, string MomentRequirementName, LifeSimSpellCastContext CastingSpellContext)
        {
            LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
            LifeSimBattleContext BattleContext = Params.BattleContext;
            PlayerCharacter MomentThreatened = BattleContext.ThreatenedCreature;
            Skirmish MomentFight = BattleContext.Fight;
            BattleContext.ThreatenedCreature = OtherCreature;
            BattleContext.Fight = Fight;
            Params.SpellCasts.BeginNestedCast();
            LastingSpell.SourceCastableSpell.PrepareMoment(LastingSpell, Character, MomentRequirementName, CastingSpellContext);
            Params.SpellCasts.EndNestedCast();
            BattleContext.ThreatenedCreature = MomentThreatened;
            BattleContext.Fight = MomentFight;
        }

        // The spells the character cast that end at the end of the turn in progress, as a dispersal into air.
        public List<ActiveSpell> GetSpellsEndingWithTurnInProgress()
        {
            List<ActiveSpell> ListEndingSpell = new List<ActiveSpell>();
            foreach (ActiveSpell OwnSpell in ListCastSpell)
            {
                if (OwnSpell.EndsWithTurnInProgress)
                {
                    ListEndingSpell.Add(OwnSpell);
                }
            }

            return ListEndingSpell;
        }

        // Ends the spells the character cast that end once it falls unconscious, as fire it ate.
        public void EndSpellsOnUnconscious()
        {
            for (int S = ListCastSpell.Count - 1; S >= 0; S--)
            {
                if (ListCastSpell[S].EndsWhenUserUnconscious)
                {
                    End(ListCastSpell[S]);
                }
            }
        }

        // A new cast of a spell that grants an action ends the earlier one of the same spell, as a second bottled storm lets the first charge dissipate.
        public void EndEarlierCast(ActiveSpell NewSpell)
        {
            for (int S = ListCastSpell.Count - 1; S >= 0; S--)
            {
                if (ListCastSpell[S] != NewSpell && ListCastSpell[S].CastSpell.RelativePath == NewSpell.CastSpell.RelativePath)
                {
                    End(ListCastSpell[S]);
                }
            }
        }

        // The creature loses what the spell gives: the Temporary Hit Points the spell gave it, when it has not gained more since, and the conditions the spell holds.
        private static void StopAffecting(ActiveSpell AffectingSpell, PlayerCharacter AffectedCreature)
        {
            AffectedCreature.ActiveSpells.ListAffectingSpell.Remove(AffectingSpell);
            if (AffectedCreature.Combat.RaisedShieldSpell == AffectingSpell)
            {
                ShieldBlock.Lower(AffectedCreature);
            }

            AffectedCreature.BattleForm.End(AffectingSpell);
            if (AffectingSpell.TemporaryHitPoints > 0 && AffectedCreature.Combat.TempHP <= AffectingSpell.TemporaryHitPoints)
            {
                AffectedCreature.Combat.SetTemporaryHitPoints(0, false);
            }

            if (AffectingSpell.HoldsConditions)
            {
                ReleaseSpellConditions(AffectedCreature, AffectingSpell);
            }

            GrantEndImmunity(AffectingSpell, AffectedCreature);
        }

        // The immunity a creature the spell affected has to it once it ends.
        private static void GrantEndImmunity(ActiveSpell EndedSpell, PlayerCharacter AffectedCreature)
        {
            if (EndedSpell.EndImmunityKey.Length > 0)
            {
                SpellOutcomeRules.GrantTemporaryImmunity(AffectedCreature, EndedSpell.EndImmunityKey, EndedSpell.EndImmunityRounds, EndedSpell.EndImmunityHours);
            }
        }

        // Removes the conditions of the creature that end with the spell, and the floor the spell kept on its other conditions.
        private static void ReleaseSpellConditions(PlayerCharacter AffectedCreature, ActiveSpell EndedSpell)
        {
            bool SpeedChanged = false;
            for (int C = AffectedCreature.Combat.Conditions.Count - 1; C >= 0; C--)
            {
                ActiveCondition HeldCondition = AffectedCreature.Combat.Conditions[C];
                if (HeldCondition.SourceSpell != EndedSpell)
                {
                    continue;
                }

                HeldCondition.SourceSpell = null;
                if (HeldCondition.Clock == "Spell")
                {
                    if (HeldCondition.Speed > 0)
                    {
                        SpeedChanged = true;
                    }

                    AffectedCreature.Combat.Conditions.RemoveAt(C);
                }
                else
                {
                    HeldCondition.Floor = 0;
                }
            }

            if (SpeedChanged)
            {
                AffectedCreature.Combat.RefreshSpeed();
            }
        }

        // The spells the character cast that it can Dismiss, such as a battle form.
        public List<ActiveSpell> GetDismissibleSpells()
        {
            List<ActiveSpell> ListDismissibleSpell = new List<ActiveSpell>();
            foreach (ActiveSpell OwnSpell in ListCastSpell)
            {
                if (OwnSpell.CanBeDismissed)
                {
                    ListDismissibleSpell.Add(OwnSpell);
                }
            }

            return ListDismissibleSpell;
        }

        // True while a spell the character cast lasts.
        public bool IsLasting(ActiveSpell OwnSpell)
        {
            return ListCastSpell.Contains(OwnSpell);
        }

        // Ends a spell the character cast, such as one it Dismisses or one whose summoned creature fell.
        public void EndSpell(ActiveSpell OwnSpell)
        {
            End(OwnSpell);
        }

        // At the end of the character's turn, each sustained spell it cast ends unless it was cast or Sustained during that turn.
        public void EndUnsustainedSpells()
        {
            for (int S = ListCastSpell.Count - 1; S >= 0; S--)
            {
                ActiveSpell OwnSpell = ListCastSpell[S];
                if (OwnSpell.CastSpell.IsSustained && !OwnSpell.SustainedThisTurn)
                {
                    End(OwnSpell);
                }
                else
                {
                    OwnSpell.SustainedThisTurn = false;
                }
            }
        }

        // A round of each spell the character cast passes when it starts its turn. A spell without rounds left ends.
        // Ends the spells the character cast that last until the end of this turn, their last round.
        public void EndSpellsAtTurnEnd()
        {
            for (int S = ListCastSpell.Count - 1; S >= 0; S--)
            {
                ActiveSpell OwnSpell = ListCastSpell[S];
                if (OwnSpell.EndsAtTurnEnd && OwnSpell.RoundsLeft <= 1)
                {
                    End(OwnSpell);
                }
            }
        }

        internal void AdvanceRound()
        {
            for (int S = ListCastSpell.Count - 1; S >= 0; S--)
            {
                ActiveSpell OwnSpell = ListCastSpell[S];
                OwnSpell.RoundsLeft--;
                if (OwnSpell.RoundsLeft <= 0)
                {
                    End(OwnSpell);
                }
                else
                {
                    OwnSpell.AdvanceBarrierRounds();
                }
            }
        }

        // The Hit Points the spells affecting the character add to the healing it receives: the best Status, Circumstance and Untyped bonuses to Healing Received.
        public int GetHealingReceivedBonus()
        {
            return GetBonus("Status", HealingReceivedRoll) + GetBonus("Circumstance", HealingReceivedRoll) + GetBonus("Untyped", HealingReceivedRoll);
        }

        // The best bonus of the kind, such as Status, that the spells affecting the character give to the roll. 0 when none does.
        public int GetBonus(string Kind, string Roll)
        {
            int Best = 0;
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                // A spell whose bonuses are for one attack gives them only to that attack (GetAttackBonus).
                if (AffectingSpell.AttackSource.Length > 0)
                {
                    continue;
                }

                foreach (ActiveSpellModifier SpellModifier in AffectingSpell.ListModifier)
                {
                    if (SpellModifier.Kind == Kind && SpellModifier.Value > Best && BattleCondition.Listed(SpellModifier.Rolls, Roll))
                    {
                        Best = SpellModifier.Value;
                    }
                }
            }

            return Best;
        }

        // The best bonus of the kind the spells affecting the character give to an attack with the source (ReactionTrigger.GetAttackSource): the bonuses for every
        // attack, and those of a spell for the one attack with that source, as an ally's next Strike with the weapon a spell reloaded.
        public int GetAttackBonus(string Kind, string AttackSource)
        {
            int Best = GetBonus(Kind, "Attack");
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.AttackSource != AttackSource)
                {
                    continue;
                }

                foreach (ActiveSpellModifier SpellModifier in AffectingSpell.ListModifier)
                {
                    if (SpellModifier.Kind == Kind && SpellModifier.Value > Best && BattleCondition.Listed(SpellModifier.Rolls, "Attack"))
                    {
                        Best = SpellModifier.Value;
                    }
                }
            }

            return Best;
        }

        // Once the character rolled an attack with the source, the spells whose bonuses were for that attack end for it.
        public void EndSpellsForAttack(string AttackSource)
        {
            foreach (ActiveSpell AffectingSpell in new List<ActiveSpell>(ListAffectingSpell))
            {
                if (AffectingSpell.AttackSource == AttackSource && ListAffectingSpell.Contains(AffectingSpell))
                {
                    AffectingSpell.SpellUser.ActiveSpells.EndForCreature(AffectingSpell, Character);
                }
            }
        }

        // The worst penalty of the kind that the spells affecting the character give to the roll, as a positive amount. 0 when none does.
        public int GetPenalty(string Kind, string Roll)
        {
            int Worst = 0;
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                foreach (ActiveSpellModifier SpellModifier in AffectingSpell.ListModifier)
                {
                    if (SpellModifier.Kind == Kind && -SpellModifier.Value > Worst && BattleCondition.Listed(SpellModifier.Rolls, Roll))
                    {
                        Worst = -SpellModifier.Value;
                    }
                }
            }

            return Worst;
        }

        // The best status bonus and the best circumstance bonus the spells affecting the character give to a check with the skill, counting bonuses to all skill checks.
        public int GetSkillBonus(string SkillName)
        {
            return Math.Max(GetBonus("Status", "Skill"), GetBonus("Status", SkillName)) + Math.Max(GetBonus("Circumstance", "Skill"), GetBonus("Circumstance", SkillName));
        }

        // The best status bonus and the best circumstance bonus the spells affecting the character give to Perception.
        public int GetPerceptionBonus()
        {
            return GetBonus("Status", "Perception") + GetBonus("Circumstance", "Perception");
        }

        // The best status bonus to Speed, from the character's actions or from the spells affecting it.
        public int GetStatusSpeedBonusFeet()
        {
            return Math.Max(Character.Combat.StatusSpeedBonusFeet, GetBonus("Status", "Speed"));
        }

        // The spells the character cast that it can Sustain now.
        public List<ActiveSpell> GetSustainableSpells()
        {
            List<ActiveSpell> ListSustainableSpell = new List<ActiveSpell>();
            foreach (ActiveSpell OwnSpell in ListCastSpell)
            {
                if (OwnSpell.CanSustain())
                {
                    ListSustainableSpell.Add(OwnSpell);
                }
            }

            return ListSustainableSpell;
        }

        public int GetResistance(string DamageType)
        {
            int Amount = 0;
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                foreach (ActiveSpellResistance SpellResistance in AffectingSpell.ListResistance)
                {
                    foreach (string ResistedType in SpellResistance.ListDamageType)
                    {
                        if (string.Equals(ResistedType, DamageType, StringComparison.OrdinalIgnoreCase))
                        {
                            Amount = Math.Max(Amount, SpellResistance.Amount);
                        }
                    }
                }
            }

            return Amount;
        }

        // The status modifier to a save against an effect with the traits: the worst penalty of the traits when one has a penalty, or else their best bonus.
        public int GetSaveStatusModifier(IReadOnlyList<string> ListEffectTrait)
        {
            int Bonus = 0;
            int Penalty = 0;
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                foreach (ActiveSpellSaveModifier SaveModifier in AffectingSpell.ListSaveModifier)
                {
                    foreach (string EffectTrait in ListEffectTrait)
                    {
                        if (string.Equals(EffectTrait, SaveModifier.TraitPath, StringComparison.OrdinalIgnoreCase))
                        {
                            Bonus = Math.Max(Bonus, SaveModifier.Modifier);
                            Penalty = Math.Min(Penalty, SaveModifier.Modifier);
                        }
                    }
                }
            }

            if (Penalty < 0)
            {
                return Penalty;
            }

            return Bonus;
        }

        // The damage the spells affecting the character add to a Strike with the source (ReactionTrigger.GetAttackSource): that of the spells for every Strike,
        // and that of a spell for the one attack with that source. Damage that hurts only some creatures needs a target with their traits; Target is null for a barrier.
        public List<DamagePacket> GetStrikeDamage(string AttackSource, PlayerCharacter Target)
        {
            List<DamagePacket> ListAddedDamage = new List<DamagePacket>();
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.AttackSource.Length > 0 && AffectingSpell.AttackSource != AttackSource)
                {
                    continue;
                }

                foreach (DamagePacket AddedDamage in AffectingSpell.ListStrikeDamage)
                {
                    if (AddedDamage.AgainstTraitPaths.Length == 0 || HasOneTrait(Target, AddedDamage.AgainstTraitPaths))
                    {
                        ListAddedDamage.Add(AddedDamage);
                    }
                }
            }

            return ListAddedDamage;
        }

        private static bool HasOneTrait(PlayerCharacter Target, string TraitPaths)
        {
            if (Target == null)
            {
                return false;
            }

            foreach (string TraitPath in TraitPaths.Split('|'))
            {
                if (Target.HasCreatureTrait(TraitPath))
                {
                    return true;
                }
            }

            return false;
        }

        // True when a spell lets the character use the skill as if trained while it isn't, adding its level to its checks.
        public bool UsesSkillUntrained(string SkillName)
        {
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.ListUntrainedSkill.Contains(SkillName))
                {
                    return true;
                }
            }

            return false;
        }

        public bool ForcesLethalStrikes()
        {
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.ForcesLethalStrikes)
                {
                    return true;
                }
            }

            return false;
        }

        public Vector3 GetGlowColor()
        {
            Vector3 GlowColor = Vector3.Zero;
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                GlowColor += AffectingSpell.GlowColor;
            }

            return GlowColor;
        }

        // The flat check DC the spells of the character give to target it: 5 while one conceals it, 0 otherwise. Its invisibility is ConditionRules.IsInvisible.
        // Hiding counts only the concealment the character can Hide or Sneak with.
        public int GetVisibilityCheck(bool Moving, bool IgnoreConcealment, bool InBrightLight, bool Hiding)
        {
            int Difficulty = 0;
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (Hiding && AffectingSpell.LeavesLocationObvious)
                {
                    continue;
                }

                bool IsConcealed = AffectingSpell.Conceals || AffectingSpell.ConcealedWhileMoving && Moving || AffectingSpell.ConcealedOutsideBrightLight && !InBrightLight;
                if (!IgnoreConcealment && IsConcealed)
                {
                    Difficulty = Math.Max(Difficulty, EncounterSight.ConcealedDifficulty);
                }
            }

            return Difficulty;
        }

        // The flat check DC the spells on the character give to the attacks of the range against it, as a cloak of mist against ranged attacks. 0 for none.
        public int GetAttackFlatCheck(bool IsRanged)
        {
            int Difficulty = 0;
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (IsRanged)
                {
                    Difficulty = Math.Max(Difficulty, AffectingSpell.RangedAttackFlatCheck);
                }
                else
                {
                    Difficulty = Math.Max(Difficulty, AffectingSpell.MeleeAttackFlatCheck);
                }
            }

            return Difficulty;
        }

        // True when a spell keeps the character invisible until it takes a move action on its turn, as embrace nothingness.
        public bool HasInvisibilityUntilMoveAction()
        {
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.InvisibleUntilMoveAction)
                {
                    return true;
                }
            }

            return false;
        }

        // The character used a hostile action: each spell on it that ends once its creature acts hostile, such as invisibility, ends after that action,
        // at the character's next action or at the end of the turn in progress.
        public void NoteHostileAction()
        {
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.EndsOnHostileAction)
                {
                    AffectingSpell.HostileActionUsed = true;
                }
            }
        }

        // Ends the spells on the character whose creature completed a hostile action, for every creature they affect.
        // True when the character cast this turn a spell on itself that ends once it uses a hostile action, as invisibility.
        public bool HasOwnSpellCastThisTurnEndingOnHostileAction()
        {
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.SpellUser == Character && AffectingSpell.SustainedThisTurn && AffectingSpell.EndsOnHostileAction)
                {
                    return true;
                }
            }

            return false;
        }

        public void EndSpellsAfterHostileAction()
        {
            foreach (ActiveSpell AffectingSpell in new List<ActiveSpell>(ListAffectingSpell))
            {
                if (AffectingSpell.HostileActionUsed && ListAffectingSpell.Contains(AffectingSpell))
                {
                    AffectingSpell.SpellUser.ActiveSpells.EndSpell(AffectingSpell);
                }
            }
        }

        // The best vision the spells that affect the character give it.
        public CreatureVision.Visions GetVision()
        {
            CreatureVision.Visions BestVision = CreatureVision.Visions.Normal;
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.Vision > BestVision)
                {
                    BestVision = AffectingSpell.Vision;
                }
            }

            return BestVision;
        }

        // True when a spell that affects the character lets it see invisible creatures, as concealed.
        public bool SeesInvisible()
        {
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.SeesInvisible)
                {
                    return true;
                }
            }

            return false;
        }

        // Adds the places the light of the spells the character cast comes from: each creature a spell with a radius of light affects, or each zone of a spell without one.
        public void AddLightSourcesTo(List<EncounterLightSource> ListSource)
        {
            foreach (ActiveSpell OwnSpell in ListCastSpell)
            {
                if (OwnSpell.Light == null)
                {
                    continue;
                }

                if (OwnSpell.Light.RadiusFeet > 0)
                {
                    foreach (PlayerCharacter LitCreature in OwnSpell.ListAffected)
                    {
                        ListSource.Add(new EncounterLightSource(OwnSpell, LitCreature));
                    }
                }
                else
                {
                    foreach (SpellZone LitZone in OwnSpell.ListZone)
                    {
                        ListSource.Add(new EncounterLightSource(OwnSpell, LitZone));
                    }
                }
            }
        }

        // Adds the zones of the spells the character cast that still last.
        // True when a zone of a spell the character cast conceals the creature standing in it, such as smoke.
        public bool HasConcealingZoneCovering(PlayerCharacter Creature)
        {
            foreach (ActiveSpell OwnSpell in ListCastSpell)
            {
                foreach (SpellZone OwnZone in OwnSpell.ListZone)
                {
                    if (OwnZone.Conceals && OwnZone.Covers(Creature))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // The barriers of the character's spells that stay once the encounter is over, as a wall of stone, become part of the world.
        public void LeavePermanentBarriers()
        {
            foreach (ActiveSpell OwnSpell in ListCastSpell)
            {
                foreach (SpellBarrier OwnBarrier in OwnSpell.ListBarrier)
                {
                    if (OwnBarrier.Form.IsPermanent)
                    {
                        OwnBarrier.LeaveInWorld();
                    }
                }
            }
        }

        // The spells the character cast that still last.
        public List<ActiveSpell> GetCastSpells()
        {
            return new List<ActiveSpell>(ListCastSpell);
        }

        // The barriers the character's spells raised that still stand.
        public void AddBarriersTo(List<SpellBarrier> ListBarrier)
        {
            foreach (ActiveSpell OwnSpell in ListCastSpell)
            {
                ListBarrier.AddRange(OwnSpell.ListBarrier);
            }
        }

        // The zones of the character's spells. Its emanations are suppressed while a condition says so, as while it is dispersed into air.
        public void AddZonesTo(List<SpellZone> ListZone)
        {
            bool SuppressesEmanations = Character.Combat.HasFlag(ConditionRules.SuppressesEmanationsFlag);
            foreach (ActiveSpell OwnSpell in ListCastSpell)
            {
                foreach (SpellZone OwnZone in OwnSpell.ListZone)
                {
                    if (!SuppressesEmanations || !OwnZone.FollowsSpellUser())
                    {
                        ListZone.Add(OwnZone);
                    }
                }
            }
        }
    }
}
