using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Where an observer last placed a creature it lost track of, in the frame of the chunk the creature stood in then.
    public sealed class DetectedPlace
    {
        public readonly Vector3 Position;
        public readonly MapInfo Frame;

        public DetectedPlace(Vector3 Position, MapInfo Frame)
        {
            this.Position = Position;
            this.Frame = Frame;
        }
    }

    // What the observers of an encounter know of one creature that hides or turns invisible, and where each one last placed it. Two states per observer:
    // its stealth, hidden or undetected after Hide or Sneak, which holds while the creature has cover or concealment against the observer or can't be seen by it;
    // and while it is invisible to the observer, hidden when the observer knows its space and undetected otherwise.
    public sealed class CreatureDetection
    {
        public readonly Dictionary<PlayerCharacter, EncounterAwareness.DetectionStates> DicStealthStateByObserver;
        public readonly Dictionary<PlayerCharacter, EncounterAwareness.DetectionStates> DicUnseenStateByObserver;
        public readonly Dictionary<PlayerCharacter, DetectedPlace> DicLastKnownPlaceByObserver;
        // The observers it is hidden from because it diverted their attention, without cover or concealment, until its turn ends.
        public readonly List<PlayerCharacter> ListDivertedObserver;
        // How many more of its turns the diversion lasts for some of them.
        public readonly Dictionary<PlayerCharacter, int> DicAddedTurnsByObserver;
        // Those it Sneaked past in the open: they don't see it until its turn ends, unless something hides it then.
        public readonly List<PlayerCharacter> ListPassedObserver;
        // Those that found it in the fog that hides it, while it stays there.
        public readonly List<PlayerCharacter> ListFogObserver;
        // Set as the creature turns invisible: a combatant that joins the fight after it doesn't know where it is until it acts.
        public bool UndetectedByNewObservers;

        public CreatureDetection()
        {
            DicStealthStateByObserver = new Dictionary<PlayerCharacter, EncounterAwareness.DetectionStates>();
            DicUnseenStateByObserver = new Dictionary<PlayerCharacter, EncounterAwareness.DetectionStates>();
            DicLastKnownPlaceByObserver = new Dictionary<PlayerCharacter, DetectedPlace>();
            ListDivertedObserver = new List<PlayerCharacter>();
            DicAddedTurnsByObserver = new Dictionary<PlayerCharacter, int>();
            ListPassedObserver = new List<PlayerCharacter>();
            ListFogObserver = new List<PlayerCharacter>();
        }

        // Once out of the fog, it has to be found again when it comes back.
        public void ForgetFogObservers(Skirmish Fight, PlayerCharacter Creature)
        {
            for (int O = ListFogObserver.Count - 1; O >= 0; O--)
            {
                if (!EncounterSight.IsInConcealingZone(Fight, ListFogObserver[O], Creature))
                {
                    ListFogObserver.RemoveAt(O);
                }
            }
        }

        public EncounterAwareness.DetectionStates GetStealthState(PlayerCharacter Observer)
        {
            EncounterAwareness.DetectionStates StealthState;
            if (DicStealthStateByObserver.TryGetValue(Observer, out StealthState))
            {
                return StealthState;
            }

            return EncounterAwareness.DetectionStates.Observed;
        }

        public EncounterAwareness.DetectionStates GetUnseenState(PlayerCharacter Observer)
        {
            EncounterAwareness.DetectionStates UnseenState;
            if (DicUnseenStateByObserver.TryGetValue(Observer, out UnseenState))
            {
                return UnseenState;
            }

            if (UndetectedByNewObservers)
            {
                return EncounterAwareness.DetectionStates.Undetected;
            }

            return EncounterAwareness.DetectionStates.Hidden;
        }
    }

    // How well each combatant of an encounter detects the others. A creature is observed unless something hides it: invisibility makes it undetected,
    // or hidden to those who saw it turn invisible, and it can never be observed while invisible, except by an observer that sees through it.
    // Hide and Sneak make it hidden or undetected for as long as it has cover or concealment, and Seek finds it again.
    // An undetected creature can't be targeted; a hidden one is targeted with a DC 11 flat check. Concealment, from light or a zone, stays with the flat check.
    public sealed class EncounterAwareness
    {
        public enum DetectionStates : byte { Observed, Hidden, Undetected }

        private readonly Dictionary<PlayerCharacter, CreatureDetection> DicDetectionByCreature;
        private readonly List<PlayerCharacter> ListExposingObserver;
        // The creatures each observer can't observe until the end of its turn, as one a curse of outrage blinds it to.
        private readonly Dictionary<PlayerCharacter, List<PlayerCharacter>> DicBlockedCreaturesByObserver;
        // Those that didn't observe each creature as its turn in progress started.
        private readonly Dictionary<PlayerCharacter, List<PlayerCharacter>> DicUnawareObserversByCreature;

        public EncounterAwareness()
        {
            DicDetectionByCreature = new Dictionary<PlayerCharacter, CreatureDetection>();
            ListExposingObserver = new List<PlayerCharacter>();
            DicBlockedCreaturesByObserver = new Dictionary<PlayerCharacter, List<PlayerCharacter>>();
            DicUnawareObserversByCreature = new Dictionary<PlayerCharacter, List<PlayerCharacter>>();
        }

        // Those of another fight come to this one: they still know who is hidden from whom.
        public void TakeOver(EncounterAwareness OtherAwareness)
        {
            foreach (KeyValuePair<PlayerCharacter, CreatureDetection> KnownDetection in OtherAwareness.DicDetectionByCreature)
            {
                DicDetectionByCreature[KnownDetection.Key] = KnownDetection.Value;
            }

            foreach (KeyValuePair<PlayerCharacter, List<PlayerCharacter>> BlockedObserver in OtherAwareness.DicBlockedCreaturesByObserver)
            {
                DicBlockedCreaturesByObserver[BlockedObserver.Key] = BlockedObserver.Value;
            }

            foreach (KeyValuePair<PlayerCharacter, List<PlayerCharacter>> UnseenCreature in OtherAwareness.DicUnawareObserversByCreature)
            {
                DicUnawareObserversByCreature[UnseenCreature.Key] = UnseenCreature.Value;
            }

            ListExposingObserver.AddRange(OtherAwareness.ListExposingObserver);
        }

        // How the observer detects the creature. Without a fight, such as in a practice, an invisible creature is hidden.
        public static DetectionStates GetDetectionState(Skirmish Fight, PlayerCharacter Observer, PlayerCharacter Creature)
        {
            if (Observer == Creature)
            {
                return DetectionStates.Observed;
            }

            if (ConditionRules.IsHiddenFromAlly(Creature, Observer, ConditionRules.UnknownToAlliesFlag) || SpellDeceit.IsUnnoticed(Observer, Creature))
            {
                return DetectionStates.Undetected;
            }

            DetectionStates SensedState = SenseRules.GetSensedState(Observer, Creature, GetSeenState(Fight, Observer, Creature));
            SightTraining Training = Observer.Combat.SightTraining;
            bool IsLocated = Creature.Combat.HasFlag(ConditionRules.NeverUndetectedFlag) || Training.Locates(Observer, Creature) || Training.FeelsAlly(Fight, Observer, Creature);
            if (SensedState == DetectionStates.Undetected && IsLocated)
            {
                return DetectionStates.Hidden;
            }

            return SensedState;
        }

        // How the observer detects the creature with its sight alone.
        private static DetectionStates GetSeenState(Skirmish Fight, PlayerCharacter Observer, PlayerCharacter Creature)
        {
            bool IsUnseen = IsUnseenBy(Observer, Creature);
            DetectionStates DetectionState = DetectionStates.Observed;
            CreatureDetection Detection;
            if (Fight != null && Fight.Awareness.DicDetectionByCreature.TryGetValue(Creature, out Detection))
            {
                DetectionState = Detection.GetStealthState(Observer);
                if (IsUnseen)
                {
                    DetectionState = GetDeepest(DetectionState, Detection.GetUnseenState(Observer));
                }
            }

            if (IsUnseen || (Fight != null && (Fight.Awareness.IsObservationBlocked(Observer, Creature) || Fight.Awareness.IsLostInFog(Fight, Observer, Creature))))
            {
                return GetDeepest(DetectionState, DetectionStates.Hidden);
            }

            return DetectionState;
        }

        // The fog around a creature at home in it hides it from the observer, until that one finds it.
        private bool IsLostInFog(Skirmish Fight, PlayerCharacter Observer, PlayerCharacter Creature)
        {
            if (!Creature.Combat.HidesInFog || !EncounterSight.IsInConcealingZone(Fight, Observer, Creature))
            {
                return false;
            }

            CreatureDetection Detection;
            return !DicDetectionByCreature.TryGetValue(Creature, out Detection) || !Detection.ListFogObserver.Contains(Observer);
        }

        // The observer can't observe the creature until the end of its own turn: the creature is at least hidden to it, and one it observes now stays where it knows it.
        public void BlockObservation(Skirmish Fight, PlayerCharacter Observer, PlayerCharacter Creature)
        {
            if (GetDetectionState(Fight, Observer, Creature) != DetectionStates.Undetected)
            {
                EnsureDetection(Creature).DicLastKnownPlaceByObserver[Observer] = new DetectedPlace(Creature.Position, CombatFrame.FrameOf(Creature));
            }

            if (!DicBlockedCreaturesByObserver.ContainsKey(Observer))
            {
                DicBlockedCreaturesByObserver.Add(Observer, new List<PlayerCharacter>());
            }

            if (!DicBlockedCreaturesByObserver[Observer].Contains(Creature))
            {
                DicBlockedCreaturesByObserver[Observer].Add(Creature);
            }
        }

        public bool IsObservationBlocked(PlayerCharacter Observer, PlayerCharacter Creature)
        {
            List<PlayerCharacter> ListBlockedCreature;
            return DicBlockedCreaturesByObserver.TryGetValue(Observer, out ListBlockedCreature) && ListBlockedCreature.Contains(Creature);
        }

        // The observer's turn ends: it can observe again the creatures it couldn't.
        public void EndObservationBlocks(PlayerCharacter Observer)
        {
            DicBlockedCreaturesByObserver.Remove(Observer);
        }

        // The creature's turn starts: those that don't observe it now won't know what comes until it ends.
        public void NoteTurnStart(Skirmish Fight, PlayerCharacter Creature)
        {
            List<PlayerCharacter> ListUnawareObserver = new List<PlayerCharacter>();
            foreach (PlayerCharacter Observer in Fight.Bodies)
            {
                if (GetDetectionState(Fight, Observer, Creature) != DetectionStates.Observed)
                {
                    ListUnawareObserver.Add(Observer);
                }
            }

            DicUnawareObserversByCreature[Creature] = ListUnawareObserver;
        }

        public void ForgetTurnStart(PlayerCharacter Creature)
        {
            DicUnawareObserversByCreature.Remove(Creature);
        }

        // True in the turn of the creature when it was hidden from the observer or undetected by it as that turn started.
        public bool StartedTurnUnobservedBy(PlayerCharacter Creature, PlayerCharacter Observer)
        {
            List<PlayerCharacter> ListUnawareObserver;
            return DicUnawareObserversByCreature.TryGetValue(Creature, out ListUnawareObserver) && ListUnawareObserver.Contains(Observer);
        }

        // True when a foe of the creature doesn't observe it.
        public static bool IsHiddenFromFoe(Skirmish Fight, PlayerCharacter Creature)
        {
            foreach (PlayerCharacter Observer in Fight.Bodies)
            {
                if (Observer.CurrentHP > 0 && Fight.Relations.IsHostile(Observer, Creature) && GetDetectionState(Fight, Observer, Creature) != DetectionStates.Observed)
                {
                    return true;
                }
            }

            return false;
        }

        // What the creature did may have shown it to the last foe it was hidden from: its skills answer it (Leaves Hiding).
        public static void NoteLeftHiding(Skirmish Fight, PlayerCharacter Creature, bool WasHidden)
        {
            if (WasHidden && !IsHiddenFromFoe(Fight, Creature))
            {
                TraitMoment.Play(Fight, Creature, Creature, LifeSimRequirement.LeavesHidingRequirementName);
            }
        }

        // A creature the observer can't detect at all can't be its target, nor one that can't be targeted, as a creature dispersed into air or a weapon that fights on
        // its own.
        public static bool CanTarget(Skirmish Fight, PlayerCharacter Observer, PlayerCharacter Creature)
        {
            if (Observer != Creature && (Creature.Combat.HasFlag(ConditionRules.UntargetableFlag) || Creature.Combat.FreedWeapon != null || FightIsolation.Separates(Observer, Creature)))
            {
                return false;
            }

            return GetDetectionState(Fight, Observer, Creature) != DetectionStates.Undetected;
        }

        // An invisible creature the observer doesn't see through its invisibility.
        public static bool IsUnseenBy(PlayerCharacter Observer, PlayerCharacter Creature)
        {
            bool IsInvisibleToObserver = ConditionRules.IsInvisible(Creature) || ConditionRules.IsHiddenFromAlly(Creature, Observer, ConditionRules.UnseenByAlliesFlag);
            return IsInvisibleToObserver && !SeesThroughInvisibility(Observer, Creature);
        }

        // An observer with true sight or whose spell lets it see invisible creatures, or the glow of a revealing light, sees an invisible creature; so does the one that marked it or that
        // it lets see it, and so do those its own spell makes invisible with it.
        public static bool SeesThroughInvisibility(PlayerCharacter Observer, PlayerCharacter Creature)
        {
            if (Creature.Combat.HasFlag(ConditionRules.NeverRevealedFlag))
            {
                return false;
            }

            return Observer.ActiveSpells.SeesInvisible() || Creature.Combat.HasFlag(EncounterSight.RevealedFlag) || Creature.ActiveSpells.IsShownTo(Observer)
                || Creature.Combat.HasFlagFrom(ConditionRules.SeenBySourceFlag, Observer) || Observer.Combat.HasFlagFrom(ConditionRules.SeesSourceFlag, Creature)
                || SharesInvisibility(Observer, Creature)
                || TrueSight.SeesThroughInvisibility(Observer, Creature);
        }

        // True when one spell makes both creatures invisible, such as shared invisibility: they see each other.
        public static bool SharesInvisibility(PlayerCharacter Observer, PlayerCharacter Creature)
        {
            foreach (ActiveCondition CreatureCondition in Creature.Combat.Conditions)
            {
                if (CreatureCondition.SourceSpell == null || !BattleCondition.Listed(CreatureCondition.Flag, EncounterSight.InvisibleFlag))
                {
                    continue;
                }

                foreach (ActiveCondition ObserverCondition in Observer.Combat.Conditions)
                {
                    if (ObserverCondition.SourceSpell == CreatureCondition.SourceSpell && BattleCondition.Listed(ObserverCondition.Flag, EncounterSight.InvisibleFlag))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // Called just before the creature turns invisible: it becomes hidden to each combatant that sees it now, which knows its space, and undetected by the others.
        public void NoteBecomingInvisible(Skirmish Fight, PlayerCharacter Creature)
        {
            CreatureDetection Detection = EnsureDetection(Creature);
            Detection.DicUnseenStateByObserver.Clear();
            Detection.UndetectedByNewObservers = true;
            foreach (PlayerCharacter Observer in Fight.Bodies)
            {
                if (Observer == Creature || Observer.CurrentHP <= 0)
                {
                    continue;
                }

                if (ConditionRules.SeesCreature(Observer, Creature))
                {
                    Detection.DicUnseenStateByObserver[Observer] = DetectionStates.Hidden;
                    Detection.DicLastKnownPlaceByObserver[Observer] = new DetectedPlace(Creature.Position, CombatFrame.FrameOf(Creature));
                }
                else
                {
                    Detection.DicUnseenStateByObserver[Observer] = DetectionStates.Undetected;
                }
            }
        }

        // The creature comes to the fight, already invisible for some: it is undetected by the enemies that can't see it, and those that aren't its enemies know its space.
        public void NoteInvisibleArrival(Skirmish Fight, PlayerCharacter Creature)
        {
            if (!ConditionRules.IsInvisible(Creature))
            {
                return;
            }

            NoteBecomingInvisible(Fight, Creature);
            foreach (PlayerCharacter Observer in Fight.Bodies)
            {
                if (Observer != Creature && !Fight.Relations.IsHostile(Observer, Creature))
                {
                    NoteFound(Observer, Creature, DetectionStates.Hidden);
                }
            }
        }

        // The creature uses an action other than one that keeps it unseen, such as a Step, or it Strikes: every combatant knows its space again,
        // one that joined the fight later too. It is observed, or hidden while it stays invisible.
        public void RevealActing(Skirmish Fight, PlayerCharacter Creature)
        {
            CreatureDetection Detection;
            if (!DicDetectionByCreature.TryGetValue(Creature, out Detection))
            {
                return;
            }

            bool WasHidden = IsHiddenFromFoe(Fight, Creature);
            Detection.ListDivertedObserver.Clear();
            Detection.ListPassedObserver.Clear();
            Detection.DicAddedTurnsByObserver.Clear();
            Detection.UndetectedByNewObservers = false;
            DetectedPlace CurrentPlace = new DetectedPlace(Creature.Position, CombatFrame.FrameOf(Creature));
            foreach (PlayerCharacter Observer in Fight.Bodies)
            {
                if (Observer != Creature)
                {
                    Detection.DicStealthStateByObserver[Observer] = DetectionStates.Observed;
                    Detection.DicUnseenStateByObserver[Observer] = DetectionStates.Hidden;
                    Detection.DicLastKnownPlaceByObserver[Observer] = CurrentPlace;
                }
            }

            NoteLeftHiding(Fight, Creature, WasHidden);
        }

        // What Hide or Sneak leaves the observer with: the creature is hidden from it, undetected by it, or observed after a failed Sneak.
        // Unless the creature is undetected, the observer knows its space, even while it can't see it.
        public void NoteStealth(PlayerCharacter Observer, PlayerCharacter Creature, DetectionStates StealthState)
        {
            CreatureDetection Detection = EnsureDetection(Creature);
            Detection.ListDivertedObserver.Remove(Observer);
            Detection.ListPassedObserver.Remove(Observer);
            Detection.DicAddedTurnsByObserver.Remove(Observer);
            Detection.DicStealthStateByObserver[Observer] = StealthState;
            if (StealthState != DetectionStates.Observed)
            {
                Detection.ListFogObserver.Remove(Observer);
            }

            if (StealthState != DetectionStates.Undetected)
            {
                Detection.DicUnseenStateByObserver[Observer] = DetectionStates.Hidden;
                Detection.DicLastKnownPlaceByObserver[Observer] = new DetectedPlace(Creature.Position, CombatFrame.FrameOf(Creature));
            }
        }

        // The creature diverts the attention of the observer: it is hidden from it, where it stands, without cover nor concealment, until the end of its turn.
        // AddedTurns: how many of its turns more.
        public void NoteDiversion(PlayerCharacter Observer, PlayerCharacter Creature, int AddedTurns)
        {
            NoteStealth(Observer, Creature, DetectionStates.Hidden);
            CreatureDetection Detection = EnsureDetection(Creature);
            Detection.ListDivertedObserver.Add(Observer);
            if (AddedTurns > 0)
            {
                Detection.DicAddedTurnsByObserver.Add(Observer, AddedTurns);
            }
        }

        // The creature Sneaked where nothing hides it from the observer, which doesn't notice it until the end of its turn, as long as it does nothing else.
        public void NoteOpenSneak(PlayerCharacter Observer, PlayerCharacter Creature)
        {
            NoteStealth(Observer, Creature, DetectionStates.Undetected);
            EnsureDetection(Creature).ListPassedObserver.Add(Observer);
        }

        // The creature's turn ends: those it only diverted observe it again, and those it Sneaked past in the open when nothing hides it from them now.
        public void EndDiversions(Skirmish Fight, PlayerCharacter Creature)
        {
            CreatureDetection Detection;
            if (!DicDetectionByCreature.TryGetValue(Creature, out Detection))
            {
                return;
            }

            foreach (PlayerCharacter DivertedObserver in new List<PlayerCharacter>(Detection.ListDivertedObserver))
            {
                if (Detection.DicAddedTurnsByObserver.TryGetValue(DivertedObserver, out int AddedTurns) && AddedTurns > 0)
                {
                    Detection.DicAddedTurnsByObserver[DivertedObserver] = AddedTurns - 1;
                    continue;
                }

                NoteStealth(DivertedObserver, Creature, DetectionStates.Observed);
            }

            foreach (PlayerCharacter PassedObserver in new List<PlayerCharacter>(Detection.ListPassedObserver))
            {
                Detection.ListPassedObserver.Remove(PassedObserver);
                if (!IsUnseenBy(PassedObserver, Creature) && !StealthRules.CanHideFrom(Fight, PassedObserver, Creature))
                {
                    NoteStealth(PassedObserver, Creature, DetectionStates.Observed);
                }
            }
        }

        // What the observer finds out by Seek or from an ally who Points the creature Out: it detects the creature at least as well as Found says.
        // A creature it can't see stays hidden from it. Unless the creature stays undetected, the observer learns its space.
        public void NoteFound(PlayerCharacter Observer, PlayerCharacter Creature, DetectionStates Found)
        {
            CreatureDetection Detection = EnsureDetection(Creature);
            Detection.DicStealthStateByObserver[Observer] = GetShallowest(Detection.GetStealthState(Observer), Found);
            if (Found == DetectionStates.Observed && !Detection.ListFogObserver.Contains(Observer))
            {
                Detection.ListFogObserver.Add(Observer);
            }

            Detection.DicUnseenStateByObserver[Observer] = GetShallowest(Detection.GetUnseenState(Observer), GetDeepest(Found, DetectionStates.Hidden));
            if (Found != DetectionStates.Undetected)
            {
                Detection.DicLastKnownPlaceByObserver[Observer] = new DetectedPlace(Creature.Position, CombatFrame.FrameOf(Creature));
            }
        }

        // A creature hidden or undetected by Hide or Sneak becomes observed by each observer it no longer has cover against or is concealed from,
        // unless the observer can't see it at all or it is in the middle of a Sneak, which only counts where it ends. Checked as the creatures move.
        public void ExposeUncovered(Skirmish Fight)
        {
            foreach (KeyValuePair<PlayerCharacter, CreatureDetection> ActiveDetection in DicDetectionByCreature)
            {
                PlayerCharacter Creature = ActiveDetection.Key;
                OverworldEncounter Encounter = Creature.Combat.CombatEncounter;
                if (Creature.CurrentHP <= 0 || Encounter == null || Encounter.IsSneaking(Creature))
                {
                    continue;
                }

                ActiveDetection.Value.ForgetFogObservers(Fight, Creature);
                ListExposingObserver.Clear();
                foreach (KeyValuePair<PlayerCharacter, DetectionStates> ActiveStealth in ActiveDetection.Value.DicStealthStateByObserver)
                {
                    PlayerCharacter Observer = ActiveStealth.Key;
                    if (ActiveStealth.Value != DetectionStates.Observed && Observer.CurrentHP > 0 && !IsUnseenBy(Observer, Creature)
                        && !ActiveDetection.Value.ListDivertedObserver.Contains(Observer) && !ActiveDetection.Value.ListPassedObserver.Contains(Observer)
                        && !StealthRules.CanHideFrom(Fight, Observer, Creature))
                    {
                        ListExposingObserver.Add(Observer);
                    }
                }

                if (ListExposingObserver.Count == 0)
                {
                    continue;
                }

                // Only a move of its own is something it did.
                bool WasHidden = Fight.Acting == Creature && IsHiddenFromFoe(Fight, Creature);
                foreach (PlayerCharacter ExposingObserver in ListExposingObserver)
                {
                    NoteStealth(ExposingObserver, Creature, DetectionStates.Observed);
                }

                NoteLeftHiding(Fight, Creature, WasHidden);
            }
        }

        // A creature that seems to have fallen dead has no place its enemies look for (ActiveSpell.FeignsDeath).
        public bool HasLastKnownPlace(PlayerCharacter Observer, PlayerCharacter Creature)
        {
            CreatureDetection Detection;
            return DicDetectionByCreature.TryGetValue(Creature, out Detection) && Detection.DicLastKnownPlaceByObserver.ContainsKey(Observer)
                && !(Creature.ActiveSpells.FeignsDeath() && Observer.Combat.CombatEncounter.Fight.Relations.IsHostile(Observer, Creature));
        }

        // Where the observer last placed the creature. Only for an observer that has one, as HasLastKnownPlace tells.
        public DetectedPlace GetLastKnownPlace(PlayerCharacter Observer, PlayerCharacter Creature)
        {
            return DicDetectionByCreature[Creature].DicLastKnownPlaceByObserver[Observer];
        }

        // The record of the creature, added the first time it hides or turns invisible.
        private CreatureDetection EnsureDetection(PlayerCharacter Creature)
        {
            CreatureDetection Detection;
            if (!DicDetectionByCreature.TryGetValue(Creature, out Detection))
            {
                Detection = new CreatureDetection();
                DicDetectionByCreature.Add(Creature, Detection);
            }

            return Detection;
        }

        // Undetected is deeper than hidden, and hidden deeper than observed.
        private static DetectionStates GetDeepest(DetectionStates First, DetectionStates Second)
        {
            if (First > Second)
            {
                return First;
            }

            return Second;
        }

        private static DetectionStates GetShallowest(DetectionStates First, DetectionStates Second)
        {
            if (First < Second)
            {
                return First;
            }

            return Second;
        }
    }
}
