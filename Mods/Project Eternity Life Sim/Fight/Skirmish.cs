using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public enum SkirmishSide { Hero, Monster, }

    public class Skirmish
    {
        const int ResultLogLength = 200;

        public readonly List<PlayerCharacter> Bodies;
        public readonly List<PlayerCharacter> Order;
        public int Turn;
        public int Round = 1;
        private string _LastResult = "";
        // Every result the encounter showed, oldest first, under the title of its round. An outcome lies one step under its action.
        public readonly ActionLogHolder ResultLog;
        // The round whose title the logs got last, 0 before the first result.
        private int LoggedRound;
        // How deep the actions being reported lie inside the action that set them off, such as a Shove made by a Strike.
        private int FollowUpDepth;
        // The whole fight, kept after it ends: results with their rolls, and the decisions of the AI.
        public readonly FightRecord Record;
        public string LastResult
        {
            get
            {
                return _LastResult;
            }
            set
            {
                if (string.IsNullOrEmpty(value))
                {
                    _LastResult = value;
                    return;
                }

                Report(new CombatLogLine().AddText(value));
            }
        }
        public StrikeDegree? LastDegree;
        public int LastDamage;
        public int LastPenalty;
        public int NextFlatCheck;
        int OpeningReturn = -1;
        int OpeningSlot = -1;

        public readonly Strike Strikes;
        public readonly Activities Actions;
        public readonly Spellcast Spells;
        // How well each combatant detects the others, such as an invisible creature undetected by those that didn't see it turn invisible.
        public readonly EncounterAwareness Awareness;
        public readonly KeptHitRolls AIHitRolls;
        public readonly KeptSurroundings AISurroundings;
        // What the combatants recalled about the creatures in the fight.
        public readonly EncounterKnowledge Knowledge;
        public readonly CombatRelations Relations;
        public bool HasBegun { get; private set; }
        public bool IsComplete { get; private set; }
        private readonly OverworldEncounter Encounter;
        // What is under way for the creature the rules play now. A fight in turns has only the shared act; in real time, that one holds what happens outside the act of a
        // combatant, as a zone that burns those in it.
        public EncounterAct PlayedAct { get; private set; }
        private readonly EncounterAct SharedAct;
        // The act of each combatant, in real time.
        private readonly Dictionary<PlayerCharacter, EncounterAct> DicActByCombatant;
        // Every act of the fight, the shared one first.
        public readonly List<EncounterAct> ListAct;
        // The minion that acts in place of its master (EncounterAct).
        public PlayerCharacter CommandedMinion { get { return PlayedAct.CommandedMinion; } }
        public bool MinionActsUncommanded { get { return PlayedAct.MinionActsUncommanded; } }
        public bool HasPassedSharedActions { get { return PlayedAct.HasPassedSharedActions; } }

        public PlayerCharacter Active
        {
            get
            {
                if (Turn < 0 || Turn >= Order.Count)
                {
                    return null;
                }

                return Order[Turn];
            }
        }

        // The combatant that acts now: the commanded minion while it has the hand, otherwise the combatant whose turn it is.
        public PlayerCharacter Acting
        {
            get
            {
                if (CommandedMinion != null)
                {
                    return CommandedMinion;
                }

                return Active;
            }
        }

        public Skirmish(CombatRelations Relations = null, OverworldEncounter Encounter = null)
        {
            this.Encounter = Encounter;
            SharedAct = new EncounterAct(Encounter);
            PlayedAct = SharedAct;
            DicActByCombatant = new Dictionary<PlayerCharacter, EncounterAct>();
            ListAct = new List<EncounterAct>();
            ListAct.Add(SharedAct);
            Bodies = new List<PlayerCharacter>();
            Order = new List<PlayerCharacter>();
            ResultLog = new ActionLogHolder();
            Record = new FightRecord();
            if (Relations != null)
            {
                this.Relations = Relations;
            }
            else
            {
                this.Relations = new CombatRelations();
            }
            Strikes = new Strike(this);
            Actions = new Activities(this);
            Spells = new Spellcast(this);
            Awareness = new EncounterAwareness();
            AIHitRolls = new KeptHitRolls();
            AISurroundings = new KeptSurroundings(this);
            Knowledge = new EncounterKnowledge();
        }

        // Writes an action in the logs and makes it the last result. Inside a follow-up, it lies under the action that set it off and adds
        // to that action's result.
        public void Report(CombatLogLine Line)
        {
            string Text = Line.GetPlainText();
            if (FollowUpDepth > 0 && _LastResult.Length > 0)
            {
                _LastResult += " " + Text;
            }
            else
            {
                _LastResult = Text;
            }

            LogLine(Line, FollowUpDepth);
        }

        // Shows the player what to choose, or why a choice can't be made, in place of the last result. The logs don't get it: nothing happened in the fight.
        public void ShowPrompt(string Prompt)
        {
            _LastResult = Prompt;
        }

        // Writes what the last action brought about, one step under it, and adds it to the last result.
        public void ReportOutcome(CombatLogLine Line)
        {
            AddToLastResult(Line);
            LogLine(Line, FollowUpDepth + 1);
        }

        // Writes what the learner finds out from a secret check, such as a creature it finds with Seek, under the action: only the combatants on its side read it.
        // The encounter's log and its last result, which read as the heroes see the fight, show it only when the learner is a hero.
        public void ReportLearned(PlayerCharacter Learner, CombatLogLine Line)
        {
            SkirmishSide LearnerSide = Learner.Combat.Side;
            if (LearnerSide == SkirmishSide.Hero)
            {
                AddToLastResult(Line);
                ResultLog.AddLog(Line, FollowUpDepth + 1, SkirmishSide.Hero);
                if (ResultLog.ListLog.Count > ResultLogLength)
                {
                    ResultLog.RemoveOldestLog();
                }

                AddRecordEntry(Line, FollowUpDepth + 1);
            }

            foreach (PlayerCharacter Combatant in Bodies)
            {
                if (Combatant.Combat.Side == LearnerSide)
                {
                    Combatant.Logs.AddLog(Line, FollowUpDepth + 1, LearnerSide);
                }
            }
        }

        private void AddToLastResult(CombatLogLine Line)
        {
            string Text = Line.GetPlainText();
            if (_LastResult.Length > 0)
            {
                _LastResult += " " + Text;
            }
            else
            {
                _LastResult = Text;
            }
        }

        // The actions reported until EndFollowUp were set off by the last one: they lie under it and add to its result.
        // Only for actions that play out at once: in real time, another combatant could report while a longer one waits.
        public void StartFollowUp()
        {
            FollowUpDepth++;
        }

        public void EndFollowUp()
        {
            FollowUpDepth--;
        }

        void LogLine(CombatLogLine Line, int Indent)
        {
            // What happens outside a fight, such as a spell cast there, has no round.
            if (HasBegun && Round != LoggedRound)
            {
                LoggedRound = Round;
                AddLogLine(CombatLogLine.CreateRoundHeader(Round), 0);
            }

            AddLogLine(Line, Indent);
            AddRecordEntry(Line, Indent);
        }

        // The encounter's log reads as the heroes see it; each combatant keeps the fight in its own log, so it can be read once the
        // encounter is over.
        void AddLogLine(CombatLogLine Line, int Indent)
        {
            ResultLog.AddLog(Line, Indent, SkirmishSide.Hero);
            if (ResultLog.ListLog.Count > ResultLogLength)
            {
                ResultLog.RemoveOldestLog();
            }

            foreach (PlayerCharacter Combatant in Bodies)
            {
                Combatant.Logs.AddLog(Line, Indent, Combatant.Combat.Side);
            }
        }

        // The rolls and the combatants gathered for this result go with it in the fight record, the active combatant among them.
        void AddRecordEntry(CombatLogLine Line, int Indent)
        {
            foreach (PlayerCharacter Combatant in Bodies)
            {
                Record.AddCombatant(Combatant);
            }

            FightRecordEntry Entry = new FightRecordEntry(Round, Line, Indent);
            Record.ListEntry.Add(Entry);

            if (Turn >= 0 && Turn < Order.Count)
            {
                Entry.AddInvolved(Order[Turn]);
            }
            foreach (PlayerCharacter InvolvedCombatant in PlayedAct.ListPendingInvolved)
            {
                Entry.AddInvolved(InvolvedCombatant);
            }
            Entry.ListDetail.AddRange(PlayedAct.ListPendingDetail);
            PlayedAct.ListPendingDetail.Clear();
            PlayedAct.ListPendingInvolved.Clear();
        }

        // A roll or a step of the damage behind the next result.
        public void AddResultDetail(string Detail)
        {
            PlayedAct.ListPendingDetail.Add(Detail);
        }

        // A combatant the next result concerns, besides the one taking its turn.
        public void AddResultInvolved(PlayerCharacter Combatant)
        {
            if (!PlayedAct.ListPendingInvolved.Contains(Combatant))
            {
                PlayedAct.ListPendingInvolved.Add(Combatant);
            }
        }

        // The body leaves the fight, such as a banished summoned creature. A commanded minion gives the hand back.
        public void Remove(PlayerCharacter Body)
        {
            if (CommandedMinion == Body)
            {
                ReleaseMinion();
            }

            Bodies.Remove(Body);
            Order.Remove(Body);
        }

        public void Add(PlayerCharacter Body)
        {
            if (Body == null)
            {
                return;
            }

            if (HasBegun && Body.Combat.Owner == null && !Body.Combat.SkipTurn)
            {
                throw new InvalidOperationException("A new combatant must be explicitly excluded from the current initiative order.");
            }

            if (!Bodies.Contains(Body))
            {
                Bodies.Add(Body);
            }
        }









        public void Begin(int[] Rolls)
        {
            RollInitiative(Rolls);
            StartFirstTurn(null);
        }

        // The skills of the combatants help the others before initiative is rolled (Before Initiative), as a scout that warns its allies.
        private void WarnBeforeInitiative()
        {
            foreach (PlayerCharacter Combatant in Bodies)
            {
                Combatant.Combat.InitiativeCircumstanceBonus = Combatant.Combat.OwnInitiativeBonus;
                Combatant.Combat.InitiativeCircumstancePenalty = 0;
                Combatant.Combat.ChooseInitiativeSkill();
            }

            foreach (PlayerCharacter Combatant in Bodies)
            {
                if (Combatant.CurrentHP <= 0 || Combatant.Combat.Incapacitated || Combatant.Combat.PreventsActions())
                {
                    continue;
                }

                // The combatant itself is one of them, for what it does for its own roll.
                foreach (PlayerCharacter HelpedCombatant in Bodies)
                {
                    TraitMoment.Play(this, Combatant, HelpedCombatant, LifeSimRequirement.BeforeInitiativeRequirementName);
                }
            }
        }

        internal void RollInitiative(int[] Rolls)
        {
            if (HasBegun)
            {
                throw new InvalidOperationException("Initiative has already begun.");
            }

            HasBegun = true;
            IsComplete = false;
            Round = 1;
            Order.Clear();
            WarnBeforeInitiative();
            for (int B = 0; B < Bodies.Count; B++)
            {
                PlayerCharacter Body = Bodies[B];
                if (Body.Combat.SkipTurn || Body.Combat.Owner != null || Body.Combat.Dead || Body.CurrentHP <= 0 && Body.Combat.DyingValue <= 0)
                {
                    continue;
                }

                int Roll = 0;
                if (Rolls != null && B < Rolls.Length)
                {
                    Roll = Rolls[B];
                }

                Body.Combat.Initiative = Roll + Body.Combat.GetInitiativeModifier() + Body.ActiveSpells.GetBonus("Status", RollNames.Initiative) + Body.Combat.InitiativeCircumstanceBonus;
                Body.Combat.InitiativeNatural = Roll;
                Body.Combat.Initiative -= Body.Combat.InitiativeCircumstancePenalty;
                Body.ActiveSpells.EndSpellsForRoll(RollNames.Initiative);
                Order.Add(Body);
            }

            SortInitiative();
            Turn = -1;
            if (Order.Count == 0 || !HasLivingHostilePair())
            {
                Complete();
            }
        }

        // The creatures use the best d20 one of them rolled for initiative, each with its own modifier, before the first turn.
        public void ShareInitiativeRoll(List<PlayerCharacter> ListSharingCreature)
        {
            int BestNatural = 0;
            foreach (PlayerCharacter SharingCreature in ListSharingCreature)
            {
                BestNatural = Math.Max(BestNatural, SharingCreature.Combat.InitiativeNatural);
            }

            foreach (PlayerCharacter SharingCreature in ListSharingCreature)
            {
                SharingCreature.Combat.Initiative += BestNatural - SharingCreature.Combat.InitiativeNatural;
                SharingCreature.Combat.InitiativeNatural = BestNatural;
            }

            SortInitiative();
        }

        // The creature lets every other one act before it.
        public void GoLast(PlayerCharacter Who)
        {
            foreach (PlayerCharacter Combatant in Order)
            {
                Who.Combat.Initiative = Math.Min(Who.Combat.Initiative, Combatant.Combat.Initiative - 1);
            }

            SortInitiative();
        }

        private void SortInitiative()
        {
            Dictionary<PlayerCharacter, int> DicInitiativeOrder = new Dictionary<PlayerCharacter, int>();
            for (int B = 0; B < Bodies.Count; B++)
            {
                DicInitiativeOrder[Bodies[B]] = B;
            }

            Order.Sort(delegate (PlayerCharacter First, PlayerCharacter Second)
            {
                int InitiativeComparison = Second.Combat.Initiative.CompareTo(First.Combat.Initiative);
                if (InitiativeComparison != 0)
                {
                    return InitiativeComparison;
                }
                else if (First.Combat.WinsInitiativeTies != Second.Combat.WinsInitiativeTies)
                {
                    return Second.Combat.WinsInitiativeTies.CompareTo(First.Combat.WinsInitiativeTies);
                }
                else
                {
                    return DicInitiativeOrder[First].CompareTo(DicInitiativeOrder[Second]);
                }
            });
        }

        internal void StartFirstTurn(PlayerCharacter OpeningPlayer)
        {
            if (!HasBegun || IsComplete || Turn >= 0)
            {
                return;
            }
            Turn = 0;
            if (OpeningPlayer != null && OpeningPlayer != Active)
            {
                OfferOpening(OpeningPlayer);
                return;
            }
            StartTurn(Active);
        }

        public void OfferOpening(PlayerCharacter Who)
        {
            if (!HasBegun || IsComplete || Turn < 0 || Who == null || Active == Who)
            {
                return;
            }

            int Slot = Order.IndexOf(Who);
            if (Slot < 0)
            {
                return;
            }

            OpeningReturn = Turn;
            OpeningSlot = Slot;
            Turn = Slot;
            StartTurn(Who);
            Report(new CombatLogLine().AddCombatant(Who).AddText(" starts with ").AddNumber(Who.Combat.ActionsLeft).AddText(" actions."));
        }


        public void EndTurn()
        {
            if (!HasBegun || IsComplete || Active == null)
            {
                return;
            }

            PlayerCharacter Who = Active;
            OverworldEncounter Encounter = Who.Combat.CombatEncounter;
            if (Encounter != null && Encounter.Fight == this && (Encounter.GetAreaDamageStep() != null || Encounter.GetMovementContestChoice() != null))
            {
                return;
            }
            if (Encounter != null && Encounter.Fight == this && Encounter.OfferTurnEndCondition(Who))
            {
                return;
            }

            CompleteTurn();
        }

        internal void CompleteTurn()
        {
            PlayerCharacter Who = Active;
            // What a spell took from the checks of its last action goes with it.
            Who.Combat.LatestAction = null;
            foreach (PlayerCharacter Combatant in new List<PlayerCharacter>(Bodies))
            {
                Combatant.ActiveSpells.EndSpellsAfterHostileAction();
            }

            // A creature invisible except while it moves on its turn turns invisible again as the turn ends: those that see it now keep it hidden.
            if (Who.Combat.TookMoveAction && Who.ActiveSpells.HasInvisibilityUntilMoveAction())
            {
                Awareness.NoteBecomingInvisible(this, Who);
            }

            // Its saves against its conditions and afflictions, the effects that end with its turn, its persistent damage and its minions' turn ends, then the spells
            // that last until the end of the turn in progress, wait for the reactions and choices they ask: the next turn starts once they are over (StartNextTurn).
            StartSequence(new EncounterTurnEnd(this, Who), Who);
        }

        // Starts the turn of the next creature in the order, once the turn in progress ended (EncounterTurnEnd). The fight ends when no hostile creatures are left.
        public void StartNextTurn()
        {
            if (!HasLivingHostilePair())
            {
                Complete();
                return;
            }

            // Time stopped for the others: only a round of its own goes by for the creature.
            if (Active.ActiveSpells.KeepsTurn() && Active.CurrentHP > 0)
            {
                MoveToRound(Round + 1);
                StartTurn(Active);
                Report(new CombatLogLine().AddText("Time stands still: ").AddCombatant(Active).AddText(" goes on with ").AddNumber(Active.Combat.EncounterActionsLeft).AddText(" actions."));
                return;
            }

            int PreviousTurn = Turn;
            if (OpeningReturn >= 0)
            {
                PreviousTurn = OpeningReturn - 1;
                OpeningReturn = -1;
            }

            for (int O = 1; O <= Order.Count; O++)
            {
                int NextTurn = (PreviousTurn + O) % Order.Count;
                if (NextTurn == OpeningSlot)
                {
                    OpeningSlot = -1;
                    continue;
                }

                if (!Order[NextTurn].Combat.Dead && (Order[NextTurn].CurrentHP > 0 || Order[NextTurn].Combat.DyingValue > 0))
                {
                    if (NextTurn <= PreviousTurn)
                    {
                        Round++;
                    }

                    Turn = NextTurn;
                    StartTurn(Active);
                    if (Active.CurrentHP > 0)
                    {
                        Report(new CombatLogLine().AddCombatant(Active).AddText(" starts with ").AddNumber(Active.Combat.EncounterActionsLeft).AddText(" actions."));
                    }

                    return;
                }

                TickSourceStartConditions(Order[NextTurn]);
            }

            Complete();
        }

        // What ends with the creature's turn, once its saves against its conditions and afflictions are made. Returns what its flight says, empty when it says nothing.
        public string ApplyTurnEndEffects(PlayerCharacter Who)
        {
            OverworldEncounter Encounter = Who.Combat.CombatEncounter;
            Who.Combat.ClearNextActionEffects();
            string FlightResult = string.Empty;
            if (Encounter != null)
            {
                if (Encounter.Fight == this)
                {
                    Encounter.FinishThrownWeapons(Who);
                }
                Encounter.FinishAirEndpoint(Who, true);
            }
            if (Who.Combat.Flight != null)
            {
                FlightResult = Who.Combat.Flight.EndTurn(Who);
            }
            Who.Combat.Breath.EndTurn(this);
            Who.Combat.TickEndConditions();
            Who.Combat.ReturnSuspendedConditions();
            ConditionRules.EndConditionsWithoutAnchor(Who);
            Who.ActiveSpells.EndSpellsAboveHitPoints();
            ConditionRules.FollowSpellAnchors(Who, true);
            ApplyZoneMoments(Who, LifeSimRequirement.SpellZoneTurnEndRequirementName);
            EndZoneTurns(Who);
            ApplyTargetMoments(Who, LifeSimRequirement.SpellTargetTurnEndRequirementName);
            Who.ActiveSpells.EndUnsustainedSpells();
            ApplyUserTurnEndMoments(Who);
            TraitMoment.Play(this, Who, Who, LifeSimRequirement.EndsTurnRequirementName);
            Who.ActiveSpells.EndSpellsAtTurnEnd();
            foreach (PlayerCharacter Combatant in Bodies)
            {
                Combatant.ActiveSpells.EndTimedEffects(Who, false);
                Combatant.Combat.TickSourceConditions(Who, "SourceEnd");
                Combatant.Combat.TickGrappleHolds(Who);
                Combatant.Combat.TickStrikeOpenings(Who);
            }
            Who.Combat.OffGuardMelee = false;
            Who.Combat.OffGuardMeleeFrom = null;
            Awareness.EndObservationBlocks(Who);
            Awareness.EndDiversions(this, Who);
            Awareness.ForgetTurnStart(Who);

            return FlightResult;
        }

        // In real time every combatant acts at once, each in an act of its own. Its turn starts with the fight, and each 6 seconds make a round that ends then starts the
        // turn of every combatant. Persistent damage and dying recovery count on their own, in RealTimeCombat.
        internal void StartRealTime()
        {
            foreach (PlayerCharacter Combatant in Order)
            {
                EncounterAct CombatantAct = new EncounterAct(Encounter);
                DicActByCombatant.Add(Combatant, CombatantAct);
                ListAct.Add(CombatantAct);
            }

            foreach (PlayerCharacter Combatant in Order)
            {
                StartRealTimeTurn(Combatant);
            }

            PlaySharedAct();
        }

        // The combatant comes into a real-time fight under way, and starts its first turn there.
        public void AddArrival(PlayerCharacter Arrival)
        {
            Bodies.Add(Arrival);
            Order.Add(Arrival);
            EncounterAct ArrivalAct = new EncounterAct(Encounter);
            DicActByCombatant.Add(Arrival, ArrivalAct);
            ListAct.Add(ArrivalAct);
            StartRealTimeTurn(Arrival);
            PlaySharedAct();
        }

        // The combatant is out of a real-time fight that goes on: nothing of the others counts by its turns anymore, nor holds it.
        public void RemoveLeaver(PlayerCharacter Leaver)
        {
            List<PlayerCharacter> ListLeaver = new List<PlayerCharacter> { Leaver };
            Leaver.Combat.ExpireTemporaryHitPoints();
            Leaver.Combat.CountTimedSourceConditionsOnOwnTurns(Bodies);
            Leaver.Combat.ClearStrikeOpenings();
            Leaver.Combat.ClearNextActionEffects();
            Leaver.Combat.StanceDefenseArmor = 0;
            Leaver.Combat.ClearGrappleHolds();
            Remove(Leaver);
            foreach (PlayerCharacter Combatant in Bodies)
            {
                Combatant.Combat.CountTimedSourceConditionsOnOwnTurns(ListLeaver);
            }

            EncounterAct LeaverAct;
            if (DicActByCombatant.TryGetValue(Leaver, out LeaverAct))
            {
                DicActByCombatant.Remove(Leaver);
                ListAct.Remove(LeaverAct);
            }

            // The one whose action the rules last looked at may be the one that left, or the last in the order.
            if (Order.Count > 0)
            {
                SetActing(Order[0]);
                PlaySharedAct();
            }
        }

        // The count of the rounds jumps ahead. Its dead have been dead for as many rounds as before.
        public void MoveToRound(int NextRound)
        {
            foreach (PlayerCharacter Body in Bodies)
            {
                Body.Combat.DeathRound += NextRound - Round;
            }

            Round = NextRound;
        }

        // The combatant goes on in another fight, that this one met.
        public void HandOver(PlayerCharacter Combatant)
        {
            Remove(Combatant);
            EncounterAct FormerAct;
            if (DicActByCombatant.TryGetValue(Combatant, out FormerAct))
            {
                DicActByCombatant.Remove(Combatant);
                ListAct.Remove(FormerAct);
            }
        }

        // It comes from another fight, in the middle of its turn. HasTurns: false for a minion, which acts on those of its master.
        public void TakeOver(PlayerCharacter Combatant, bool HasTurns)
        {
            Bodies.Add(Combatant);
            if (HasTurns)
            {
                Order.Add(Combatant);
                EncounterAct NewAct = new EncounterAct(Encounter);
                DicActByCombatant.Add(Combatant, NewAct);
                ListAct.Add(NewAct);
            }
        }

        // What is under way for the creature: the shared act in a fight in turns. A minion acts within the act of its master.
        public EncounterAct GetAct(PlayerCharacter Creature)
        {
            EncounterAct CreatureAct;
            if (DicActByCombatant.TryGetValue(Creature, out CreatureAct))
            {
                return CreatureAct;
            }

            if (Creature.Combat.Owner != null && DicActByCombatant.TryGetValue(Creature.Combat.Owner, out CreatureAct))
            {
                return CreatureAct;
            }

            return SharedAct;
        }

        public void PlaySharedAct()
        {
            PlayedAct = SharedAct;
        }

        public void PlayAct(EncounterAct ContinuedAct)
        {
            PlayedAct = ContinuedAct;
        }

        internal void AdvanceRealTimeRound()
        {
            Round++;
            if (!HasLivingHostilePair())
            {
                Complete();
                return;
            }

            foreach (PlayerCharacter Combatant in Order)
            {
                GetAct(Combatant).IsTurnDue = true;
            }
        }

        // The turn of the combatant ends with the round and its next one starts, once nothing it does is under way.
        internal void StartNextRealTimeTurn(PlayerCharacter Combatant)
        {
            PlayedAct.IsTurnDue = false;
            if (Combatant.Combat.Dead)
            {
                return;
            }

            StartSequence(new EncounterFreedWeaponTurns(Combatant), Combatant);
            StartSequence(new EncounterIncarnateDeparture(this, Combatant), Combatant);
            ConditionRules.AttemptRecoverySaves(Combatant, this);
            Combatant.Afflictions.AdvanceRound(this);
            string FlightResult = ApplyTurnEndEffects(Combatant);
            if (!string.IsNullOrEmpty(FlightResult))
            {
                LastResult = FlightResult;
            }

            StartRealTimeTurn(Combatant);
        }

        private void StartRealTimeTurn(PlayerCharacter Combatant)
        {
            if (Combatant.Combat.Dead)
            {
                return;
            }

            SetActing(Combatant);
            ApplyTurnStartEffects(Combatant);
            if (Combatant.CurrentHP > 0)
            {
                StartTurnActions(Combatant);
            }
        }

        // Makes Who the combatant whose action the rules resolve now, in real time where every combatant acts at once: what it does goes on in its own act.
        internal void SetActing(PlayerCharacter Who)
        {
            Turn = Order.IndexOf(Who);
            PlayedAct = GetAct(Who);
        }

        private bool HasLivingHostilePair()
        {
            for (int B = 0; B < Bodies.Count; B++)
            {
                PlayerCharacter First = Bodies[B];
                if (First.CurrentHP <= 0)
                {
                    continue;
                }

                for (int J = B + 1; J < Bodies.Count; J++)
                {
                    PlayerCharacter Second = Bodies[J];
                    if (Second.CurrentHP > 0 && Relations.IsHostile(First, Second))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private void Complete()
        {
            LoseStatues();
            ClearSourceEndConditions();
            IsComplete = true;
            Turn = -1;
            LastResult = "Combat ended.";
            Record.Ended = true;
        }

        // Those that were turned to stone and whose side lost are lost too: nobody is left to turn them back to flesh.
        private void LoseStatues()
        {
            foreach (PlayerCharacter Statue in Bodies)
            {
                if (Statue.CurrentHP <= 0 || !Statue.Combat.HasFlag(ConditionRules.TurnedToStoneFlag))
                {
                    continue;
                }

                foreach (PlayerCharacter Survivor in Bodies)
                {
                    if (Survivor.CurrentHP > 0 && !Survivor.Combat.HasFlag(ConditionRules.TurnedToStoneFlag) && Relations.IsEnemy(Survivor, Statue))
                    {
                        FightRoll.Kill(Statue);
                        break;
                    }
                }
            }
        }

        internal void ClearSourceEndConditions()
        {
            foreach (PlayerCharacter Combatant in Bodies)
            {
                Combatant.Combat.ExpireTemporaryHitPoints();
                Combatant.Combat.CountTimedSourceConditionsOnOwnTurns(Bodies);
                Combatant.Combat.ClearStrikeOpenings();
                Combatant.Combat.ClearEncounterCooldowns();
                Combatant.Combat.ClearNextActionEffects();
                Combatant.Combat.StanceDefenseArmor = 0;
                Combatant.Combat.ClearGrappleHolds();
            }
        }


        private void TickSourceStartConditions(PlayerCharacter Source)
        {
            foreach (PlayerCharacter Combatant in Bodies)
            {
                Combatant.Combat.TickSourceConditions(Source, "SourceStart");
            }
        }

        public void StartTurn(PlayerCharacter Who)
        {
            if (Who == null || Who.Combat.Dead)
            {
                return;
            }

            foreach (PlayerCharacter Combatant in Bodies)
            {
                if (Combatant != Who)
                {
                    Combatant.Combat.ExtraReactions.StartOtherTurn(Relations.IsHostile(Combatant, Who));
                }
            }

            TrueSight.CheckIllusions(this);
            StartLockedActions(Who);
            ApplyTurnStartEffects(Who);
            StartMinionTurns(Who);
            if (Who.CurrentHP <= 0)
            {
                if (Who.Combat.DyingValue <= 0)
                {
                    return;
                }

                if (!WakesBeforeRecoveryCheck(Who))
                {
                    int DyingValueBeforeCheck = Who.Combat.DyingValue;
                    LastResult = FightRoll.RollRecoveryCheck(Who, RandomHelper.Next(20) + 1);
                    if (Who.Combat.DyingValue >= FightRoll.GetMaximumDying(Who))
                    {
                        StartRecoveryDeath(Who, DyingValueBeforeCheck);
                    }

                    return;
                }
            }

            StartTurnActions(Who);
        }

        // A spell that makes the creature use the actions of its last turn again.
        private static void StartLockedActions(PlayerCharacter Who)
        {
            Who.Combat.Locked = null;
            foreach (ActiveSpell AffectingSpell in Who.ActiveSpells.GetAffectingSpells())
            {
                if (AffectingSpell.ActionLock != null)
                {
                    AffectingSpell.ActionLock.StartTurn(Who, AffectingSpell);
                }
            }

            Who.Combat.ListTurnAction.Clear();
        }

        // What the start of the turn of Who changes, whether or not it can act.
        private void ApplyTurnStartEffects(PlayerCharacter Who)
        {
            Who.Combat.FreeSustainsLeft = 0;
            Who.Combat.ExpireTemporaryHitPoints();
            TickSourceStartConditions(Who);
            BattleCondition.TickTurnStart(Who.Combat);
            Who.Combat.TookMoveAction = false;
            Who.Combat.EnteredStanceThisTurn = Who.Combat.EnteredStanceAtInitiative;
            Who.Combat.EnteredStanceAtInitiative = false;
            Who.Combat.AdvanceEncounterCooldowns();
            Who.ActiveSpells.AdvanceRound();
            Who.Combat.AdvanceFlights();
            Who.Combat.GrantedStrideFeet = 0;
            Who.Combat.ClearWeaponStrikeHistory();
            foreach (PlayerCharacter Combatant in Bodies)
            {
                Combatant.ActiveSpells.EndTimedEffects(Who, true);
            }

            ApplyZoneMoments(Who, LifeSimRequirement.SpellZoneTurnStartRequirementName);
            Who.ActiveSpells.RollKeptDice(this);
            ApplyTargetMoments(Who, LifeSimRequirement.SpellTargetTurnStartRequirementName);
            TraitMoment.Play(this, Who, Who, LifeSimRequirement.StartsTurnRequirementName);
            ApplyBarrierUserMoments(Who);
            foreach (ActiveSpell OwnSpell in Who.ActiveSpells.GetCastSpells())
            {
                MovingZoneRules.DriftZones(this, OwnSpell);
                if (OwnSpell.SustainRules.MovesZoneEachTurn && Who.ActiveSpells.IsLasting(OwnSpell))
                {
                    StartSequence(new EncounterZoneMove(this, OwnSpell), Who);
                }
            }

            foreach (ActiveSpell OwnSpell in Who.ActiveSpells.GetCastSpells())
            {
                if (OwnSpell.ActsOnUserTurnStart)
                {
                    ApplyUserTurnMoment(OwnSpell, LifeSimRequirement.SpellUserTurnStartRequirementName);
                }
            }

            ConditionRules.AttemptSourceTurnRecoverySaves(Who, this);
        }

        // The spells of the creature that act at the end of its turn act on the creatures in their zone, as a cloud whose rain burns the undead.
        private void ApplyUserTurnEndMoments(PlayerCharacter SpellUser)
        {
            foreach (ActiveSpell OwnSpell in SpellUser.ActiveSpells.GetCastSpells())
            {
                if (OwnSpell.ActsOnUserTurnEnd)
                {
                    ApplyUserTurnMoment(OwnSpell, LifeSimRequirement.SpellUserTurnEndRequirementName);
                }
            }
        }

        // It also has the moves it gives at that moment made, as a teleportation at the end of each turn.
        private void ApplyUserTurnMoment(ActiveSpell OwnSpell, string MomentRequirementName)
        {
            if (OwnSpell.SpellUser.Combat.CombatEncounter != null)
            {
                StartSequence(new EncounterTurnMoves(OwnSpell, OwnSpell.SourceCastableSpell.CreateMomentMoves(OwnSpell, MomentRequirementName)), OwnSpell.SpellUser);
            }

            if (OwnSpell.ListZone.Count > 0)
            {
                OwnSpell.SourceCastableSpell.ApplyMomentIn(this, OwnSpell, OwnSpell.ListZone[0].GetArea(CombatFrame.FrameOf(OwnSpell.SpellUser)), MomentRequirementName,
                    new List<EncounterSequence>());
                return;
            }

            foreach (PlayerCharacter AffectedCreature in new List<PlayerCharacter>(OwnSpell.ListAffected))
            {
                OwnSpell.SourceCastableSpell.ApplyMoment(this, OwnSpell, AffectedCreature, MomentRequirementName, true);
            }
        }

        // True for a creature on ground that slows it: the terrain of the map, that of a spell, or its own condition. A creature in flight is above it.
        public bool IsInDifficultTerrain(PlayerCharacter Creature)
        {
            if (OverworldEncounter.IsHoldingFlight(Creature))
            {
                return false;
            }

            return new StrideBudget(Creature, CombatFrame.FrameOf(Creature), GetSpellZones()).IsSlowedAt(Creature.Position);
        }

        // The zones of the spells that last on the field.
        public List<SpellZone> GetSpellZones()
        {
            List<SpellZone> ListZone = new List<SpellZone>();
            foreach (PlayerCharacter SpellUser in Bodies)
            {
                SpellUser.ActiveSpells.AddZonesTo(ListZone);
            }

            return ListZone;
        }

        // The barriers the spells raised on the field, as a wall of stone.
        public List<SpellBarrier> GetSpellBarriers()
        {
            List<SpellBarrier> ListBarrier = new List<SpellBarrier>();
            foreach (PlayerCharacter SpellUser in Bodies)
            {
                SpellUser.ActiveSpells.AddBarriersTo(ListBarrier);
            }

            return ListBarrier;
        }

        // True when a barrier of the fight that stops effects stands between the two creatures, as a wall of stone a melee Strike can't reach across.
        public bool IsEffectBlockedByBarrier(PlayerCharacter From, PlayerCharacter To)
        {
            foreach (SpellBarrier StandingBarrier in GetSpellBarriers())
            {
                Vector3 FromPoint = StandingBarrier.ToBarrierFrame(From.Position, CombatFrame.FrameOf(From)) + SpellBarrier.LineRise;
                Vector3 ToPoint = StandingBarrier.ToBarrierFrame(To.Position, CombatFrame.FrameOf(To)) + SpellBarrier.LineRise;
                if (StandingBarrier.BlocksEffectAcross(FromPoint, ToPoint))
                {
                    return true;
                }
            }

            return false;
        }

        // Runs the moment of the skills of each zone the creature stands in, such as the start of its turn in it.
        // Each spell affecting the creature acts at the start or the end of its turn, such as a save it attempts each turn against a spell's tentacle.
        private void ApplyTargetMoments(PlayerCharacter Creature, string MomentRequirementName)
        {
            foreach (ActiveSpell AffectingSpell in Creature.ActiveSpells.GetAffectingSpells())
            {
                if (AffectingSpell.ActsOnTurns)
                {
                    AffectingSpell.SourceCastableSpell.ApplyMoment(this, AffectingSpell, Creature, MomentRequirementName, true);
                }
            }
        }

        // At the start of the turn of a spell user, each of its barriers that acts then acts on a creature in its zone its user chooses, as the limbs of a wall of
        // bones that strike a creature beside it (EncounterBarrierUserTurnStart).
        private void ApplyBarrierUserMoments(PlayerCharacter SpellUser)
        {
            List<ActiveSpell> ListActingSpell = new List<ActiveSpell>();
            foreach (ActiveSpell OwnSpell in SpellUser.ActiveSpells.GetCastSpells())
            {
                if (OwnSpell.ListBarrier.Count > 0 && OwnSpell.ActsOnBarrierUserTurnStart)
                {
                    ListActingSpell.Add(OwnSpell);
                }
            }

            if (ListActingSpell.Count > 0)
            {
                StartSequence(new EncounterBarrierUserTurnStart(this, SpellUser, ListActingSpell), SpellUser);
            }
        }

        // The zones of spells let go of the creature, or hold it, only until the end of its turn: one that spared it gives it what its spell gives again.
        private void EndZoneTurns(PlayerCharacter Creature)
        {
            foreach (SpellZone ActiveZone in GetSpellZones())
            {
                if (ActiveZone.EndCreatureTurn(Creature) && ActiveZone.ListInside.Contains(Creature))
                {
                    GiveZoneEffect(ActiveZone, Creature);
                }
            }
        }

        // The creature begins a move action in the zones of spells: the Spell Zone Move Start moment of each acts on it. It counts as an entry of the zone for the move
        // action. The saves it starts are added to the list, for the move to wait for them.
        public void ApplyMoveStartMoments(PlayerCharacter Mover, List<EncounterSequence> ListStartedSequence)
        {
            foreach (SpellZone ActiveZone in GetSpellZones())
            {
                CastableSpell SourceCastableSpell = ActiveZone.SourceSpell.SourceCastableSpell;
                if (!SourceCastableSpell.HasSkillsForMoment(LifeSimRequirement.SpellZoneMoveStartRequirementName) || !ActiveZone.Contains(this, Mover)
                    || ActiveZone.HasActedThisTurn(Mover, Round, Turn))
                {
                    continue;
                }

                ActiveZone.RecordEntry(Mover, Round);
                EncounterSequence StartedSequence = SourceCastableSpell.ApplyZoneMoment(this, ActiveZone, Mover, LifeSimRequirement.SpellZoneMoveStartRequirementName);
                if (StartedSequence != null)
                {
                    ListStartedSequence.Add(StartedSequence);
                }
            }
        }

        // The zones the creature stands in act on it as it starts a Strike or a spell there. The moment only comes in an encounter.
        public void ApplyActStartMoments(PlayerCharacter Creature, string MomentRequirementName, List<EncounterSequence> ListStartedSequence)
        {
            foreach (SpellZone ActiveZone in GetSpellZones())
            {
                CastableSpell SourceCastableSpell = ActiveZone.SourceSpell.SourceCastableSpell;
                if (!SourceCastableSpell.HasSkillsForMoment(MomentRequirementName) || !ActiveZone.Contains(this, Creature) || !SourceCastableSpell.CanAffect(this, Creature))
                {
                    continue;
                }

                EncounterSequence StartedSequence = SourceCastableSpell.ApplyZoneMoment(this, ActiveZone, Creature, MomentRequirementName);
                if (StartedSequence != null)
                {
                    ListStartedSequence.Add(StartedSequence);
                }
            }
        }

        private void ApplyZoneMoments(PlayerCharacter Creature, string MomentRequirementName)
        {
            foreach (SpellZone ActiveZone in GetSpellZones())
            {
                CastableSpell SourceCastableSpell = ActiveZone.SourceSpell.SourceCastableSpell;
                // A moment the spell does nothing at doesn't count for a zone that acts once per turn: it still acts at the turn's end.
                if (ActiveZone.Contains(this, Creature) && !ActiveZone.HasActedThisTurn(Creature, Round, Turn) && SourceCastableSpell.HasSkillsForMoment(MomentRequirementName))
                {
                    ActiveZone.RecordAction(Creature, Round, Turn);
                    SourceCastableSpell.ApplyZoneMoment(this, ActiveZone, Creature, MomentRequirementName);
                }
            }
        }

        // Updates the creatures standing in each zone. A zone that affects the creatures inside gives its spell to those that enter it and that the spell can affect,
        // and takes it from those that leave it. The Spell Zone Enter moment runs for each creature that enters a zone, as often as the zone allows (once per round
        // unless it says otherwise), and the Spell Zone Leave moment for each creature that leaves one. A trail follows the creature that leaves it, and the squares
        // of a zone the creatures that move through them (SpellZoneClearing). Lines drawn from creature to creature break once they are too long.
        public void UpdateSpellZones()
        {
            List<PlayerCharacter> ListEntered = new List<PlayerCharacter>();
            List<PlayerCharacter> ListLeft = new List<PlayerCharacter>();
            foreach (SpellZone ActiveZone in GetSpellZones())
            {
                ListEntered.Clear();
                ListLeft.Clear();
                ActiveSpell SourceSpell = ActiveZone.SourceSpell;
                if (SourceSpell.ReachesFromZone && FarHand.IsOutOfPlace(SourceSpell))
                {
                    SourceSpell.SpellUser.ActiveSpells.EndSpell(SourceSpell);
                    continue;
                }

                if (ActiveZone.Lines != null)
                {
                    BreakAnchorLines(ActiveZone);
                    if (ActiveZone.Lines.ListLine.Count == 0)
                    {
                        SourceSpell.SpellUser.ActiveSpells.EndSpell(SourceSpell);
                        continue;
                    }
                }

                if (ActiveZone.Trail != null)
                {
                    ActiveZone.Trail.Follow(SourceSpell);
                }

                ActiveZone.UpdateCreaturesInside(this, ListEntered, ListLeft);
                foreach (PlayerCharacter LeavingCreature in ListLeft)
                {
                    SourceSpell.SourceCastableSpell.ApplyZoneMoment(this, ActiveZone, LeavingCreature, LifeSimRequirement.SpellZoneLeaveRequirementName);
                    if (ActiveZone.AffectsCreaturesInside && SourceSpell.ListAffected.Contains(LeavingCreature))
                    {
                        SourceSpell.SpellUser.ActiveSpells.RemoveAffectedCreature(SourceSpell, LeavingCreature);
                    }
                }

                foreach (PlayerCharacter EnteringCreature in ListEntered)
                {
                    GiveZoneEffect(ActiveZone, EnteringCreature);
                    if (!ActiveZone.IsRepeatedEntry(EnteringCreature, Round) && !ActiveZone.HasActedThisTurn(EnteringCreature, Round, Turn))
                    {
                        ActiveZone.RecordEntry(EnteringCreature, Round);
                        if (SourceSpell.SourceCastableSpell.HasSkillsForMoment(LifeSimRequirement.SpellZoneEnterRequirementName))
                        {
                            ActiveZone.RecordAction(EnteringCreature, Round, Turn);
                            SourceSpell.SourceCastableSpell.ApplyZoneMoment(this, ActiveZone, EnteringCreature, LifeSimRequirement.SpellZoneEnterRequirementName);
                        }
                    }
                }

                if (ActiveZone.Squares != null)
                {
                    SpellZoneClearing.FollowCreatures(this, ActiveZone);
                }

                if (ActiveZone.Openings != null && Encounter != null)
                {
                    ActiveZone.Openings.Follow(Encounter, ActiveZone);
                }
            }
        }

        // Drops the lines of the zone whose anchors moved too far apart, and those that no longer lead to the spell user.
        private void BreakAnchorLines(SpellZone LineZone)
        {
            int BrokenLineCount = LineZone.Lines.BreakLines();
            if (BrokenLineCount == 0)
            {
                return;
            }

            CombatLogLine BreakLine = new CombatLogLine().AddNumber(BrokenLineCount);
            if (BrokenLineCount == 1)
            {
                BreakLine.AddText(" line of ");
            }
            else
            {
                BreakLine.AddText(" lines of ");
            }

            BreakLine.AddAction(LineZone.SourceSpell.CastSpell.Name).AddText(" from ").AddCombatant(LineZone.SourceSpell.SpellUser);
            if (BrokenLineCount == 1)
            {
                BreakLine.AddText(" breaks.");
            }
            else
            {
                BreakLine.AddText(" break.");
            }

            Report(BreakLine);
        }

        // The creature standing in the zone gets what the spell gives there, when the spell can affect it and the zone doesn't spare it. A spell that gives its effect
        // on a result gives it back to the creatures that already have it.
        private void GiveZoneEffect(SpellZone ActiveZone, PlayerCharacter Creature)
        {
            ActiveSpell SourceSpell = ActiveZone.SourceSpell;
            bool GetsEffect = !SourceSpell.GivesEffectOnResult || SourceSpell.ListEffectBearer.Contains(Creature);
            if (ActiveZone.AffectsCreaturesInside && GetsEffect && !ActiveZone.SparesUntilTurnEnd(Creature) && SourceSpell.SourceCastableSpell.CanAffect(this, Creature))
            {
                SourceSpell.SpellUser.ActiveSpells.AddAffectedCreature(SourceSpell, Creature);
            }
        }

        // The actions, reactions and turn choices of a living combatant whose turn starts.
        private void StartTurnActions(PlayerCharacter Who)
        {
            bool PlayerChoosesActionLoss = Who.Combat.CombatEncounter != null && OverworldEncounter.GetManualUser(Who) != null;
            Who.Combat.StartEncounterActions(3, PlayerChoosesActionLoss);
            PlayerCharacter LifeSharer = GetLifeSharer(Who);
            if (LifeSharer != null)
            {
                Who.Combat.StartSharedTurn(LifeSharer.Combat, 3);
            }

            ResetTurnState(Who);
            // A new turn starts for everyone: a reaction made during it can be a flourish too.
            foreach (PlayerCharacter Combatant in Bodies)
            {
                Combatant.Combat.FlourishUsed = false;
            }

            OverworldEncounter Encounter = Who.Combat.CombatEncounter;
            if (Encounter != null && Encounter.Fight == this)
            {
                Encounter.OfferStartTurnStance(Who);
            }
        }

        // What a turn clears for its combatant: its Strikes, its reaction, and the bonuses that last until its next turn.
        private void ResetTurnState(PlayerCharacter Who)
        {
            Awareness.NoteTurnStart(this, Who);
            Who.Combat.StrikesThisTurn = 0;
            Who.Combat.WallHolds.StartTurn();
            Who.Combat.AssuredChecks.Forget();
            Who.Combat.FooledItem = null;
            Who.Combat.ListHurtThisTurn.Clear();
            Who.UnarmedAttacks.RecoverLostAttacks();
            Who.Combat.Attacked = false;
            Who.Combat.FlourishUsed = false;
            Who.Combat.CircumstanceArmor = 0;
            Who.Combat.StanceResistanceFloor = 0;
            Who.Combat.StanceDefenseArmor = 0;
            if (Who.Combat.KeepsShieldRaised())
            {
                ShieldBlock.Raise(Who);
            }
            else
            {
                ShieldBlock.Lower(Who);
            }
            bool LosesReaction = Who.Combat.LosesReaction();
            if (LosesReaction)
            {
                Who.Combat.ReactionLeft = 0;
            }
            else
            {
                Who.Combat.ReactionLeft = 1;
            }
            Who.Combat.ExtraReactions.StartTurn(LosesReaction);
            for (int B = 0; B < Bodies.Count; B++)
            {
                Bodies[B].Combat.ReleaseFrom(Who);
            }
        }

        // A minion has no turn of its own: its turn starts with its master's, without actions until the master commands it, and a minion has no reaction.
        private void StartMinionTurns(PlayerCharacter Master)
        {
            PlayedAct.CommandedMinion = null;
            PlayedAct.MinionActsUncommanded = false;
            PlayedAct.ActsWithMasterActions = false;
            PlayedAct.HasPassedSharedActions = false;
            PlayedAct.ListMinionThatActed.Clear();
            for (int B = 0; B < Bodies.Count; B++)
            {
                PlayerCharacter Minion = Bodies[B];
                if (Minion.Combat.Owner != Master || Minion.Combat.Dead)
                {
                    continue;
                }

                ApplyTurnStartEffects(Minion);
                if (Minion.CurrentHP > 0)
                {
                    ResetTurnState(Minion);
                    Minion.Combat.ActionsLeft = 0;
                    Minion.Combat.ReactionLeft = 0;
                }
            }
        }

        // The turn of each minion of the master ends with the master's: no minion keeps the hand. Returns the living minions, whose saves, turn-end effects and
        // persistent damage follow (EncounterTurnEnd).
        public List<PlayerCharacter> EndMinionTurns(PlayerCharacter Master)
        {
            PlayedAct.CommandedMinion = null;
            PlayedAct.MinionActsUncommanded = false;
            List<PlayerCharacter> ListMinion = new List<PlayerCharacter>();
            for (int B = 0; B < Bodies.Count; B++)
            {
                PlayerCharacter Minion = Bodies[B];
                if (Minion.Combat.Owner == Master && !Minion.Combat.Dead)
                {
                    ListMinion.Add(Minion);
                }
            }

            return ListMinion;
        }

        // A living minion of the combatant whose turn it is, that has not acted on this turn, while no other minion has the hand.
        public bool CanCommandMinion(PlayerCharacter Minion)
        {
            return CommandedMinion == null && !Minion.LivesByMaster() && !Minion.Combat.IsDecoy && Minion.Combat.Owner != null && Minion.Combat.Owner == Active && !Minion.Combat.Dead && Minion.CurrentHP > 0
                && Bodies.Contains(Minion) && !PlayedAct.ListMinionThatActed.Contains(Minion);
        }

        // The first minion of the master that it can command now, or null.
        public PlayerCharacter GetCommandableMinion(PlayerCharacter Master)
        {
            for (int B = 0; B < Bodies.Count; B++)
            {
                PlayerCharacter Minion = Bodies[B];
                if (Minion.Combat.Owner == Master && CanCommandMinion(Minion))
                {
                    return Minion;
                }
            }

            return null;
        }

        // A minion that would act now without being commanded, such as a mature animal companion, or null.
        public PlayerCharacter GetUncommandedMinion(PlayerCharacter Master)
        {
            for (int B = 0; B < Bodies.Count; B++)
            {
                PlayerCharacter Minion = Bodies[B];
                if (Minion.Combat.Owner == Master && CanCommandMinion(Minion) && Minion.Uncommanded.Actions > 0)
                {
                    return Minion;
                }
            }

            return null;
        }

        // The master gives the minion its actions and the hand: the minion acts now, and the master goes on once the minion is done.
        public void CommandMinion(PlayerCharacter Minion, int Actions)
        {
            GiveMinionActions(Minion, Actions);
            PlayedAct.MinionActsUncommanded = false;
        }

        // The minion acts on its own with its uncommanded actions; its master can no longer command it on this turn.
        public void LetMinionActUncommanded(PlayerCharacter Minion)
        {
            GiveMinionActions(Minion, Minion.Uncommanded.Actions);
            PlayedAct.MinionActsUncommanded = true;
        }

        // A minion gains its actions when it is given the hand, and the conditions that change actions, such as slowed or quickened, apply then.
        private void GiveMinionActions(PlayerCharacter Minion, int Actions)
        {
            bool PlayerChoosesActionLoss = Minion.Combat.CombatEncounter != null && OverworldEncounter.GetManualUser(Minion) != null;
            Minion.Combat.StartEncounterActions(Actions, PlayerChoosesActionLoss);
            PlayedAct.ListMinionThatActed.Add(Minion);
            PlayedAct.CommandedMinion = Minion;
        }

        // True for the combatant that acts now, and for the one that lives by the same life: they act on the same turn.
        public bool IsActing(PlayerCharacter Combatant)
        {
            return Acting != null && Acting.Vitality == Combatant.Vitality;
        }

        // The companion in the fight that lives by the character's life, or null.
        public PlayerCharacter GetLifeSharer(PlayerCharacter Character)
        {
            PlayerCharacter LifeSharer = Character.Vitality.GetOther(Character);
            if (LifeSharer == null || !Bodies.Contains(LifeSharer))
            {
                return null;
            }

            return LifeSharer;
        }

        // Whether the companion that lives by the life of the character whose turn it is can take the hand now: with actions added to theirs, once a turn, or with those the
        // character has left.
        public bool CanShareActions(PlayerCharacter Master, int AddedActions)
        {
            PlayerCharacter LifeSharer = GetLifeSharer(Master);
            if (CommandedMinion != null || Master != Active || LifeSharer == null || LifeSharer.CurrentHP <= 0 || LifeSharer.Combat.PreventsActions())
            {
                return false;
            }

            if (AddedActions > 0)
            {
                return !PlayedAct.ListMinionThatActed.Contains(LifeSharer) && (Master.Combat.ActionsLeft > 0 || Master.Combat.HasActedThisTurn);
            }

            return Master.Combat.ActionsLeft > 0 || LifeSharer.Combat.QuickenedActionLeft;
        }

        // The companion takes the hand with actions of its own.
        public void LendActions(PlayerCharacter Companion, int Actions, bool OncePerTurn)
        {
            Companion.Combat.ActionsLeft = Actions;
            Companion.Combat.HasCompletedActions = false;
            if (OncePerTurn)
            {
                PlayedAct.ListMinionThatActed.Add(Companion);
            }

            PlayedAct.CommandedMinion = Companion;
        }

        // The companion takes the hand with the actions its master has left. Those it doesn't use come back to the master (ReleaseMinion).
        public void ShareActions(PlayerCharacter Companion)
        {
            PlayedAct.SharedActionCount = Active.Combat.ActionsLeft;
            Companion.Combat.ActionsLeft = PlayedAct.SharedActionCount;
            Companion.Combat.HasCompletedActions = false;
            Active.Combat.ActionsLeft = 0;
            PlayedAct.ActsWithMasterActions = true;
            PlayedAct.CommandedMinion = Companion;
        }

        // The commanded minion gives the hand back to its master, with the actions it did not use lost.
        public void ReleaseMinion()
        {
            if (PlayedAct.ActsWithMasterActions)
            {
                PlayedAct.HasPassedSharedActions = CommandedMinion.Combat.ActionsLeft >= PlayedAct.SharedActionCount;
                Active.Combat.ActionsLeft += CommandedMinion.Combat.ActionsLeft;
                Active.Combat.HasActedThisTurn = true;
                PlayedAct.ActsWithMasterActions = false;
            }

            CommandedMinion.Combat.ActionsLeft = 0;
            PlayedAct.CommandedMinion = null;
            PlayedAct.MinionActsUncommanded = false;
        }

        // A minion acting uncommanded only takes the actions its uncommanded actions allow, and a character whose actions left are for the capabilities with a trait only takes
        // those; anyone else takes any action.
        public bool AllowsStrikeAction(PlayerCharacter Character)
        {
            bool IsLimited = Character.Combat.OnlyActionTraitPath.Length > 0 || Character.Combat.HasOnlySolitaryActions;
            bool IsLocked = Character.Combat.Locked != null && !Character.Combat.Locked.AllowsStrike();
            return !IsLimited && !IsLocked && (!IsUncommanded(Character) || Character.Uncommanded.AllowsStrikeAction());
        }

        public bool AllowsMoveAction(PlayerCharacter Character)
        {
            bool IsLimited = Character.Combat.OnlyActionTraitPath.Length > 0 || Character.Combat.HasOnlySolitaryActions;
            bool IsLocked = (Character.Combat.Locked != null && !Character.Combat.Locked.AllowsMove()) || Character.Combat.HasFlag(ConditionRules.OnlyAllowedActionsFlag);
            return !IsLimited && !IsLocked && (!IsUncommanded(Character) || Character.Uncommanded.AllowsMoveAction());
        }

        public bool AllowsCapabilityAction(PlayerCharacter Character, CharacterCapability Capability)
        {
            if (Character.BattleForm.PreventsCapability(Capability) || ConditionRules.DisablesCapability(Character, Capability))
            {
                return false;
            }

            if (Character.Combat.Locked != null && !Character.Combat.Locked.Allows(Capability))
            {
                return false;
            }

            if (Character.Combat.HasOnlySolitaryActions && !Character.Combat.SetSolitaryCapabilityPath.Contains(Capability.RelativePath))
            {
                return false;
            }

            string OnlyTraitPath = Character.Combat.OnlyActionTraitPath;
            if (OnlyTraitPath.Length > 0 && !Capability.HasTraitAsset(OnlyTraitPath))
            {
                return false;
            }

            return !IsUncommanded(Character) || Character.Uncommanded.AllowsCapability(Capability);
        }

        public bool AllowsOtherAction(PlayerCharacter Character)
        {
            if (Character.Combat.HasFlag(ConditionRules.OnlyAllowedActionsFlag))
            {
                return false;
            }

            return Character.Combat.OnlyActionTraitPath.Length == 0 && (!IsUncommanded(Character) || Character.Uncommanded.AllowsOtherAction());
        }

        private bool IsUncommanded(PlayerCharacter Character)
        {
            return MinionActsUncommanded && CommandedMinion == Character;
        }

        // Activates what the traits of the attacker add just before the first Strike of a pair activity, as a feint.
        public void ActivateStrikePairStart(PlayerCharacter Attacker, PlayerCharacter FirstTarget, string StrikePairPath)
        {
            LifeSimBattleContext BattleContext = LifeSimCharacterParams.GlobalParams.BattleContext;
            foreach (BaseAutomaticSkill ActiveSkill in Attacker.GetTraitSkills())
            {
                BattleContext.Self = Attacker;
                BattleContext.Opponent = FirstTarget;
                BattleContext.Roll = null;
                BattleContext.Fight = this;
                LifeSimCharacterParams.GlobalParams.StrikePairContext.StrikePairPath = StrikePairPath;
                ActiveSkill.AddSkillEffectsToTarget(LifeSimRequirement.BeforeStrikePairRequirementName);
            }
        }

        // Activates what the traits of the attacker add once the two Strikes of a pair activity are made. HitDamage counts the Strikes that hit.
        public void ActivateStrikePairSkills(PlayerCharacter Attacker, PlayerCharacter FirstTarget, PlayerCharacter SecondTarget, int HitDamage, int HitCount, bool HasCriticalHit,
            string StrikePairPath, Weapon Attack)
        {
            LifeSimBattleContext BattleContext = LifeSimCharacterParams.GlobalParams.BattleContext;
            LifeSimStrikePairContext StrikePairContext = LifeSimCharacterParams.GlobalParams.StrikePairContext;
            foreach (BaseAutomaticSkill ActiveSkill in Attacker.GetTraitSkills())
            {
                // Written before each skill: an effect can start a save that activates other skills.
                BattleContext.Self = Attacker;
                BattleContext.Opponent = FirstTarget;
                BattleContext.Roll = null;
                BattleContext.Fight = this;
                StrikePairContext.SecondTarget = SecondTarget;
                StrikePairContext.HitDamage = HitDamage;
                StrikePairContext.HitCount = HitCount;
                StrikePairContext.HasCriticalHit = HasCriticalHit;
                StrikePairContext.StrikePairPath = StrikePairPath;
                StrikePairContext.Attack = Attack;
                ActiveSkill.AddSkillEffectsToTarget(LifeSimRequirement.AfterStrikePairRequirementName);
            }

            if (FirstTarget == SecondTarget && Attacker.HasReactionForMoment(LifeSimRequirement.MadeStrikePairRequirementName))
            {
                StartSequence(new EncounterCreatureReactionOffer(this, Attacker, FirstTarget), Attacker);
            }
        }

        public void OfferTemporaryHitPoints(PlayerCharacter Target, int Amount, string Source, bool ExpiresAtTurnStart)
        {
            if (Amount <= 0)
            {
                return;
            }
            OverworldEncounter Encounter = Target.Combat.CombatEncounter;
            if (Encounter != null && Encounter.Fight == this && Target.Combat.TempHP > 0 && OverworldEncounter.GetManualUser(Target) != null)
            {
                Encounter.OfferTemporaryHitPoints(Target, Amount, Source, ExpiresAtTurnStart);
                return;
            }
            KeepBestTemporaryHitPoints(Target, Amount, ExpiresAtTurnStart);
        }

        internal static void KeepBestTemporaryHitPoints(PlayerCharacter Target, int Amount, bool ExpiresAtTurnStart)
        {
            if (Amount > Target.Combat.TempHP || (Amount == Target.Combat.TempHP && Target.Combat.TemporaryHitPointsExpireAtTurnStart && !ExpiresAtTurnStart))
            {
                Target.Combat.SetTemporaryHitPoints(Amount, ExpiresAtTurnStart);
            }
        }


        public void Stride(PlayerCharacter Who, Vector3 Dest)
        {
            if (Who == null || Who.Combat.ActionsLeft < 1 || Who.CurrentHP <= 0)
            {
                LastResult = "No actions left.";
                return;
            }

            Move(Who, Dest, Who.Inventory.AdjustSpeedForEncumbrance(Who.Combat.GetSpeedFeet() - Who.Combat.SpeedPenaltyFeet));
            Who.Combat.SpendEncounterActions(1);
            Report(new CombatLogLine().AddCombatant(Who).AddText(" used ").AddAction("Stride").AddText("."));
        }


        public void Move(PlayerCharacter Who, Vector3 Dest, float Feet)
        {
            if (Who == null)
            {
                return;
            }

            float Budget = PracticeMath.ToUnits(Feet);
            if (Budget < 0f)
            {
                Budget = 0f;
            }

            Vector3 Delta = Dest - Who.Position;
            Delta.Z = 0f;
            float Length = Delta.Length();
            if (Length > Budget && Length > 0.001f)
            {
                Dest = Who.Position + Delta * (Budget / Length);
            }

            Dest.Z = Who.Position.Z;
            Who.Position = Dest;
        }


        public void Step(PlayerCharacter Who, Vector3 Dest)
        {
            Move(Who, Dest, 5f);
        }




        public void MonsterAct(PlayerCharacter Monster, int Natural, int DieFace)
        {
            if (Monster != null && Monster.Combat.Charmed)
            {
                LastResult = "Charmed.";
                return;
            }

            PlayerCharacter Foe = NearestHostile(Monster);
            if (Monster == null || Foe == null)
            {
                LastResult = "No target.";
                return;
            }

            float Distance = CombatFrame.Distance(Monster, Foe);
            Weapon Melee = null;
            Weapon Bow = null;
            List<Weapon> ListHands = FightRoll.WeaponsOf(Monster);
            for (int H = 0; H < ListHands.Count; H++)
            {
                Weapon Attack = ListHands[H];
                if (Attack == null)
                {
                    continue;
                }

                if (Attack.WeaponType == Weapon.WeaponTypes.Range && Bow == null)
                {
                    Bow = Attack;
                }

                if (Attack.WeaponType != Weapon.WeaponTypes.Range && Melee == null)
                {
                    Melee = Attack;
                }
            }

            if (Melee != null && Distance <= PracticeMath.ToUnits(Melee.FarRange / PracticeMath.FeetToMeters))
            {
                Strikes.Make(Monster, Foe, Melee, Natural, DieFace);
                return;
            }

            if (Bow != null && Distance <= PracticeMath.ToUnits(Bow.FarRange / PracticeMath.FeetToMeters))
            {
                Strikes.Make(Monster, Foe, Bow, Natural, DieFace);
                return;
            }

            Stride(Monster, CombatFrame.PositionSeenBy(Monster, Foe));
        }



















        // Raises the shield of a spell that affects the creature, as a shield of fire, or else the shield it holds.
        public void RaiseShield(PlayerCharacter Who)
        {
            if (Who == null || Who.CurrentHP <= 0 || Who.Combat.ActionsLeft < 1)
            {
                return;
            }

            if (!ShieldBlock.HasShieldToRaise(Who))
            {
                LastResult = "You must be wielding a shield.";
                return;
            }

            Who.Combat.SpendEncounterActions(1);
            StartAction(CreatureAction.CreateShieldRaise(Who), new EncounterShieldRaise(this, Who));
        }

















        /// <summary>
        /// Puts a yes or no question to the character. The question comes back answered when nobody has to choose.
        /// </summary>
        public EncounterDecision AskCombatDecision(PlayerCharacter Character, string Prompt, string AcceptLabel, string DeclineLabel)
        {
            List<string> ListAcceptLabel = new List<string>();
            ListAcceptLabel.Add(AcceptLabel);
            return AskCombatDecision(Character, Prompt, ListAcceptLabel, DeclineLabel);
        }

        // ListAcceptLabel: the ways to accept, as the options of a reaction.
        public EncounterDecision AskCombatDecision(PlayerCharacter Character, string Prompt, List<string> ListAcceptLabel, string DeclineLabel)
        {
            OverworldEncounter Encounter = Character.Combat.CombatEncounter;
            if (Encounter != null && Encounter.Fight == this)
            {
                return Encounter.AskEncounterDecision(Character, Prompt, ListAcceptLabel, DeclineLabel);
            }

            EncounterDecision Decision = new EncounterDecision(Character, Prompt, ListAcceptLabel, DeclineLabel);
            Decision.Answer(Character.CurrentHP > 0);
            return Decision;
        }

        // Asks the reactor where its reaction spell teleports it, within the spell's range of where it stands (SpaceChoice).
        public SpaceChoice AskReactionDestination(PlayerCharacter Reactor, CastableSpell ReactionSpell, ReactionTrigger Trigger, string TriggerText)
        {
            int RangeFeet = ReactionSpell.GetReactionTeleportRangeFeet(Trigger);
            SpaceChoice Choice = new SpaceChoice(Reactor, TriggerText + " Choose where " + ReactionSpell.CastSpell.Name + " teleports you.", Reactor.Position, RangeFeet, true);
            return AskSpace(Choice);
        }

        // Asks the chooser of the space where it goes, as AskCombatDecision asks a yes or no question: the AI chooses at once.
        public SpaceChoice AskSpace(SpaceChoice Choice)
        {
            OverworldEncounter Encounter = Choice.Chooser.Combat.CombatEncounter;
            if (Encounter != null && Encounter.Fight == this)
            {
                return Encounter.AskSpace(Choice);
            }

            Vector3 ChosenSpace;
            if (Spells.FindAISpace(Choice, out ChosenSpace))
            {
                Choice.Choose(ChosenSpace);
            }
            else
            {
                Choice.Decline();
            }

            return Choice;
        }

        // Asks the character which creature its spell acts on now, as the one it casts its reaction spell at, as AskCombatDecision asks a yes or no question.
        public SpellTargetChoice AskSpellTarget(PlayerCharacter Character, string Prompt, CastableSpell TargetingSpell, List<PlayerCharacter> ListTarget, bool HarmsTarget)
        {
            return AskTarget(new SpellTargetChoice(Character, Prompt, TargetingSpell, ListTarget, HarmsTarget));
        }

        // Asks the chooser of the choice which creature its spell or its Strike acts on.
        public SpellTargetChoice AskTarget(SpellTargetChoice Choice)
        {
            OverworldEncounter Encounter = Choice.Chooser.Combat.CombatEncounter;
            if (Encounter != null && Encounter.Fight == this)
            {
                return Encounter.AskTarget(Choice);
            }

            Choice.Answer(Choice.ChooseAITarget(this));
            return Choice;
        }

        /// <summary>
        /// Circumstance bonus to the Armor Class of the target against an attack.
        /// </summary>
        public int GetDefenseBonus(PlayerCharacter Target, bool IsRangedAttack, bool TriggeredByMovement)
        {
            if (Target == null || Target.Combat.HasFlag(ConditionRules.NoBonusesFlag))
            {
                return 0;
            }

            int Bonus = Math.Max(ShieldBlock.GetRaisedBonus(Target), Target.Combat.CircumstanceArmor);
            if (TriggeredByMovement)
            {
                Bonus = Math.Max(Bonus, Target.Combat.MovementReactionArmor);
            }

            if (IsRangedAttack)
            {
                Bonus = Math.Max(Bonus, Target.Combat.GetStanceRangedArmor());
            }

            return Bonus;
        }

        /// <summary>
        /// The defender's chance to reroll an attack made against them, or null when none of their reactions applies. It comes back completed when nobody has to choose.
        /// </summary>
        public DefensiveRollChoice AskDefensiveRoll(PlayerCharacter Source, PlayerCharacter Defender, StrikeDegree Degree, int Natural, bool UsesFortune)
        {
            if (Source == Defender || Natural < 1 || Natural > 20)
            {
                return null;
            }

            return AskReroll(FindReroll(LifeSimRequirement.DefensiveRollRequirementName, new ReactionTrigger(Source, Defender, "", null), Source, Defender, DefensiveRollKinds.Attack, Degree,
                Natural, UsesFortune, null, null));
        }

        // The defender's chance to reroll its saving throw against another creature.
        public DefensiveRollChoice AskSaveReroll(DefensiveSave Save, StrikeDegree Degree, int Natural)
        {
            PlayerCharacter Source = Save.Effect.Source;
            if (Source == null || Source == Save.Defender || Natural < 1 || Natural > 20)
            {
                return null;
            }

            return AskReroll(FindReroll(LifeSimRequirement.DefensiveRollRequirementName, new ReactionTrigger(Source, Save.Defender, "", null), Source, Save.Defender, DefensiveRollKinds.Save,
                Degree, Natural, Save.UsesFortune(), Save, null));
        }

        // The attacker's chance to reroll its failed attack roll (Own Roll Fails).
        // FailedStrike: the Strike it was, null for a spell attack.
        public DefensiveRollChoice AskAttackReroll(CheckEvent FailedAttack, StrikeRoll FailedStrike, PlayerCharacter Target, int Natural, bool UsesFortune)
        {
            return AskReroll(FindReroll(LifeSimRequirement.OwnRollFailsRequirementName, new ReactionTrigger(FailedAttack.Creature, null, null, null, null, FailedAttack, null), Target,
                FailedAttack.Creature, DefensiveRollKinds.Own, FailedAttack.Degree, Natural, UsesFortune, null, FailedStrike));
        }

        // The reroll of a creature's failed check. The rules read a check at once: the creature uses its reaction without being asked. Null when it has none for it.
        public DefensiveRollChoice RerollCheck(CheckEvent FailedCheck, int Natural)
        {
            ReactionTrigger Trigger = new ReactionTrigger(FailedCheck.Creature, null, null, null, null, FailedCheck, null);
            DefensiveRollChoice Choice = FindReroll(LifeSimRequirement.OwnRollFailsRequirementName, Trigger, FailedCheck.Opponent, FailedCheck.Creature, DefensiveRollKinds.Own, FailedCheck.Degree,
                Natural, false, null, null);
            if (Choice == null)
            {
                Choice = FindAllyReroll(Trigger, FailedCheck, Natural);
            }

            if (Choice != null)
            {
                CompleteDefensiveRoll(Choice, true);
                CombatLogLine RerollLine = new CombatLogLine().AddCombatant(Choice.Defender).AddText(" uses ").AddAction(Choice.ReactionName);
                if (Choice.Defender != FailedCheck.Creature)
                {
                    RerollLine.AddText(" for ").AddCombatant(FailedCheck.Creature);
                }

                if (Choice.SoftensCriticalFailure)
                {
                    ReportOutcome(RerollLine.AddText(": only a failure."));
                }
                else if (Choice.SureNatural > 0)
                {
                    int SureTotal = Choice.SureNatural + FailedCheck.Creature.Combat.AssuredChecks.GetBonus(FailedCheck.SkillName);
                    ReportOutcome(RerollLine.AddText(" instead of a failure: a sure ").AddNumber(SureTotal).AddText("."));
                }
                else if (Choice.StatusBonus > 0 && Choice.SelectedNatural == Natural)
                {
                    ReportOutcome(RerollLine.AddText(": +").AddNumber(Choice.StatusBonus).AddText(" to the check."));
                }
                else
                {
                    ReportOutcome(RerollLine.AddText(" and rerolls ").AddNumber(Natural).AddText(" into ").AddNumber(Choice.SelectedNatural).AddText("."));
                }
            }

            return Choice;
        }

        // The first reaction of an ally that lets the creature roll its failed check again (Ally Roll Fails). Null for none.
        private DefensiveRollChoice FindAllyReroll(ReactionTrigger Trigger, CheckEvent FailedCheck, int Natural)
        {
            foreach (PlayerCharacter Ally in Bodies)
            {
                if (Ally == FailedCheck.Creature || Ally.CurrentHP <= 0 || !Relations.IsAllied(Ally, FailedCheck.Creature))
                {
                    continue;
                }

                DefensiveRollChoice Choice = FindReroll(LifeSimRequirement.AllyRollFailsRequirementName, Trigger, FailedCheck.Creature, Ally, DefensiveRollKinds.Own, FailedCheck.Degree,
                    Natural, false, null, null);
                if (Choice != null)
                {
                    return Choice;
                }
            }

            return null;
        }

        // The first reaction that lets the creature reroll at the moment. Null for none.
        private DefensiveRollChoice FindReroll(string MomentRequirementName, ReactionTrigger Trigger, PlayerCharacter Source, PlayerCharacter Defender, DefensiveRollKinds RollKind,
            StrikeDegree Degree, int Natural, bool UsesFortune, DefensiveSave Save, StrikeRoll FailedStrike)
        {
            foreach (CharacterReaction OwnedReaction in Defender.GetReactions())
            {
                DefensiveRollChoice Choice = new DefensiveRollChoice(OwnedReaction, Source, Defender, RollKind, Degree, Natural, UsesFortune, MomentRequirementName, Trigger, Save);
                Choice.FailedStrike = FailedStrike;
                WriteDefensiveRollContext(Choice);
                if (OwnedReaction.IsAvailable(this) && OwnedReaction.CanUse(this, MomentRequirementName, Trigger)
                    && (OverworldEncounter.GetManualUser(Defender) != null || OwnedReaction.IsWorthAI(this, MomentRequirementName, Trigger)))
                {
                    return Choice;
                }
            }

            return null;
        }

        private DefensiveRollChoice AskReroll(DefensiveRollChoice Choice)
        {
            if (Choice == null)
            {
                return null;
            }

            OverworldEncounter Encounter = Choice.Defender.Combat.CombatEncounter;
            if (Encounter != null && Encounter.Fight == this)
            {
                if (Encounter.HasEnded)
                {
                    return null;
                }

                if (Encounter.OfferDefensiveRoll(Choice))
                {
                    return Choice;
                }
            }
            CompleteDefensiveRoll(Choice, true);
            return Choice;
        }

        internal void CompleteDefensiveRoll(DefensiveRollChoice Choice, bool UseReaction)
        {
            int Natural = Choice.Natural;
            // The answer can come later: the defender must still have the reaction and be able to use it.
            if (UseReaction && Choice.Reaction.IsKept())
            {
                WriteDefensiveRollContext(Choice);
                if (Choice.Reaction.CanUse(this, Choice.MomentRequirementName, Choice.Trigger) && Choice.Reaction.Spend(this))
                {
                    Choice.Reaction.Activate(this, Choice.MomentRequirementName, Choice.Trigger, Choice.Reaction.GetCastTarget(this, Choice.Trigger));
                    LifeSimDefensiveRollContext RollContext = LifeSimCharacterParams.GlobalParams.DefensiveRollContext;
                    Natural = RollContext.SelectedNatural;
                    Choice.CircumstanceBonus = RollContext.CircumstanceBonus;
                    Choice.SureNatural = RollContext.SureNatural;
                    Choice.StatusBonus = RollContext.StatusBonus;
                    Choice.SoftensCriticalFailure = RollContext.SoftensCriticalFailure;
                    Choice.IsRerolled = true;
                    if (IsRerollDisrupted(Choice, Natural))
                    {
                        Natural = Choice.Natural;
                        Choice.CircumstanceBonus = 0;
                        Choice.SureNatural = 0;
                        Choice.StatusBonus = 0;
                    }
                }
            }

            Choice.Completed = true;
            Choice.SelectedNatural = Natural;
            // The reroll of a check tells itself (RerollCheck).
            if (Choice.IsRerolled && (Choice.Trigger.Check == null || Choice.Trigger.Check.Kind == CheckEvent.CheckKinds.Attack))
            {
                ReportReroll(Choice);
            }
        }

        // The log tells what a reaction made of a save or of an attack roll.
        private void ReportReroll(DefensiveRollChoice Choice)
        {
            CombatLogLine RerollLine = new CombatLogLine().AddCombatant(Choice.Defender).AddText(" uses ").AddAction(Choice.ReactionName).AddText(": the roll of ").AddNumber(Choice.Natural);
            if (Choice.SelectedNatural == Choice.Natural)
            {
                RerollLine.AddText(" stands.");
            }
            else
            {
                RerollLine.AddText(" becomes ").AddNumber(Choice.SelectedNatural).AddText(".");
            }

            ReportOutcome(RerollLine);
        }

        // A roll made again is a fortune, or a misfortune for an attacker whose target has it roll again: a creature can disrupt it.
        private bool IsRerollDisrupted(DefensiveRollChoice Choice, int NewNatural)
        {
            if (Choice.SoftensCriticalFailure || (NewNatural == Choice.Natural && Choice.SureNatural == 0))
            {
                return false;
            }

            if (Choice.RollKind == DefensiveRollKinds.Attack)
            {
                return FateTwist.Offer(Choice.Source, true).IsDisrupted;
            }

            PlayerCharacter RollingCreature = Choice.Defender;
            if (Choice.Trigger.Check != null)
            {
                RollingCreature = Choice.Trigger.Check.Creature;
            }

            return FateTwist.Offer(RollingCreature, false).IsDisrupted;
        }

        private void WriteDefensiveRollContext(DefensiveRollChoice Choice)
        {
            LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
            LifeSimBattleContext BattleContext = Params.BattleContext;
            BattleContext.Self = Choice.Defender;
            BattleContext.Opponent = Choice.Source;
            BattleContext.Roll = Choice.FailedStrike;
            BattleContext.Fight = this;
            LifeSimDefensiveRollContext RollContext = Params.DefensiveRollContext;
            RollContext.RollKind = Choice.RollKind;
            RollContext.Degree = Choice.Degree;
            RollContext.UsesFortune = Choice.UsesFortune;
            RollContext.SelectedNatural = Choice.Natural;
            RollContext.CircumstanceBonus = 0;
            RollContext.SureNatural = 0;
            RollContext.StatusBonus = 0;
            RollContext.SoftensCriticalFailure = false;
            if (Choice.Save != null)
            {
                Params.SaveContext.Save = Choice.Save;
            }
        }

        /// <summary>
        /// Plays a sequence of the rules. When it has to wait, the encounter of the participant keeps it and plays the rest later.
        /// </summary>
        public void StartSequence(EncounterSequence StartedSequence, PlayerCharacter Participant)
        {
            StartedSequence.Participant = Participant;
            StartedSequence.PlayStages();
            if (!StartedSequence.IsComplete)
            {
                Participant.Combat.CombatEncounter.AddActiveSequence(StartedSequence);
            }
        }

        /// <summary>
        /// Starts an action whose cost is paid: its start (EncounterActionStart), then the sequence of what it does unless its start made its user waste it.
        /// Every action of a creature begins here, or with an EncounterActionStart of its own when more than what it does follows its start.
        /// </summary>
        public EncounterSequence StartAction(CreatureAction StartedAction, EncounterSequence ActionSequence)
        {
            EncounterStartedAction StartedSequence = new EncounterStartedAction(this, StartedAction, ActionSequence);
            StartSequence(StartedSequence, StartedAction.ActingCreature);
            return StartedSequence;
        }

        /// <summary>
        /// The creature takes the hurt in the fight (EncounterHurt): it is asked about it first when the hurt would bring it to 0 Hit Points, the other creatures once
        /// it did, and every creature about its death when it would die.
        /// </summary>
        public EncounterHurt Hurt(HurtEvent TakenHurt)
        {
            EncounterHurt StartedHurt = new EncounterHurt(this, TakenHurt);
            StartSequence(StartedHurt, TakenHurt.Target);
            return StartedHurt;
        }

        // The creature takes the hurt in the fight, with the reactions to it. Returns the damage it deals past its hardness.
        public int Hurt(PlayerCharacter Target, int Damage, bool Nonlethal, PlayerCharacter Source)
        {
            return Hurt(Target, Damage, Nonlethal, 1, 1, true, Source);
        }

        public int Hurt(PlayerCharacter Target, int Damage, bool Nonlethal, int DyingIncrease, int HardnessDivisor, bool AllowsDamageFlatCheck, PlayerCharacter Source)
        {
            HurtEvent TakenHurt = new HurtEvent(Target, Source, Damage, Nonlethal, DyingIncrease, HardnessDivisor, AllowsDamageFlatCheck, false);
            Hurt(TakenHurt);
            return TakenHurt.GetDamageDealt();
        }

        /// <summary>
        /// The creature lands from a fall that would hurt it (EncounterLanding): every creature is asked about it, the falling one first, then it takes the fall's damage
        /// unless a reaction prevented it.
        /// </summary>
        public EncounterLanding Land(FallLanding Landing)
        {
            EncounterLanding StartedLanding = new EncounterLanding(this, Landing);
            StartSequence(StartedLanding, Landing.Creature);
            return StartedLanding;
        }

        // The creatures are asked about the result of the creature's check (Check Result), as one that mocks its critical failure, itself last.
        public void OfferCheckResult(CheckEvent Check)
        {
            StartSequence(new EncounterCreatureReactionOffer(this, Check), Check.Creature);
        }

        // The other creatures, then the creature itself, are asked about the condition it just gained (Gains Condition), as one that feeds on its fear.
        public void OfferGainedCondition(PlayerCharacter Creature, ActiveCondition GainedCondition)
        {
            StartSequence(new EncounterCreatureReactionOffer(this, Creature, GainedCondition), Creature);
        }

        // The allies of the creature a polymorph effect just started on can answer it (Ally Transforms), as one that joins its shape.
        public void OfferTransformation(PlayerCharacter TransformedCreature)
        {
            StartSequence(new EncounterCreatureReactionOffer(this, TransformedCreature, Relations), TransformedCreature);
        }

        // The creature a polymorph effect just made bigger can answer it (Grows), as one that shakes its foes with the sight.
        public void OfferGrowth(PlayerCharacter GrownCreature)
        {
            StartSequence(new EncounterCreatureReactionOffer(this, EncounterCreatureReactionOffer.CreatureMoments.Grows, GrownCreature), GrownCreature);
        }

        // The seeker whose check missed creatures it can't detect can answer it (Seek Fails), as one that feels them all the same.
        public void OfferFailedSeek(PlayerCharacter Seeker, List<PlayerCharacter> ListMissedCreature)
        {
            StartSequence(new EncounterCreatureReactionOffer(this, EncounterCreatureReactionOffer.CreatureMoments.SeekFails, Seeker, ListMissedCreature), Seeker);
        }

        // The seeker can answer a Seek that found some creatures, as with a growl at one of them.
        public void OfferSuccessfulSeek(PlayerCharacter Seeker, List<PlayerCharacter> ListFoundCreature)
        {
            StartSequence(new EncounterCreatureReactionOffer(this, EncounterCreatureReactionOffer.CreatureMoments.SeekFinds, Seeker, ListFoundCreature), Seeker);
        }

        // The creatures are asked about one that wakes after it was dying (Regains Consciousness), itself first.
        public void OfferRegainedConsciousness(PlayerCharacter WakingCreature)
        {
            StartSequence(new EncounterCreatureReactionOffer(this, WakingCreature), WakingCreature);
        }

        // The creature another one touches can answer it (Touched), as with skin that poisons.
        public void OfferTouch(PlayerCharacter TouchingCreature, PlayerCharacter TouchedCreature)
        {
            StartSequence(new EncounterCreatureReactionOffer(this, EncounterCreatureReactionOffer.CreatureMoments.Touches, TouchingCreature, TouchedCreature), TouchedCreature);
        }

        // The creature another one now holds can answer it (Grabbed), as with thorns.
        public void OfferGrab(PlayerCharacter GrabbingCreature, PlayerCharacter GrabbedCreature)
        {
            StartSequence(new EncounterCreatureReactionOffer(this, EncounterCreatureReactionOffer.CreatureMoments.Grabs, GrabbingCreature, GrabbedCreature), GrabbedCreature);
        }

        // The creature that just escaped can answer it (Escapes), as with a step away. Holder: the creature that held it, the creature itself when nothing alive did.
        public void OfferEscape(PlayerCharacter FreedCreature, PlayerCharacter Holder)
        {
            List<PlayerCharacter> ListHolder = new List<PlayerCharacter>();
            if (Holder != FreedCreature)
            {
                ListHolder.Add(Holder);
            }

            StartSequence(new EncounterCreatureReactionOffer(this, EncounterCreatureReactionOffer.CreatureMoments.Escapes, FreedCreature, ListHolder), FreedCreature);
        }

        // A death effect takes the creature, whatever its Hit Points. One that lives by its master's life only goes away.
        public void KillAtOnce(PlayerCharacter Creature)
        {
            if (Creature.LivesByMaster())
            {
                Creature.Combat.CombatEncounter.Banish(Creature);
                return;
            }

            Creature.CurrentHP = 0;
            StartDeath(Creature, CreatureDeath.DeathCauses.KillingEffect);
        }

        /// <summary>
        /// The creature's death is held while every creature is asked about it (EncounterDeath): it dies unless a reaction keeps it alive.
        /// </summary>
        public EncounterDeath StartDeath(PlayerCharacter Creature, CreatureDeath.DeathCauses Cause)
        {
            EncounterDeath StartedDeath = new EncounterDeath(this, new CreatureDeath(Creature, Cause));
            StartSequence(StartedDeath, Creature);
            return StartedDeath;
        }

        // The creature would die of a recovery check it failed. DyingValueBeforeCheck: its dying value before it.
        public void StartRecoveryDeath(PlayerCharacter Creature, int DyingValueBeforeCheck)
        {
            CreatureDeath FailedRecovery = new CreatureDeath(Creature, CreatureDeath.DeathCauses.Dying);
            FailedRecovery.DyingValueBeforeCheck = DyingValueBeforeCheck;
            StartSequence(new EncounterDeath(this, FailedRecovery), Creature);
        }

        // The dying creature can answer its recovery check before it attempts it (Before Recovery Check), as with a last burst of power that wakes it. Returns whether it woke.
        public bool WakesBeforeRecoveryCheck(PlayerCharacter Creature)
        {
            TraitMoment.Play(this, Creature, Creature, LifeSimRequirement.BeforeRecoveryCheckRequirementName);
            return Creature.CurrentHP > 0;
        }

        /// <summary>
        /// Starts the defender's saving throw against the effect (DefensiveSave): the creatures of the fight are asked about it before it is rolled and once its result
        /// is known, and the defender may reroll it. The save comes back with its result when nobody has to choose: HasResult says so.
        /// </summary>
        public DefensiveSave RollDefensiveSave(SaveEffect Effect, PlayerCharacter Defender, string Save, int Natural, int Bonus, int Penalty, int DC, int EffectStatusBonus)
        {
            DefensiveSave StartedSave = new DefensiveSave(this, Effect, Defender, Save, Natural, Bonus, Penalty, DC, EffectStatusBonus);
            StartSequence(StartedSave, Defender);
            return StartedSave;
        }

        public bool HasReaction(PlayerCharacter Who, string Use)
        {
            return Who != null && Who.CurrentHP > 0 && !Who.Combat.LosesReaction()
                && (Who.Combat.ReactionLeft > 0 || Who.Combat.ExtraReactions.HasLeft(Use));
        }

        // False when the creature has no reaction left for that use, and when a foe foils the reaction it has just spent.
        public bool SpendReaction(PlayerCharacter Who, string Use)
        {
            return PayReaction(Who, Use) && !ReactionInterference.Foils(this, Who, Use);
        }

        private bool PayReaction(PlayerCharacter Who, string Use)
        {
            if (Who == null || Who.CurrentHP <= 0 || Who.Combat.LosesReaction())
            {
                return false;
            }

            if (Who.Combat.ExtraReactions.Spend(Use))
            {
                Who.Combat.ClearNextActionEffects();
                return true;
            }

            if (Who.Combat.ReactionLeft > 0)
            {
                Who.Combat.ReactionLeft--;
                Who.Combat.ClearNextActionEffects();
                return true;
            }

            return false;
        }


        public float GetRangeIncrement(PlayerCharacter Attacker, Weapon Attack)
        {
            return PracticeMath.RangeIncrementUnits(Attack.FarRange / PracticeMath.FeetToMeters, Attacker.Combat.FarShot);
        }

        public bool HasLineOfEffect(PlayerCharacter Source, PlayerCharacter Target)
        {
            return !GetRangedCover(Source, Target).Blocked;
        }

        // True when a creature between the two gives the target lesser cover.
        public bool HasCoveringCreature(PlayerCharacter Attacker, PlayerCharacter Target)
        {
            return RangedCover.GetCoveringCreatures(Attacker, Target).Count > 0;
        }

        // The distance a ranged attack counts to its target, with what the zones on its way add or take away, as a lens that bends space: they help the allies of their
        // user, and hinder its enemies, except one that stands in the zone.
        public float GetShotDistance(PlayerCharacter Attacker, PlayerCharacter Target, float Distance)
        {
            foreach (SpellZone ActiveZone in GetSpellZones())
            {
                if (ActiveZone.Shots == null || !ActiveZone.Shots.ChangesRange())
                {
                    continue;
                }

                MapInfo Frame = CombatFrame.FrameOf(Attacker);
                if (!ActiveZone.IsCrossed(Attacker.Position, CombatFrame.PositionIn(Target, Frame), Frame))
                {
                    continue;
                }

                PlayerCharacter SpellUser = ActiveZone.SourceSpell.SpellUser;
                if (Attacker == SpellUser || Relations.IsAllied(SpellUser, Attacker))
                {
                    Distance -= PracticeMath.ToUnits(ActiveZone.Shots.AllyRangeFeet);
                }
                else if (Relations.IsHostile(SpellUser, Attacker) && !ActiveZone.ContainsPoint(Attacker.Position, Frame))
                {
                    Distance += PracticeMath.ToUnits(ActiveZone.Shots.FoeRangeFeet);
                }
            }

            return Math.Max(0f, Distance);
        }

        internal RangedCover GetRangedCover(PlayerCharacter Attacker, PlayerCharacter Target)
        {
            return GetRangedCover(Attacker, Target, null);
        }

        // IgnoredBarrier: a barrier whose cover doesn't count, as that of a bulwark whose limbs attack. Null for none.
        internal RangedCover GetRangedCover(PlayerCharacter Attacker, PlayerCharacter Target, SpellBarrier IgnoredBarrier)
        {
            if (Attacker.Combat.CombatEncounter != null && Attacker.Combat.CombatEncounter.Fight == this)
            {
                if (IgnoredBarrier == null)
                {
                    return AISurroundings.GetRangedCover(Attacker, Target);
                }

                return RangedCover.Measure(Attacker, Target, Attacker.Position, CombatFrame.FrameOf(Attacker), Attacker, IgnoredBarrier);
            }
            return new RangedCover();
        }

        public int ArmorOf(PlayerCharacter Target, int Ignore, int DefenseBonus)
        {
            return ArmorOfStrike(Target, Ignore, DefenseBonus, false);
        }

        internal int ArmorOfStrike(PlayerCharacter Target, int Ignore, int DefenseBonus, bool StrikeOpening)
        {
            int Circumstance = Math.Max(DefenseBonus, Target.Combat.StanceDefenseArmor);
            Circumstance = Math.Max(Circumstance, Target.Combat.GetStanceArmor());
            Circumstance = Math.Max(Circumstance, Target.ActiveSpells.GetBonus("Circumstance", "AC"));
            CombatStance Stance = Target.Combat.GetActiveStance();
            if (Stance != null)
            {
                Circumstance = Math.Max(Circumstance, Stance.CircumstanceArmor);
            }
            if (Ignore > 0)
            {
                Circumstance -= Ignore;
                if (Circumstance < 0)
                {
                    Circumstance = 0;
                }
            }

            int Base = Target.Combat.GetArmorClass();

            int Penalty = Target.Combat.CircumstancePenalty("AC");
            if ((Target.Combat.OffGuardMelee || StrikeOpening) && Penalty < 2)
            {
                Penalty = 2;
            }

            return Base + Circumstance + Target.ActiveSpells.GetBonus("Status", "AC") - Penalty - Target.Combat.StatusPenalty("AC") - Target.ActiveSpells.GetPenalty("Untyped", "AC");
        }


        public bool TargetOffGuard(PlayerCharacter Attacker, PlayerCharacter Target, bool Ranged)
        {
            if (Target.Combat.HasFlagFrom(ConditionRules.NotOffGuardToSourceFlag, Attacker))
            {
                return false;
            }

            if (Target.Combat.OffGuard || (Target.Combat.Prone && !Target.Combat.GuardsWhileProne) || Target.Combat.Grabbed || Target.Combat.HasFlagFrom(ConditionRules.OffGuardToSourceFlag, Attacker)
                || ConditionRules.IsOffGuardToOther(Target, Attacker))
            {
                return true;
            }

            if (Attacker.Combat.FindsOpeningIn(Target))
            {
                return true;
            }

            if (Target.Combat.OffGuardMelee && !Ranged && Target.Combat.OffGuardMeleeFrom == Attacker)
            {
                return true;
            }

            return IsFlanked(Target, Attacker);
        }


        private static bool FlanksAsCompanions(PlayerCharacter Attacker, PlayerCharacter Other)
        {
            return (Attacker.Combat.FlanksWithCompanions && Other.Combat.Owner == Attacker) || (Other.Combat.FlanksWithCompanions && Attacker.Combat.Owner == Other);
        }

        // In a real-time fight nobody stands on a space of the ground: a foe is as near as its blows reach.
        private static bool IsNearEnoughToFlank(PlayerCharacter Flanker, PlayerCharacter Target)
        {
            float LongestDistance = PracticeMath.ToUnits(5f) + .01f;
            if (Flanker.Combat.CombatEncounter != null && Flanker.Combat.CombatEncounter.RealTime)
            {
                LongestDistance = OverworldEncounter.GetReachUnits(Flanker, Target, 5f);
            }

            return CombatFrame.Distance(Flanker, Target) <= LongestDistance;
        }

        public bool IsFlanked(PlayerCharacter Target, PlayerCharacter Attacker)
        {
            if (Target == null || Attacker == null)
            {
                return false;
            }

            if (Target.Combat.DeniesAdvantageOf(Attacker) || Target.Combat.HasFlag(ConditionRules.NeverFlankedFlag) || Attacker.Combat.HasFlagFrom(ConditionRules.CannotFlankSourceFlag, Target))
            {
                return false;
            }

            // A weapon that fights on its own doesn't flank.
            if (Attacker.Combat.FreedWeapon != null || Attacker.Combat.HasFlag(ConditionRules.CannotFlankFlag))
            {
                return false;
            }

            bool IsWithinReach = CombatFrame.Distance(Attacker, Target) <= OverworldEncounter.GetReachUnits(Attacker, Target, MeleeReach.GetFeet(Attacker));
            if (Attacker.Combat.HasFlag(ConditionRules.FlanksAloneFlag) && IsWithinReach)
            {
                return true;
            }

            Vector3 ToAttacker = CombatFrame.PositionSeenBy(Target, Attacker) - Target.Position;
            ToAttacker.Z = 0f;
            if (ToAttacker.LengthSquared() < 0.01f || !IsNearEnoughToFlank(Attacker, Target))
            {
                return false;
            }

            ToAttacker.Normalize();
            for (int B = 0; B < Bodies.Count; B++)
            {
                PlayerCharacter Other = Bodies[B];
                if (Other == Attacker || Other.CurrentHP <= 0 || !Relations.IsAllied(Other, Attacker) || Other.Combat.IsDecoy || Other.Combat.HasFlag(ConditionRules.CannotFlankFlag))
                {
                    continue;
                }

                if (Other.Combat.CannotFlank)
                {
                    continue;
                }

                if (!IsNearEnoughToFlank(Other, Target))
                {
                    continue;
                }

                Vector3 ToOther = CombatFrame.PositionSeenBy(Target, Other) - Target.Position;
                ToOther.Z = 0f;
                if (ToOther.LengthSquared() < 0.01f)
                {
                    continue;
                }

                ToOther.Normalize();
                if (Attacker.Combat.FlanksFromAnySide || Other.Combat.FlanksFromAnySide || FlanksAsCompanions(Attacker, Other) || Vector3.Dot(ToAttacker, ToOther) < -0.5f)
                {
                    return true;
                }
            }

            return false;
        }













        public int TickPersistent(PlayerCharacter Who, int Flat, int DieFace)
        {
            if (Who == null || Who.Combat.Persistent.Count == 0)
            {
                return 0;
            }

            int Check = Flat;
            if (Check < 1 || Check > 20)
            {
                Check = RandomHelper.Next(20) + 1;
            }

            int Damage = FightRoll.TakePersistentDamage(Who, Check, DieFace);
            if (Damage > 0)
            {
                LastDamage = Damage;
            }

            return Damage;
        }








        public PlayerCharacter NearestHostile(PlayerCharacter From)
        {
            return NearestHostile(From, From.Position);
        }

        // The living hostile of From nearest to Position, in the frame From stands in.
        public PlayerCharacter NearestHostile(PlayerCharacter From, Vector3 Position)
        {
            return NearestHostile(From, Position, null);
        }

        // The nearest one other than the creature left out. Null leaves none out. In real time, those of a player leave out the foes too far from it (ActionTeam.IsWithinCompany).
        public PlayerCharacter NearestHostile(PlayerCharacter From, Vector3 Position, PlayerCharacter LeftOutCreature)
        {
            PlayerCharacter Best = null;
            float Score = float.MaxValue;
            for (int B = 0; B < Bodies.Count; B++)
            {
                PlayerCharacter Body = Bodies[B];
                if (Body == null || Body == LeftOutCreature || Body.CurrentHP <= 0 || !Relations.IsHostile(From, Body) || !EncounterAwareness.CanTarget(this, From, Body))
                {
                    continue;
                }

                if (Encounter != null && Encounter.RealTime && !Encounter.Action.Team.IsWithinCompany(From, Body))
                {
                    continue;
                }

                float Distance = Vector3.Distance(Position, CombatFrame.PositionSeenBy(From, Body));
                if (Distance < Score)
                {
                    Score = Distance;
                    Best = Body;
                }
            }

            return Best;
        }





    }
}
