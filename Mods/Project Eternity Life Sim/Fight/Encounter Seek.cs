using Microsoft.Xna.Framework;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Seek: the seeker scans a cone from itself or a burst on a point it sees. One secret Perception check is compared to the Stealth DC of each creature in the area
    // that is hidden from it or undetected by it. An undetected creature becomes hidden on a success and observed on a critical success, and a hidden one becomes observed
    // on a success. A creature the seeker can't see, such as an invisible one, stays hidden. The check also notices the hidden zones of spells in the area, against
    // the DC of the spell. Only the seeker's side reads what it finds.
    public static class EncounterSeek
    {
        public enum Areas : byte { Cone, Burst }

        // The area scanned: a cone from the seeker toward the point, or a burst centered on it. The point is in the frame of the seeker's chunk.
        public static SpellDamageArea CreateScannedArea(PlayerCharacter Seeker, Areas Area, int AreaFeet, Vector3 Point)
        {
            MapInfo Frame = CombatFrame.FrameOf(Seeker);
            if (Area == Areas.Cone)
            {
                return new SpellDamageArea(Frame, SpellDamageArea.Shapes.Cone, Seeker.Position, Point - Seeker.Position, PracticeMath.ToUnits(AreaFeet), 0f);
            }

            return new SpellDamageArea(Frame, Point, PracticeMath.ToUnits(AreaFeet));
        }

        // A cone can be scanned toward any point, and a burst on a point the seeker sees.
        public static bool CanScan(PlayerCharacter Seeker, Areas Area, Vector3 Point)
        {
            return Area == Areas.Cone || RangedCover.HasClearSight(Seeker, Point);
        }

        // True when an ally the seeker sees or hears shows it where the creature is, as a hunter that watches its prey (Ally Seeks).
        private static bool IsGuided(Skirmish Fight, PlayerCharacter Seeker, PlayerCharacter Creature)
        {
            LifeSimSeekContext SeekContext = LifeSimCharacterParams.GlobalParams.SeekContext;
            foreach (PlayerCharacter Guide in Fight.Bodies)
            {
                bool CanGuide = Guide != Seeker && Guide != Creature && Guide.CurrentHP > 0 && !Guide.Combat.Incapacitated && Fight.Relations.IsAllied(Seeker, Guide);
                if (!CanGuide || (!ConditionRules.SeesCreature(Seeker, Guide) && Seeker.Combat.FindCondition("Deafened") != null))
                {
                    continue;
                }

                SeekContext.IsGuided = false;
                TraitMoment.Play(Fight, Guide, Creature, LifeSimRequirement.AllySeeksRequirementName);
                if (SeekContext.IsGuided)
                {
                    Fight.ReportLearned(Seeker, new CombatLogLine().AddCombatant(Guide).AddText(" shows ").AddCombatant(Seeker).AddText(" where to look."));
                    return true;
                }
            }

            return false;
        }

        public static bool Use(OverworldEncounter Encounter, PlayerCharacter Seeker, CharacterCapability Capability, int Cost, SpellDamageArea ScannedArea, int Natural)
        {
            Skirmish Fight = Encounter.Fight;
            if (!Encounter.CanAct(Seeker) || !Encounter.HasEncounterCapability(Seeker, Capability) || Seeker.Combat.ActionsLeft < Cost)
            {
                Fight.LastResult = "Cannot Seek now.";
                return false;
            }

            Seeker.Combat.SpendEncounterActions(Cost);
            if (Cost == 0)
            {
                Seeker.Combat.SpendOncePerRound(Capability.RelativePath, Fight.Round);
            }

            CreatureAction SeekAction = new CreatureAction(Fight, Seeker, CreatureAction.Kinds.Other, CreatureAction.Scopes.Whole, Capability, null);
            Fight.StartAction(SeekAction, new EncounterSeekAction(Fight, Seeker, Capability.Name, ScannedArea, Natural));
            return true;
        }

        // What the action does once its start is over.
        public static void ScanArea(Skirmish Fight, PlayerCharacter Seeker, string ActionName, SpellDamageArea ScannedArea, int Natural)
        {
            Fight.Report(new CombatLogLine().AddCombatant(Seeker).AddText(" used ").AddAction(ActionName).AddText("."));
            bool HasFound = false;
            int ActionBonus = Seeker.ActiveSpells.GetBonus("Circumstance", ActionName);
            List<PlayerCharacter> ListMissedCreature = new List<PlayerCharacter>();
            List<PlayerCharacter> ListFoundCreature = new List<PlayerCharacter>();
            CheckAgainstEachDC PerceptionCheck = new CheckAgainstEachDC(Seeker, CheckEvent.CheckKinds.Perception, "", Natural);
            foreach (PlayerCharacter Creature in Fight.Bodies)
            {
                if (Creature == Seeker || Creature.CurrentHP <= 0 || !ScannedArea.Contains(Creature))
                {
                    continue;
                }

                EncounterAwareness.DetectionStates StateBefore = EncounterAwareness.GetDetectionState(Fight, Seeker, Creature);
                if (StateBefore == EncounterAwareness.DetectionStates.Observed)
                {
                    continue;
                }

                StrikeDegree Degree = StealthRules.RollPerception(Seeker, PerceptionCheck.RollNatural(), Creature, ActionBonus);
                if (PerceptionCheck.RerollsFailure(Degree))
                {
                    Degree = StealthRules.RollPerception(Seeker, PerceptionCheck.RollNatural(), Creature, ActionBonus);
                }

                bool IsMissed = Degree == StrikeDegree.Failure || Degree == StrikeDegree.CriticalFailure;
                if (IsMissed && IsGuided(Fight, Seeker, Creature))
                {
                    Degree = StrikeDegree.Success;
                }

                PerceptionCheck.NoteDegree(Degree);
                if (Degree != StrikeDegree.Success && Degree != StrikeDegree.CriticalSuccess)
                {
                    if (StateBefore == EncounterAwareness.DetectionStates.Undetected)
                    {
                        ListMissedCreature.Add(Creature);
                    }

                    continue;
                }

                EncounterAwareness.DetectionStates Found = EncounterAwareness.DetectionStates.Hidden;
                if (Degree == StrikeDegree.CriticalSuccess || StateBefore == EncounterAwareness.DetectionStates.Hidden)
                {
                    Found = EncounterAwareness.DetectionStates.Observed;
                }

                // A creature found but still hidden, as an invisible one, is in the space the seeker now knows.
                Fight.Awareness.NoteFound(Seeker, Creature, Found);
                ListFoundCreature.Add(Creature);
                HasFound = true;
                if (EncounterAwareness.GetDetectionState(Fight, Seeker, Creature) == EncounterAwareness.DetectionStates.Observed)
                {
                    Fight.ReportLearned(Seeker, new CombatLogLine().AddCombatant(Seeker).AddText(" spots ").AddCombatant(Creature).AddText("."));
                }
                else
                {
                    Fight.ReportLearned(Seeker, new CombatLogLine().AddCombatant(Seeker).AddText(" finds where ").AddCombatant(Creature).AddText(" is."));
                }
            }

            foreach (SpellZone HiddenZone in Fight.GetSpellZones())
            {
                if (HiddenZone.Secrecy == null || HiddenZone.Secrecy.IsKnownTo(Fight, HiddenZone.SourceSpell.SpellUser, Seeker) || !HiddenZone.Overlaps(ScannedArea))
                {
                    continue;
                }

                StrikeDegree ZoneDegree = StealthRules.RollPerceptionAgainst(Seeker, PerceptionCheck.RollNatural(), HiddenZone.Secrecy.DifficultyClass);
                PerceptionCheck.NoteDegree(ZoneDegree);
                if (ZoneDegree == StrikeDegree.Success || ZoneDegree == StrikeDegree.CriticalSuccess)
                {
                    HiddenZone.Secrecy.NoteObserver(Seeker);
                    HasFound = true;
                    Fight.ReportLearned(Seeker, new CombatLogLine().AddCombatant(Seeker).AddText(" notices ").AddAction(HiddenZone.SourceSpell.CastSpell.Name).AddText("."));
                }
            }

            IllusionExamination.ExamineArea(Fight, Seeker, ScannedArea, PerceptionCheck);
            if (!HasFound)
            {
                Fight.ReportLearned(Seeker, new CombatLogLine().AddCombatant(Seeker).AddText(" finds nothing."));
            }

            PerceptionCheck.OfferResult();
            if (ListMissedCreature.Count > 0)
            {
                Fight.OfferFailedSeek(Seeker, ListMissedCreature);
            }

            if (ListFoundCreature.Count > 0)
            {
                Fight.OfferSuccessfulSeek(Seeker, ListFoundCreature);
            }
        }
    }
}
