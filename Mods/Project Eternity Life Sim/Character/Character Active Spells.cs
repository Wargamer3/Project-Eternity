using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spells that last: those the character cast, and those that affect it with what they give it.
    public sealed class CharacterActiveSpells
    {
        // The roll a spell modifier names to add to the Hit Points its creature regains from healing.
        public const string HealingReceivedRoll = "Healing Received";
        // The roll an untyped penalty names to lower every resistance of its creature.
        public const string ResistancesRoll = "Resistances";
        // The AC against ranged attacks that deal physical damage, as a cloak of wind that turns arrows aside.
        public const string PhysicalRangedArmorRoll = "Physical Ranged AC";
        public const string HardnessRoll = "Hardness";

        private readonly PlayerCharacter Character;
        // The spells the character cast that still last. Their rounds pass on its turns, and with the time of the world outside a fight.
        private readonly List<ActiveSpell> ListCastSpell;
        // The spells of its save that wait for a creature they were on to be in the world.
        private readonly List<SavedSpell> ListWaitingSpell;
        // The resistances spells give the character for a turn, each ending at the start or end of a creature's turn. Not saved: they last a round.
        private readonly List<TimedResistance> ListTimedResistance;
        // The bonuses, penalties and temporary Hit Points spells give the character for a time.
        private readonly List<TimedModifier> ListTimedModifier;
        private readonly List<TimedHitPoints> ListTimedHitPoints;
        // The spells whose effects the character gets, cast by itself or by another creature.
        private readonly List<ActiveSpell> ListAffectingSpell;
        // The spell that summoned the character, which ends when it is reduced to 0 Hit Points. Null for a creature that was not summoned.
        public ActiveSpell SummoningSpell;

        public CharacterActiveSpells(PlayerCharacter Character)
        {
            this.Character = Character;
            ListCastSpell = new List<ActiveSpell>();
            ListWaitingSpell = new List<SavedSpell>();
            ListTimedResistance = new List<TimedResistance>();
            ListTimedModifier = new List<TimedModifier>();
            ListTimedHitPoints = new List<TimedHitPoints>();
            ListAffectingSpell = new List<ActiveSpell>();
        }

        // Starts a spell the character cast on the creatures it affects. Casting a spell again on one of them ends the one already active, except on another weapon.
        public void Add(ActiveSpell AddedSpell)
        {
            for (int S = ListCastSpell.Count - 1; S >= 0; S--)
            {
                ActiveSpell OwnSpell = ListCastSpell[S];
                if (OwnSpell.CastSpell.RelativePath != AddedSpell.CastSpell.RelativePath || OwnSpell.IsOnAnotherWeapon(AddedSpell))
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
            RefreshAffectedCreature(OwnSpell, SparedCreature);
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
            RefreshAffectedCreature(AffectingSpell, AffectedCreature);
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

        // Ends the spells the character cast, as those of a summoned creature that leaves.
        public void EndCastSpells()
        {
            ListWaitingSpell.Clear();
            for (int S = ListCastSpell.Count - 1; S >= 0; S--)
            {
                End(ListCastSpell[S]);
            }
        }

        // The fight is over for the character: the spells that don't outlast a fight end, and so do all those on a dead creature. The others go on for the time they have
        // left, and what spells gave until a turn of the fight counts the rounds of the character.
        public void EndFight()
        {
            for (int S = ListCastSpell.Count - 1; S >= 0; S--)
            {
                if (ListCastSpell[S].OutlastsFight())
                {
                    ListCastSpell[S].CountMarksOnUserTurns();
                }
                else
                {
                    End(ListCastSpell[S]);
                }
            }

            foreach (ActiveSpell AffectingSpell in new List<ActiveSpell>(ListAffectingSpell))
            {
                if (Character.Combat.Dead || !AffectingSpell.OutlastsFight())
                {
                    AffectingSpell.SpellUser.ActiveSpells.EndForCreature(AffectingSpell, Character);
                }
            }

            foreach (TimedResistance ActiveResistance in ListTimedResistance)
            {
                ActiveResistance.Clock.CountOnTurnsOf(Character);
            }

            foreach (TimedModifier ActiveModifier in ListTimedModifier)
            {
                ActiveModifier.Clock.CountOnTurnsOf(Character);
            }

            foreach (TimedHitPoints ActiveHitPoints in ListTimedHitPoints)
            {
                ActiveHitPoints.Clock.CountOnTurnsOf(Character);
            }
        }

        // The character prepares for the day: the spells it cast that last until then end.
        public void EndSpellsAtDailyPreparations()
        {
            for (int S = ListWaitingSpell.Count - 1; S >= 0; S--)
            {
                if (ListWaitingSpell[S].EndsAtDailyPreparations())
                {
                    ListWaitingSpell.RemoveAt(S);
                }
            }

            for (int S = ListCastSpell.Count - 1; S >= 0; S--)
            {
                if (ListCastSpell[S].CastSpell.Duration == Spell.Durations.UntilDailyPreparations)
                {
                    End(ListCastSpell[S]);
                }
            }
        }

        // Ends a spell the character cast for every creature it affects.
        private void End(ActiveSpell EndedSpell)
        {
            foreach (PlayerCharacter AffectedCreature in new List<PlayerCharacter>(EndedSpell.ListAffected))
            {
                ApplyEndMoment(EndedSpell, AffectedCreature);
            }

            ListCastSpell.Remove(EndedSpell);
            EndTimedEffectsOf(EndedSpell);
            Character.Afflictions.ReleaseSpell(EndedSpell);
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

            if (EndedSpell.ConjuredWeapon != null)
            {
                EndedSpell.ConjuredWeapon.TakeBack(Character);
            }

            if (EndedSpell.StoredWeapon != null)
            {
                CombatFrame.FrameOf(Character).AddDroppedWeapon(EndedSpell.StoredWeapon, Character.Position, Character);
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

        public void AddTimedModifier(TimedModifier AddedModifier)
        {
            ListTimedModifier.Add(AddedModifier);
        }

        public void AddTimedHitPoints(TimedHitPoints AddedHitPoints)
        {
            ListTimedHitPoints.Add(AddedHitPoints);
            Character.Combat.SetTemporaryHitPoints(AddedHitPoints.Amount, false);
        }

        // At the start or the end of a creature's turn, what spells gave the character until then ends, as do the marks of the spells it cast.
        public void EndTimedEffects(PlayerCharacter TurnCreature, bool AtTurnStart)
        {
            for (int R = ListTimedResistance.Count - 1; R >= 0; R--)
            {
                if (ListTimedResistance[R].Clock.AdvanceTurn(TurnCreature, AtTurnStart))
                {
                    ListTimedResistance.RemoveAt(R);
                }
            }

            for (int M = ListTimedModifier.Count - 1; M >= 0; M--)
            {
                if (ListTimedModifier[M].Clock.AdvanceTurn(TurnCreature, AtTurnStart))
                {
                    ListTimedModifier.RemoveAt(M);
                }
            }

            for (int H = ListTimedHitPoints.Count - 1; H >= 0; H--)
            {
                if (ListTimedHitPoints[H].Clock.AdvanceTurn(TurnCreature, AtTurnStart))
                {
                    LoseTimedHitPoints(H);
                }
            }

            foreach (ActiveSpell OwnSpell in ListCastSpell)
            {
                OwnSpell.EndTimedMarks(TurnCreature, AtTurnStart);
            }
        }

        // True while something spells gave the character counts turns, which the rounds of the world stand for outside a fight.
        public bool HasTimedEffects()
        {
            if (ListTimedResistance.Count > 0 || ListTimedModifier.Count > 0 || ListTimedHitPoints.Count > 0)
            {
                return true;
            }

            foreach (ActiveSpell OwnSpell in ListCastSpell)
            {
                if (OwnSpell.HasMarks())
                {
                    return true;
                }
            }

            return false;
        }

        // The timed bonuses, penalties and temporary Hit Points that end with the spell go away.
        private void EndTimedEffectsOf(ActiveSpell EndedSpell)
        {
            for (int M = ListTimedModifier.Count - 1; M >= 0; M--)
            {
                if (ListTimedModifier[M].EndingSpell == EndedSpell)
                {
                    ListTimedModifier.RemoveAt(M);
                }
            }

            for (int H = ListTimedHitPoints.Count - 1; H >= 0; H--)
            {
                if (ListTimedHitPoints[H].EndingSpell == EndedSpell)
                {
                    LoseTimedHitPoints(H);
                }
            }
        }

        private void LoseTimedHitPoints(int HitPointsIndex)
        {
            if (Character.Combat.TempHP <= ListTimedHitPoints[HitPointsIndex].Amount)
            {
                Character.Combat.SetTemporaryHitPoints(0, false);
            }

            ListTimedHitPoints.RemoveAt(HitPointsIndex);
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
                    PlayDamageMoment(Fight, MomentSpell, Damage.Target, LifeSimRequirement.SpellTargetDealtDamageRequirementName);
                }

                if (MomentSpell.ActsOnDamageDealtByUser && ListCastSpell.Contains(MomentSpell))
                {
                    PlayDamageMoment(Fight, MomentSpell, Damage.Target, LifeSimRequirement.SpellUserDealtDamageRequirementName);
                }
            }
        }

        // A moment about damage the character dealt. The spell can be Sustained by it, as spirits that smell a new wound.
        private void PlayDamageMoment(Skirmish Fight, ActiveSpell MomentSpell, PlayerCharacter DamagedCreature, string MomentRequirementName)
        {
            LifeSimSpellCastContext MomentContext = PlayNestedMoment(Fight, MomentSpell, DamagedCreature, MomentRequirementName, null);
            if (MomentContext.Outcome.SustainsSpell && Character.Combat.CombatEncounter != null)
            {
                Character.Combat.CombatEncounter.SustainWithoutAction(MomentSpell);
            }
        }

        // The spells that affect the character act on its Strike at one of the moments of the Strike, as its feats do.
        public void PlayStrikeMoment(Skirmish Fight, PlayerCharacter Target, StrikeRoll Roll, string MomentRequirementName)
        {
            foreach (ActiveSpell AffectingSpell in new List<ActiveSpell>(ListAffectingSpell))
            {
                // One of the spells can end another, or itself once it did what it does.
                if (AffectingSpell.ActsOnTargetStrikes && AffectingSpell.ActsOnStrikesWith(Roll.Weapon) && ListAffectingSpell.Contains(AffectingSpell))
                {
                    AffectingSpell.SourceCastableSpell.PlayStrikeMoment(Fight, AffectingSpell, Target, Roll, MomentRequirementName);
                }
            }
        }

        // True when a spell of the same name already acts on the character's Strikes with the weapon.
        public bool HasSpellOnStrikes(Spell StrikeSpell, Weapon Attack)
        {
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.CastSpell.RelativePath == StrikeSpell.RelativePath && AffectingSpell.ActsOnStrikesWith(Attack))
                {
                    return true;
                }
            }

            return false;
        }

        // What the spells that affect the character do once its Strike hit a creature, added to what follows the Strike: some act on a creature it damaged, and the
        // character can Dismiss others of its own to act on the creature.
        public void AddHitFollowUps(Skirmish Fight, PlayerCharacter StruckCreature, StrikeRoll Roll, int Damage, List<EncounterSequence> ListFollowUpSequence)
        {
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (!AffectingSpell.ActsOnStrikesWith(Roll.Weapon))
                {
                    continue;
                }

                if (AffectingSpell.ActsOnTargetStrikeDamage && Damage > 0)
                {
                    ListFollowUpSequence.Add(new EncounterSpellHitMoment(Fight, AffectingSpell, StruckCreature, Roll, LifeSimRequirement.SpellTargetStrikeDamageRequirementName));
                }

                if (AffectingSpell.CanBeDismissedOnHit && AffectingSpell.SpellUser == Character)
                {
                    ListFollowUpSequence.Add(new EncounterSpellHitDismissal(Fight, AffectingSpell, StruckCreature));
                }
            }
        }

        // What the spells affecting the character do to the creature whose Strike hit it, as a body so cold that it hurts what touches it.
        public void AddStruckFollowUps(Skirmish Fight, StrikeRoll Roll, List<EncounterSequence> ListFollowUpSequence)
        {
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.ActsOnStrikeReceived)
                {
                    ListFollowUpSequence.Add(new EncounterSpellHitMoment(Fight, AffectingSpell, Roll.Attacker, Roll, LifeSimRequirement.AfterStrikeReceivedRequirementName));
                }
            }
        }

        // The reactions the lasting spells on the character give it, and those the spells it cast give their user, as one that answers the creature it marked.
        // A spell cast as a reaction gives none: what triggered it doesn't act again while it lasts.
        public void AddReactions(List<CharacterReaction> ListReaction)
        {
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (!AffectingSpell.ListUnchangedCreature.Contains(Character))
                {
                    AddSpellReactions(AffectingSpell, false, ListReaction);
                }
            }

            foreach (ActiveSpell OwnSpell in ListCastSpell)
            {
                AddSpellReactions(OwnSpell, true, ListReaction);
            }
        }

        private void AddSpellReactions(ActiveSpell GivingSpell, bool SpellUserReacts, List<CharacterReaction> ListReaction)
        {
            if (!GivingSpell.GivesReactions)
            {
                return;
            }

            foreach (BaseAutomaticSkill SpellSkill in GivingSpell.CastSpell.ListActiveSkill)
            {
                if (LifeSimRequirement.HasRequirement(SpellSkill, LifeSimRequirement.SpellUserReactsRequirementName) == SpellUserReacts)
                {
                    ListReaction.Add(new CharacterReaction(Character, SpellSkill, GivingSpell));
                }
            }
        }

        // True when a spell on the character keeps the attacker from attacking it, as a sanctuary it failed its save against.
        public bool BarsAttacksOf(PlayerCharacter Attacker)
        {
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.BarsAttacksOf(Attacker))
                {
                    return true;
                }
            }

            return false;
        }

        // The feats the spells on the character grant it, each once, without those it owns.
        public List<Feat> GetGrantedFeats()
        {
            List<Feat> ListGrantedFeat = new List<Feat>();
            HashSet<string> SetFeatPath = new HashSet<string>();
            foreach (Feat OwnedFeat in Character.ListFeat)
            {
                SetFeatPath.Add(OwnedFeat.RelativePath);
            }

            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.ListUnchangedCreature.Contains(Character))
                {
                    continue;
                }

                foreach (Feat GrantedFeat in AffectingSpell.ListGrantedFeat)
                {
                    if (SetFeatPath.Add(GrantedFeat.RelativePath))
                    {
                        ListGrantedFeat.Add(GrantedFeat);
                    }
                }
            }

            return ListGrantedFeat;
        }

        // True when a spell keeps the weapon in the character's hand, whatever tries to take it.
        public bool KeepsWeaponInHand(Weapon HeldWeapon)
        {
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.KeepsWeaponInHand && AffectingSpell.IsOnWeapon(HeldWeapon))
                {
                    return true;
                }
            }

            return false;
        }

        // The character no longer holds the weapon: the spells on it that need it held end. The others stay on the weapon.
        public void EndSpellsOnReleasedWeapon(Weapon ReleasedWeapon)
        {
            foreach (ActiveSpell AffectingSpell in new List<ActiveSpell>(ListAffectingSpell))
            {
                if (AffectingSpell.EndsWhenWeaponReleased && AffectingSpell.IsOnWeapon(ReleasedWeapon))
                {
                    AffectingSpell.SpellUser.ActiveSpells.EndSpell(AffectingSpell);
                }
            }
        }

        // The spells on a weapon the character dropped go with it to the creature that picked it up.
        public void PassWeaponSpells(Weapon PickedUpWeapon, PlayerCharacter NewHolder)
        {
            foreach (ActiveSpell AffectingSpell in new List<ActiveSpell>(ListAffectingSpell))
            {
                if (AffectingSpell.IsOnWeapon(PickedUpWeapon))
                {
                    AffectingSpell.SpellUser.ActiveSpells.RemoveAffectedCreature(AffectingSpell, Character);
                    AffectingSpell.SpellUser.ActiveSpells.AddAffectedCreature(AffectingSpell, NewHolder);
                }
            }
        }

        // How much farther the spells affecting the character make its attack reach, or its bare hands for a null attack. The highest counts. A battle form gives its own
        // reach, and a spell that makes creatures grow gives one only to those smaller than the size it gives.
        public int GetReachBonusFeet(Weapon Attack)
        {
            int BestBonus = 0;
            if (Character.BattleForm.HasForm())
            {
                return BestBonus;
            }

            CharacterAncestry.CharacterSizes OwnSize = Character.CreatureSize.GetOwnSize();
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.GivesSize && AffectingSpell.Size <= OwnSize)
                {
                    continue;
                }

                foreach (SpellReach GivenReach in AffectingSpell.ListReach)
                {
                    if (GivenReach.AppliesTo(Attack))
                    {
                        BestBonus = Math.Max(BestBonus, GivenReach.GetBonusFeet(OwnSize));
                    }
                }
            }

            return BestBonus;
        }

        // The size of the character once its spells made it grow.
        public CharacterAncestry.CharacterSizes GetGrownSize(CharacterAncestry.CharacterSizes OwnSize)
        {
            CharacterAncestry.CharacterSizes GrownSize = OwnSize;
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.GivesSize && AffectingSpell.Size > GrownSize)
                {
                    GrownSize = AffectingSpell.Size;
                }
            }

            return GrownSize;
        }

        // True when a spell makes the character immune to the type of damage, the condition or the trait.
        public bool IsImmune(string ImmunityName)
        {
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                foreach (string GivenImmunity in AffectingSpell.ListImmunity)
                {
                    if (string.Equals(GivenImmunity, ImmunityName, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // The polymorph spell that affects the character, which can be under only one at a time. Null for none.
        public ActiveSpell GetPolymorphSpell()
        {
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.IsPolymorph())
                {
                    return AffectingSpell;
                }
            }

            return null;
        }

        // The spells that affect the character add their passive bonuses to those of its traits and feats.
        public void ApplyPassiveBonuses()
        {
            Character.UnarmedAttacks.ReplaceFist();
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.ChangesPassiveBonuses)
                {
                    AffectingSpell.SourceCastableSpell.ApplyPassiveBonuses(AffectingSpell, Character);
                }
            }
        }

        // Once a spell starts or stops affecting a creature, the bonuses the creature has on its own are worked out again if the spell changes them, and its body is drawn
        // at its new size if the spell gives it one.
        private static void RefreshAffectedCreature(ActiveSpell ChangedSpell, PlayerCharacter AffectedCreature)
        {
            if (ChangedSpell.ChangesPassiveBonuses || ChangedSpell.ReplacesFist() || ChangedSpell.ListGrantedFeat.Count > 0)
            {
                AffectedCreature.RefreshPassiveBonuses();
            }

            if (ChangedSpell.GivesSize)
            {
                AffectedCreature.Animation.RefreshBodySize();
            }
        }

        // The spells the character cast act on a spell it casts now, once it passed its checks, as a wheel of thermal energy that adds cold damage to a fire spell, or give
        // it something for a time, as thorns that thrive on a vitality spell.
        public void PlayUserCastMoments(Skirmish Fight, LifeSimSpellCastContext CastingSpellContext)
        {
            foreach (ActiveSpell OwnSpell in new List<ActiveSpell>(ListCastSpell))
            {
                if (OwnSpell.ActsOnUserCast)
                {
                    LifeSimSpellCastContext MomentContext = PlayNestedMoment(Fight, OwnSpell, CastingSpellContext.Target, LifeSimRequirement.SpellUserCastsSpellRequirementName,
                        CastingSpellContext);
                    MomentContext.Outcome.GiveTimedOutcome(Character, StrikeDegree.Success, Fight);
                }
            }
        }

        // A moment of a lasting spell played while something else resolves, with a spell context of its own: the character is the creature it acts on, and the
        // other creature, as the one damaged, the threatened creature of its requirements.
        private LifeSimSpellCastContext PlayNestedMoment(Skirmish Fight, ActiveSpell LastingSpell, PlayerCharacter OtherCreature, string MomentRequirementName,
            LifeSimSpellCastContext CastingSpellContext)
        {
            LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
            LifeSimBattleContext BattleContext = Params.BattleContext;
            PlayerCharacter MomentThreatened = BattleContext.ThreatenedCreature;
            Skirmish MomentFight = BattleContext.Fight;
            BattleContext.ThreatenedCreature = OtherCreature;
            BattleContext.Fight = Fight;
            Params.SpellCasts.BeginNestedCast();
            LifeSimSpellCastContext MomentContext = LastingSpell.SourceCastableSpell.PrepareMoment(LastingSpell, Character, MomentRequirementName, CastingSpellContext);
            Params.SpellCasts.EndNestedCast();
            BattleContext.ThreatenedCreature = MomentThreatened;
            BattleContext.Fight = MomentFight;
            return MomentContext;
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
            AffectedCreature.ActiveSpells.EndTimedEffectsOf(AffectingSpell);
            RefreshAffectedCreature(AffectingSpell, AffectedCreature);
            if (AffectedCreature.Combat.RaisedShieldSpell == AffectingSpell)
            {
                ShieldBlock.Lower(AffectedCreature);
            }

            AffectedCreature.BattleForm.End(AffectingSpell);
            if (AffectingSpell.HoldsTemporaryHitPointsOf(AffectedCreature))
            {
                AffectedCreature.Combat.SetTemporaryHitPoints(0, false);
            }

            if (AffectingSpell.HoldsConditions)
            {
                ReleaseSpellConditions(AffectedCreature, AffectingSpell);
            }

            AffectedCreature.Afflictions.ReleaseSpell(AffectingSpell);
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

        // Ends the spells the character cast that last until the end of this turn, their last round.
        public void EndSpellsAtTurnEnd()
        {
            for (int S = ListCastSpell.Count - 1; S >= 0; S--)
            {
                ActiveSpell OwnSpell = ListCastSpell[S];
                if (OwnSpell.EndsWithUserTurn())
                {
                    End(OwnSpell);
                }
            }
        }

        // The character starts its turn: a round of each spell it cast passes, and of each spell on it whose user takes no turns. A spell without rounds left ends.
        internal void AdvanceRound()
        {
            for (int S = ListCastSpell.Count - 1; S >= 0; S--)
            {
                PassRound(ListCastSpell[S]);
            }

            foreach (ActiveSpell AffectingSpell in new List<ActiveSpell>(ListAffectingSpell))
            {
                if (AffectingSpell.SpellUser != Character && AffectingSpell.GetTurnKeeper() == Character)
                {
                    PassRound(AffectingSpell);
                }
            }
        }

        private static void PassRound(ActiveSpell PassingSpell)
        {
            PassingSpell.RoundsLeft--;
            if (PassingSpell.RoundsLeft <= 0)
            {
                PassingSpell.SpellUser.ActiveSpells.End(PassingSpell);
            }
            else
            {
                PassingSpell.AdvanceBarrierRounds();
            }
        }

        // The spells of the save start again on the creatures that joined the world since. A character that fights starts them after the fight.
        public void StartWaitingSpells(DungeonParty Party)
        {
            for (int S = ListWaitingSpell.Count - 1; S >= 0; S--)
            {
                SavedSpell WaitingSpell = ListWaitingSpell[S];
                WaitingSpell.CountWorldTime(Character);
                if (!WaitingSpell.IsOver() && Character.Combat.CombatEncounter == null)
                {
                    WaitingSpell.StartOnPresentCreatures(Character, Party);
                }

                if (WaitingSpell.IsOver())
                {
                    ListWaitingSpell.RemoveAt(S);
                }
            }
        }

        // The temporary Hit Points of the character come from a spell, which ends them: they aren't its own.
        public bool HoldsTemporaryHitPoints()
        {
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.HoldsTemporaryHitPointsOf(Character))
                {
                    return true;
                }
            }

            foreach (TimedHitPoints ActiveHitPoints in ListTimedHitPoints)
            {
                if (Character.Combat.TempHP <= ActiveHitPoints.Amount)
                {
                    return true;
                }
            }

            return false;
        }

        // The spells the character cast that go on, on the creatures they affect that have a save. A spell on the character from another one is in the save of its user.
        public void Write(BinaryWriter BW, DungeonParty Party)
        {
            List<SavedSpell> ListSavedSpell = new List<SavedSpell>(ListWaitingSpell);
            foreach (ActiveSpell OwnSpell in ListCastSpell)
            {
                SavedSpell OwnSave = new SavedSpell(OwnSpell, Party);
                if (OwnSpell.OutlastsFight() && !OwnSave.IsOver())
                {
                    ListSavedSpell.Add(OwnSave);
                }
            }

            BW.Write(ListSavedSpell.Count);
            foreach (SavedSpell WrittenSpell in ListSavedSpell)
            {
                WrittenSpell.Write(BW);
            }
        }

        public void Read(BinaryReader BR)
        {
            ListWaitingSpell.Clear();
            int SpellCount = BR.ReadInt32();
            for (int S = 0; S < SpellCount; S++)
            {
                ListWaitingSpell.Add(new SavedSpell(BR, Character.SimHour));
            }
        }

        // The time of the world passes for the spells the character cast and for those on it. A spell without rounds left ends.
        public void AdvanceWorldTime()
        {
            if (ListWaitingSpell.Count > 0)
            {
                StartWaitingSpells(Character.SharedMapContex.RootMapContainer.Home.Party);
            }

            if (ListCastSpell.Count == 0 && ListAffectingSpell.Count == 0)
            {
                return;
            }

            List<ActiveSpell> ListCountedSpell = new List<ActiveSpell>(ListCastSpell);
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.SpellUser != Character)
                {
                    ListCountedSpell.Add(AffectingSpell);
                }
            }

            foreach (ActiveSpell CountedSpell in ListCountedSpell)
            {
                CountedSpell.CountWorldTime(Character.SimHour);
                if (CountedSpell.RoundsLeft <= 0)
                {
                    CountedSpell.SpellUser.ActiveSpells.End(CountedSpell);
                }
            }
        }

        // The Hit Points the spells affecting the character add to the healing it receives from a spell: the best Status, Circumstance and Untyped bonuses to Healing
        // Received, those for the healing of some spells only included.
        public int GetHealingReceivedBonus(HealingSource Source)
        {
            int Bonus = GetHealingReceivedBonus("Status", Source) + GetHealingReceivedBonus("Circumstance", Source) + GetHealingReceivedBonus("Untyped", Source);
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                foreach (ActiveSpellHealingBonus HealingBonus in AffectingSpell.ListHealingBonus)
                {
                    HealingBonus.NoteHealing(Source);
                }
            }

            return Bonus;
        }

        private int GetHealingReceivedBonus(string Kind, HealingSource Source)
        {
            int Best = GetBonus(Kind, HealingReceivedRoll);
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                foreach (ActiveSpellHealingBonus HealingBonus in AffectingSpell.ListHealingBonus)
                {
                    if (HealingBonus.Kind == Kind)
                    {
                        Best = Math.Max(Best, HealingBonus.GetAmount(Source));
                    }
                }
            }

            return Best;
        }

        // The Hit Points the spells affecting the character take from a healing. A spell that reduces only one healing ends for it.
        public int ReduceHealing(HealingSource Source, int HealAmount)
        {
            int Reduction = 0;
            foreach (ActiveSpell AffectingSpell in new List<ActiveSpell>(ListAffectingSpell))
            {
                bool EndsSpell = false;
                foreach (ActiveSpellHealingReduction HealingReduction in AffectingSpell.ListHealingReduction)
                {
                    if (Source.HasOneTrait(HealingReduction.TraitPaths))
                    {
                        Reduction += HealingReduction.GetReduction(AffectingSpell, Character, HealAmount);
                        EndsSpell |= HealingReduction.EndsSpell;
                    }
                }

                if (EndsSpell)
                {
                    AffectingSpell.SpellUser.ActiveSpells.EndForCreature(AffectingSpell, Character);
                }
            }

            return Reduction;
        }

        // The best bonus of the kind the spells affecting the character give to the roll against the opponent, for one of its traits. 0 when none does.
        public int GetBonusAgainst(string Kind, string Roll, PlayerCharacter Opponent)
        {
            int Best = 0;
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                foreach (ActiveSpellTraitModifier TraitModifier in AffectingSpell.ListTraitModifier)
                {
                    ActiveSpellModifier SpellModifier = TraitModifier.Modifier;
                    if (SpellModifier.Kind == Kind && SpellModifier.Value > Best && BattleCondition.Listed(SpellModifier.Rolls, Roll) && HasOneTrait(Opponent, TraitModifier.TraitPaths))
                    {
                        Best = SpellModifier.Value;
                    }
                }
            }

            Best = Math.Max(Best, GetTimedBonus(Kind, Roll, Opponent));
            return Math.Max(Best, Math.Max(GetMarkBonus(Kind, Roll, Opponent), GetWardBonus(Kind, Roll, Opponent)));
        }

        // The best bonus of the kind spells give the character for a time against the opponent alone, or against every creature when it is null.
        private int GetTimedBonus(string Kind, string Roll, PlayerCharacter Opponent)
        {
            int Best = 0;
            foreach (TimedModifier ActiveModifier in ListTimedModifier)
            {
                ActiveSpellModifier SpellModifier = ActiveModifier.Modifier;
                if (ActiveModifier.Opponent == Opponent && SpellModifier.Kind == Kind && SpellModifier.Value > Best && BattleCondition.Listed(SpellModifier.Rolls, Roll))
                {
                    Best = SpellModifier.Value;
                }
            }

            return Best;
        }

        // The best bonus of the kind the spells affecting the opponent give the character against it.
        private int GetMarkBonus(string Kind, string Roll, PlayerCharacter Opponent)
        {
            int Best = 0;
            if (Opponent == null)
            {
                return Best;
            }

            foreach (ActiveSpell MarkingSpell in Opponent.ActiveSpells.ListAffectingSpell)
            {
                foreach (ActiveSpellMarkModifier MarkModifier in MarkingSpell.ListMarkModifier)
                {
                    ActiveSpellModifier SpellModifier = MarkModifier.Modifier;
                    if (SpellModifier.Kind == Kind && SpellModifier.Value > Best && BattleCondition.Listed(SpellModifier.Rolls, Roll)
                        && ActiveSpellMarkModifier.Helps(MarkModifier.Beneficiary, MarkingSpell.SpellUser, Character))
                    {
                        Best = SpellModifier.Value;
                    }
                }
            }

            return Best;
        }

        // The best bonus of the kind a spell that affects both the character and the opponent gives the character, when the spell user is on its side and not on the other's.
        private int GetWardBonus(string Kind, string Roll, PlayerCharacter Opponent)
        {
            int Best = 0;
            foreach (ActiveSpell WardingSpell in ListAffectingSpell)
            {
                PlayerCharacter SpellUser = WardingSpell.SpellUser;
                bool IsWarded = Character == SpellUser || ActiveSpellMarkModifier.IsAllied(SpellUser, Character);
                if (!IsWarded || !WardingSpell.ListAffected.Contains(Opponent) || Opponent == SpellUser || ActiveSpellMarkModifier.IsAllied(SpellUser, Opponent))
                {
                    continue;
                }

                foreach (ActiveSpellModifier WardModifier in WardingSpell.ListWardModifier)
                {
                    if (WardModifier.Kind == Kind && WardModifier.Value > Best && BattleCondition.Listed(WardModifier.Rolls, Roll))
                    {
                        Best = WardModifier.Value;
                    }
                }
            }

            return Best;
        }

        // The damage the spells affecting the character add to a Strike that hits it. A spell that adds it once ends for the character.
        public List<DamagePacket> TakeStruckDamage(PlayerCharacter Attacker, int Damage, string DamageType, int Round)
        {
            List<DamagePacket> ListAddedDamage = new List<DamagePacket>();
            foreach (ActiveSpell AffectingSpell in new List<ActiveSpell>(ListAffectingSpell))
            {
                bool EndsSpell = false;
                foreach (ActiveSpellStruckDamage StruckDamage in AffectingSpell.ListStruckDamage)
                {
                    if (StruckDamage.AddsTo(AffectingSpell.SpellUser, Attacker, Character, Damage, DamageType, Round))
                    {
                        ListAddedDamage.Add(StruckDamage.CreateDamage(DamageType));
                        StruckDamage.NoteAdded(Round);
                        EndsSpell |= StruckDamage.EndsSpell;
                    }
                }

                if (EndsSpell)
                {
                    AffectingSpell.SpellUser.ActiveSpells.EndForCreature(AffectingSpell, Character);
                }
            }

            return ListAddedDamage;
        }

        // Lessens the condition the character is about to gain by what its spells take from it. The spells that lessen one condition only then end for it.
        public void RelieveGainedCondition(ActiveCondition GainedCondition)
        {
            foreach (ActiveSpell AffectingSpell in new List<ActiveSpell>(ListAffectingSpell))
            {
                bool EndsSpell = false;
                foreach (ActiveSpellConditionRelief ConditionRelief in AffectingSpell.ListConditionRelief)
                {
                    if (ConditionRelief.Relieves(GainedCondition.Name))
                    {
                        GainedCondition.Value = ConditionRelief.GetValue(GainedCondition.Name, GainedCondition.Value);
                        GainedCondition.Rounds = ConditionRelief.GetRounds(GainedCondition.Name, GainedCondition.Rounds);
                        EndsSpell |= ConditionRelief.EndsSpellWhen == "Always";
                    }
                }

                if (EndsSpell)
                {
                    AffectingSpell.SpellUser.ActiveSpells.EndForCreature(AffectingSpell, Character);
                }
            }
        }

        // The spells that lessened a condition a save gave the character end for it when the degree of that save says so, as confidence broken by terror.
        public void EndRelievingSpells(string ConditionName, StrikeDegree Degree)
        {
            foreach (ActiveSpell AffectingSpell in new List<ActiveSpell>(ListAffectingSpell))
            {
                if (AffectingSpell.EndsAfterRelief(ConditionName, Degree))
                {
                    AffectingSpell.SpellUser.ActiveSpells.EndForCreature(AffectingSpell, Character);
                }
            }
        }

        // True when a sense a spell gives the character tells it where the creature is. PreciseOnly leaves out the imprecise senses.
        public bool SensesCreature(PlayerCharacter Creature, bool PreciseOnly)
        {
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                foreach (ActiveSpellSense GivenSense in AffectingSpell.ListSense)
                {
                    if ((GivenSense.IsPrecise || !PreciseOnly) && GivenSense.Senses(Character, Creature))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // True when a spell has the other spell treat the character as though it had the trait.
        public bool CountsAsHavingTrait(string TraitPath, string SpellPath)
        {
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                foreach (ActiveSpellAddedTrait AddedTrait in AffectingSpell.ListAddedTrait)
                {
                    if (Array.IndexOf(AddedTrait.TraitPaths.Split('|'), TraitPath) >= 0 && Array.IndexOf(AddedTrait.SpellPaths.Split('|'), SpellPath) >= 0)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // How much higher the character's status bonus to a check with the skill is against the opponent than against any other creature.
        public int GetExtraSkillBonusAgainst(string SkillName, PlayerCharacter Opponent)
        {
            int UsualBonus = Math.Max(GetBonus("Status", "Skill"), GetBonus("Status", SkillName));
            int BonusAgainst = Math.Max(GetBonusAgainst("Status", "Skill", Opponent), GetBonusAgainst("Status", SkillName, Opponent));
            return Math.Max(0, BonusAgainst - UsualBonus);
        }

        // How much higher the character's status bonus to a roll, or to its Armor Class, is against the opponent than against any other creature.
        public int GetExtraStatusBonusAgainst(string Roll, PlayerCharacter Opponent)
        {
            return Math.Max(0, GetBonusAgainst("Status", Roll, Opponent) - GetBonus("Status", Roll));
        }

        // The DC of the flat check that ends a persistent damage of the type: the lowest the spells affecting the character give, never above the usual one.
        public int GetPersistentCheckDifficulty(string DamageType, int UsualDifficulty)
        {
            int Difficulty = UsualDifficulty;
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                foreach (ActiveSpellPersistentCheck PersistentCheck in AffectingSpell.ListPersistentCheck)
                {
                    if (DamageTypeGroups.CoversAny(PersistentCheck.DamageTypes, DamageType))
                    {
                        Difficulty = Math.Min(Difficulty, PersistentCheck.DifficultyClass);
                    }
                }
            }

            return Difficulty;
        }

        // Uses the fortune a spell gives the character on the roll, which ends the spell for it. One that only cancels a misfortune waits for a roll that has one.
        // Returns whether a spell gave one.
        public bool UseRollFortune(string RollName, bool HasMisfortune)
        {
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                foreach (ActiveSpellRollFortune RollFortune in AffectingSpell.ListRollFortune)
                {
                    if (RollNames.Includes(RollFortune.Rolls, RollName) && (HasMisfortune || !RollFortune.OnlyCancelsMisfortune))
                    {
                        AffectingSpell.SpellUser.ActiveSpells.EndForCreature(AffectingSpell, Character);
                        return true;
                    }
                }
            }

            return false;
        }

        // The status bonus a spell adds to a roll the character failed, beyond the one the roll already has. 0 when no spell nudges it.
        public int GetRollNudge(string RollName)
        {
            int Nudge = 0;
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (RollNames.Includes(AffectingSpell.NudgedRolls, RollName))
                {
                    Nudge = Math.Max(Nudge, AffectingSpell.RollNudge);
                }
            }

            return Math.Max(0, Nudge - Math.Max(GetBonus("Status", RollName), GetBonus("Status", RollNames.GetGroup(RollName))));
        }

        // The spell that nudged the character's failed roll ends for it.
        public void SpendRollNudge(string RollName)
        {
            foreach (ActiveSpell AffectingSpell in new List<ActiveSpell>(ListAffectingSpell))
            {
                if (AffectingSpell.RollNudge > 0 && RollNames.Includes(AffectingSpell.NudgedRolls, RollName))
                {
                    FightRoll.ReportFortune(Character, new CombatLogLine().AddAction(AffectingSpell.CastSpell.Name).AddText(" adds ").AddNumber(AffectingSpell.RollNudge)
                        .AddText(" to the failed roll of ").AddCombatant(Character).AddText("."));
                    AffectingSpell.SpellUser.ActiveSpells.EndForCreature(AffectingSpell, Character);
                    return;
                }
            }
        }

        // Before the character takes a hurt, the users of the spells that share its damage take their part of it.
        public void ShareDamage(HurtEvent Hurt, Skirmish Fight)
        {
            if (Hurt.IsShared)
            {
                return;
            }

            foreach (ActiveSpell AffectingSpell in new List<ActiveSpell>(ListAffectingSpell))
            {
                if (AffectingSpell.DamageShare == null || AffectingSpell.SpellUser == Character)
                {
                    continue;
                }

                if (AffectingSpell.DamageShare.IsBroken(AffectingSpell))
                {
                    AffectingSpell.SpellUser.ActiveSpells.EndSpell(AffectingSpell);
                }
                else
                {
                    AffectingSpell.DamageShare.ShareHurt(AffectingSpell, Hurt, Fight);
                }
            }
        }

        // The character is reduced to 0 Hit Points: the spells that share its damage, or that have it take another's, end when they say so.
        public void EndDamageShares()
        {
            List<ActiveSpell> ListLinkingSpell = new List<ActiveSpell>(ListCastSpell);
            ListLinkingSpell.AddRange(ListAffectingSpell);
            foreach (ActiveSpell LinkingSpell in ListLinkingSpell)
            {
                CharacterActiveSpells UserSpells = LinkingSpell.SpellUser.ActiveSpells;
                if (LinkingSpell.DamageShare != null && LinkingSpell.DamageShare.EndsAtZeroHitPoints && UserSpells.IsLasting(LinkingSpell))
                {
                    UserSpells.EndSpell(LinkingSpell);
                }
            }
        }

        // Once the character made the roll, the spells that last until its next one end for it.
        public void EndSpellsForRoll(string RollName)
        {
            foreach (ActiveSpell AffectingSpell in new List<ActiveSpell>(ListAffectingSpell))
            {
                if (AffectingSpell.EndsAfterRolls.Length > 0 && RollNames.Includes(AffectingSpell.EndsAfterRolls, RollName) && ListAffectingSpell.Contains(AffectingSpell))
                {
                    AffectingSpell.SpellUser.ActiveSpells.EndForCreature(AffectingSpell, Character);
                }
            }
        }

        public bool IgnoresAttackHindrances()
        {
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.IgnoresAttackHindrances)
                {
                    return true;
                }
            }

            return false;
        }

        // True when a success of the character against an effect with the traits becomes a critical success.
        public bool ImprovesSaveSuccess(IReadOnlyList<string> ListEffectTrait)
        {
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                foreach (string ImprovedTraitPath in AffectingSpell.ListImprovedSaveTraitPath)
                {
                    if (SaveEffect.HasTraitName(ListEffectTrait, ImprovedTraitPath))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // The best bonus of the kind, such as Status, that the spells affecting the character give to the roll. 0 when none does.
        public int GetBonus(string Kind, string Roll)
        {
            int Best = GetTimedBonus(Kind, Roll, null);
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
            foreach (TimedModifier ActiveModifier in ListTimedModifier)
            {
                ActiveSpellModifier TimedPenalty = ActiveModifier.Modifier;
                if (ActiveModifier.Opponent == null && TimedPenalty.Kind == Kind && -TimedPenalty.Value > Worst && BattleCondition.Listed(TimedPenalty.Rolls, Roll))
                {
                    Worst = -TimedPenalty.Value;
                }
            }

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

        // The best circumstance bonus to AC and saves the spells affecting the character give against an effect with the traits. 0 when none does.
        public int GetCircumstanceDefense(IReadOnlyList<string> ListEffectTrait)
        {
            int Best = 0;
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                foreach (ActiveSpellSaveModifier DefenseModifier in AffectingSpell.ListCircumstanceDefense)
                {
                    if (DefenseModifier.Modifier > Best && SaveEffect.HasTraitName(ListEffectTrait, DefenseModifier.TraitPath))
                    {
                        Best = DefenseModifier.Modifier;
                    }
                }
            }

            return Best;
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

        public static bool HasOneTrait(PlayerCharacter Target, string TraitPaths)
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
