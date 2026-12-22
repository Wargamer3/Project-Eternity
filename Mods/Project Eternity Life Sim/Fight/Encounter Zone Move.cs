using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The user of a spell moves its zone, as it casts it or Sustains it: it chooses where the zone goes (SpaceChoice), the zone moves with the creatures it carries,
    /// then the spell acts on those it passed over or reached (the Spell Zone Moved moment). A zone its user leaves where it is acts there.
    /// </summary>
    public sealed class EncounterZoneMove : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly ActiveSpell MovedSpell;
        private readonly List<EncounterSequence> ListStartedSequence;
        private SpaceChoice DestinationChoice;
        private bool HasMoved;

        public EncounterZoneMove(Skirmish Fight, ActiveSpell MovedSpell)
        {
            this.Fight = Fight;
            this.MovedSpell = MovedSpell;
            ListStartedSequence = new List<EncounterSequence>();
        }

        public override void PlayStages()
        {
            PlayerCharacter SpellUser = MovedSpell.SpellUser;
            if (DestinationChoice == null)
            {
                string Prompt = "Choose where " + MovedSpell.CastSpell.Name + " goes, up to " + MovedSpell.SustainRules.ZoneMoveFeet + " feet.";
                DestinationChoice = Fight.AskSpace(new SpaceChoice(SpellUser, Prompt, MovingZoneRules.GetCenter(MovedSpell), MovedSpell.SustainRules.ZoneMoveFeet, MovedSpell));
            }

            if (!DestinationChoice.Answered)
            {
                return;
            }

            if (!HasMoved)
            {
                HasMoved = true;
                // The spell may have ended while its user chose.
                if (!SpellUser.ActiveSpells.IsLasting(MovedSpell))
                {
                    IsComplete = true;
                    return;
                }

                MoveZone();
            }

            foreach (EncounterSequence StartedSequence in ListStartedSequence)
            {
                if (!StartedSequence.IsComplete)
                {
                    return;
                }
            }

            IsComplete = true;
        }

        private void MoveZone()
        {
            Vector3 Center = MovingZoneRules.GetCenter(MovedSpell);
            Vector3 Point = Center;
            if (DestinationChoice.HasDestination)
            {
                Point = DestinationChoice.Destination;
                Vector3 Offset = Point - Center;
                Offset.Z = 0f;
                Fight.Report(new CombatLogLine().AddCombatant(MovedSpell.SpellUser).AddText(" moves ").AddAction(MovedSpell.CastSpell.Name).AddText(" ")
                    .AddNumber(Convert.ToInt32(Offset.Length() / PracticeMath.ToUnits(1f))).AddText(" feet."));
            }

            SpellDamageArea ActedArea = MovingZoneRules.MoveZones(Fight, MovedSpell, Point);
            MovedSpell.SourceCastableSpell.ApplyMomentIn(Fight, MovedSpell, ActedArea, LifeSimRequirement.SpellZoneMovedRequirementName, ListStartedSequence);
        }
    }
}
