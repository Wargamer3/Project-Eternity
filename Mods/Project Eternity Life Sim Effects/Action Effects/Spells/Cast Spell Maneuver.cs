using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Casts a spell during an encounter, with the actions the capability spends on it. A spell that targets several creatures is cast at the ones the player chose,
    /// the target of the maneuver first; without a choice, the AI adds the nearest ones it would aim the spell at.
    /// </summary>
    public sealed class CastSpellManeuver : EncounterManeuver
    {
        private readonly CastableSpell SpellToCast;
        private readonly int ActionsSpent;
        private readonly List<PlayerCharacter> ListChosenTarget;

        public CastSpellManeuver(CastableSpell SpellToCast, int ActionsSpent)
            : base(SpellToCast.NeedsTarget(ActionsSpent), SpellToCast.CanTargetNonHostile(), true, SpellToCast.CanTargetSelf(), SpellToCast.TargetsCorpse(ActionsSpent))
        {
            this.SpellToCast = SpellToCast;
            this.ActionsSpent = ActionsSpent;
            ListChosenTarget = new List<PlayerCharacter>();
        }

        public CastSpellManeuver(CastableSpell SpellToCast, int ActionsSpent, List<PlayerCharacter> ListChosenTarget)
            : base(SpellToCast.NeedsTarget(ActionsSpent), SpellToCast.CanTargetNonHostile(), true, SpellToCast.CanTargetSelf(), SpellToCast.TargetsCorpse(ActionsSpent))
        {
            this.SpellToCast = SpellToCast;
            this.ActionsSpent = ActionsSpent;
            this.ListChosenTarget = new List<PlayerCharacter>(ListChosenTarget);
        }

        public override bool CanUse(PlayerCharacter Character)
        {
            // A spell cast on a weapon needs one it can be cast on.
            if (SpellToCast.NeedsWeapon(ActionsSpent) && SpellToCast.GetWeaponChoices(Character.Combat.CombatEncounter.Fight, ActionsSpent).Count == 0)
            {
                return false;
            }

            return SpellToCast.CanCast();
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
                SpellToCast.Cast(Fight, GetAITargets(Fight, Character, Target), ActionsSpent, Natural);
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

                ListTarget.Add(NearestCreature);
                ListOtherCreature.Remove(NearestCreature);
            }

            return ListTarget;
        }
    }
}
