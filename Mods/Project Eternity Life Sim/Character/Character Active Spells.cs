using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spells that last during an encounter: those the character cast, and those that affect it with what they give it.
    public sealed class CharacterActiveSpells
    {
        private readonly PlayerCharacter Character;
        // The spells the character cast that still last. Their rounds pass on its turns.
        private readonly List<ActiveSpell> ListCastSpell;
        // The spells whose effects the character gets, cast by itself or by another creature.
        private readonly List<ActiveSpell> ListAffectingSpell;
        // The spell that summoned the character, which ends when it is reduced to 0 Hit Points. Null for a creature that was not summoned.
        public ActiveSpell SummoningSpell;

        public CharacterActiveSpells(PlayerCharacter Character)
        {
            this.Character = Character;
            ListCastSpell = new List<ActiveSpell>();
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
        }

        // Gives a spell the character cast to a creature that comes to be affected by it, such as an ally that enters its emanation.
        public void AddAffectedCreature(ActiveSpell OwnSpell, PlayerCharacter AffectedCreature)
        {
            OwnSpell.ListAffected.Add(AffectedCreature);
            StartAffecting(OwnSpell, AffectedCreature);
        }

        // Takes a spell the character cast from a creature it affects, such as an ally that leaves its emanation. The spell lasts for the others.
        public void RemoveAffectedCreature(ActiveSpell OwnSpell, PlayerCharacter AffectedCreature)
        {
            OwnSpell.ListAffected.Remove(AffectedCreature);
            StopAffecting(OwnSpell, AffectedCreature);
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

        // A counteracted spell the character cast stops affecting the creature. It ends when it affects no creature and leaves no area.
        public void EndForCreature(ActiveSpell OwnSpell, PlayerCharacter AffectedCreature)
        {
            ApplyEndMoment(OwnSpell, AffectedCreature);
            RemoveAffectedCreature(OwnSpell, AffectedCreature);
            if (OwnSpell.ListAffected.Count == 0 && OwnSpell.ListZone.Count == 0)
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

            foreach (PlayerCharacter SummonedCreature in EndedSpell.ListSummoned)
            {
                if (SummonedCreature.Combat.CombatEncounter != null)
                {
                    SummonedCreature.Combat.CombatEncounter.Banish(SummonedCreature);
                }
            }

            EndedSpell.ListSummoned.Clear();
        }

        // The creature loses what the spell gives: the Temporary Hit Points the spell gave it, when it has not gained more since, and the conditions the spell holds.
        private static void StopAffecting(ActiveSpell AffectingSpell, PlayerCharacter AffectedCreature)
        {
            AffectedCreature.ActiveSpells.ListAffectingSpell.Remove(AffectingSpell);
            AffectedCreature.BattleForm.End(AffectingSpell);
            if (AffectingSpell.TemporaryHitPoints > 0 && AffectedCreature.Combat.TempHP <= AffectingSpell.TemporaryHitPoints)
            {
                AffectedCreature.Combat.SetTemporaryHitPoints(0, false);
            }

            if (AffectingSpell.HoldsConditions)
            {
                ReleaseSpellConditions(AffectedCreature, AffectingSpell);
            }

            if (AffectingSpell.EndImmunityKey.Length > 0)
            {
                SpellOutcomeRules.GrantTemporaryImmunity(AffectedCreature, AffectingSpell.EndImmunityKey, AffectingSpell.EndImmunityRounds, AffectingSpell.EndImmunityHours);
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
            }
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

        // The damage an active spell adds to each Strike of the character. Null when no spell adds any.
        public DamagePacket GetStrikeDamage()
        {
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.ListStrikeDamage.Count > 0)
                {
                    return AffectingSpell.ListStrikeDamage[0];
                }
            }

            return null;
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

                if (!IgnoreConcealment && (AffectingSpell.ConcealedWhileMoving && Moving || AffectingSpell.ConcealedOutsideBrightLight && !InBrightLight))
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

        public void AddZonesTo(List<SpellZone> ListZone)
        {
            foreach (ActiveSpell OwnSpell in ListCastSpell)
            {
                ListZone.AddRange(OwnSpell.ListZone);
            }
        }
    }
}
