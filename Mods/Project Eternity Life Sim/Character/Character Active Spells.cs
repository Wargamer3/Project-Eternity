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
        // The computer uses a d20 kept for a check from that number.
        private const int LeastKeptRollAI = 12;
        // The roll an untyped penalty names to lower every resistance of its creature.
        public const string ResistancesRoll = "Resistances";
        // The AC against ranged attacks that deal physical damage, as a cloak of wind that turns arrows aside.
        public const string PhysicalRangedArmorRoll = "Physical Ranged AC";
        public const string RangedCoverRoll = "Ranged Cover";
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
        // The bonuses the character has for one roll against one creature. They end with the fight.
        private readonly List<NextRollModifier> ListNextRollModifier;
        // The casts of other creatures it shares for a time. Those of its master come on top (GetCastShares).
        private readonly List<CastShare> ListCastShare;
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
            ListNextRollModifier = new List<NextRollModifier>();
            ListCastShare = new List<CastShare>();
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

            List<PlayerCharacter> ListTransformedCreature = new List<PlayerCharacter>();
            List<CharacterAncestry.CharacterSizes> ListPreviousSize = new List<CharacterAncestry.CharacterSizes>();
            if (AddedSpell.IsPolymorph())
            {
                foreach (PlayerCharacter AffectedCreature in AddedSpell.ListAffected)
                {
                    ListTransformedCreature.Add(AffectedCreature);
                    ListPreviousSize.Add(AffectedCreature.CreatureSize.GetSize());
                }
            }

            ListCastSpell.Add(AddedSpell);
            foreach (PlayerCharacter AffectedCreature in AddedSpell.ListAffected)
            {
                StartAffecting(AddedSpell, AffectedCreature);
            }

            SpellGrowth.OfferGrowth(ListTransformedCreature, ListPreviousSize);
            foreach (PlayerCharacter TransformedCreature in ListTransformedCreature)
            {
                if (TransformedCreature.Combat.CombatEncounter != null)
                {
                    TransformedCreature.Combat.CombatEncounter.Fight.OfferTransformation(TransformedCreature);
                }
            }

            RefreshSpellUser(AddedSpell);
            // A spell that grants an action gives its user the capability that casts it while it lasts (PlayerCharacter.GetEncounterCapabilities).
            foreach (GrantedSpellAction GivenAction in AddedSpell.ListGrantedAction)
            {
                if (GivenAction.CapabilityPath.Length > 0)
                {
                    GivenAction.Capability = new CharacterCapability(GivenAction.CapabilityPath, null);
                    Character.EquipCapability(GivenAction.Capability);
                }
            }
        }

        // True while a spell lets the companion go as far as it wants from the master it lives by.
        public bool IsUntethered()
        {
            foreach (ActiveSpell AffectingSpell in GetAffectingSpells())
            {
                if (AffectingSpell.FreesFromTether)
                {
                    return true;
                }
            }

            return false;
        }

        // True when the capability is a free action that one of its spells grants until the end of the turn.
        public bool IsGrantedForTurn(CharacterCapability Capability)
        {
            foreach (ActiveSpell OwnSpell in ListCastSpell)
            {
                if (OwnSpell.EndsWithTurnInProgress && OwnSpell.GetGrantedCapabilities().Contains(Capability) && Capability.ActionCost == 0)
                {
                    return true;
                }
            }

            return false;
        }

        // The character casts a spell that deals damage or heals: the spells on it that waited for one end for it.
        public void EndSpellsForDamagingCast()
        {
            foreach (ActiveSpell AffectingSpell in GetAffectingSpells())
            {
                if (AffectingSpell.EndsAfterDamagingCast)
                {
                    AffectingSpell.SpellUser.ActiveSpells.EndForCreature(AffectingSpell, Character);
                }
            }
        }

        // The spells of its foes that last on the character, or whose conditions do.
        public List<ActiveSpell> GetHarmfulSpells(Skirmish Fight)
        {
            List<ActiveSpell> ListHarmfulSpell = new List<ActiveSpell>();
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (Fight.Relations.IsHostile(AffectingSpell.SpellUser, Character))
                {
                    ListHarmfulSpell.Add(AffectingSpell);
                }
            }

            foreach (ActiveCondition HeldCondition in Character.Combat.Conditions)
            {
                ActiveSpell OriginSpell = HeldCondition.OriginSpell;
                if (OriginSpell != null && !ListHarmfulSpell.Contains(OriginSpell) && Fight.Relations.IsHostile(OriginSpell.SpellUser, Character))
                {
                    ListHarmfulSpell.Add(OriginSpell);
                }
            }

            return ListHarmfulSpell;
        }

        // What mythic proficiency adds to a roll, for a spell that gives it. OwnBonus: the proficiency bonus the modifier already counts.
        public int GetMythicBonus(string RollName, int OwnBonus)
        {
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.MythicRolls.Length > 0 && RollNames.Includes(AffectingSpell.MythicRolls, RollName))
                {
                    return MythicProficiency.GetAddedBonus(Character, OwnBonus, true);
                }
            }

            return 0;
        }

        // What the spells on the character do for its breath (SpellBreathGift).
        private List<SpellBreathGift> GetBreathGifts()
        {
            List<SpellBreathGift> ListGift = new List<SpellBreathGift>();
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.BreathGift != null)
                {
                    ListGift.Add(AffectingSpell.BreathGift);
                }
            }

            return ListGift;
        }

        // The place the character looks from now, as the eyes of its familiar. Null for its own eyes.
        public SpellViewpoint GetLookedThroughViewpoint()
        {
            foreach (ActiveSpell OwnSpell in ListCastSpell)
            {
                if (OwnSpell.Viewpoint != null && OwnSpell.Viewpoint.IsLookedThrough && OwnSpell.Viewpoint.IsOpen())
                {
                    return OwnSpell.Viewpoint;
                }
            }

            return null;
        }

        // The places the character sees from besides its own body, those it doesn't look through included when they leave it its own senses.
        public List<SpellViewpoint> GetSeeingViewpoints()
        {
            List<SpellViewpoint> ListViewpoint = new List<SpellViewpoint>();
            foreach (ActiveSpell OwnSpell in ListCastSpell)
            {
                SpellViewpoint OwnViewpoint = OwnSpell.Viewpoint;
                if (OwnViewpoint != null && OwnViewpoint.GivesSight && OwnViewpoint.IsOpen() && (OwnViewpoint.IsLookedThrough || !OwnViewpoint.ReplacesOwnSenses))
                {
                    ListViewpoint.Add(OwnViewpoint);
                }
            }

            return ListViewpoint;
        }

        // True when the character looks from somewhere else and senses nothing around its own body.
        public bool HasMutedSenses()
        {
            SpellViewpoint LookedViewpoint = GetLookedThroughViewpoint();
            return LookedViewpoint != null && LookedViewpoint.ReplacesOwnSenses;
        }

        // True when a spell lets the character hear the creature from somewhere else.
        public bool HearsFromAfar(PlayerCharacter Creature)
        {
            foreach (ActiveSpell OwnSpell in ListCastSpell)
            {
                if (OwnSpell.Viewpoint != null && OwnSpell.Viewpoint.Hears(Creature))
                {
                    return true;
                }
            }

            return false;
        }

        public bool GivesAir()
        {
            foreach (SpellBreathGift ActiveGift in GetBreathGifts())
            {
                if (ActiveGift.GivesAir)
                {
                    return true;
                }
            }

            return false;
        }

        public bool GivesWaterBreath()
        {
            foreach (SpellBreathGift ActiveGift in GetBreathGifts())
            {
                if (ActiveGift.GivesWaterBreath || ActiveGift.KeepsAfloat)
                {
                    return true;
                }
            }

            return false;
        }

        public bool KeepsBreathWhenHit()
        {
            foreach (SpellBreathGift ActiveGift in GetBreathGifts())
            {
                if (ActiveGift.KeepsBreathWhenHit)
                {
                    return true;
                }
            }

            return false;
        }

        public int GetAddedBreathRounds()
        {
            int AddedRounds = 0;
            foreach (SpellBreathGift ActiveGift in GetBreathGifts())
            {
                AddedRounds = Math.Max(AddedRounds, ActiveGift.AddedRounds);
            }

            return AddedRounds;
        }

        // The rounds of air the words of a spell let out. 0 for all of them.
        public int GetSpokenBreathRounds()
        {
            foreach (SpellBreathGift ActiveGift in GetBreathGifts())
            {
                if (ActiveGift.SpokenRounds > 0)
                {
                    return ActiveGift.SpokenRounds;
                }
            }

            return 0;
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
            CreatureLeashes.Untie(OwnSpell, AffectedCreature);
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

        // The skills of the spell act on the creature as the spell ends for it, in an encounter. They still act on the user of the spell once it falls, as the rest a rage
        // asks for.
        private static void ApplyEndMoment(ActiveSpell EndedSpell, PlayerCharacter AffectedCreature)
        {
            OverworldEncounter Encounter = AffectedCreature.Combat.CombatEncounter;
            if (!EndedSpell.ActsOnEnd || (AffectedCreature.CurrentHP <= 0 && AffectedCreature != EndedSpell.SpellUser))
            {
                return;
            }

            if (Encounter != null)
            {
                EndedSpell.SourceCastableSpell.ApplyMoment(Encounter.Fight, EndedSpell, AffectedCreature, LifeSimRequirement.SpellEndRequirementName, true);
            }
            else
            {
                EndedSpell.SourceCastableSpell.HealAtWorldEnd(EndedSpell, AffectedCreature);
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
            SpellPunishment.PunishNewSpell(AffectedCreature, AffectingSpell);
            RefreshAffectedCreature(AffectingSpell, AffectedCreature);
            if (AffectingSpell.Form != null && AffectingSpell.AnchorCondition.Length == 0)
            {
                AffectedCreature.BattleForm.Start(AffectingSpell);
            }
            foreach (string ConditionName in AffectingSpell.ListConditionAside)
            {
                AffectedCreature.Combat.PutConditionAside(ConditionName, int.MaxValue);
            }

            if (AffectingSpell.KeepsCompanionAway && AffectedCreature.Combat.CombatEncounter != null)
            {
                AffectedCreature.Combat.CombatEncounter.Banish(AffectedCreature);
            }

            if (AffectingSpell.HoldsCreatureInside && AffectedCreature != AffectingSpell.SpellUser)
            {
                AffectedCreature.Combat.HiddenFromBattle = true;
            }

            if (AffectingSpell.Meld != null)
            {
                AffectingSpell.Meld.Start(AffectingSpell, AffectedCreature);
            }

            if (AffectingSpell.Deceit != null)
            {
                AffectingSpell.Deceit.Start(AffectedCreature);
                AffectedCreature.Combat.DeceivingSpell = AffectingSpell;
            }

            if (AffectingSpell.TakesMinion && AffectedCreature != AffectingSpell.SpellUser && AffectedCreature.Combat.Owner == null)
            {
                AffectedCreature.Combat.Owner = AffectingSpell.SpellUser;
            }

            if (AffectingSpell.AttackTraitPath.Length > 0)
            {
                AffectedCreature.UnarmedAttacks.AddTraitToSpellAttacks(AffectingSpell.AttackTraitSpellPath, AffectingSpell.AttackTraitPath);
            }

            if (AffectingSpell.AddsTemporaryHitPoints)
            {
                AffectingSpell.KeptTemporaryHitPoints = AffectedCreature.Combat.TempHP;
                AffectingSpell.TemporaryHitPoints += AffectedCreature.Combat.TempHP;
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

            foreach (CastShare ActiveShare in ListCastShare)
            {
                ActiveShare.Clock.CountOnTurnsOf(Character);
            }

            ListNextRollModifier.Clear();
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

        // Ends a spell the character cast for every creature it affects. Those tied to it end first, so what they added goes before what they added it to.
        private void End(ActiveSpell EndedSpell)
        {
            EndSpellsTiedTo(EndedSpell);
            foreach (PlayerCharacter AffectedCreature in new List<PlayerCharacter>(EndedSpell.ListAffected))
            {
                ApplyEndMoment(EndedSpell, AffectedCreature);
            }

            ListCastSpell.Remove(EndedSpell);
            EndedSpell.EndTraces();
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

            RefreshSpellUser(EndedSpell);
            foreach (PlayerCharacter ConditionBearer in EndedSpell.ListConditionBearer)
            {
                ReleaseSpellConditions(ConditionBearer, EndedSpell);
                GrantEndImmunity(EndedSpell, ConditionBearer);
            }

            foreach (PlayerCharacter SummonedCreature in EndedSpell.ListSummoned)
            {
                if (Character.Combat.CastingImage == SummonedCreature)
                {
                    Character.Combat.CastingImage = null;
                }

                if (SummonedCreature.Combat.CombatEncounter != null)
                {
                    SummonedCreature.Combat.CombatEncounter.Banish(SummonedCreature);
                }
            }

            EndedSpell.ListSummoned.Clear();
            ReleaseHeldBack(EndedSpell);
        }

        // Ends the spells and actions of the character that last only as long as the ended one, as those of its rage.
        private void EndSpellsTiedTo(ActiveSpell EndedSpell)
        {
            foreach (ActiveSpell TiedSpell in new List<ActiveSpell>(ListCastSpell))
            {
                bool IsTied = string.Equals(TiedSpell.EndsWithSpellPath, EndedSpell.CastSpell.RelativePath, StringComparison.OrdinalIgnoreCase);
                if (IsTied && ListCastSpell.Contains(TiedSpell))
                {
                    End(TiedSpell);
                }
            }
        }

        // Damage took the last temporary Hit Points of the character: the spells it cast that lasted as long as they did end.
        public void EndSpellsWithoutTemporaryHitPoints()
        {
            for (int S = ListCastSpell.Count - 1; S >= 0; S--)
            {
                if (S < ListCastSpell.Count && ListCastSpell[S].EndsWithoutTemporaryHitPoints)
                {
                    End(ListCastSpell[S]);
                }
            }
        }

        // The spells that help the character only while it is badly hurt end for it once it has more Hit Points than that.
        public void EndSpellsAboveHitPoints()
        {
            foreach (ActiveSpell AffectingSpell in new List<ActiveSpell>(ListAffectingSpell))
            {
                bool IsAbove = AffectingSpell.MaximumHitPointsPercent > 0 && Character.CurrentHP * 100 > Character.MaxHP * AffectingSpell.MaximumHitPointsPercent;
                if (IsAbove && ListAffectingSpell.Contains(AffectingSpell))
                {
                    AffectingSpell.SpellUser.ActiveSpells.EndForCreature(AffectingSpell, Character);
                }
            }
        }

        // What the character does with the weapons it holds, as a parry, ends once it no longer holds them as it needs to.
        public void EndSpellsWithoutNeededWeapons()
        {
            foreach (ActiveSpell OwnSpell in new List<ActiveSpell>(ListCastSpell))
            {
                if (!WeaponGrip.Holds(Character, OwnSpell.NeededWeapons) && ListCastSpell.Contains(OwnSpell))
                {
                    End(OwnSpell);
                }
            }
        }

        // The character leaves its stance: what the sheet of the stance gave it ends.
        public void EndSpellsWithStance()
        {
            foreach (ActiveSpell OwnSpell in new List<ActiveSpell>(ListCastSpell))
            {
                if (OwnSpell.LastsWithStance && ListCastSpell.Contains(OwnSpell))
                {
                    End(OwnSpell);
                }
            }
        }

        // The shield of the character is no longer raised: the spells of its own that last with it end.
        public void EndSpellsWithRaisedShield()
        {
            foreach (ActiveSpell OwnSpell in new List<ActiveSpell>(ListCastSpell))
            {
                if (OwnSpell.LastsWithRaisedShield && ListCastSpell.Contains(OwnSpell))
                {
                    End(OwnSpell);
                }
            }
        }

        // True when a spell keeps the condition from forbidding any action to the character.
        public bool LiftsRestrictionsOf(string ConditionName)
        {
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (string.Equals(AffectingSpell.LiftedConditionName, ConditionName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        // How far the spells on the character make each of its melee attacks reach at least. 0 without one.
        public int GetMinimumReachFeet()
        {
            int MinimumReachFeet = 0;
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                MinimumReachFeet = Math.Max(MinimumReachFeet, AffectingSpell.MinimumReachFeet);
            }

            return MinimumReachFeet;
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

        // The resistances the spells give the character, for as long as they last or for a time.
        // How much the spells affecting the character lower each of its resistances: the one that lowers them the most counts.
        public int GetResistanceLoss()
        {
            int GreatestLoss = 0;
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                GreatestLoss = Math.Max(GreatestLoss, AffectingSpell.ResistanceLoss);
            }

            return GreatestLoss;
        }

        public void AddResistances(List<DamageResistance> ListDamageResistance)
        {
            foreach (TimedResistance ActiveResistance in ListTimedResistance)
            {
                foreach (string DamageType in ActiveResistance.DamageTypes.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    ListDamageResistance.Add(new DamageResistance(DamageType, ActiveResistance.Amount, ActiveResistance.ExceptMaterial, false));
                }
            }

            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                foreach (ActiveSpellResistance SpellResistance in AffectingSpell.ListResistance)
                {
                    foreach (string DamageType in SpellResistance.ListDamageType)
                    {
                        ListDamageResistance.Add(new DamageResistance(DamageType, SpellResistance.Amount, SpellResistance.Exceptions, SpellResistance.DoubledAgainstNonmagical));
                    }
                }
            }

            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.TakesGreatestResistance)
                {
                    DamageResistance.RemoveGreatest(ListDamageResistance);
                }
            }
        }

        public void AddTimedModifier(TimedModifier AddedModifier)
        {
            ListTimedModifier.Add(AddedModifier);
        }

        public void AddNextRollModifier(NextRollModifier AddedModifier)
        {
            ListNextRollModifier.Add(AddedModifier);
        }

        // The character made the roll against the opponent, as an attack, or was attacked by it for its AC: the bonuses it had for one such roll are used.
        public void UseNextRollModifiers(string Roll, PlayerCharacter Opponent)
        {
            for (int M = ListNextRollModifier.Count - 1; M >= 0; M--)
            {
                if (ListNextRollModifier[M].CountsFor(Roll, Opponent))
                {
                    ListNextRollModifier.RemoveAt(M);
                }
            }
        }

        public void AddTimedHitPoints(TimedHitPoints AddedHitPoints)
        {
            ListTimedHitPoints.Add(AddedHitPoints);
            Character.Combat.SetTemporaryHitPoints(AddedHitPoints.Amount, false);
        }

        // A share of the same casts replaces the one the character has.
        public void AddCastShare(CastShare AddedShare)
        {
            for (int S = ListCastShare.Count - 1; S >= 0; S--)
            {
                if (ListCastShare[S].CastUser == AddedShare.CastUser && ListCastShare[S].SpellPath == AddedShare.SpellPath)
                {
                    ListCastShare.RemoveAt(S);
                }
            }

            ListCastShare.Add(AddedShare);
        }

        public void RemoveCastShare(CastShare RemovedShare)
        {
            ListCastShare.Remove(RemovedShare);
        }

        // The casts of other creatures that count as its own: those shared with it for a time, then those its master shares with its companion.
        public List<CastShare> GetCastShares()
        {
            List<CastShare> ListActiveShare = new List<CastShare>(ListCastShare);
            PlayerCharacter Master = Character.Combat.Owner;
            if (Master != null)
            {
                foreach (CompanionCastShare MasterShare in Master.Combat.ListCompanionCastShare)
                {
                    if (MasterShare.IsFor(Character))
                    {
                        ListActiveShare.Add(new CastShare(Master, MasterShare.SpellPath, MasterShare.TraitPaths, null, null));
                    }
                }
            }

            return ListActiveShare;
        }

        // True when a lasting spell of another creature counts as one of the character's own.
        public bool SharesCast(ActiveSpell LastingSpell)
        {
            foreach (CastShare ActiveShare in GetCastShares())
            {
                if (ActiveShare.Includes(LastingSpell))
                {
                    return true;
                }
            }

            return false;
        }

        // The traits other creatures share with the character while the casts they come with last, each once.
        public List<Trait> GetSharedTraits()
        {
            List<Trait> ListSharedTrait = new List<Trait>();
            foreach (CastShare ActiveShare in GetCastShares())
            {
                if (ActiveShare.CastUser.ActiveSpells.GetLastingCasts(ActiveShare.SpellPath).Count == 0)
                {
                    continue;
                }

                foreach (Trait SharedTrait in ActiveShare.GetTraits())
                {
                    if (!ListSharedTrait.Contains(SharedTrait))
                    {
                        ListSharedTrait.Add(SharedTrait);
                    }
                }
            }

            return ListSharedTrait;
        }

        public bool HasSharedTrait(string TraitPath)
        {
            foreach (Trait SharedTrait in GetSharedTraits())
            {
                if (string.Equals(SharedTrait.AssetPath, TraitPath, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        // The lasting casts of the spell or action at the path the character made, or shares.
        // The option the last of its lasting casts of the spell holds, as the type of damage of a stance. DefaultChoice without that spell, or without an option.
        public string GetHeldChoice(string SpellPath, string DefaultChoice)
        {
            string HeldChoice = DefaultChoice;
            foreach (ActiveSpell LastingCast in GetLastingCasts(SpellPath))
            {
                if (LastingCast.LastChoice.Length > 0)
                {
                    HeldChoice = LastingCast.LastChoice;
                }
            }

            return HeldChoice;
        }

        public List<ActiveSpell> GetLastingCasts(string SpellPath)
        {
            List<ActiveSpell> ListLastingCast = new List<ActiveSpell>();
            foreach (ActiveSpell OwnSpell in ListCastSpell)
            {
                if (string.Equals(OwnSpell.CastSpell.RelativePath, SpellPath, StringComparison.OrdinalIgnoreCase))
                {
                    ListLastingCast.Add(OwnSpell);
                }
            }

            foreach (CastShare ActiveShare in GetCastShares())
            {
                foreach (ActiveSpell SharedSpell in ActiveShare.CastUser.ActiveSpells.GetCastSpells())
                {
                    if (string.Equals(ActiveShare.SpellPath, SpellPath, StringComparison.OrdinalIgnoreCase) && ActiveShare.Includes(SharedSpell))
                    {
                        ListLastingCast.Add(SharedSpell);
                    }
                }
            }

            return ListLastingCast;
        }

        // The traits lasting spells of the character give it instead of others. ActingSpell: one being cast, or weighed, which takes the place of the casts of the same spell.
        // Null for none.
        public List<SpellTraitSwap> GetTraitSwaps(ActiveSpell ActingSpell)
        {
            List<SpellTraitSwap> ListTraitSwap = new List<SpellTraitSwap>();
            foreach (ActiveSpell OwnSpell in ListCastSpell)
            {
                if (OwnSpell.TraitSwap != null && (ActingSpell == null || OwnSpell.CastSpell.RelativePath != ActingSpell.CastSpell.RelativePath))
                {
                    ListTraitSwap.Add(OwnSpell.TraitSwap);
                }
            }

            if (ActingSpell != null && ActingSpell.SpellUser == Character && ActingSpell.TraitSwap != null)
            {
                ListTraitSwap.Add(ActingSpell.TraitSwap);
            }

            return ListTraitSwap;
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

            for (int S = ListCastShare.Count - 1; S >= 0; S--)
            {
                if (ListCastShare[S].Clock.AdvanceTurn(TurnCreature, AtTurnStart))
                {
                    ListCastShare.RemoveAt(S);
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
            if (ListTimedResistance.Count > 0 || ListTimedModifier.Count > 0 || ListTimedHitPoints.Count > 0 || ListCastShare.Count > 0)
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

        // The timed bonuses, penalties, temporary Hit Points and shares that end with the spell go away.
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

            for (int S = ListCastShare.Count - 1; S >= 0; S--)
            {
                if (ListCastShare[S].EndingSpell == EndedSpell)
                {
                    ListCastShare.RemoveAt(S);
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

        // The spell that grants the character the spell at the path, as its breath of smoke, or as the beacon of an ally it stands beside. Null when none does.
        public ActiveSpell GetGrantingSpell(string SpellPath)
        {
            foreach (ActiveSpell OwnSpell in ListCastSpell)
            {
                if (OwnSpell.GetGrantedAction(SpellPath) != null)
                {
                    return OwnSpell;
                }
            }

            foreach (ActiveSpell AffectingSpell in GetAffectingSpells())
            {
                if (AffectingSpell.SharedGrant != null && AffectingSpell.GetGrantedAction(SpellPath) != null)
                {
                    return AffectingSpell;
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
                ListGrantedCapability.AddRange(OwnSpell.GetGrantedCapabilities());
            }

            foreach (ActiveSpell AffectingSpell in GetAffectingSpells())
            {
                if (AffectingSpell.SharedGrant != null && AffectingSpell.SpellUser != Character)
                {
                    ListGrantedCapability.AddRange(AffectingSpell.GetGrantedCapabilities());
                }
            }

            return ListGrantedCapability;
        }

        // True when a shield of a spell stands before the character by itself.
        public bool HasStandingShield()
        {
            ActiveSpell ShieldSpell = GetSpellShieldSpell();
            return ShieldSpell != null && ShieldSpell.Shield.StandsByItself;
        }

        // The creature that shares its failed saves with the character, among those that save against the same effect. Null for none.
        public PlayerCharacter GetFailedSavePartner(List<PlayerCharacter> ListSavingCreature)
        {
            foreach (PlayerCharacter SavingCreature in ListSavingCreature)
            {
                if (SharesFailedSavesWith(SavingCreature) || SavingCreature.ActiveSpells.SharesFailedSavesWith(Character))
                {
                    return SavingCreature;
                }
            }

            return null;
        }

        // True for a creature the character cast such a spell on.
        private bool SharesFailedSavesWith(PlayerCharacter BoundCreature)
        {
            foreach (ActiveSpell OwnSpell in ListCastSpell)
            {
                if (OwnSpell.SharesFailedSaves && BoundCreature != Character && OwnSpell.ListAffected.Contains(BoundCreature))
                {
                    return true;
                }
            }

            return false;
        }

        // A melee attack against the character was lost to its flat check: the spells on it act on the attacker, as scarves that hold its weapon.
        public void PlayStoppedAttackMoments(Skirmish Fight, PlayerCharacter Attacker)
        {
            foreach (ActiveSpell AffectingSpell in new List<ActiveSpell>(ListAffectingSpell))
            {
                if (AffectingSpell.SourceCastableSpell.HasSkillsForMoment(LifeSimRequirement.SpellStopsAttackRequirementName))
                {
                    AffectingSpell.SourceCastableSpell.ApplyMoment(Fight, AffectingSpell, Attacker, LifeSimRequirement.SpellStopsAttackRequirementName, true);
                }
            }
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

        // The spells that affect the character act on its Strike at one of the moments of the Strike, as its feats do, and so does the spell that has it make the Strike,
        // even one that doesn't last.
        public void PlayStrikeMoment(Skirmish Fight, PlayerCharacter Target, StrikeRoll Roll, string MomentRequirementName)
        {
            ActiveSpell MakingSpell = Roll.MakingSpell;
            if (MakingSpell != null && MakingSpell.ActsOnTargetStrikes && !ListAffectingSpell.Contains(MakingSpell))
            {
                MakingSpell.SourceCastableSpell.PlayStrikeMoment(Fight, MakingSpell, Target, Roll, MomentRequirementName);
            }

            foreach (ActiveSpell AffectingSpell in new List<ActiveSpell>(ListAffectingSpell))
            {
                // One of the spells can end another, or itself once it did what it does.
                if (AffectingSpell.ActsOnTargetStrikes && AffectingSpell.ActsOnStrikesWith(Roll.Weapon) && ListAffectingSpell.Contains(AffectingSpell))
                {
                    AffectingSpell.SourceCastableSpell.PlayStrikeMoment(Fight, AffectingSpell, Target, Roll, MomentRequirementName);
                }
            }
        }

        // True when a spell lays bare what conceals the character: attacks against it ignore its concealment, as while a trail of light follows it.
        public bool NegatesConcealment()
        {
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.NegatesConcealment)
                {
                    return true;
                }
            }

            return false;
        }

        // True when a lasting spell of this path, by its user or on both, binds the character and the other creature.
        public bool IsBoundWith(PlayerCharacter OtherCreature, string SpellPath)
        {
            List<ActiveSpell> ListBindingSpell = new List<ActiveSpell>(ListCastSpell);
            ListBindingSpell.AddRange(ListAffectingSpell);
            foreach (ActiveSpell BindingSpell in ListBindingSpell)
            {
                bool BindsOther = BindingSpell.SpellUser == OtherCreature || BindingSpell.ListAffected.Contains(OtherCreature);
                if (BindsOther && BindingSpell.CastSpell.RelativePath == SpellPath)
                {
                    return true;
                }
            }

            return false;
        }

        // True when a spell on the character shows it clearly to the observer, whatever the light and what conceals it, as to the hunter that marked it.
        public bool IsShownTo(PlayerCharacter Observer)
        {
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.ShowsCreatureTo(Observer))
                {
                    return true;
                }
            }

            return false;
        }

        // How many degrees lower the spells on the character have its cover count against attacks.
        public int GetCoverDegreesRemoved()
        {
            int DegreesRemoved = 0;
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                DegreesRemoved = Math.Max(DegreesRemoved, AffectingSpell.CoverDegreesRemoved);
            }

            return DegreesRemoved;
        }

        // How much lower the DC of the flat check the condition asks to cast a spell is.
        public int GetCastCheckReduction(string ConditionName)
        {
            int HighestReduction = 0;
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.EasedCastCondition == ConditionName)
                {
                    HighestReduction = Math.Max(HighestReduction, AffectingSpell.CastCheckReduction);
                }
            }

            return HighestReduction;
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
        // reach, which only a creature merged with it lengthens, and a spell that makes creatures grow gives one only to those smaller than the size it gives.
        public int GetReachBonusFeet(Weapon Attack)
        {
            int BestBonus = 0;
            CharacterAncestry.CharacterSizes OwnSize = Character.CreatureSize.GetOwnSize();
            bool HasForm = Character.BattleForm.HasForm();
            if (HasForm)
            {
                OwnSize = Character.BattleForm.GetSizeOr(OwnSize);
            }
            else
            {
                BestBonus = Character.CreatureSize.GetPassiveReachFeet();
                OwnSize = Character.CreatureSize.GetPassiveSize(OwnSize);
            }

            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if ((AffectingSpell.GivesSize && AffectingSpell.Size <= OwnSize) || (HasForm && AffectingSpell.Meld == null))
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

        // The size of its battle form once a creature merged with it makes it grow (UserMeld). Other spells don't change the size of a form.
        public CharacterAncestry.CharacterSizes GetGrownFormSize(CharacterAncestry.CharacterSizes FormSize)
        {
            CharacterAncestry.CharacterSizes GrownSize = FormSize;
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.Meld != null && AffectingSpell.GivesSize && AffectingSpell.Size > GrownSize)
                {
                    GrownSize = AffectingSpell.Size;
                }
            }

            return GrownSize;
        }

        // The size of the character once its spells made it grow.
        public CharacterAncestry.CharacterSizes GetGrownSize(CharacterAncestry.CharacterSizes OwnSize)
        {
            CharacterAncestry.CharacterSizes GrownSize = Character.CreatureSize.GetPassiveSize(OwnSize);
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.GivesSize && AffectingSpell.Size > GrownSize)
                {
                    GrownSize = AffectingSpell.Size;
                }
            }

            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.ShrinksSize && AffectingSpell.Size < GrownSize)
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

        // The spells that affect the character add their passive bonuses to those of its traits and feats, and those it cast what they give their user.
        public void ApplyPassiveBonuses()
        {
            Character.UnarmedAttacks.ImproveFist();
            Character.UnarmedAttacks.ReplaceFist();
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.ChangesPassiveBonuses)
                {
                    AffectingSpell.SourceCastableSpell.ApplyPassiveBonuses(AffectingSpell, Character);
                }
            }

            foreach (ActiveSpell OwnSpell in ListCastSpell)
            {
                if (OwnSpell.ChangesUserPassiveBonuses)
                {
                    OwnSpell.SourceCastableSpell.ApplyUserPassiveBonuses(OwnSpell);
                }
            }
        }

        // The traits the spells that affect the character give a spell it casts.
        public void AddCastTraits(List<string> ListSpellTraitPath)
        {
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                foreach (ActiveSpellCastTrait CastTrait in AffectingSpell.ListCastTrait)
                {
                    CastTrait.AddTo(ListSpellTraitPath);
                }
            }
        }

        // Once a spell the character cast starts or ends, the bonuses of the character are worked out again if the spell gives it some.
        private void RefreshSpellUser(ActiveSpell ChangedSpell)
        {
            if (ChangedSpell.ChangesUserPassiveBonuses)
            {
                Character.RefreshPassiveBonuses();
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

        // The spells the character cast that still last know what it casts next, spells and actions alike.
        public void NoteUserCast(Spell CastSpell)
        {
            foreach (ActiveSpell OwnSpell in ListCastSpell)
            {
                OwnSpell.ListUserCastPath.Add(CastSpell.RelativePath);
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
                    if (MomentContext.Outcome.CastRankResistanceTypes.Length > 0)
                    {
                        GiveCastRankResistance(Fight, OwnSpell, MomentContext.Outcome.CastRankResistanceTypes, CastingSpellContext.CastRank);
                    }

                    if (MomentContext.Outcome.SustainsSpell && Character.Combat.CombatEncounter != null)
                    {
                        Character.Combat.CombatEncounter.SustainWithoutAction(OwnSpell);
                    }

                    string EndsSpellWhen = MomentContext.Outcome.EndsSpellWhen;
                    if (EndsSpellWhen.Length > 0 && FightRoll.ConditionMatches(EndsSpellWhen, StrikeDegree.Success))
                    {
                        EndSpell(OwnSpell);
                    }
                }
            }
        }

        private void GiveCastRankResistance(Skirmish Fight, ActiveSpell OwnSpell, string DamageTypes, int CastRank)
        {
            foreach (PlayerCharacter AffectedCreature in OwnSpell.ListAffected)
            {
                SpellClock Clock = new SpellClock(SpellClock.ClockEnds.SpellUserTurnStart, 1, AffectedCreature, Character, Fight);
                AffectedCreature.ActiveSpells.AddTimedResistance(new TimedResistance(DamageTypes, CastRank, string.Empty, Clock));
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(AffectedCreature).AddText(" gains resistance ").AddNumber(CastRank).AddText(" to " + DamageTypes.ToLowerInvariant() + "."));
            }
        }

        // The character tumbled past the creature or leapt over it: the spells it cast that wait for that act on the creature.
        public void PlayPassingMoments(Skirmish Fight, PlayerCharacter PassedCreature)
        {
            foreach (ActiveSpell OwnSpell in new List<ActiveSpell>(ListCastSpell))
            {
                if (OwnSpell.ActsOnUserPassing && ListCastSpell.Contains(OwnSpell))
                {
                    OwnSpell.SourceCastableSpell.ApplyMoment(Fight, OwnSpell, PassedCreature, LifeSimRequirement.SpellUserPassesCreatureRequirementName, false);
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

        // The spells whose being departs as the turn of the character ends.
        public List<ActiveSpell> GetDepartingSpells()
        {
            List<ActiveSpell> ListDepartingSpell = new List<ActiveSpell>();
            foreach (ActiveSpell OwnSpell in ListCastSpell)
            {
                if (OwnSpell.IsBeingDeparting() && !OwnSpell.Being.HasStartedDeparture)
                {
                    ListDepartingSpell.Add(OwnSpell);
                }
            }

            return ListDepartingSpell;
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

            foreach (ActiveSpell AffectingSpell in GetAffectingSpells())
            {
                if (AffectingSpell.EndsWithFallenCreature)
                {
                    AffectingSpell.SpellUser.ActiveSpells.EndSpell(AffectingSpell);
                }
            }
        }

        // True while a spell of the character gives it a new turn after each of its turns.
        public bool KeepsTurn()
        {
            foreach (ActiveSpell OwnSpell in ListCastSpell)
            {
                if (OwnSpell.KeepsTurn)
                {
                    return true;
                }
            }

            return false;
        }

        // A turn of the character starts: it rolls the d20 its spells keep for one of its checks. One it didn't use ends the spell. The computer uses a good one.
        public void RollKeptDice(Skirmish Fight)
        {
            foreach (ActiveSpell AffectingSpell in GetAffectingSpells())
            {
                SpellKeptRoll KeptRoll = AffectingSpell.KeptRoll;
                if (KeptRoll == null)
                {
                    continue;
                }

                if (!KeptRoll.StartTurn(RandomHelper.Next(20) + 1))
                {
                    AffectingSpell.SpellUser.ActiveSpells.EndForCreature(AffectingSpell, Character);
                    continue;
                }

                Fight.ReportOutcome(new CombatLogLine().AddCombatant(Character).AddText(" keeps a ").AddNumber(KeptRoll.Natural).AddText(" for one of its checks (")
                    .AddAction(AffectingSpell.CastSpell.Name).AddText(")."));
                KeptRoll.IsArmed = KeptRoll.Natural >= LeastKeptRollAI && OverworldEncounter.GetManualUser(Character) == null;
            }
        }

        // On its turn, a spell can twist fate once between the character and the other creature. Returns whether it did.
        public bool UseTurnFate(PlayerCharacter Opponent)
        {
            OverworldEncounter Encounter = Character.Combat.CombatEncounter;
            if (Encounter == null || Opponent == null || Opponent == Character || Encounter.Fight.Acting != Character)
            {
                return false;
            }

            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.TurnFate != null && AffectingSpell.ListAffected.Contains(Opponent) && AffectingSpell.TurnFate.Use(Character, Encounter.Fight.Round))
                {
                    return true;
                }
            }

            return false;
        }

        // Ends every lasting spell of that path the character cast, as a rage it spends.
        public void EndOwnSpells(string SpellPath)
        {
            foreach (ActiveSpell OwnSpell in new List<ActiveSpell>(GetCastSpells()))
            {
                if (string.Equals(OwnSpell.CastSpell.RelativePath, SpellPath, StringComparison.OrdinalIgnoreCase))
                {
                    EndSpell(OwnSpell);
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
                AffectedCreature.Combat.SetTemporaryHitPoints(Math.Min(AffectedCreature.Combat.TempHP, AffectingSpell.KeptTemporaryHitPoints), false);
            }

            if (AffectingSpell.HoldsConditions)
            {
                ReleaseSpellConditions(AffectedCreature, AffectingSpell);
            }

            AffectedCreature.Afflictions.ReleaseSpell(AffectingSpell);
            GrantEndImmunity(AffectingSpell, AffectedCreature);
            if (AffectingSpell.Meld != null)
            {
                AffectingSpell.Meld.End(AffectingSpell, AffectedCreature);
            }

            foreach (LightCondition GivenCondition in AffectingSpell.ListLightCondition)
            {
                GivenCondition.End(AffectedCreature);
            }

            foreach (string ConditionName in AffectingSpell.ListConditionAside)
            {
                AffectedCreature.Combat.ReturnConditionAside(ConditionName);
            }

            if (AffectedCreature.Combat.DeceivingSpell == AffectingSpell)
            {
                AffectedCreature.Combat.DeceivingSpell = null;
            }

            if (AffectingSpell.TakesMinion && AffectedCreature.Combat.Owner == AffectingSpell.SpellUser)
            {
                AffectingSpell.SpellUser.Companions.ForgetOrdersOf(AffectedCreature);
                AffectedCreature.Combat.Owner = null;
            }

            if (AffectingSpell.KeepsCompanionAway || AffectingSpell.HoldsCreatureInside)
            {
                BringBack(AffectingSpell, AffectedCreature);
            }
        }

        // A creature the spell kept out of the way comes back beside the spell user: a companion joins the fight of its master again.
        private static void BringBack(ActiveSpell EndedSpell, PlayerCharacter ReturningCreature)
        {
            PlayerCharacter SpellUser = EndedSpell.SpellUser;
            OverworldEncounter Encounter = SpellUser.Combat.CombatEncounter;
            if (EndedSpell.HoldsCreatureInside)
            {
                ReturningCreature.Combat.HiddenFromBattle = false;
                if (Encounter != null && ReturningCreature != SpellUser && ReturningCreature.Combat.CombatEncounter == Encounter)
                {
                    Encounter.Fight.Spells.BringBeside(SpellUser, ReturningCreature);
                }

                return;
            }

            // Outside a fight, a companion comes back by itself (CharacterCompanions.UpdatePresence).
            CharacterCompanion ReturningCompanion = SpellUser.Companions.GetCompanionOfCreature(ReturningCreature);
            if (Encounter != null && ReturningCompanion != null && ReturningCreature.Combat.CombatEncounter == null)
            {
                Encounter.BringCompanion(ReturningCompanion, 0, string.Empty);
            }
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
        public void AdvanceRound()
        {
            if (Character.Combat.HasFlag(ConditionRules.OutOfTimeFlag))
            {
                return;
            }

            for (int S = ListCastSpell.Count - 1; S >= 0; S--)
            {
                if (!IsDurationKept(ListCastSpell[S]))
                {
                    PassRound(ListCastSpell[S]);
                }
            }

            foreach (ActiveSpell AffectingSpell in new List<ActiveSpell>(ListAffectingSpell))
            {
                if (AffectingSpell.SpellUser != Character && AffectingSpell.GetTurnKeeper() == Character && !IsDurationKept(AffectingSpell))
                {
                    PassRound(AffectingSpell);
                }
            }
        }

        // True while another spell of the fight feeds this one, whose round doesn't pass.
        private bool IsDurationKept(ActiveSpell PassingSpell)
        {
            // The departure of its being ends it, which takes longer than a round in a real-time fight.
            if (PassingSpell.IsBeingDeparting())
            {
                return true;
            }

            if (Character.Combat.CombatEncounter == null)
            {
                return false;
            }

            foreach (PlayerCharacter Combatant in Character.Combat.CombatEncounter.Fight.Bodies)
            {
                foreach (ActiveSpell FeedingSpell in Combatant.ActiveSpells.ListCastSpell)
                {
                    if (FeedingSpell.DurationKeeping != null && FeedingSpell.DurationKeeping.Keeps(FeedingSpell, PassingSpell))
                    {
                        return true;
                    }
                }
            }

            return false;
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
                if (OwnSpell.OutlastsFight() && !OwnSpell.HoldsPlace() && !OwnSave.IsOver())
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

        // True when a spell keeps the need from growing.
        public bool KeepsNeedSteady(LifeNeeds Need)
        {
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.ListSteadyNeed.Contains(Need))
                {
                    return true;
                }
            }

            return false;
        }

        // The most comfort a spell adds to a bed.
        public int GetSleepComfort()
        {
            int Comfort = 0;
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                Comfort = Math.Max(Comfort, AffectingSpell.SleepComfort);
            }

            return Comfort;
        }

        // How fast the character goes on foot, as RoadPace is what the ground lets it. The best spell counts, and none does in a fight.
        public float GetOverlandPace(float RoadPace)
        {
            float BestPace = RoadPace;
            if (Character.Combat.CombatEncounter != null)
            {
                return BestPace;
            }

            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.OverlandPace != null)
                {
                    BestPace = Math.Max(BestPace, AffectingSpell.OverlandPace.GetPace(RoadPace));
                }
            }

            return BestPace;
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

            foreach (ActiveSpell OwnSpell in new List<ActiveSpell>(ListCastSpell))
            {
                if (!OwnSpell.FollowTraces())
                {
                    End(OwnSpell);
                }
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
            if (ConditionRules.IgnoresBonuses(Character, Kind))
            {
                return 0;
            }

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
            Best = Math.Max(Best, GetNextRollBonus(Kind, Roll, Opponent));
            if (Kind == "Circumstance" && Roll == RollNames.Attack && Opponent != null)
            {
                Best = Math.Max(Best, ConditionRules.GetAttackerCircumstanceBonus(Character, Opponent));
            }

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

        private int GetNextRollBonus(string Kind, string Roll, PlayerCharacter Opponent)
        {
            int Best = 0;
            foreach (NextRollModifier ActiveModifier in ListNextRollModifier)
            {
                if (ActiveModifier.Modifier.Kind == Kind && ActiveModifier.CountsFor(Roll, Opponent))
                {
                    Best = Math.Max(Best, ActiveModifier.Modifier.Value);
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
                // An ally that shares the mark isn't marked.
                if (Opponent.ActiveSpells.SharesCast(MarkingSpell))
                {
                    continue;
                }

                foreach (ActiveSpellMarkModifier MarkModifier in MarkingSpell.ListMarkModifier)
                {
                    ActiveSpellModifier SpellModifier = MarkModifier.Modifier;
                    if (SpellModifier.Kind == Kind && SpellModifier.Value > Best && BattleCondition.Listed(SpellModifier.Rolls, Roll)
                        && MarkModifier.Helps(MarkingSpell, Character))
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

        // True when a sense of the character, its own or one a spell gives it, tells it where the creature is. PreciseOnly leaves out the imprecise senses.
        public bool SensesCreature(PlayerCharacter Creature, bool PreciseOnly)
        {
            foreach (ActiveSpellSense OwnSense in Character.Combat.ListPassiveSense)
            {
                if ((OwnSense.IsPrecise || !PreciseOnly) && OwnSense.Senses(Character, Creature))
                {
                    return true;
                }
            }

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

        // How much higher the character's status and circumstance bonuses to a check with the skill are against the opponent than against any other creature.
        public int GetExtraSkillBonusAgainst(string SkillName, PlayerCharacter Opponent)
        {
            return GetExtraSkillBonusAgainst("Status", SkillName, Opponent) + GetExtraSkillBonusAgainst("Circumstance", SkillName, Opponent) - GetExtraSkillPenaltyAgainst(SkillName, Opponent);
        }

        // How much worse the character's status penalty to a check with the skill is against the opponent than against any other creature.
        private int GetExtraSkillPenaltyAgainst(string SkillName, PlayerCharacter Opponent)
        {
            int PenaltyAgainst = Math.Max(GetPenaltyAgainst("Skill", Opponent), GetPenaltyAgainst(SkillName, Opponent));
            return Math.Max(0, PenaltyAgainst - Character.Combat.StatusPenalty(SkillName));
        }

        // The worst status penalty the spells affecting the character, and those it cast that bind it too, give to the roll against the opponent. 0 when none does.
        public int GetPenaltyAgainst(string Roll, PlayerCharacter Opponent)
        {
            int Worst = 0;
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                foreach (ActiveSpellPenaltyAgainst GivenPenalty in AffectingSpell.ListPenaltyAgainst)
                {
                    if (GivenPenalty.Value > Worst && GivenPenalty.Hinders(AffectingSpell, Character, Opponent, Roll))
                    {
                        Worst = GivenPenalty.Value;
                    }
                }
            }

            foreach (ActiveSpell OwnSpell in ListCastSpell)
            {
                foreach (ActiveSpellPenaltyAgainst GivenPenalty in OwnSpell.ListPenaltyAgainst)
                {
                    if (GivenPenalty.Value > Worst && GivenPenalty.HindersSpellUser(OwnSpell, Opponent, Roll))
                    {
                        Worst = GivenPenalty.Value;
                    }
                }
            }

            return Worst;
        }

        private int GetExtraSkillBonusAgainst(string Kind, string SkillName, PlayerCharacter Opponent)
        {
            int UsualBonus = Math.Max(GetBonus(Kind, "Skill"), GetBonus(Kind, SkillName));
            int BonusAgainst = Math.Max(GetBonusAgainst(Kind, "Skill", Opponent), GetBonusAgainst(Kind, SkillName, Opponent));
            return Math.Max(0, BonusAgainst - UsualBonus);
        }

        // How much higher the character's bonus of the kind to a roll, or to its Armor Class, is against the opponent than against any other creature.
        public int GetExtraBonusAgainst(string Kind, string Roll, PlayerCharacter Opponent)
        {
            return Math.Max(0, GetBonusAgainst(Kind, Roll, Opponent) - GetBonus(Kind, Roll));
        }

        // True when a spell of the character at the path, or one it shares, lasts that was cast at the target, as the prey it hunts.
        public bool HasCastAt(string SpellPath, PlayerCharacter Target)
        {
            foreach (ActiveSpell LastingSpell in GetLastingCasts(SpellPath))
            {
                if (LastingSpell.IsCastAt(SpellPath, Target))
                {
                    return true;
                }
            }

            return false;
        }

        // True while a cast of the spell, from any creature, affects the character.
        public bool IsAffectedBy(string SpellPath)
        {
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.CastSpell.RelativePath == SpellPath)
                {
                    return true;
                }
            }

            return false;
        }

        // The DC of the flat check that ends a persistent damage of the type: the lowest its own endurance and the spells affecting the character give, never above the usual one.
        public int GetPersistentCheckDifficulty(string DamageType, int UsualDifficulty)
        {
            int Difficulty = UsualDifficulty;
            foreach (PersistentTolerance OwnTolerance in Character.Combat.ListPersistentTolerance)
            {
                if (DamageTypeGroups.CoversAny(OwnTolerance.DamageTypes, DamageType))
                {
                    Difficulty = Math.Min(Difficulty, OwnTolerance.DifficultyClass);
                }
            }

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

        // The DC of that flat check when the character has effective help.
        public int GetHelpedPersistentDifficulty(string DamageType, int UsualDifficulty)
        {
            int Difficulty = UsualDifficulty;
            foreach (PersistentTolerance OwnTolerance in Character.Combat.ListPersistentTolerance)
            {
                if (DamageTypeGroups.CoversAny(OwnTolerance.DamageTypes, DamageType))
                {
                    Difficulty = Math.Min(Difficulty, OwnTolerance.HelpedDifficultyClass);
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
                        if (!RollFortune.Lasts)
                        {
                            AffectingSpell.SpellUser.ActiveSpells.EndForCreature(AffectingSpell, Character);
                        }

                        return true;
                    }
                }
            }

            return false;
        }

        // What the d20 of a roll counts for under the spells that limit it, once its fortune and its misfortune are settled.
        public int LimitNatural(string RollName, int Natural)
        {
            int LimitedNatural = Natural;
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.KeptRoll != null && AffectingSpell.KeptRoll.IsArmed)
                {
                    LimitedNatural = AffectingSpell.KeptRoll.Use();
                }

                foreach (SpellRollLimit RollLimit in AffectingSpell.ListRollLimit)
                {
                    if (RollNames.Includes(RollLimit.Rolls, RollName))
                    {
                        LimitedNatural = RollLimit.GetNatural(LimitedNatural);
                    }
                }
            }

            if (LimitedNatural != Natural)
            {
                FightRoll.ReportFortune(Character, new CombatLogLine().AddText("Fate: the ").AddNumber(Natural).AddText(" of ").AddCombatant(Character).AddText(" counts as ")
                    .AddNumber(LimitedNatural).AddText("."));
            }

            return LimitedNatural;
        }

        // Whether the character rolls its damage dice twice, and which roll it keeps. A fortune and a misfortune cancel each other.
        public SpellDamageLuck GetDamageLuck()
        {
            bool IsBetter = false;
            bool IsWorse = false;
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                IsBetter |= AffectingSpell.DamageLuck == SpellDamageLuck.Better;
                IsWorse |= AffectingSpell.DamageLuck == SpellDamageLuck.Worse;
            }

            if (IsBetter == IsWorse)
            {
                return SpellDamageLuck.None;
            }

            if (IsBetter)
            {
                return SpellDamageLuck.Better;
            }

            return SpellDamageLuck.Worse;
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

        // The character failed a roll whose d20 shows the number of a spell on it: it rolls again with its reaction, a fortune that ends the spell. Outside a fight,
        // it always has that reaction. Null when no spell has it roll again.
        public SpellReroll RerollNumber(string RollName, int Natural)
        {
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.RerolledNumber != Natural || !RollNames.Includes(AffectingSpell.RerolledRolls, RollName))
                {
                    continue;
                }

                OverworldEncounter Encounter = Character.Combat.CombatEncounter;
                if (Encounter != null && !Encounter.Fight.SpendReaction(Character, AffectingSpell.CastSpell.Name))
                {
                    continue;
                }

                int SecondNatural = RandomHelper.Next(20) + 1;
                FightRoll.ReportFortune(Character, new CombatLogLine().AddCombatant(Character).AddText(" rolls again with ").AddAction(AffectingSpell.CastSpell.Name).AddText(": ")
                    .AddNumber(Natural).AddText(" becomes ").AddNumber(SecondNatural).AddText("."));
                bool IsCriticalFailure = AffectingSpell.RerollRepeatFails && SecondNatural == Natural;
                AffectingSpell.SpellUser.ActiveSpells.EndForCreature(AffectingSpell, Character);
                return new SpellReroll(SecondNatural, IsCriticalFailure);
            }

            return null;
        }

        // The spell links its user and the creatures it affects: the same spell ends for each of them, whoever cast it.
        public static void EndLinksWith(ActiveSpell NewSpell)
        {
            List<PlayerCharacter> ListLinkedCreature = new List<PlayerCharacter>(NewSpell.ListAffected);
            ListLinkedCreature.Add(NewSpell.SpellUser);
            foreach (PlayerCharacter LinkedCreature in ListLinkedCreature)
            {
                List<ActiveSpell> ListLinkingSpell = new List<ActiveSpell>(LinkedCreature.ActiveSpells.ListCastSpell);
                ListLinkingSpell.AddRange(LinkedCreature.ActiveSpells.ListAffectingSpell);
                foreach (ActiveSpell LinkingSpell in ListLinkingSpell)
                {
                    if (LinkingSpell.CastSpell.RelativePath == NewSpell.CastSpell.RelativePath && LinkingSpell.SpellUser.ActiveSpells.IsLasting(LinkingSpell))
                    {
                        LinkingSpell.SpellUser.ActiveSpells.EndSpell(LinkingSpell);
                    }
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
                    CountRoll(AffectingSpell);
                }
            }
        }

        // The character made one of the rolls the spell lasts for, which ends it for the character after the last one.
        private void CountRoll(ActiveSpell AffectingSpell)
        {
            AffectingSpell.RollsLeft--;
            if (AffectingSpell.RollsLeft <= 0)
            {
                AffectingSpell.SpellUser.ActiveSpells.EndForCreature(AffectingSpell, Character);
            }
        }

        // Once the character tried the action, the spells that last until it does, as a grasp that makes its next Escape harder, end for it.
        public void EndSpellsForAction(string ActionName)
        {
            foreach (ActiveSpell AffectingSpell in new List<ActiveSpell>(ListAffectingSpell))
            {
                if (BattleCondition.Listed(AffectingSpell.EndsAfterRolls, ActionName) && ListAffectingSpell.Contains(AffectingSpell))
                {
                    CountRoll(AffectingSpell);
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

        public void AddAfflictionCaresTo(List<AfflictionCare> ListCare, Affliction Asset)
        {
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                foreach (AfflictionCare GivenCare in AffectingSpell.ListAfflictionCare)
                {
                    if (GivenCare.IsFor(Asset))
                    {
                        ListCare.Add(GivenCare);
                    }
                }
            }
        }

        // The best bonus of the kind, such as Status, that the spells affecting the character give to the roll. 0 when none does.
        public int GetBonus(string Kind, string Roll)
        {
            if (ConditionRules.IgnoresBonuses(Character, Kind))
            {
                return 0;
            }

            int Best = Math.Max(GetTimedBonus(Kind, Roll, null), Character.Combat.GetPassiveRollBonus(Kind, Roll));
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.KeptRoll != null && Kind == "Status")
                {
                    Best = Math.Max(Best, AffectingSpell.KeptRoll.GetBonus(Roll));
                }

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
            if (ConditionRules.IgnoresBonuses(Character, Kind))
            {
                return 0;
            }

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
            return Math.Max(GetBonus("Status", "Skill"), GetBonus("Status", SkillName)) + Math.Max(GetBonus("Circumstance", "Skill"), GetBonus("Circumstance", SkillName))
                + Math.Max(GetRaisedRankBonus(SkillName), GetMythicBonus(SkillName, Character.Combat.GetProficiencyBonus(SkillName)));
        }

        // The rank the character has with the skill once the spells on it count: one more than its own while it remembers another life, or the one a spell gives.
        public Proficiency.ProficiencyRanks GetRaisedSkillRank(string SkillPath, Proficiency.ProficiencyRanks OwnRank)
        {
            Proficiency.ProficiencyRanks BestRank = OwnRank;
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                bool RaisesRank = AffectingSpell.RaisedSkillPath.Length > 0 && AffectingSpell.RaisedSkillPath == SkillPath && OwnRank < AffectingSpell.RaisedSkillMaximumRank;
                if (RaisesRank && OwnRank + 1 > BestRank)
                {
                    BestRank = OwnRank + 1;
                }

                Proficiency.ProficiencyRanks GivenRank;
                if (AffectingSpell.DicGivenRankBySkillPath.TryGetValue(SkillPath, out GivenRank) && GivenRank > BestRank)
                {
                    BestRank = GivenRank;
                }
            }

            return BestRank;
        }

        // What that rank adds to the modifier the character has with the skill.
        private int GetRaisedRankBonus(string SkillPath)
        {
            Proficiency.ProficiencyRanks OwnRank = Character.Combat.GetOwnSkillRank(SkillPath);
            Proficiency.ProficiencyRanks RaisedRank = GetRaisedSkillRank(SkillPath, OwnRank);
            if (RaisedRank == OwnRank)
            {
                return 0;
            }

            if (OwnRank == Proficiency.ProficiencyRanks.None)
            {
                return Character.Level + PracticeMath.RankBonus(RaisedRank) - Character.Combat.GetUntrainedBonus(SkillPath);
            }

            return PracticeMath.RankBonus(RaisedRank) - PracticeMath.RankBonus(OwnRank);
        }

        // True when a natural 1 doesn't lower the result of the roll (RollNames).
        public bool SteadiesRoll(string RollName)
        {
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.SteadiedRolls.Length > 0 && RollNames.Includes(AffectingSpell.SteadiedRolls, RollName))
                {
                    return true;
                }
            }

            return false;
        }

        // What the bonuses to some checks of the skill alone, as the Athletics checks of attacks, add to those the character has for every check of it (GetSkillBonus).
        public int GetExtraSkillBonus(string SkillName, List<string> ListCheckName)
        {
            return GetExtraSkillBonus("Status", SkillName, ListCheckName) + GetExtraSkillBonus("Circumstance", SkillName, ListCheckName);
        }

        private int GetExtraSkillBonus(string Kind, string SkillName, List<string> ListCheckName)
        {
            int SkillBonus = Math.Max(GetBonus(Kind, "Skill"), GetBonus(Kind, SkillName));
            int CheckBonus = SkillBonus;
            foreach (string CheckName in ListCheckName)
            {
                CheckBonus = Math.Max(CheckBonus, GetBonus(Kind, CheckName));
            }

            return CheckBonus - SkillBonus;
        }

        // The best status bonus and the best circumstance bonus the spells affecting the character give to Perception.
        public int GetPerceptionBonus()
        {
            return GetBonus("Status", "Perception") + GetBonus("Circumstance", "Perception") + GetMythicBonus(RollNames.Perception, Character.Combat.GetProficiencyBonus(RollNames.Perception));
        }

        // The best status bonus to Speed, from the character's actions, from the terrain it favors or from the spells affecting it.
        public int GetStatusSpeedBonusFeet()
        {
            int OwnBonusFeet = Math.Max(Character.Combat.StatusSpeedBonusFeet, Character.Combat.WildSkills.GetSpeedBonusFeet());
            return Math.Max(Math.Max(OwnBonusFeet, Character.Combat.GetWoundedSpeedBonusFeet()), GetBonus("Status", "Speed"));
        }

        // The extra feet per foot moved that difficult terrain doesn't cost the character: the most one of its spells gives.
        public int GetIgnoredMoveCost()
        {
            int MoveCost = 0;
            foreach (ActiveSpell AffectingSpell in GetAffectingSpells())
            {
                MoveCost = Math.Max(MoveCost, AffectingSpell.IgnoredMoveCost);
            }

            return MoveCost;
        }

        // How far a spell lets the character Leap. 0 when none does.
        public int GetLeapFeet()
        {
            int LeapFeet = 0;
            foreach (ActiveSpell AffectingSpell in GetAffectingSpells())
            {
                LeapFeet = Math.Max(LeapFeet, AffectingSpell.LeapFeet);
            }

            return LeapFeet;
        }

        // The spell that lets the character pass through the space of an enemy, when it hasn't yet this round. Null when there is none.
        public ActiveSpell GetCrossingSpell(int Round)
        {
            foreach (ActiveSpell AffectingSpell in GetAffectingSpells())
            {
                if (AffectingSpell.CrossesSpaces && AffectingSpell.CrossedRound != Round)
                {
                    return AffectingSpell;
                }
            }

            return null;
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
                    if (SaveEffect.HasTraitName(ListEffectTrait, SaveModifier.TraitPath))
                    {
                        Bonus = Math.Max(Bonus, SaveModifier.Modifier);
                        Penalty = Math.Min(Penalty, SaveModifier.Modifier);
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
        public int GetVisibilityCheck(PlayerCharacter Observer, bool Moving, bool IgnoreConcealment, bool InBrightLight, bool Hiding)
        {
            int Difficulty = 0;
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if ((Hiding && AffectingSpell.LeavesLocationObvious) || TrueSight.SeesThrough(Observer, Character, AffectingSpell))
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

        // Ends the spells on the character whose creature completed a hostile action, for every creature they affect.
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

                if (AffectingSpell.SharesVision && AffectingSpell.GetSharedVision() > BestVision)
                {
                    BestVision = AffectingSpell.GetSharedVision();
                }
            }

            // Its user sees through the eyes of the others too.
            foreach (ActiveSpell OwnSpell in ListCastSpell)
            {
                if (OwnSpell.SharesVision && OwnSpell.GetSharedVision() > BestVision)
                {
                    BestVision = OwnSpell.GetSharedVision();
                }
            }

            return BestVision;
        }

        // The vision the character has without what others share with it: that of its own eyes, or a better one a spell gives them.
        public CreatureVision.Visions GetOwnVision()
        {
            CreatureVision.Visions BestVision = Character.Combat.Vision;
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.Vision > BestVision)
                {
                    BestVision = AffectingSpell.Vision;
                }
            }

            return BestVision;
        }

        // The skills and the Lores the spells on the character give it a rank in.
        public List<string> GetGivenSkillPaths()
        {
            List<string> ListSkillPath = new List<string>();
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                ListSkillPath.AddRange(AffectingSpell.DicGivenRankBySkillPath.Keys);
            }

            return ListSkillPath;
        }

        // True for a companion a spell keeps out of the world.
        public bool IsKeptAway()
        {
            foreach (ActiveSpell AffectingSpell in ListAffectingSpell)
            {
                if (AffectingSpell.KeepsCompanionAway)
                {
                    return true;
                }
            }

            return false;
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
        public bool HasConcealingZoneCovering(PlayerCharacter Creature, PlayerCharacter Observer)
        {
            foreach (ActiveSpell OwnSpell in ListCastSpell)
            {
                foreach (SpellZone OwnZone in OwnSpell.ListZone)
                {
                    if (OwnZone.Conceals && OwnZone.Covers(Creature) && !IllusionExamination.IsDisbelieved(OwnSpell, Observer))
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
