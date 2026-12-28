using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Casts a spell during an encounter, with the actions the capability spends on it. A spell that targets several creatures is cast at the ones the player chose,
    /// the target of the maneuver first; without a choice, the AI adds the nearest ones it would aim the spell at. It also names what the player didn't (SpellNamingAI).
    /// </summary>
    public sealed class CastSpellManeuver : EncounterManeuver
    {
        private readonly CastableSpell SpellToCast;
        private readonly int ActionsSpent;
        private readonly List<PlayerCharacter> ListChosenTarget;

        public CastSpellManeuver(CastableSpell SpellToCast, int ActionsSpent)
            : base(SpellToCast.NeedsTarget(ActionsSpent), SpellToCast.CanTargetNonHostile(ActionsSpent), true, SpellToCast.CanTargetSelf(ActionsSpent), SpellToCast.TargetsCorpse(ActionsSpent),
                SpellToCast.HelpsFallen(ActionsSpent), SpellToCast.RaisesDead(ActionsSpent), SpellToCast.IsRevealedByItsParts(ActionsSpent))
        {
            this.SpellToCast = SpellToCast;
            this.ActionsSpent = ActionsSpent;
            ListChosenTarget = new List<PlayerCharacter>();
        }

        public CastSpellManeuver(CastableSpell SpellToCast, int ActionsSpent, List<PlayerCharacter> ListChosenTarget)
            : base(SpellToCast.NeedsTarget(ActionsSpent), SpellToCast.CanTargetNonHostile(ActionsSpent), true, SpellToCast.CanTargetSelf(ActionsSpent), SpellToCast.TargetsCorpse(ActionsSpent),
                SpellToCast.HelpsFallen(ActionsSpent), SpellToCast.RaisesDead(ActionsSpent), SpellToCast.IsRevealedByItsParts(ActionsSpent))
        {
            this.SpellToCast = SpellToCast;
            this.ActionsSpent = ActionsSpent;
            this.ListChosenTarget = new List<PlayerCharacter>(ListChosenTarget);
        }

        public override bool KeepsUserHidden(PlayerCharacter Target)
        {
            return SpellToCast.KeepsUserHidden(ActionsSpent, Target);
        }

        public override bool CanUse(PlayerCharacter Character)
        {
            // A spell cast on a weapon needs one it can be cast on.
            if (SpellToCast.NeedsWeapon(ActionsSpent) && SpellToCast.GetWeaponChoices(Character.Combat.CombatEncounter.Fight, ActionsSpent).Count == 0)
            {
                return false;
            }

            // One cast in minutes takes longer than a fight lets it.
            Spell CastSpell = SpellToCast.CastSpell;
            if (CastSpell.CastingTime == Spell.CastingTimes.Minutes)
            {
                return false;
            }

            if (CastSpell.CastingTime == Spell.CastingTimes.Reaction && !Character.Combat.CombatEncounter.Fight.HasReaction(Character, CastSpell.Name))
            {
                return false;
            }

            return SpellToCast.CanCast() && SpellToCast.GetUserActionError(ActionsSpent).Length == 0;
        }

        public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
        {
            return SpellToCast.CanTarget(Fight, Target, ActionsSpent);
        }

        public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
        {
            if (SpellToCast.AtGuessedSpace)
            {
                SpellToCast.CastAtGuessedSpace(Fight, ActionsSpent, Natural);
            }
            else if (ListChosenTarget.Count > 0)
            {
                SpellToCast.Cast(Fight, ListChosenTarget, ActionsSpent, Natural);
            }
            else
            {
                SpellNamingAI.CreateNamedAI(Fight, SpellToCast, Target, ActionsSpent).Cast(Fight, GetAITargets(Fight, Character, Target), ActionsSpent, Natural);
            }
        }

        // The creatures the AI casts the spell at: the target, then the nearest other creatures the spell can target, of the side the target is on, or of the other side for
        // a spell that needs one on each, up to the most the spell targets with these actions.
        public List<PlayerCharacter> GetAITargets(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
        {
            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            ListTarget.Add(Target);
            if (Target == null)
            {
                return ListTarget;
            }

            int MaxTargets = SpellToCast.GetMaxTargets(ActionsSpent);
            if (MaxTargets > 1 && SpellToCast.IsSharedAsCast(ActionsSpent))
            {
                AddAISharingAllies(Fight, Character, ListTarget, MaxTargets);
            }

            bool TargetIsHostile = Fight.Relations.IsHostile(Character, Target);
            bool TargetsBothSides = SpellToCast.TargetsBothSides(ActionsSpent);
            List<PlayerCharacter> ListOtherCreature = new List<PlayerCharacter>();
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                bool SameSide = Fight.Relations.IsHostile(Character, Combatant) == TargetIsHostile;
                if (Combatant != Target && Combatant.CurrentHP > 0 && SameSide != TargetsBothSides && SpellToCast.CanTarget(Fight, Combatant, ActionsSpent))
                {
                    ListOtherCreature.Add(Combatant);
                }
            }

            if (SpellToCast.JumpsBetweenTargets(ActionsSpent))
            {
                AddAIJumps(Fight, ListTarget, ListOtherCreature, MaxTargets);
                return ListTarget;
            }

            while (ListTarget.Count < MaxTargets && ListOtherCreature.Count > 0)
            {
                PlayerCharacter NearestCreature = ListOtherCreature[0];
                foreach (PlayerCharacter OtherCreature in ListOtherCreature)
                {
                    if (CombatFrame.Distance(Character, OtherCreature) < CombatFrame.Distance(Character, NearestCreature))
                    {
                        NearestCreature = OtherCreature;
                    }
                }

                ListOtherCreature.Remove(NearestCreature);
                if (SpellToCast.FitsChosenTargets(Fight, ListTarget, NearestCreature, ActionsSpent))
                {
                    ListTarget.Add(NearestCreature);
                }
            }

            return ListTarget;
        }

        // The spell goes on to the nearest creature it can jump to from the last one, as long as there is one.
        private void AddAIJumps(Skirmish Fight, List<PlayerCharacter> ListTarget, List<PlayerCharacter> ListOtherCreature, int MaxTargets)
        {
            while (ListTarget.Count < MaxTargets)
            {
                PlayerCharacter LastTarget = ListTarget[ListTarget.Count - 1];
                PlayerCharacter NextTarget = null;
                foreach (PlayerCharacter OtherCreature in ListOtherCreature)
                {
                    bool IsNearer = NextTarget == null || CombatFrame.Distance(LastTarget, OtherCreature) < CombatFrame.Distance(LastTarget, NextTarget);
                    if (IsNearer && SpellToCast.FitsChosenTargets(Fight, ListTarget, OtherCreature, ActionsSpent))
                    {
                        NextTarget = OtherCreature;
                    }
                }

                if (NextTarget == null)
                {
                    return;
                }

                ListTarget.Add(NextTarget);
            }
        }

        // The allies the AI shares the spell with as it casts it, the nearest first: they hunt the same prey instead of its user hunting two. Its own companion shares it
        // already.
        private void AddAISharingAllies(Skirmish Fight, PlayerCharacter Character, List<PlayerCharacter> ListTarget, int MaxTargets)
        {
            while (ListTarget.Count < MaxTargets)
            {
                PlayerCharacter NearestAlly = null;
                foreach (PlayerCharacter Combatant in Fight.Bodies)
                {
                    bool IsFreeAlly = Combatant != Character && Combatant.CurrentHP > 0 && Combatant.Combat.Owner != Character && !ListTarget.Contains(Combatant)
                        && Fight.Relations.IsAllied(Character, Combatant);
                    if (IsFreeAlly && (NearestAlly == null || CombatFrame.Distance(Character, Combatant) < CombatFrame.Distance(Character, NearestAlly))
                        && SpellToCast.CanTarget(Fight, Combatant, ActionsSpent) && SpellToCast.FitsChosenTargets(Fight, ListTarget, Combatant, ActionsSpent))
                    {
                        NearestAlly = Combatant;
                    }
                }

                if (NearestAlly == null)
                {
                    return;
                }

                ListTarget.Add(NearestAlly);
            }
        }
    }
}
