using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A question put to a character during a fight, with its answer once it is given: it accepts or declines. There can be several ways to accept, as the options of an action.
    /// </summary>
    public sealed class EncounterDecision
    {
        public readonly PlayerCharacter Character;
        public readonly string Prompt;
        // The first way to accept.
        public readonly string AcceptLabel;
        public readonly List<string> ListAcceptLabel;
        public readonly string DeclineLabel;
        public bool Answered;
        public bool Accepted;
        // Which way to accept was chosen.
        public int AcceptedIndex;

        public EncounterDecision(PlayerCharacter Character, string Prompt, List<string> ListAcceptLabel, string DeclineLabel)
        {
            this.Character = Character;
            this.Prompt = Prompt;
            this.ListAcceptLabel = ListAcceptLabel;
            AcceptLabel = ListAcceptLabel[0];
            this.DeclineLabel = DeclineLabel;
        }

        public void Answer(bool Accept)
        {
            Answered = true;
            Accepted = Accept;
        }
    }

    internal sealed class TemporaryHitPointOffer
    {
        internal readonly PlayerCharacter Recipient;
        internal readonly int Amount;
        internal readonly string Source;
        internal readonly bool ExpiresAtTurnStart;

        internal TemporaryHitPointOffer(PlayerCharacter Recipient, int Amount, string Source, bool ExpiresAtTurnStart)
        {
            this.Recipient = Recipient;
            this.Amount = Amount;
            this.Source = Source;
            this.ExpiresAtTurnStart = ExpiresAtTurnStart;
        }
    }

    public sealed class OverworldEncounter
    {
        private enum DisplacementModes { WithinReach, StraightPush, DirectedPush, ForcedPush, ChosenPush }

        // How many ways to each side, up to a quarter turn, the AI looks at to aim a push.
        private const int AIPushTurns = 4;

        private sealed class DisplacementChoice
        {
            public readonly PlayerCharacter Chooser;
            public readonly PlayerCharacter MovedCharacter;
            public readonly float Distance;
            public readonly float Reach;
            public readonly Vector3 PushDirection;
            public readonly float PushStep;
            public readonly CombatPushRule PushRule;
            public readonly DisplacementModes Mode;
            public readonly bool AllowsThroughChooser;

            public DisplacementChoice(PlayerCharacter Chooser, PlayerCharacter MovedCharacter, float Distance, float Reach,
                Vector3 PushDirection, float PushStep, CombatPushRule PushRule, DisplacementModes Mode, bool AllowsThroughChooser = false)
            {
                this.Chooser = Chooser;
                this.MovedCharacter = MovedCharacter;
                this.Distance = Distance;
                this.Reach = Reach;
                this.PushDirection = PushDirection;
                this.PushStep = PushStep;
                this.PushRule = PushRule;
                this.Mode = Mode;
                this.AllowsThroughChooser = AllowsThroughChooser;
            }
        }

        private sealed class MovementReactionState
        {
            public readonly PlayerCharacter Mover;
            public readonly HashSet<PlayerCharacter> Reacted;
            public readonly HashSet<PlayerCharacter> Contested;
            // The contests the hostile combatants oppose to the move, as it starts.
            public readonly List<MovementContest> ListContest;
            public readonly bool ProvokesReactions;
            public readonly bool IsStride;
            public readonly bool IsLeap;
            // A combatant reacts to the mover entering a space, so each space it enters is offered to them.
            public readonly bool WatchesEnteredSpaces;
            // A combatant reacts to the mover once it moved, from where it started.
            public readonly bool WatchesEnd;
            // A spell on the mover answers its own moves, once each ends.
            public readonly bool WatchesOwnEnd;
            // How far it moved so far.
            public float UnitsMoved;
            public readonly FramedPoint Start;
            // How the spells cast as the move started hinder it (HinderMovement): every square counts as difficult terrain, and the creature that chooses
            // where it goes, with its choice once asked.
            // The space the move ends in was offered as an entered space.
            public bool FinalSpaceOffered;
            public bool HasDifficultTerrain;
            public PlayerCharacter DestinationChooser;
            public MovementDestinationChoice DestinationChoice;
            // How far a spell cast as the move started carries the mover on once it ends, and its user (PropelMovement). 0 for none.
            public int PropelledFeet;
            public PlayerCharacter Propeller;
            public MapInfo Frame;
            public Vector3 PreviousPosition;
            public Vector3 Departure;
            public float DistanceSinceDeparture;
            public bool LeftStartingSpace;

            // The stretch walked since the last check, and the reactions offered for the space the mover is leaving along it.
            public Vector3 StretchStart;
            public Vector3 StretchEnd;
            public EncounterWatcherReactions SpaceReactions;
            public EncounterWatcherReactions EnteredSpaceReactions;

            public MovementReactionState(PlayerCharacter Mover, bool ProvokesReactions, bool IsStride, bool IsLeap, bool WatchesEnteredSpaces, bool WatchesEnd,
                bool WatchesOwnEnd, List<MovementContest> ListContest)
            {
                this.WatchesOwnEnd = WatchesOwnEnd;
                this.Mover = Mover;
                Reacted = new HashSet<PlayerCharacter>();
                Contested = new HashSet<PlayerCharacter>();
                this.ListContest = ListContest;
                this.ProvokesReactions = ProvokesReactions;
                this.IsStride = IsStride;
                this.IsLeap = IsLeap;
                this.WatchesEnteredSpaces = WatchesEnteredSpaces;
                this.WatchesEnd = WatchesEnd;
                Start = FramedPoint.GetPlaceOf(Mover);
                Frame = Mover.SharedMapContex.CurrentMapInfo;
                PreviousPosition = Mover.Position;
                Departure = Mover.Position;
            }

            public void NoteTravelTo(Vector3 Position)
            {
                UnitsMoved += Vector3.Distance(PreviousPosition, Position);
                PreviousPosition = Position;
            }
        }

        // Each new turn is announced this long before its combatant acts, so everyone sees who takes it.
        public const double TurnAnnouncementSeconds = 1d;
        // In real time, what counts in turns, such as cooldowns and conditions, counts once per this many seconds.
        public const double RealTimeRoundSeconds = 6d;
        // How far into another creature's space a move may end, for a walk that stops within a unit of its goal.
        private const float SpaceTolerance = 1f;
        // A creature diagonal to a Medium attacker stands this much farther than the reach of a 5-foot square, and a walk ends within a unit of its goal.
        private const float DiagonalReachFeet = 2.2f;
        // How much farther than the reach of a blow its target has to be, once the blow lands, to dodge it.
        private const float DodgeMarginFeet = 2.5f;
        // How long the foes of a creature have to leave the area of its spell or its breath in an action fight.
        private const float AreaNoticeSeconds = 1.25f;

        private readonly Dictionary<PlayerCharacter, AIObjective> DicCombatObjectiveByCharacter;
        // The summoned creatures to banish once no loop goes through the combatants.
        private readonly List<PlayerCharacter> ListPendingBanishment;
        // Set by the encounter manager while a local player has a character in the fight: only they see the announcement, so only then do turns wait for it.
        public bool AnnouncesTurns;
        private PlayerCharacter _AnnouncedCombatant;
        private int AnnouncedRound;
        private double TurnAnnouncementSecondsLeft;
        public PlayerCharacter AnnouncedCombatant { get { return _AnnouncedCombatant; } }
        public bool AnnouncingTurn { get { return TurnAnnouncementSecondsLeft > 0d; } }
        private readonly List<UnarmedStrikePairPlayback> ListStrikePlayback;
        private readonly List<EncounterWeaponFlight> ListWeaponFlight;
        // The weapons released to fight on their own.
        public readonly EncounterFreedWeapons FreedWeapons;
        // The weapons left in the body of their target.
        public readonly EncounterLodgedWeapons LodgedWeapons;
        // The combatants that enter a stance or use an action for free as they roll initiative, and the one that chooses now.
        private readonly List<PlayerCharacter> ListInitiativeChooser;
        private readonly InitiativeActions FreeInitiativeActions;
        // The companions that just joined the fight: each takes what its body gives it (UseArrivalAction).
        private readonly InitiativeActions ArrivalActions;
        private readonly List<PlayerCharacter> ListArrivingCompanion;
        // The moves granted in what is under way now (EncounterAct).
        public GrantedMoveQueue GrantedMoves { get { return Fight.PlayedAct.GrantedMoves; } }
        private readonly EncounterCover Cover;
        private readonly Queue<DefensiveRollChoice> PendingDefensiveRoll;
        // The swings of the Strikes waiting to reach their targets and the spells waiting to leave the hands, counted down each frame.
        private readonly List<StrikeContact> ListStrikeContact;
        private EncounterDecision PendingEncounterDecision;
        private SpellTargetChoice PendingSpellTargetChoice;
        private MovementDestinationChoice PendingMovementDestination;
        private SpaceChoice PendingSpaceChoice;
        private readonly Queue<TemporaryHitPointOffer> PendingTemporaryHitPoints;
        private int InitiativeChooserIndex;
        private PlayerCharacter StartTurnStanceChooser;
        private PlayerCharacter TurnEndConditionChooser;
        public readonly List<CharacterCapability> ListSharedCapability;
        public bool Ended { get; private set; }
        internal bool HasEnded => Ended;
        private DisplacementChoice PendingDisplacement;
        // The creature whose maneuver stopped on its target while its player chooses where the target goes.
        private PlayerCharacter HeldManeuverUser;
        private Vector3 FollowDisplacement;
        private bool FollowTriggersReactions;
        private const int CompanionArrivalFeet = 10;
        private readonly Dictionary<PlayerCharacter, MovementReactionState> DicMovementReactionByMover;
        // The last walk each combatant began in real time, which its next decisions may revise while it lasts.
        private readonly Dictionary<PlayerCharacter, FollowPath> DicRealTimeWalkByWalker;
        // The combatant whose walk stopped for the decision being taken, if any.

        public readonly Skirmish Fight;
        // In real time every combatant acts at once, without initiative turns, and the AI plays each of them.
        public readonly bool RealTime;
        // A real-time fight that began by itself, as two sides met: those who see it or hear it can join it. One made for some creatures alone, as a duel, stays theirs.
        public bool IsOpenToOthers;
        // How the bodies fight in a real-time encounter. Null in one played in turns.
        public readonly ActionCombat Action;
        private double RealTimeRoundElapsed;
        // In real time, the player stopped the fight to give orders: nothing in the world moves until it resumes.
        private bool PausedForOrders;
        // In real time, the actions each decision starts with: those the combatant had as the current round started.
        private readonly Dictionary<PlayerCharacter, int> DicActionsPerDecisionByCombatant;
        private const int CommandedMinionActions = 2;
        // The slowest pace of a creature that Crawls, next to that of its walk. One that Crawls far goes faster.
        public const float CrawlPace = .4f;

        public OverworldEncounter(IList<PlayerCharacter> Participants, CombatRelations Relations, bool RealTime)
        {
            DicCombatObjectiveByCharacter = new Dictionary<PlayerCharacter, AIObjective>();
            ListPendingBanishment = new List<PlayerCharacter>();
            DicMovementReactionByMover = new Dictionary<PlayerCharacter, MovementReactionState>();
            DicRealTimeWalkByWalker = new Dictionary<PlayerCharacter, FollowPath>();
            DicActionsPerDecisionByCombatant = new Dictionary<PlayerCharacter, int>();
            ListStrikePlayback = new List<UnarmedStrikePairPlayback>();
            ListWeaponFlight = new List<EncounterWeaponFlight>();
            FreedWeapons = new EncounterFreedWeapons(this);
            ListInitiativeChooser = new List<PlayerCharacter>();
            Cover = new EncounterCover();
            PendingDefensiveRoll = new Queue<DefensiveRollChoice>();
            ListStrikeContact = new List<StrikeContact>();
            PendingTemporaryHitPoints = new Queue<TemporaryHitPointOffer>();
            ListSharedCapability = new List<CharacterCapability>();
            const string SharedCapabilityFolder = "Content/Life Sim/Capabilities/Encounter Actions";
            if (Directory.Exists(SharedCapabilityFolder))
            {
                LifeSimCharacterParams.Init();
                foreach (string ActivePath in Directory.EnumerateFiles(SharedCapabilityFolder, "*.pecap"))
                {
                    ListSharedCapability.Add(new CharacterCapability("Encounter Actions/" + Path.GetFileNameWithoutExtension(ActivePath), null));
                }
            }
            if (Participants == null)
            {
                throw new ArgumentNullException(nameof(Participants));
            }

            HashSet<PlayerCharacter> UniqueParticipants = new HashSet<PlayerCharacter>();
            foreach (PlayerCharacter ActiveCharacter in Participants)
            {
                if (ActiveCharacter == null || !UniqueParticipants.Add(ActiveCharacter) || ActiveCharacter.Combat.CombatEncounter != null)
                {
                    throw new ArgumentException("Encounter participants must be distinct characters not already in an encounter.", nameof(Participants));
                }
            }

            this.RealTime = RealTime;
            if (RealTime)
            {
                Action = new ActionCombat(this);
            }

            Fight = new Skirmish(Relations, this);
            LodgedWeapons = new EncounterLodgedWeapons(Fight);
            FreeInitiativeActions = new InitiativeActions(Fight);
            ArrivalActions = new InitiativeActions(Fight);
            ListArrivingCompanion = new List<PlayerCharacter>();
            List<PlayerCharacter> ListCombatant = new List<PlayerCharacter>(Participants);
            AddMinionsOfCombatants(ListCombatant);
            int[] ArrayRolls = new int[ListCombatant.Count];
            for (int P = 0; P < ListCombatant.Count; P++)
            {
                Fight.Add(ListCombatant[P]);
                PrepareToFight(ListCombatant[P]);
                ArrayRolls[P] = RandomHelper.Next(20) + 1;
            }

            foreach (PlayerCharacter Combatant in ListCombatant)
            {
                Fight.Awareness.NoteInvisibleArrival(Fight, Combatant);
                if (Combatant.LivesByMaster())
                {
                    ListArrivingCompanion.Add(Combatant);
                }
            }

            Fight.RollInitiative(ArrayRolls);
            if (!Fight.IsComplete)
            {
                foreach (PlayerCharacter Combatant in Fight.Order)
                {
                    if (Combatant.Combat.InitiativeStanceChoice || FreeInitiativeActions.GetActions(Combatant).Count > 0)
                    {
                        ListInitiativeChooser.Add(Combatant);
                    }
                }
                ContinueInitiative();
            }
        }

        private void PrepareToFight(PlayerCharacter Combatant)
        {
            if (!Combatant.AI.HasAnyBehavior())
            {
                Combatant.AI.InitAI();
            }

            AIObjective Objective = new AIObjective { GoalName = "Fight", IsFight = true, HasFixedPlan = true };
            Combatant.Combat.CombatEncounter = this;
            Combatant.Combat.ActionHistory.StartFight();
            Combatant.Combat.EnteredStanceThisTurn = false;
            Combatant.Combat.EnteredStanceAtInitiative = false;
            WeaponGrip.TakeStartingGrip(Combatant);
            WeaponLoading.Refill(Combatant);
            Combatant.Combat.Fall.Reset(Combatant, Combatant.Position.Z);
            Combatant.Animation.PrepareCombatClips();
            Combatant.Combat.UpdateOwnFlight();
            Combatant.TimedActivity.Interrupt();
            Combatant.AI.TurnBased = true;
            Combatant.Orders.PushShortTerm(Objective);
            DicCombatObjectiveByCharacter.Add(Combatant, Objective);
        }

        // They come into a real-time fight under way, each from where it stands, with their minions. Those already in it are left out.
        public void TakeIn(List<PlayerCharacter> ListNewcomer)
        {
            List<PlayerCharacter> ListArrival = new List<PlayerCharacter>();
            foreach (PlayerCharacter Newcomer in ListNewcomer)
            {
                if (Newcomer.Combat.CombatEncounter == null && Newcomer.CurrentHP > 0)
                {
                    ListArrival.Add(Newcomer);
                }
            }

            if (Ended || Fight.IsComplete || ListArrival.Count == 0)
            {
                return;
            }

            AddMinionsOfCombatants(ListArrival);
            foreach (PlayerCharacter Arrival in ListArrival)
            {
                PrepareToFight(Arrival);
                if (Arrival.Combat.Owner != null)
                {
                    Fight.Add(Arrival);
                }
                else
                {
                    Fight.AddArrival(Arrival);
                    DicActionsPerDecisionByCombatant[Arrival] = Arrival.Combat.ActionsLeft;
                }

                Fight.Awareness.NoteInvisibleArrival(Fight, Arrival);
                Fight.Report(new CombatLogLine().AddCombatant(Arrival).AddText(" joins the fight."));
            }

            Action.Reinforcements.NoteArrival(ListArrival);
        }

        // The minions of the combatants that stand in a chunk where a combatant stands, such as an animal companion beside its master, fight on their master's side.
        private static void AddMinionsOfCombatants(List<PlayerCharacter> ListCombatant)
        {
            List<MapInfo> ListCombatChunk = new List<MapInfo>();
            foreach (PlayerCharacter ActiveCombatant in ListCombatant)
            {
                MapInfo CombatantChunk = CombatFrame.FrameOf(ActiveCombatant);
                if (CombatantChunk != null && CombatantChunk.People != null && !ListCombatChunk.Contains(CombatantChunk))
                {
                    ListCombatChunk.Add(CombatantChunk);
                }
            }

            foreach (MapInfo CombatChunk in ListCombatChunk)
            {
                foreach (PlayerCharacter NearbyCharacter in CombatChunk.People)
                {
                    if (NearbyCharacter.Combat.Owner != null && ListCombatant.Contains(NearbyCharacter.Combat.Owner) && !ListCombatant.Contains(NearbyCharacter)
                        && NearbyCharacter.Combat.CombatEncounter == null && NearbyCharacter.CurrentHP > 0)
                    {
                        ListCombatant.Add(NearbyCharacter);
                    }
                }
            }
        }

        // The commanded minion hands the turn back to its master; anyone else ends its turn.
        private void EndActingTurn()
        {
            if (Fight.CommandedMinion != null)
            {
                Fight.ReleaseMinion();
            }
            else
            {
                Fight.EndTurn();
            }
        }

        internal PlayerCharacter GetInitiativeChooser()
        {
            if (!Ended && InitiativeChooserIndex < ListInitiativeChooser.Count)
            {
                return ListInitiativeChooser[InitiativeChooserIndex];
            }
            return null;
        }

        // The combatant that can enter a stance or use an action for free now, as it rolls initiative or starts its turn. Null while what it chose still plays.
        internal PlayerCharacter GetFreeActionChooser()
        {
            PlayerCharacter InitiativeChooser = GetInitiativeChooser();
            if (InitiativeChooser != null)
            {
                if (IsInitiativeHeld())
                {
                    return null;
                }
                return InitiativeChooser;
            }
            if (!Ended && StartTurnStanceChooser == Fight.Active)
            {
                return StartTurnStanceChooser;
            }
            return null;
        }

        internal void OfferStartTurnStance(PlayerCharacter Character)
        {
            StartTurnStanceChooser = null;
            if (Ended || Character != Fight.Active || !Character.Combat.StartTurnStanceChoice || Character.Combat.EnteredStanceThisTurn || Character.Combat.ChoosingQuickenedActionLoss)
            {
                return;
            }

            StartTurnStanceChooser = Character;
            List<CharacterCapability> ListStance = GetFreeStances(Character);
            if (ListStance.Count == 0 || GetManualUser(Character) == null)
            {
                StartTurnStanceChooser = null;
                if (ListStance.Count > 0)
                {
                    EnterFreeStance(Character, ChooseStanceAI(Character, ListStance), false);
                }
            }
        }

        // The player who answers the choices of the character. Null when the AI answers them, as it does for every combatant in real time.
        public static PlayerOverseer GetManualUser(PlayerCharacter Character)
        {
            // A minion is played by whoever plays its master.
            if (Character != null && Character.Combat.Owner != null)
            {
                return GetManualUser(Character.Combat.Owner);
            }

            // A condition such as fleeing or confused takes the character's turns, even a player's.
            if (Character == null || Character.AI.AIControlled || Character.SharedMapContex == null || ConditionRules.GetForcedBehaviorName(Character).Length > 0)
            {
                return null;
            }
            if (Character.Combat.CombatEncounter != null && Character.Combat.CombatEncounter.RealTime)
            {
                return null;
            }
            PlayerOverseer User = Character.SharedMapContex.User;
            if (User != null && User.Session != null && User.ActionHolder != null)
            {
                return User;
            }
            return null;
        }

        internal void ChooseQuickenedActionToKeep(PlayerCharacter Character, bool KeepQuickened)
        {
            if (!Ended && Character == Fight.Active && Character.CurrentHP > 0 && Character.Combat.ChoosingQuickenedActionLoss)
            {
                Character.Combat.ChooseActionToKeep(KeepQuickened);
                OfferStartTurnStance(Character);
            }
        }

        internal List<CharacterCapability> GetFreeStances(PlayerCharacter Character)
        {
            List<CharacterCapability> ListStance = new List<CharacterCapability>();
            if (Character == null || Character != GetFreeActionChooser() || Character.Combat.Incapacitated || Character.Combat.PreventsActions()
                || Character.Combat.WaitsForActionRecovery() || Character.Combat.EnteredStanceThisTurn)
            {
                return ListStance;
            }
            bool DuringInitiative = Character == GetInitiativeChooser();
            if ((DuringInitiative && !Character.Combat.InitiativeStanceChoice) || (!DuringInitiative && !Character.Combat.StartTurnStanceChoice))
            {
                return ListStance;
            }

            return GetEnterableStances(Character, true);
        }

        /// <summary>
        /// The stances the character can enter now, among its own capabilities, the shared ones and those of the weapon in hand.
        /// A stance that is a spell needs its slot or Focus Point only when entering it spends one.
        /// </summary>
        public List<CharacterCapability> GetEnterableStances(PlayerCharacter Character, bool SpendsFocusPoint)
        {
            List<CharacterCapability> ListStance = new List<CharacterCapability>();
            foreach (CharacterCapability AvailableCapability in Character.GetEncounterCapabilities())
            {
                if (CanEnterStance(Character, Character.Combat.GetKnownStance(AvailableCapability), SpendsFocusPoint))
                {
                    ListStance.Add(AvailableCapability);
                }
            }

            return ListStance;
        }

        // The actions the combatant can use for free as it rolls initiative. None at the start of a turn.
        internal List<CastableSpell> GetInitiativeActions(PlayerCharacter Character)
        {
            if (Character != GetInitiativeChooser() || IsInitiativeHeld())
            {
                return new List<CastableSpell>();
            }

            return FreeInitiativeActions.GetActions(Character);
        }

        internal bool ChooseFreeStance(PlayerCharacter Character, CharacterCapability Stance)
        {
            if (Character == null || Character != GetFreeActionChooser() || !HasHostilePair())
            {
                return false;
            }
            if (!GetFreeStances(Character).Contains(Stance))
            {
                Fight.LastResult = "That stance is no longer available.";
                return false;
            }

            bool DuringInitiative = Character == GetInitiativeChooser();
            EnterFreeStance(Character, Stance, DuringInitiative);
            if (DuringInitiative)
            {
                ContinueInitiative();
            }
            else
            {
                StartTurnStanceChooser = null;
            }
            return true;
        }

        internal bool UseInitiativeAction(PlayerCharacter Character, CastableSpell FreeAction)
        {
            if (Character != GetInitiativeChooser() || IsInitiativeHeld() || !HasHostilePair() || !FreeAction.CanCast())
            {
                return false;
            }

            FreeInitiativeActions.Use(FreeAction);
            ContinueInitiative();
            return true;
        }

        // The character enters no stance and uses none of the free actions left.
        internal void DeclineFreeActions(PlayerCharacter Character)
        {
            if (Character == null || Character != GetFreeActionChooser() || !HasHostilePair())
            {
                return;
            }

            if (Character == GetInitiativeChooser())
            {
                GoToNextInitiativeChooser();
                ContinueInitiative();
            }
            else
            {
                StartTurnStanceChooser = null;
            }
        }

        private void GoToNextInitiativeChooser()
        {
            InitiativeChooserIndex++;
            FreeInitiativeActions.Reset();
        }

        // True while what a combatant chose as it rolled initiative still plays, or gives temporary Hit Points it has to accept.
        private bool IsInitiativeHeld()
        {
            return PendingTemporaryHitPoints.Count > 0 || Fight.PlayedAct.ListActiveSequence.Count > 0;
        }

        // The combatants enter their free stances and use their free actions one after the other, then the first turn starts. A player's choices are waited for.
        private void ContinueInitiative()
        {
            while (!IsInitiativeHeld() && InitiativeChooserIndex < ListInitiativeChooser.Count)
            {
                PlayerCharacter Character = ListInitiativeChooser[InitiativeChooserIndex];
                List<CharacterCapability> ListStance = GetFreeStances(Character);
                List<CastableSpell> ListFreeAction = GetInitiativeActions(Character);
                if (ListStance.Count == 0 && ListFreeAction.Count == 0)
                {
                    GoToNextInitiativeChooser();
                }
                else if (GetManualUser(Character) != null)
                {
                    return;
                }
                else if (ListStance.Count > 0)
                {
                    EnterFreeStance(Character, ChooseStanceAI(Character, ListStance), true);
                }
                else
                {
                    // The AI takes the first option, as it does for a spell: the skills list the strongest one first.
                    FreeInitiativeActions.Use(ListFreeAction[0]);
                }
            }

            if (IsInitiativeHeld())
            {
                return;
            }

            if (RealTime)
            {
                Fight.StartRealTime();
                RecordActionsPerDecision();
                return;
            }

            foreach (PlayerCharacter Combatant in Fight.Order)
            {
                if (Combatant.CurrentHP > 0 && GetManualUser(Combatant) != null)
                {
                    Fight.StartFirstTurn(Combatant);
                    return;
                }
            }
            Fight.StartFirstTurn(null);
        }

        /// <summary>
        /// The stance whose attack reaches the nearest hostile, or else the first stance.
        /// </summary>
        public CharacterCapability ChooseStanceAI(PlayerCharacter Character, List<CharacterCapability> ListStance)
        {
            PlayerCharacter Target = Fight.NearestHostile(Character);
            foreach (CharacterCapability StanceCapability in ListStance)
            {
                Weapon Attack = Character.Combat.GetKnownStance(StanceCapability).GetStrikeWeapon(Character);
                if (IsStrikeTarget(Character, Target, Attack))
                {
                    return StanceCapability;
                }
            }
            return ListStance[0];
        }

        private void EnterFreeStance(PlayerCharacter Character, CharacterCapability Stance, bool DuringInitiative)
        {
            EnterStance(Character, Stance, 0, true);
            Character.Combat.EnteredStanceAtInitiative = DuringInitiative;
        }

        // Starts the announcement when another combatant, or the same one in a new round, takes the turn, then counts it down.
        void UpdateTurnAnnouncement(double ElapsedSeconds)
        {
            PlayerCharacter Active = Fight.Active;
            if (Ended || Active == null)
            {
                TurnAnnouncementSecondsLeft = 0d;
                return;
            }

            if (Active != _AnnouncedCombatant || Fight.Round != AnnouncedRound)
            {
                _AnnouncedCombatant = Active;
                AnnouncedRound = Fight.Round;
                TurnAnnouncementSecondsLeft = 0d;
                if (AnnouncesTurns)
                {
                    TurnAnnouncementSecondsLeft = TurnAnnouncementSeconds;
                }
                return;
            }

            TurnAnnouncementSecondsLeft = Math.Max(0d, TurnAnnouncementSecondsLeft - ElapsedSeconds);
        }

        // A combatant whose name others in the fight share gets its rank among them, such as Goblin Warrior 2.
        public string GetTurnName(PlayerCharacter Combatant)
        {
            int SameNameCount = 0;
            int Rank = 0;
            foreach (PlayerCharacter FightBody in Fight.Bodies)
            {
                if (FightBody.Name != Combatant.Name)
                {
                    continue;
                }

                SameNameCount++;
                if (FightBody == Combatant)
                {
                    Rank = SameNameCount;
                }
            }

            if (SameNameCount > 1)
            {
                return Combatant.Name + " " + Rank;
            }

            return Combatant.Name;
        }

        public bool HasHostilePair()
        {
            if (PendingDefensiveRoll.Count > 0 || HasActiveAct())
            {
                return true;
            }

            if (Ended || !Fight.HasBegun || Fight.IsComplete)
            {
                return false;
            }

            for (int B = 0; B < Fight.Bodies.Count; B++)
            {
                for (int J = B + 1; J < Fight.Bodies.Count; J++)
                {
                    PlayerCharacter First = Fight.Bodies[B];
                    PlayerCharacter Second = Fight.Bodies[J];
                    if (First.CurrentHP > 0 && Second.CurrentHP > 0 && Fight.Relations.IsHostile(First, Second))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // True while a combatant still swings, flinches, waits for a blow to reach it or falls, so the fight ends once its last blow has shown.
        public bool IsShowingLastBlows()
        {
            if (FreedWeapons.IsShowingMotion())
            {
                return true;
            }

            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant.Animation.IsShowingCombatMotion())
                {
                    return true;
                }
            }

            return false;
        }

        public bool IsMoving(PlayerCharacter Character)
        {
            return Character != null && DicCombatObjectiveByCharacter.TryGetValue(Character, out AIObjective Objective) && Objective.ListRemainingStep.Count > 0
                && (Objective.ListRemainingStep[0] is FollowPath || Objective.ListRemainingStep[0] is EncounterJumpStep || Objective.ListRemainingStep[0] is EncounterWallRunStep
                || Objective.ListRemainingStep[0] is EncounterSurfaceStride || Objective.ListRemainingStep[0] is EncounterFlyStep || Objective.ListRemainingStep[0] is EncounterSneakEnd
                || Objective.ListRemainingStep[0] is EncounterCarryStep || Objective.ListRemainingStep[0] is EncounterPassageStep);
        }

        // True while the character is in the movement of a Sneak, before its Stealth check.
        public bool IsSneaking(PlayerCharacter Character)
        {
            AIObjective Objective;
            if (!DicCombatObjectiveByCharacter.TryGetValue(Character, out Objective))
            {
                return false;
            }

            foreach (AutomatedAction RemainingStep in Objective.ListRemainingStep)
            {
                if (RemainingStep is EncounterSneakEnd)
                {
                    return true;
                }
            }

            return false;
        }

        internal AIObjective ObjectiveFor(PlayerCharacter Character)
        {
            if (DicCombatObjectiveByCharacter.TryGetValue(Character, out AIObjective Objective))
            {
                return Objective;
            }
            else
            {
                return null;
            }
        }

        public bool CanAct(PlayerCharacter Character)
        {
            return !Ended && PendingDefensiveRoll.Count == 0 && !Fight.PlayedAct.IsWaiting() && Character != null && Character.Combat.CombatEncounter == this && Character == Fight.Acting
                && StartTurnStanceChooser == null && TurnEndConditionChooser == null && Character.CurrentHP > 0 && !IsMoving(Character)
                && Character.Orders.TopObjective() == ObjectiveFor(Character) && !Character.Combat.PreventsActions() && !Character.Combat.WaitsForActionRecovery()
                && !Character.Combat.ChoosingQuickenedActionLoss && PendingTemporaryHitPoints.Count == 0;
        }

        public bool TryStride(PlayerCharacter Character, Vector3 Destination)
        {
            if (!CanUseStride(Character))
            {
                Fight.LastResult = "Cannot stride now.";
                return false;
            }
            // Its body goes there by itself (ActionBrain).
            if (RealTime)
            {
                Action.GetBrain(Character).OrderWalk(Destination);
                return true;
            }

            return UseStride(Character, Destination, 1, Character.Combat.CanSpendQuickenedStride(1));
        }

        // In real time a combatant walks without spending an action.
        public bool CanUseStride(PlayerCharacter Character)
        {
            if (RealTime)
            {
                return CanAct(Character) && CanStride(Character);
            }

            return CanAct(Character) && CanStride(Character) && (Character.Combat.ActionsLeft > 0 || Character.Combat.CanSpendQuickenedStride(1)) && Fight.AllowsMoveAction(Character);
        }

        // The fight is decided: the motions of its last blows go on to their end.
        public void UpdateLastBlows(double Seconds)
        {
            FreedWeapons.Update(Seconds);
            if (RealTime)
            {
                Action.UpdateFighters(Seconds);
            }
        }

        // The actions of a turn, back at any moment in an action fight, where they only say what a capability asks of its user. The attacks before it don't hinder it either.
        public void RefillActions(PlayerCharacter Combatant)
        {
            Combatant.Combat.ActionsLeft = GetActionsPerDecision(Combatant);
            Combatant.Combat.StrikesThisTurn = 0;
        }

        public int GetActionsPerDecision(PlayerCharacter Combatant)
        {
            int ActionsPerDecision;
            if (!DicActionsPerDecisionByCombatant.TryGetValue(Combatant, out ActionsPerDecision))
            {
                // A minion has those of a command.
                return CommandedMinionActions;
            }

            return ActionsPerDecision;
        }

        // The combatant decides by the weights of its behaviors, and starts what the best one plans. A blow in reach or a walk goes to its body (ActionBrain), and the rest is
        // played by the rules. False when no behavior has anything to do.
        public bool DecideInAction(PlayerCharacter Combatant, GameTime gameTime)
        {
            StopWalk(Combatant);
            AIObjective Objective = DicCombatObjectiveByCharacter[Combatant];
            if (IsMoving(Combatant) || Combatant.Orders.TopObjective() != Objective)
            {
                return false;
            }

            // What an earlier plan left unfinished is over.
            if (IsInActivity(Combatant))
            {
                Fight.PlayedAct.ActiveActivity = null;
            }

            RefillActions(Combatant);
            AIBehavior Chosen = Combatant.AISelection.PickAICombatBehavior();
            FightAIDecisionRecord DecisionRecord = RecordAIDecision(Combatant);
            if (Chosen == null)
            {
                return false;
            }

            Objective.ChosenBehavior = Chosen;
            Objective.ListRemainingStep = Chosen.GetChosenPlan(Combatant.SharedMapContex.RootMapContainer);
            Combatant.Orders.ListCurrentAIObjectiveStep = Objective.ListRemainingStep;
            RecordAIPlan(DecisionRecord, Objective.ListRemainingStep);
            if (Objective.ListRemainingStep.Count == 0)
            {
                Combatant.Logs.AddLog("Could not plan selected combat behavior " + Chosen.BehaviorName + ".");
                return false;
            }

            Objective.ListRemainingStep[0].OnStarted();
            Combatant.Orders.AdvanceObjectiveSteps(Objective, gameTime);
            return true;
        }

        // The combatant uses the capability on the target as the AI does (ActionEffect.ActivateAutomatedAction). False when it does nothing.
        public bool StartCapabilityInAction(PlayerCharacter Combatant, CharacterCapability UsedCapability, PlayerCharacter Target)
        {
            StopWalk(Combatant);
            if (IsMoving(Combatant))
            {
                return false;
            }

            EncounterAct PreviousAct = Fight.PlayedAct;
            TakeHand(Combatant);
            int ActionsBefore = Combatant.Combat.ActionsLeft;
            AIObjective Objective = DicCombatObjectiveByCharacter[Combatant];
            Objective.ListRemainingStep = new List<AutomatedAction>();
            Combatant.Orders.ListCurrentAIObjectiveStep = Objective.ListRemainingStep;
            ActionAim.Point(Combatant, UsedCapability, Target);
            foreach (ActionEffect UsedEffect in UsedCapability.ListActionEffect)
            {
                UsedEffect.ActivateAutomatedAction();
            }

            if (Objective.ListRemainingStep.Count > 0)
            {
                Objective.ListRemainingStep[0].OnStarted();
            }

            Fight.PlayAct(PreviousAct);
            return Objective.ListRemainingStep.Count > 0 || Combatant.Combat.ActionsLeft < ActionsBefore;
        }

        // The shot is rolled as a Strike without a multiple attack penalty, and flies to its target. False when it can't be made: LastResult says why.
        public bool StartShotInAction(PlayerCharacter Shooter, PlayerCharacter Target, Weapon ShootingWeapon)
        {
            StopWalk(Shooter);
            EncounterAct PreviousAct = Fight.PlayedAct;
            TakeHand(Shooter);
            EncounterStrike ShotStrike = Fight.Strikes.StartHeldStrike(Shooter, Target, ShootingWeapon, RandomHelper.Next(20) + 1, string.Empty);
            Fight.PlayAct(PreviousAct);
            return ShotStrike != null;
        }

        // What the combatant does from now on goes on in its own act. A minion that acts already has the hand of its master.
        private void TakeHand(PlayerCharacter Combatant)
        {
            if (Fight.Acting != Combatant)
            {
                Fight.SetActing(Combatant);
            }
        }

        // True until what the combatant performs took effect.
        public bool IsPerforming(PlayerCharacter Combatant)
        {
            EncounterAct CombatantAct = Fight.GetAct(Combatant);
            return DicCombatObjectiveByCharacter[Combatant].ListRemainingStep.Count > 0 || CombatantAct.ListActiveSequence.Count > 0 || CombatantAct.ActiveStrikePair != null
                || CombatantAct.PairedMovement != null;
        }

        // Shows what is on its way out of the hands of the combatant (ActionHud). Nothing in a fight in turns.
        private void ShowRelease(PlayerCharacter Combatant, string ReleaseName, double Seconds)
        {
            if (RealTime && Seconds > 0d)
            {
                Action.GetFighter(Combatant).ShowRelease(ReleaseName, Seconds);
            }
        }

        // The walk of an action fight: nothing reacts to it, and the next one replaces it at any moment.
        public void WalkInAction(PlayerCharacter Character, Vector3 Destination)
        {
            StopWalk(Character);
            if (IsMoving(Character) || !CanStride(Character))
            {
                return;
            }

            MapInfo Here = CombatFrame.FrameOf(Character);
            FollowPath Path = Character.Navigation.PlanPath(Here, Destination, true);
            StrideBudget WalkBudget = new StrideBudget(Character, Here, float.MaxValue, false, Character.Position, Fight.GetSpellZones());
            List<PathSegment> ListSegment = WalkBudget.GetCoveredSegments(Path.Segments);
            if (ListSegment.Count > 0)
            {
                EncounterGroundMovement Walk = new EncounterGroundMovement(Fight, Character, ListSegment, Here, 0f);
                DicRealTimeWalkByWalker[Character] = Walk;
                StartMovementStep(Character, Walk);
            }
        }

        // What the AI had in mind for the combatant of an action fight is over, as when a player takes it, leaves it or gives it an order. What it performs goes on.
        public void ForgetAIPlan(PlayerCharacter Combatant)
        {
            if (Action.GetFighter(Combatant).Stage != ActionFighter.Stages.Perform)
            {
                StopWalk(Combatant);
            }

            Action.GetFighter(Combatant).HoldGuard(false);
            Action.GetBrain(Combatant).Forget();
            // The orders of a character left to the AI ask its last behavior what comes next: it has none.
            DicCombatObjectiveByCharacter[Combatant].ChosenBehavior = null;
        }

        // A leap or a climb on the way goes on to its end.
        public void StopWalk(PlayerCharacter Character)
        {
            bool IsHeldByWalk = IsWalkingInRealTime(Character) && !IsRevisableRealTimeWalk(Character);
            if (!IsHeldByWalk && DicCombatObjectiveByCharacter[Character].ListRemainingStep.Count > 0)
            {
                CancelPlan(Character);
            }
        }

        // Whether the combatant is on a stretch of ground of its own real-time walk, where a decision may turn it elsewhere.
        // A leap, a climb or a ladder goes on to its end.
        private bool IsRevisableRealTimeWalk(PlayerCharacter Combatant)
        {
            if (!IsWalkingInRealTime(Combatant))
            {
                return false;
            }

            FollowPath Walk = DicRealTimeWalkByWalker[Combatant];
            if (Walk.SegmentIndex >= Walk.Segments.Count)
            {
                return false;
            }

            Traversal Kind = Walk.Segments[Walk.SegmentIndex].Kind;
            return Kind == Traversal.Walk || Kind == Traversal.Run;
        }

        // True while the combatant is on the walk it decided in real time.
        private bool IsWalkingInRealTime(PlayerCharacter Combatant)
        {
            FollowPath Walk;
            AIObjective Objective = ObjectiveFor(Combatant);
            return DicRealTimeWalkByWalker.TryGetValue(Combatant, out Walk) && Objective != null && Objective.ListRemainingStep.Count > 0 && Objective.ListRemainingStep[0] == Walk;
        }

        // True while the creature still goes where a maneuver, a throw or a spell sent it. In real time it can walk on its own meanwhile: what moved it doesn't wait for that.
        public bool IsBeingMoved(PlayerCharacter Creature)
        {
            return IsMoving(Creature) && !IsWalkingInRealTime(Creature);
        }

        public bool CanStride(PlayerCharacter Character)
        {
            return !IsHoldingAirEndpoint(Character) && !IsHoldingFlight(Character) && !Character.Combat.Prone && !Character.Combat.Immobilized;
        }

        // True when the character is prone and can Crawl now.
        public bool CanCrawl(PlayerCharacter Character)
        {
            return !RealTime && CanAct(Character) && Character.Combat.Prone && !Character.Combat.Immobilized && !Character.Combat.Grabbed && Character.Combat.GetCrawlFeet() > 0
                && Fight.AllowsMoveAction(Character);
        }

        // Crawl: the prone character moves a few feet and stays prone.
        public bool UseCrawl(PlayerCharacter Character, CharacterCapability Capability, Vector3 Destination, int Cost)
        {
            if (!CanCrawl(Character) || !HasEncounterCapability(Character, Capability) || Character.Combat.ActionsLeft < Cost)
            {
                Fight.LastResult = "Cannot Crawl now.";
                return false;
            }

            MapInfo Here = CombatFrame.FrameOf(Character);
            FollowPath Path = Character.Navigation.PlanPath(Here, Destination, false);
            float CrawlUnits = PracticeMath.ToUnits(Character.Combat.GetCrawlFeet());
            List<PathSegment> ListSegment = new StrideBudget(Character, Here, Fight.GetSpellZones(), CrawlUnits).GetCoveredSegments(Path.Segments);
            KeepOutOfOtherSpaces(Character, ListSegment);
            if (ListSegment.Count == 0)
            {
                Fight.LastResult = "No path leads to that destination within the distance of a Crawl.";
                return false;
            }

            Character.Combat.SpendEncounterActions(Cost);
            Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" used ").AddAction(Capability.Name).AddText("."));
            EncounterGroundMovement Movement = new EncounterGroundMovement(Fight, Character, ListSegment, Here, 0f);
            Movement.IsCrawl = true;
            Movement.Pace = Math.Max(CrawlPace, CrawlUnits / PracticeMath.StrideUnits(Character));
            List<AutomatedAction> ListMovementStep = new List<AutomatedAction>();
            ListMovementStep.Add(Movement);
            CreatureAction CrawlAction = new CreatureAction(Fight, Character, CreatureAction.Kinds.Other, CreatureAction.Scopes.Whole, Capability, null);
            Fight.StartAction(CrawlAction, new EncounterMovementStepStart(this, Character, ListMovementStep, true));
            return true;
        }

        // Sneak: a Stride up to half the character's Speed that keeps it unseen. Its Stealth check comes as the movement ends (EncounterSneakEnd).
        public bool UseSneak(PlayerCharacter Character, CharacterCapability Capability, Vector3 Destination, int Cost)
        {
            if (RealTime || !CanAct(Character) || !HasEncounterCapability(Character, Capability) || Character.Combat.ActionsLeft < Cost || !CanStride(Character)
                || !Fight.AllowsMoveAction(Character))
            {
                Fight.LastResult = "Cannot Sneak now.";
                return false;
            }

            MapInfo Here = CombatFrame.FrameOf(Character);
            FollowPath Path = Character.Navigation.PlanPath(Here, Destination, false);
            float SneakUnits = PracticeMath.ToUnits(Character.Combat.WildSkills.GetSneakSpeedFeet());
            List<PathSegment> ListSegment = new StrideBudget(Character, Here, Fight.GetSpellZones(), SneakUnits).GetCoveredSegments(Path.Segments);
            KeepOutOfOtherSpaces(Character, ListSegment);
            if (ListSegment.Count == 0)
            {
                Fight.LastResult = "No path leads to that destination within the distance of a Sneak.";
                return false;
            }

            Character.Combat.SpendStealthyEncounterActions(Cost);
            Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" used ").AddAction(Capability.Name).AddText("."));
            CreatureAction SneakAction = new CreatureAction(Fight, Character, CreatureAction.Kinds.Other, CreatureAction.Scopes.Whole, Capability, null);
            BeginSneak(Character, new EncounterGroundMovement(Fight, Character, ListSegment, Here, SneakUnits), true, SneakAction);
            return true;
        }

        // The movement of a Sneak, then its Stealth check. Returns its start, which waits for the reactions to it.
        public EncounterSequence BeginSneak(PlayerCharacter Character, EncounterGroundMovement Movement, bool ProvokesMovementReactions, CreatureAction SneakAction)
        {
            List<AutomatedAction> ListMovementStep = new List<AutomatedAction>();
            ListMovementStep.Add(Movement);
            ListMovementStep.Add(new EncounterSneakEnd(Fight, Character));
            return Fight.StartAction(SneakAction, new EncounterMovementStepStart(this, Character, ListMovementStep, ProvokesMovementReactions));
        }

        private bool UseStride(PlayerCharacter Character, Vector3 Destination, int Cost, bool UsesQuickenedAction = false)
        {
            MapInfo Here = CombatFrame.FrameOf(Character);
            CreatureAction StrideAction = CreatureAction.CreateMove(Character, "Stride", GetActionScope(Character));
            StrideBudget Budget = new StrideBudget(Character, Here, Fight.GetSpellZones());
            if (BeginSurfaceStride(Character, Destination, Cost, PracticeMath.StrideUnits(Character), Budget, UsesQuickenedAction, StrideAction))
            {
                return true;
            }

            EncounterGroundMovement Movement = PlanGroundMove(Character, Destination, PracticeMath.StrideUnits(Character), true);
            if (Movement == null)
            {
                return false;
            }

            Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" used ").AddAction("Stride").AddText("."));
            BeginGroundMovement(Character, Movement, Cost, true, true, UsesQuickenedAction, StrideAction);
            return true;
        }

        // The movement along the ground of a Stride, or of a move like one, toward the destination, as far as its distance goes. Null, with the reason in the fight's last
        // result, when it goes nowhere.
        // FollowsSpeed: the distance comes from the character's Speed, and gets shorter when the Speed drops on the way (EncounterGroundMovement).
        public EncounterGroundMovement PlanGroundMove(PlayerCharacter Character, Vector3 Destination, float Distance, bool FollowsSpeed)
        {
            MapInfo Here = CombatFrame.FrameOf(Character);
            SpaceCrossing Crossing = SpaceCrossing.GetCrossingToward(Fight, Character, Destination);
            // Nobody strolls through an action fight.
            FollowPath Path = Character.Navigation.PlanPath(Here, Destination, RealTime, Crossing);
            StrideBudget Budget = new StrideBudget(Character, Here, Fight.GetSpellZones(), Distance);
            List<PathSegment> ListSegment = Budget.GetCoveredSegments(Path.Segments);
            if (ListSegment.Count == 0)
            {
                Fight.ShowPrompt("No path leads to that destination.");
                return null;
            }

            KeepOutOfOtherSpaces(Character, ListSegment);
            if (ListSegment.Count == 0)
            {
                Fight.ShowPrompt("Another creature takes that space.");
                return null;
            }

            float SpeedDistance = 0f;
            if (FollowsSpeed)
            {
                SpeedDistance = Distance;
            }

            // What the path costs once it stops short of the creatures in its way.
            StrideBudget SpentBudget = new StrideBudget(Character, Here, Fight.GetSpellZones(), Distance);
            SpentBudget.GetCoveredSegments(ListSegment);
            EncounterGroundMovement Movement = new EncounterGroundMovement(Fight, Character, ListSegment, Here, SpeedDistance, Crossing);
            Movement.SpentUnits = SpentBudget.GetSpentUnits();
            return Movement;
        }

        // Fills ListPathPoint with the ground path a Stride to Destination follows, in the frame of the mover's chunk, and returns the length of it the Stride covers.
        // It plans as UseStride, UseGrantedStride, a granted move and a real-time walk do, so a panel shows the walk a click starts. A surface stride is not previewed.
        public float PlanStridePreview(PlayerCharacter Character, Vector3 Destination, bool UsesGrantedStride, List<Vector3> ListPathPoint)
        {
            ListPathPoint.Clear();
            MapInfo Here = CombatFrame.FrameOf(Character);
            StrideBudget Budget;
            if (GrantedMoveQueue.GetMoveOf(Character) != null)
            {
                Budget = new StrideBudget(Character, Here, Fight.GetSpellZones(), GetStrideDistance(Character));
            }
            else if (UsesGrantedStride)
            {
                int Feet = Math.Min(Character.Combat.GrantedStrideFeet, PracticeMath.LandSpeedFeet(Character));
                Budget = new StrideBudget(Character, Here, Fight.GetSpellZones(), PracticeMath.ToUnits(Feet));
            }
            else if (RealTime)
            {
                Budget = new StrideBudget(Character, Here, float.MaxValue, false, Character.Position, Fight.GetSpellZones());
            }
            else
            {
                Budget = new StrideBudget(Character, Here, Fight.GetSpellZones());
            }

            FollowPath Path = Character.Navigation.PlanPath(Here, Destination, RealTime, SpaceCrossing.GetCrossingToward(Fight, Character, Destination));
            foreach (PathSegment ActiveSegment in Path.Segments)
            {
                if (ActiveSegment.Polyline == null || ActiveSegment.Polyline.Count < 2)
                {
                    break;
                }

                foreach (Vector3 PathPoint in ActiveSegment.Polyline)
                {
                    if (ListPathPoint.Count == 0 || Vector3.DistanceSquared(ListPathPoint[ListPathPoint.Count - 1], PathPoint) > .0001f)
                    {
                        ListPathPoint.Add(PathPoint);
                    }
                }
            }

            float ReachUnits = 0f;
            List<PathSegment> ListReachedSegment = Budget.GetCoveredSegments(Path.Segments);
            KeepOutOfOtherSpaces(Character, ListReachedSegment);
            foreach (PathSegment ReachedSegment in ListReachedSegment)
            {
                for (int P = 1; P < ReachedSegment.Polyline.Count; P++)
                {
                    ReachUnits += Vector3.Distance(ReachedSegment.Polyline[P - 1], ReachedSegment.Polyline[P]);
                }
            }

            return ReachUnits;
        }

        // How far the Stride the character makes goes: that of its granted move, or its Speed.
        private static float GetStrideDistance(PlayerCharacter Character)
        {
            GrantedMove Move = GrantedMoveQueue.GetMoveOf(Character);
            if (Move != null)
            {
                return Move.GetDistanceUnits(GrantedMoveRules.Moves.Stride);
            }

            return PracticeMath.StrideUnits(Character);
        }

        internal bool UseGrantedStride(PlayerCharacter Character, Vector3 Destination)
        {
            int Feet = Math.Min(Character.Combat.GrantedStrideFeet, PracticeMath.LandSpeedFeet(Character));
            if (!CanAct(Character) || IsHoldingAirEndpoint(Character) || Character.Combat.Prone || Character.Combat.Immobilized || Feet <= 0)
            {
                return false;
            }

            MapInfo Here = CombatFrame.FrameOf(Character);
            float Distance = PracticeMath.ToUnits(Feet);
            CreatureAction StrideAction = CreatureAction.CreateMove(Character, "Stride", CreatureAction.Scopes.Part);
            StrideBudget Budget = new StrideBudget(Character, Here, Distance, false, Character.Position, Fight.GetSpellZones());
            if (BeginSurfaceStride(Character, Destination, 0, Distance, Budget, false, StrideAction))
            {
                Character.Combat.GrantedStrideFeet = 0;
                return true;
            }

            EncounterGroundMovement Movement = PlanGroundMove(Character, Destination, Distance, true);
            if (Movement == null)
            {
                return false;
            }

            Character.Combat.GrantedStrideFeet = 0;
            Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" used ").AddAction("Stride").AddText("."));
            BeginGroundMovement(Character, Movement, 0, true, true, false, StrideAction);
            return true;
        }

        public List<PlayerCharacter> GetManeuverTargets(PlayerCharacter Character, CharacterCapability Capability, EncounterManeuver Maneuver, int Cost)
        {
            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            if (!CanAct(Character) || !HasEncounterCapability(Character, Capability) || Character.Combat.ActionsLeft < Cost || !Maneuver.NeedsTarget || !Maneuver.CanUse(Character))
            {
                return ListTarget;
            }

            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (IsManeuverTarget(Character, Combatant, Maneuver) && !IsBarredAttack(Character, Capability, Combatant))
                {
                    ListTarget.Add(Combatant);
                }
            }

            return ListTarget;
        }

        // True when the capability is an attack a spell on the target keeps the character from, as a sanctuary.
        private static bool IsBarredAttack(PlayerCharacter Character, CharacterCapability Capability, PlayerCharacter Target)
        {
            return Target.ActiveSpells.BarsAttacksOf(Character) && SaveEffect.HasTraitName(Capability.ListTraitsRelativePath, "Attack");
        }

        public bool UseManeuver(PlayerCharacter Character, CharacterCapability Capability, EncounterManeuver Maneuver, PlayerCharacter Target, int Cost)
        {
            if (!CanAct(Character) || !HasEncounterCapability(Character, Capability) || Character.Combat.ActionsLeft < Cost)
            {
                Fight.LastResult = "Cannot use this maneuver now.";
                return false;
            }
            if (!Maneuver.CanUse(Character) || (Maneuver.NeedsTarget && (!IsManeuverTarget(Character, Target, Maneuver) || IsBarredAttack(Character, Capability, Target))))
            {
                Fight.LastResult = "Cannot use this maneuver on this target.";
                return false;
            }

            if (Maneuver.IsRevealedByItsParts || Maneuver.KeepsUserHidden(Target))
            {
                Character.Combat.SpendStealthyEncounterActions(Cost);
            }
            else
            {
                Character.Combat.SpendEncounterActions(Cost);
            }

            if (Cost == 0 && IsHoldingAirEndpoint(Character))
            {
                Fight.GetAct(Character).HeldAirEndpoint.UsedFreeAction = true;
            }
            ClearDisplacementChoice();
            CreatureAction.Scopes Scope = GetActionScope(Character);
            int ActivityAttackCount = GetActivityAttackCount(Character);
            CountActivityAction(Character);
            // The cast of a spell has a start of its own (EncounterSpellCast).
            if (Maneuver.CastsSpell)
            {
                Fight.StartSequence(new EncounterManeuverStart(this, Character, Capability, Maneuver, Target, ActivityAttackCount, null), Character);
                return true;
            }

            // A maneuver that makes Strikes isn't an attack itself: each of its Strikes is. Nobody answers one at a corpse.
            PlayerCharacter AnsweringCreature = Target;
            if (Maneuver.TargetsCorpse)
            {
                AnsweringCreature = null;
            }

            CreatureAction StartedAction = new CreatureAction(Fight, Character, CreatureAction.Kinds.Other, Scope, Capability, AnsweringCreature);
            Fight.StartAction(StartedAction, new EncounterManeuverStart(this, Character, Capability, Maneuver, Target, ActivityAttackCount, StartedAction));
            return true;
        }

        public List<EncounterWeaponTarget> GetWeaponActionTargets(PlayerCharacter Character, CharacterCapability Capability, EncounterWeaponAction ActionRules)
        {
            List<EncounterWeaponTarget> ListTarget = new List<EncounterWeaponTarget>();
            if (Fight.PlayedAct.ActiveActivity != null || !CanAct(Character) || !HasEncounterCapability(Character, Capability) || Character.Combat.ActionsLeft < Capability.ActionCost)
            {
                return ListTarget;
            }

            if (!ActionRules.CanUse(Fight, Character))
            {
                return ListTarget;
            }

            switch (ActionRules.Target)
            {
                case EncounterWeaponAction.Targets.Own:
                    AddHeldWeaponTargets(ListTarget, Character, Character, ActionRules);
                    AddPrintedStrikeTargets(ListTarget, Character, ActionRules);
                    break;

                case EncounterWeaponAction.Targets.Carried:
                    foreach (Weapon PutAwayWeapon in CarriedWeapons.GetPutAwayWeapons(Character))
                    {
                        EncounterWeaponTarget CarriedSelection = new EncounterWeaponTarget(Character, PutAwayWeapon, null, null);
                        if (!IsInFlight(PutAwayWeapon) && ActionRules.CanSelect(Fight, Character, CarriedSelection))
                        {
                            ListTarget.Add(CarriedSelection);
                        }
                    }
                    break;

                case EncounterWeaponAction.Targets.Held:
                    foreach (PlayerCharacter Combatant in Fight.Bodies)
                    {
                        if (Combatant != Character && Combatant.CurrentHP > 0 && !IsBarredAttack(Character, Capability, Combatant))
                        {
                            AddHeldWeaponTargets(ListTarget, Character, Combatant, ActionRules);
                        }
                    }
                    break;

                case EncounterWeaponAction.Targets.Ground:
                    // A dropped weapon lies in the chunk it fell in, which may be beside the character's.
                    float GroundReachFeet = ActionRules.GroundReachFeet;
                    if (GroundReachFeet <= 0f)
                    {
                        GroundReachFeet = MeleeReach.GetFeet(Character, null);
                    }

                    foreach (MapInfo DropChunk in ChunkCross.ChunksNear(CombatFrame.FrameOf(Character), Character.Position, PracticeMath.ToUnits(GroundReachFeet)))
                    {
                        foreach (DroppedWeapon Drop in DropChunk.ListDroppedWeapon)
                        {
                            EncounterWeaponTarget Selection = new EncounterWeaponTarget(null, Drop.Weapon, Drop, DropChunk);
                            if (DropChunk.CanPickUpDroppedWeapon(Character, Drop) && ActionRules.CanSelect(Fight, Character, Selection))
                            {
                                ListTarget.Add(Selection);
                            }
                        }
                    }
                    break;
            }
            return ListTarget;
        }

        private void AddHeldWeaponTargets(List<EncounterWeaponTarget> ListTarget, PlayerCharacter Character, PlayerCharacter Holder, EncounterWeaponAction ActionRules)
        {
            if (!EncounterAwareness.CanTarget(Fight, Character, Holder))
            {
                return;
            }

            AddHeldWeaponTarget(ListTarget, Character, Holder, Holder.Combat.Weapon, ActionRules);
            if (Holder.Combat.OtherWeapon != Holder.Combat.Weapon)
            {
                AddHeldWeaponTarget(ListTarget, Character, Holder, Holder.Combat.OtherWeapon, ActionRules);
            }
        }

        private void AddHeldWeaponTarget(List<EncounterWeaponTarget> ListTarget, PlayerCharacter Character, PlayerCharacter Holder, Weapon HeldWeapon, EncounterWeaponAction ActionRules)
        {
            // No one can take a weapon worn on the hand.
            if (ActionRules.Target == EncounterWeaponAction.Targets.Held && WeaponGrip.IsWorn(HeldWeapon))
            {
                return;
            }

            if (Holder.Combat.IsHoldingWeapon(HeldWeapon))
            {
                EncounterWeaponTarget Selection = new EncounterWeaponTarget(Holder, HeldWeapon, null, null);
                if (ActionRules.CanSelect(Fight, Character, Selection))
                {
                    ListTarget.Add(Selection);
                }
            }
        }

        // A creature uses all its printed strikes, more than its hands hold.
        private void AddPrintedStrikeTargets(List<EncounterWeaponTarget> ListTarget, PlayerCharacter Creature, EncounterWeaponAction ActionRules)
        {
            foreach (Weapon CreatureWeapon in FightRoll.WeaponsOf(Creature))
            {
                if (!CreatureWeapon.HasPrintedAttackBonus || Creature.Combat.IsHoldingWeapon(CreatureWeapon))
                {
                    continue;
                }

                EncounterWeaponTarget Selection = new EncounterWeaponTarget(Creature, CreatureWeapon, null, null);
                if (ActionRules.CanSelect(Fight, Creature, Selection))
                {
                    ListTarget.Add(Selection);
                }
            }
        }

        public bool UseWeaponAction(PlayerCharacter Character, CharacterCapability Capability, EncounterWeaponAction ActionRules, EncounterWeaponTarget Selection)
        {
            if (Selection == null)
            {
                return false;
            }
            foreach (EncounterWeaponTarget AvailableTarget in GetWeaponActionTargets(Character, Capability, ActionRules))
            {
                if (AvailableTarget.Weapon == Selection.Weapon && AvailableTarget.Holder == Selection.Holder && AvailableTarget.Drop == Selection.Drop)
                {
                    Character.Combat.SpendEncounterActions(Capability.ActionCost);
                    CreatureAction WeaponAction = CreatureAction.CreateWeaponAction(Fight, Character, Capability, ActionRules, AvailableTarget);
                    Fight.StartAction(WeaponAction, new EncounterWeaponActionStart(this, Character, Capability, ActionRules, AvailableTarget, WeaponAction));
                    return true;
                }
            }
            Fight.LastResult = "That weapon is no longer available for " + Capability.Name + ".";
            return false;
        }

        public bool DropHeldWeapon(PlayerCharacter Holder, Weapon HeldWeapon)
        {
            return CombatFrame.FrameOf(Holder).DropHeldWeapon(Holder, HeldWeapon);
        }

        public bool PickUpDroppedWeapon(PlayerCharacter Character, EncounterWeaponTarget Selection)
        {
            if (!Selection.DropChunk.PickUpDroppedWeapon(Character, Selection.Drop))
            {
                return false;
            }

            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant != Character)
                {
                    Combatant.ActiveSpells.PassWeaponSpells(Selection.Weapon, Character);
                }
            }

            SpellConjuredWeapon.HurtHandler(Fight, Character, Selection.Weapon);
            return true;
        }

        /// <summary>
        /// True when the character can begin an activity made of several basic actions, such as Mixed Maneuver or Winding Flow.
        /// </summary>
        public bool CanStartActivity(PlayerCharacter Character, CharacterCapability Capability)
        {
            return Fight.PlayedAct.ActiveActivity == null && CanAct(Character) && !HasDisplacementChoice() && HasEncounterCapability(Character, Capability)
                && Character.Combat.ActionsLeft >= Capability.ActionCost;
        }

        /// <summary>
        /// Begins an activity. Nothing is spent yet: the first basic action used as part of it pays the cost of the activity.
        /// </summary>
        public EncounterActivity StartActivity(PlayerCharacter Character, CharacterCapability Capability, bool DefersAttackPenalty)
        {
            Fight.PlayedAct.ActiveActivity = new EncounterActivity(Character, Capability, Fight.Round, DefersAttackPenalty, Character.Combat.StrikesThisTurn);

            return Fight.PlayedAct.ActiveActivity;
        }

        public void EndActivity(EncounterActivity Activity)
        {
            if (Fight.PlayedAct.ActiveActivity == Activity)
            {
                Fight.PlayedAct.ActiveActivity = null;
            }
        }

        private bool IsInActivity(PlayerCharacter Character)
        {
            return Fight.PlayedAct.ActiveActivity != null && Fight.PlayedAct.ActiveActivity.Character == Character;
        }

        /// <summary>
        /// Ends the activity in progress when the panel that was running it is gone.
        /// </summary>
        public void EndInterruptedActivity()
        {
            Fight.PlayedAct.ActiveActivity = null;
        }

        /// <summary>
        /// What using a capability costs the character now. During an activity, the first basic action pays the cost of the activity and the following ones are free.
        /// </summary>
        public int GetActionCost(PlayerCharacter Character, CharacterCapability Capability)
        {
            if (!IsInActivity(Character))
            {
                return Character.Combat.GetDiscountedActionCost(Capability);
            }

            return GetActivityActionCost(Fight.PlayedAct.ActiveActivity);
        }

        // What using the capability on the creature costs the character now: nothing when its last action offers it for free on that creature.
        public int GetActionCostOn(PlayerCharacter Character, CharacterCapability Capability, PlayerCharacter Target)
        {
            if (Character.Combat.GetFreeActionOffer(Capability, Target) != null)
            {
                return 0;
            }

            return GetActionCost(Character, Capability);
        }

        // True while the character can still use what its last action offers it for free, as what a rune of its weapon gives after a hit.
        private bool HasUsableFreeAction(PlayerCharacter Character)
        {
            if (Fight.CanShareActions(Character, 1))
            {
                return true;
            }

            foreach (CharacterCapability OwnedCapability in GetCapabilitiesInEncounter(Character))
            {
                bool IsFree = Character.Combat.IsOfferedForFree(OwnedCapability) || Character.ActiveSpells.IsGrantedForTurn(OwnedCapability);
                if (IsFree && CanActivateCapability(Character, OwnedCapability))
                {
                    return true;
                }
            }

            return false;
        }

        // The companion that joined the fight takes the next thing its body gives it, as a size or an aura, once the one before is over.
        private void UseArrivalAction()
        {
            PlayerCharacter Companion = ListArrivingCompanion[0];
            List<CastableSpell> ListFreeAction = new List<CastableSpell>();
            if (Fight.Bodies.Contains(Companion))
            {
                ListFreeAction = ArrivalActions.GetActions(Companion);
            }

            if (ListFreeAction.Count == 0)
            {
                ListArrivingCompanion.RemoveAt(0);
                ArrivalActions.Reset();
                return;
            }

            ArrivalActions.Use(ListFreeAction[0]);
        }

        private static int GetActivityActionCost(EncounterActivity Activity)
        {
            if (Activity.UsedActionCount > 0)
            {
                return 0;
            }

            return Activity.Capability.ActionCost;
        }

        private void CountActivityAction(PlayerCharacter Character)
        {
            if (IsInActivity(Character))
            {
                Fight.PlayedAct.ActiveActivity.UsedActionCount++;
            }
        }

        // The first basic action of an activity is the whole action, and the ones after it are parts of it.
        private CreatureAction.Scopes GetActionScope(PlayerCharacter Character)
        {
            if (IsInActivity(Character) && Fight.PlayedAct.ActiveActivity.UsedActionCount > 0)
            {
                return CreatureAction.Scopes.Part;
            }

            return CreatureAction.Scopes.Whole;
        }

        /// <summary>
        /// The attack count every attack of an activity that defers the multiple attack penalty rolls with, or -1 outside such an activity.
        /// </summary>
        private int GetActivityAttackCount(PlayerCharacter Character)
        {
            if (IsInActivity(Character) && Fight.PlayedAct.ActiveActivity.DefersAttackPenalty)
            {
                return Fight.PlayedAct.ActiveActivity.StartingAttackCount;
            }

            return -1;
        }

        public bool CanUseActivityStride(PlayerCharacter Character, EncounterActivity Activity)
        {
            return Fight.PlayedAct.ActiveActivity == Activity && CanAct(Character) && CanStride(Character) && PracticeMath.StrideUnits(Character) > 0f
                && Character.Combat.ActionsLeft >= GetActivityActionCost(Activity);
        }

        /// <summary>
        /// A Stride taken as one of the basic actions of an activity.
        /// </summary>
        public bool UseActivityStride(PlayerCharacter Character, EncounterActivity Activity, Vector3 Destination)
        {
            if (!CanUseActivityStride(Character, Activity))
            {
                Fight.LastResult = "Cannot stride now.";
                return false;
            }
            if (!UseStride(Character, Destination, GetActivityActionCost(Activity)))
            {
                return false;
            }

            Activity.UsedActionCount++;
            return true;
        }

        /// <summary>
        /// A Strike made as one of the basic actions of an activity.
        /// </summary>
        public bool UseActivityStrike(PlayerCharacter Character, EncounterActivity Activity, string StrikeName, Weapon Attack, PlayerCharacter Target, bool UseLethalDamage)
        {
            if (Fight.PlayedAct.ActiveActivity != Activity || !CanAct(Character) || Character.Combat.ActionsLeft < GetActivityActionCost(Activity)
                || Character.Combat.IsRestrained() || !IsStrikeTarget(Character, Target, Attack))
            {
                Fight.LastResult = "Cannot Strike this target now.";
                return false;
            }

            // The Strike reveals the character as it is rolled.
            Character.Combat.SpendStealthyEncounterActions(GetActivityActionCost(Activity));
            CreatureAction.Scopes Scope = GetActionScope(Character);
            Activity.UsedActionCount++;
            Character.Combat.ActivityAttackCount = GetActivityAttackCount(Character);
            Fight.Strikes.StartActivityStrike(Character, Target, Attack, RandomHelper.Next(20) + 1, StrikeName, UseLethalDamage, Scope);
            Character.Combat.ActivityAttackCount = -1;
            return true;
        }

        /// <summary>
        /// The basic action every combatant has at this path, or null when there is none.
        /// </summary>
        public CharacterCapability GetSharedCapability(string RelativePath)
        {
            foreach (CharacterCapability SharedCapability in ListSharedCapability)
            {
                if (SharedCapability.RelativePath == RelativePath)
                {
                    return SharedCapability;
                }
            }

            return null;
        }

        // True for the name of an action every creature of the fight can take.
        public bool OffersToAll(string ActionName)
        {
            foreach (CharacterCapability SharedCapability in ListSharedCapability)
            {
                if (SharedCapability.Name == ActionName)
                {
                    return true;
                }
            }

            return false;
        }

        public void PushCombatant(PlayerCharacter Character, PlayerCharacter Target, int Steps, float StepDistance, bool ChooseDistance, CombatPushRule PushRule = null)
        {
            OfferCombatPush(Character, Target, Steps, StepDistance, ChooseDistance, PushRule, DisplacementModes.StraightPush);
        }

        public void PushCombatantAway(PlayerCharacter Character, PlayerCharacter Target, int Steps, float StepDistance)
        {
            OfferCombatPush(Character, Target, Steps, StepDistance, false, null, DisplacementModes.ForcedPush);
        }

        // A spell or an effect moves the creature in steps of 5 feet along the direction. A player taking the turn chooses how far, up to the steps,
        // when ChooseDistance is set and no other displacement waits for a choice; otherwise the creature moves the whole distance.
        public void ForceCombatantMovement(PlayerCharacter Character, PlayerCharacter Target, Vector3 Direction, int Steps, bool ChooseDistance, CombatPushRule PushRule)
        {
            Direction.Z = 0f;
            if (Steps <= 0 || Direction.LengthSquared() < .001f)
            {
                return;
            }

            Direction.Normalize();
            float StepDistance = PracticeMath.ToUnits(5f);
            if (ChooseDistance && PendingDisplacement == null && Fight.Acting == Character && GetManualUser(Character) != null)
            {
                PendingDisplacement = new DisplacementChoice(Character, Target, Steps * StepDistance, 0f, Direction, StepDistance, PushRule, DisplacementModes.ChosenPush);
                return;
            }

            StartForcedMovement(new ForcedPush(Character, Target, Steps, Direction, PushRule, false));
        }

        public void OfferDirectedCombatPush(PlayerCharacter Character, PlayerCharacter Target, int Steps, float StepDistance, CombatPushRule PushRule)
        {
            OfferCombatPush(Character, Target, Steps, StepDistance, true, PushRule, DisplacementModes.DirectedPush);
        }

        private void OfferCombatPush(PlayerCharacter Character, PlayerCharacter Target, int Steps, float StepDistance, bool ChooseDistance, CombatPushRule PushRule, DisplacementModes Mode)
        {
            Vector3 Direction = CombatFrame.PositionSeenBy(Character, Target) - Character.Position;
            Direction.Z = 0f;
            if (Direction.LengthSquared() < .001f)
            {
                return;
            }

            Direction.Normalize();
            if (ChooseDistance && Fight.Acting == Character && GetManualUser(Character) != null)
            {
                PendingDisplacement = new DisplacementChoice(Character, Target, Steps * StepDistance, 0f, Direction, StepDistance, PushRule, Mode);
                return;
            }

            if (Mode == DisplacementModes.DirectedPush)
            {
                Direction = GetAIPushDirection(Target, Steps, StepDistance, Direction);
            }

            StartForcedMovement(new ForcedPush(Character, Target, Steps, Direction, PushRule, Mode == DisplacementModes.StraightPush));
        }

        // How many steps the AI could push the creature where it would aim it. 0 when it is blocked on every side.
        public int GetAIPushSteps(PlayerCharacter Pusher, PlayerCharacter Target, int Steps, float StepDistance)
        {
            Vector3 Direction = CombatFrame.PositionSeenBy(Pusher, Target) - Pusher.Position;
            Direction.Z = 0f;
            if (Direction.LengthSquared() < .001f)
            {
                return 0;
            }

            Direction.Normalize();
            Vector3 Landing;
            return PlanCombatPush(Target, Steps, StepDistance, GetAIPushDirection(Target, Steps, StepDistance, Direction), out Landing).MovedSteps;
        }

        // Where the AI aims a push it can aim, as a throw: straight away from it, or else the way to one side that takes the creature the farthest.
        private Vector3 GetAIPushDirection(PlayerCharacter Target, int Steps, float StepDistance, Vector3 StraightDirection)
        {
            Vector3 BestDirection = StraightDirection;
            Vector3 Landing;
            int MostSteps = PlanCombatPush(Target, Steps, StepDistance, StraightDirection, out Landing).MovedSteps;
            for (int T = 1; T <= AIPushTurns && MostSteps < Steps; T++)
            {
                for (int S = -1; S <= 1; S += 2)
                {
                    Vector3 TurnedDirection = Vector3.Transform(StraightDirection, Matrix.CreateRotationZ(S * T * MathHelper.PiOver2 / AIPushTurns));
                    int TurnedSteps = PlanCombatPush(Target, Steps, StepDistance, TurnedDirection, out Landing).MovedSteps;
                    if (TurnedSteps > MostSteps)
                    {
                        MostSteps = TurnedSteps;
                        BestDirection = TurnedDirection;
                    }
                }
            }

            return BestDirection;
        }

        private void StartForcedMovement(ForcedMovement Movement)
        {
            Fight.StartSequence(new EncounterForcedMovement(this, Movement), Movement.MovedCreature);
        }

        // The creature moves as far as its reactions to the push let it.
        public void FinishCombatPush(ForcedPush Push)
        {
            PlayerCharacter Character = Push.Mover;
            CombatPushRule PushRule = Push.PushRule;
            float StepDistance = PracticeMath.ToUnits(ForcedPush.StepFeet);
            CombatPushResult Result = ApplyCombatPush(Push.MovedCreature, Push.GetAllowedSteps(), StepDistance, Push.Direction);
            bool CanFollow = Fight.Acting == Character && GetManualUser(Character) != null && !Character.Combat.Prone && !Character.Combat.Immobilized;
            if (Push.CanBeFollowed && Result.MovedSteps > 0 && CanFollow)
            {
                FollowDisplacement = Push.Direction * (StepDistance * Result.MovedSteps);
                FollowTriggersReactions = PushRule == null || PushRule.FollowTriggersReactions;
            }
            if (PushRule != null)
            {
                PushRule.ApplyPushResult(Fight, Result);
            }
        }

        // The creature goes to the place chosen, or toward it as far as its reactions let it.
        public void FinishCombatDisplacement(ForcedDisplacement Displacement)
        {
            PlayerCharacter MovedCreature = Displacement.MovedCreature;
            Vector3 Landing = Displacement.Landing;
            if (Displacement.AllowedFeet < Displacement.DistanceFeet)
            {
                Vector3 Destination = Vector3.Lerp(MovedCreature.Position, Landing, Displacement.AllowedFeet / Displacement.DistanceFeet);
                if (Displacement.AllowedFeet <= 0f || !CanDisplaceCombatant(MovedCreature, Destination, false, out Landing, Displacement.PassThrough))
                {
                    return;
                }
            }

            MoveDisplacedCombatant(MovedCreature, Landing);
            Fight.Report(new CombatLogLine().AddCombatant(Displacement.Mover).AddText(" moves ").AddCombatant(MovedCreature).AddText("."));
        }

        private CombatPushResult ApplyCombatPush(PlayerCharacter Target, int Steps, float StepDistance, Vector3 Direction)
        {
            Vector3 Landing;
            CombatPushResult Result = PlanCombatPush(Target, Steps, StepDistance, Direction, out Landing);
            if (Result.MovedSteps > 0)
            {
                MoveDisplacedCombatant(Target, Landing);
            }

            return Result;
        }

        // How far the creature would go, and what would stop it.
        private CombatPushResult PlanCombatPush(PlayerCharacter Target, int Steps, float StepDistance, Vector3 Direction, out Vector3 Landing)
        {
            Landing = Target.Position;
            PlayerCharacter BlockingCombatant = null;
            bool HitSolid = false;
            int MovedSteps = 0;
            List<BoxVolume> ListSolid = new List<BoxVolume>();
            if (!Target.Movement.PhysicsDriven)
            {
                StructureWorld.SolidsAround(CombatFrame.FrameOf(Target), Steps * StepDistance, ListSolid);
            }

            for (int S = 1; S <= Steps; S++)
            {
                Vector3 Next = Target.Position + Direction * (StepDistance * S);
                Next.Z = TraversalSurfaces.GetHeightAlong(Target, Landing, Next);
                if (Target.Movement.PhysicsDriven)
                {
                    ParkourHit Hit = Target.Movement.Physics.GetGroundTravelHit(Target, Landing, Next, null);
                    Target.Movement.Physics.GetRestingPoint(Target, Next, out Next);
                    BlockingCombatant = GetPushBlockingCombatant(Target, Landing, Next, out float CombatantHit);
                    if (BlockingCombatant != null && (!Hit.Hit || CombatantHit <= Hit.Fraction))
                    {
                        break;
                    }
                    if (Hit.Hit && Hit.Fraction < .999f)
                    {
                        BlockingCombatant = Target.Movement.Physics.GetCollidingCharacter(Hit.Collider);
                        HitSolid = BlockingCombatant == null && (Hit.Overlap || Math.Abs(Hit.Normal.Y) < .6f);
                        break;
                    }
                    BlockingCombatant = null;
                }
                else
                {
                    BlockingCombatant = GetGridPushBlocker(Target, Landing, Next, ListSolid, out HitSolid);
                    if (BlockingCombatant != null || HitSolid || !GetDirectDisplacementLanding(Target, Target.Position, Next, out Next))
                    {
                        break;
                    }
                }

                Landing = Next;
                MovedSteps++;
            }

            return new CombatPushResult(Target, Steps, MovedSteps, BlockingCombatant, HitSolid);
        }

        private PlayerCharacter GetGridPushBlocker(PlayerCharacter Target, Vector3 From, Vector3 To, List<BoxVolume> ListSolid, out bool HitSolid)
        {
            PlayerCharacter BlockingCombatant = GetPushBlockingCombatant(Target, From, To, out float FirstHit);
            HitSolid = false;
            // Only what reaches the part of the body above the height of a step stops it.
            From.Z += PhysicsManager.CharacterStepHeight;
            To.Z += PhysicsManager.CharacterStepHeight;
            float SweptLength = PhysicsManager.CharacterLength - PhysicsManager.CharacterStepHeight;
            foreach (BoxVolume Solid in ListSolid)
            {
                BoxVolume Expanded = Solid;
                Expanded.Width += 2f * PhysicsManager.CharacterRadius;
                Expanded.Length += 2f * PhysicsManager.CharacterRadius;
                Expanded.Position.Z -= SweptLength;
                Expanded.Height += SweptLength;
                if (Expanded.Hits(From, Vector3.Lerp(From, To, FirstHit)))
                {
                    HitSolid = true;
                    return null;
                }
            }
            return BlockingCombatant;
        }

        private PlayerCharacter GetPushBlockingCombatant(PlayerCharacter Target, Vector3 From, Vector3 To, out float FirstHit)
        {
            PlayerCharacter BlockingCombatant = null;
            FirstHit = 1f;
            Vector2 Travel = new Vector2(To.X - From.X, To.Y - From.Y);
            float DistanceSquared = Travel.LengthSquared();
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant == Target)
                {
                    continue;
                }
                // A pushed creature stops at the edge of another creature's space.
                float Clearance = GetAdjacentDistanceUnits(Target, Combatant) - SpaceTolerance;
                Vector3 CombatantPosition = CombatFrame.PositionSeenBy(Target, Combatant);
                Vector2 Offset = new Vector2(CombatantPosition.X - From.X, CombatantPosition.Y - From.Y);
                float Along = Vector2.Dot(Travel, Offset);
                float Separation = Offset.LengthSquared() - Clearance * Clearance;
                float Discriminant = Along * Along - DistanceSquared * Separation;
                if (Along <= 0f || Discriminant <= 0f)
                {
                    continue;
                }
                float Hit = Math.Max(0f, (Along - (float)Math.Sqrt(Discriminant)) / DistanceSquared);
                float Height = MathHelper.Lerp(From.Z, To.Z, Hit);
                if (Hit < FirstHit && Math.Abs(CombatantPosition.Z - Height) < PhysicsManager.CharacterLength)
                {
                    FirstHit = Hit;
                    BlockingCombatant = Combatant;
                }
            }
            return BlockingCombatant;
        }

        public void OfferCombatDisplacement(PlayerCharacter Chooser, PlayerCharacter Target, float Distance, float Reach, bool AllowsThroughChooser = false)
        {
            PendingDisplacement = new DisplacementChoice(Chooser, Target, Distance, Reach, Vector3.Zero, 0f, null, DisplacementModes.WithinReach, AllowsThroughChooser);
            if (GetManualUser(Chooser) == null)
            {
                ChooseCombatDisplacementAI();
                ClearDisplacementChoice();
            }
        }

        private void ChooseCombatDisplacementAI()
        {
            DisplacementChoice Choice = PendingDisplacement;
            Vector3 Offset = Choice.MovedCharacter.Position - CombatFrame.PositionSeenBy(Choice.MovedCharacter, Choice.Chooser);
            Offset.Z = 0f;
            if (Offset.LengthSquared() < .001f)
            {
                return;
            }

            Vector3 Position = Choice.MovedCharacter.Position;
            float Angle = Math.Min(MathHelper.PiOver2, Choice.Distance / Offset.Length());
            Vector3 Left = Vector3.Transform(Offset, Matrix.CreateRotationZ(Angle));
            MapInfo MovedFrame = CombatFrame.FrameOf(Choice.MovedCharacter);
            if (!UseCombatDisplacement(Position + Left - Offset, MovedFrame))
            {
                Vector3 Right = Vector3.Transform(Offset, Matrix.CreateRotationZ(-Angle));
                UseCombatDisplacement(Position + Right - Offset, MovedFrame);
            }
        }

        public PlayerCharacter DisplacementChooser()
        {
            if (PendingDisplacement != null)
            {
                return PendingDisplacement.Chooser;
            }
            return Fight.Acting;
        }

        public bool HasDisplacementChoice()
        {
            return HasPendingDisplacement() || IsFollowingDisplacement();
        }

        /// <summary>True while a player chooses where a creature goes. The Stride after it is another choice, which comes later.</summary>
        public bool HasPendingDisplacement()
        {
            return PendingDisplacement != null;
        }

        // A maneuver made with the last action still lets its user choose where it moves its target, follow it, or take the Stride it won.
        private bool IsOfferedMovement(PlayerCharacter Character)
        {
            return HasDisplacementChoice() || (Character.Combat.GrantedStrideFeet > 0 && !Character.Combat.Immobilized && !Character.Combat.Prone);
        }

        /// <summary>
        /// True while the player given chooses where a maneuver or a spell moves a creature, which the sequence that moves it can wait for, or whether to Stride after it, once
        /// every sequence is over.
        /// </summary>
        public bool IsChoosingDisplacement(PlayerOverseer Player)
        {
            bool CanChoose = HasPendingDisplacement() || (IsFollowingDisplacement() && Fight.PlayedAct.ListActiveSequence.Count == 0);
            return CanChoose && GetManualUser(DisplacementChooser()) == Player;
        }

        internal bool IsFollowingDisplacement()
        {
            return PendingDisplacement == null && FollowDisplacement != Vector3.Zero;
        }

        internal bool IsChoosingPushDistance()
        {
            return PendingDisplacement != null && (PendingDisplacement.Mode == DisplacementModes.StraightPush || PendingDisplacement.Mode == DisplacementModes.ChosenPush);
        }

        internal bool IsChoosingDirectedDisplacement()
        {
            return PendingDisplacement != null && PendingDisplacement.Mode == DisplacementModes.DirectedPush;
        }

        internal void ClearDisplacementChoice()
        {
            PendingDisplacement = null;
            FollowDisplacement = Vector3.Zero;
        }

        // The destination is in the frame of the chunk given, such as the chunk the cursor points in.
        internal bool UseCombatDisplacement(Vector3 ChosenDestination, MapInfo DestinationFrame)
        {
            DisplacementChoice Choice = PendingDisplacement;
            if (Choice == null || Choice.Chooser.CurrentHP <= 0 || Choice.MovedCharacter.CurrentHP <= 0)
            {
                return false;
            }

            Vector3 Destination = CombatFrame.PointForCreature(Choice.MovedCharacter, ChosenDestination, DestinationFrame);
            if (Choice.Mode != DisplacementModes.WithinReach)
            {
                Vector3 Offset = Destination - Choice.MovedCharacter.Position;
                Offset.Z = 0f;
                Vector3 Direction = Choice.PushDirection;
                float Distance = Vector3.Dot(Offset, Direction);
                if (Choice.Mode == DisplacementModes.DirectedPush)
                {
                    if (Distance < -.01f)
                    {
                        return false;
                    }
                    Distance = Offset.Length();
                    if (Distance > 0f)
                    {
                        Direction = Offset / Distance;
                    }
                }
                if (Distance < Choice.PushStep * .5f)
                {
                    return false;
                }
                int Steps = Convert.ToInt32(Math.Floor(Math.Min(Choice.Distance, Distance) / Choice.PushStep + .5f));
                PendingDisplacement = null;
                StartForcedMovement(new ForcedPush(Choice.Chooser, Choice.MovedCharacter, Steps, Direction, Choice.PushRule, Choice.Mode == DisplacementModes.StraightPush));
                return true;
            }
            if (Vector2.DistanceSquared(new Vector2(Choice.MovedCharacter.Position.X, Choice.MovedCharacter.Position.Y), new Vector2(Destination.X, Destination.Y))
                > Choice.Distance * Choice.Distance + .01f)
            {
                return false;
            }
            PlayerCharacter PassThrough = null;
            if (Choice.AllowsThroughChooser || GetDistanceAroundChooser(Choice, Destination) <= Choice.Distance + SpaceTolerance)
            {
                PassThrough = Choice.Chooser;
            }
            if (!CanDisplaceCombatant(Choice.MovedCharacter, Destination, false, out Vector3 Landing, PassThrough))
            {
                return false;
            }
            if (CombatFrame.Distance(Choice.Chooser, Choice.MovedCharacter) > Choice.Reach + .01f
                || Vector3.Distance(CombatFrame.PositionSeenBy(Choice.MovedCharacter, Choice.Chooser), Landing) > Choice.Reach + .01f)
            {
                return false;
            }

            ClearDisplacementChoice();
            float DistanceFeet = Vector3.Distance(Choice.MovedCharacter.Position, Landing) / PracticeMath.ToUnits(1f);
            StartForcedMovement(new ForcedDisplacement(Choice.Chooser, Choice.MovedCharacter, DistanceFeet, Landing, PassThrough));
            return true;
        }

        // How far the creature goes when it is led around its chooser. A straight line between two places beside the chooser always cuts through the chooser's space.
        private static float GetDistanceAroundChooser(DisplacementChoice Choice, Vector3 Destination)
        {
            Vector3 ChooserPosition = CombatFrame.PositionSeenBy(Choice.MovedCharacter, Choice.Chooser);
            Vector2 From = new Vector2(Choice.MovedCharacter.Position.X - ChooserPosition.X, Choice.MovedCharacter.Position.Y - ChooserPosition.Y);
            Vector2 To = new Vector2(Destination.X - ChooserPosition.X, Destination.Y - ChooserPosition.Y);
            float Turn = MathF.Abs(MathF.Atan2(From.X * To.Y - From.Y * To.X, Vector2.Dot(From, To)));

            return Turn * Math.Max(From.Length(), To.Length());
        }

        internal bool FollowCombatDisplacement(PlayerCharacter Character)
        {
            if (!CanAct(Character) || !IsFollowingDisplacement() || Character.Combat.Prone || Character.Combat.Immobilized)
            {
                return false;
            }

            Vector3 Destination = Character.Position + FollowDisplacement;
            MapInfo Here = CombatFrame.FrameOf(Character);
            CreatureAction StrideAction = CreatureAction.CreateMove(Character, "Stride", CreatureAction.Scopes.Part);
            StrideBudget FollowBudget = new StrideBudget(Character, Here, Fight.GetSpellZones());
            if (BeginSurfaceStride(Character, Destination, 0, PracticeMath.StrideUnits(Character), FollowBudget, false, StrideAction, FollowTriggersReactions))
            {
                ClearDisplacementChoice();
                return true;
            }
            if (!CanDisplaceCombatant(Character, Destination, false, out Vector3 Landing))
            {
                return false;
            }
            FollowPath Path = Character.Navigation.PlanPath(Here, Landing, false);
            List<PathSegment> ListSegment = GetStepPath(Path, Landing, new StrideBudget(Character, Here, PracticeMath.StrideUnits(Character), false, Character.Position, Fight.GetSpellZones()));
            if (ListSegment.Count == 0)
            {
                return false;
            }

            ClearDisplacementChoice();
            Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" used ").AddAction("Stride").AddText("."));
            BeginGroundMovement(Character, new EncounterGroundMovement(Fight, Character, ListSegment, Here, PracticeMath.StrideUnits(Character)), 0, FollowTriggersReactions, true, false, StrideAction);
            return true;
        }

        private bool CanDisplaceCombatant(PlayerCharacter Character, Vector3 Destination, bool CanFall, out Vector3 Landing, PlayerCharacter PassThrough = null)
        {
            Vector3 Start = Character.Position;
            Landing = Destination;
            Landing.Z = TraversalSurfaces.GetHeightAlong(Character, Start, Destination);
            if (Character.Movement.PhysicsDriven)
            {
                ParkourHit Hit = Character.Movement.Physics.GetGroundTravelHit(Character, Start, Landing, PassThrough);
                bool HasGround = Character.Movement.Physics.GetRestingPoint(Character, Landing, out Landing);
                if ((!HasGround && !CanFall) || (Hit.Hit && Hit.Fraction < .999f))
                {
                    return false;
                }
            }
            else if (!GetDirectDisplacementLanding(Character, Start, Landing, out Landing))
            {
                return false;
            }

            Vector2 Segment = new Vector2(Landing.X - Start.X, Landing.Y - Start.Y);
            float LengthSquared = Segment.LengthSquared();
            if (LengthSquared < 1f)
            {
                return false;
            }

            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant == Character)
                {
                    continue;
                }
                Vector3 CombatantPosition = CombatFrame.PositionSeenBy(Character, Combatant);
                Vector2 Offset = new Vector2(CombatantPosition.X - Start.X, CombatantPosition.Y - Start.Y);
                float Fraction = 1f;
                if (Combatant != PassThrough)
                {
                    Fraction = MathHelper.Clamp(Vector2.Dot(Offset, Segment) / LengthSquared, 0f, 1f);
                }
                float Height = MathHelper.Lerp(Start.Z, Landing.Z, Fraction);
                float Clearance = GetAdjacentDistanceUnits(Character, Combatant) - SpaceTolerance;
                if (Math.Abs(CombatantPosition.Z - Height) < PhysicsManager.CharacterLength
                    && (Offset - Segment * Fraction).LengthSquared() < Clearance * Clearance
                    && (Fraction > 0f || (Offset - Segment).LengthSquared() < Clearance * Clearance))
                {
                    return false;
                }
            }
            return true;
        }

        // Where a creature without a physics body ends when it is moved straight to the destination, which is at the height of the ground there. False when it couldn't
        // walk there in a straight line. The navigation mesh is made of cells, so its path may be off by the size of one.
        private bool GetDirectDisplacementLanding(PlayerCharacter Character, Vector3 Start, Vector3 Destination, out Vector3 Landing)
        {
            float ToleranceSquared = NavMeshLimits.CellSize * NavMeshLimits.CellSize;
            Landing = Start;
            Vector2 Displacement = new Vector2(Destination.X - Start.X, Destination.Y - Start.Y);
            if (Displacement.LengthSquared() < 1f)
            {
                return false;
            }
            Vector2 Direction = Vector2.Normalize(Displacement);
            float Distance = 0f;
            FollowPath Path = Character.Navigation.PlanPath(CombatFrame.FrameOf(Character), Destination, false);
            foreach (PathSegment ActiveSegment in Path.Segments)
            {
                if (ActiveSegment.Kind != Traversal.Walk && ActiveSegment.Kind != Traversal.Run)
                {
                    return false;
                }
                foreach (Vector3 PathPoint in ActiveSegment.Polyline)
                {
                    Vector2 Offset = new Vector2(PathPoint.X - Start.X, PathPoint.Y - Start.Y);
                    float Projection = Vector2.Dot(Offset, Direction);
                    if (Projection < Distance - 1f || (Offset - Direction * Projection).LengthSquared() > ToleranceSquared)
                    {
                        return false;
                    }
                    Distance = Projection;
                    Landing = PathPoint;
                }
            }
            Vector2 MissedDistance = new Vector2(Destination.X - Landing.X, Destination.Y - Landing.Y);
            return MissedDistance.LengthSquared() <= ToleranceSquared && Math.Abs(Destination.Z - Landing.Z) <= PhysicsManager.CharacterStepHeight;
        }

        private void MoveDisplacedCombatant(PlayerCharacter Character, Vector3 Landing)
        {
            Vector3 PreviousPlace = Character.Animation.GetWorldPlace();
            ReleaseGrapplesFrom(Character);
            FinishAirEndpoint(Character, true);
            if (Character.Combat.Flight != null)
            {
                Character.Combat.Flight.Release(Character);
            }
            if (Character.Movement.PhysicsDriven && Landing.Z < Character.Position.Z)
            {
                // The landing is as high as the last ground on the way: what it went down along a slope isn't a fall.
                Character.Combat.Fall.BeginDrop(Character, Landing.Z);
            }
            Character.Movement.PlaceAt(Landing);
            Character.Animation.SlideFrom(PreviousPlace);
        }

        // The creature falls from the place in the air, as one that drops onto a foe on purpose. Its landing follows the rules of any fall.
        public void DropCombatant(PlayerCharacter Character, Vector3 Place)
        {
            MoveDisplacedCombatant(Character, Place);
            Character.Combat.Fall.BeginDrop(Character, Place.Z);
        }

        // A hostile target is one the character may act against, unlike the source of a charm; a creature that isn't hostile needs a maneuver that can target it.
        public bool IsManeuverTarget(PlayerCharacter Character, PlayerCharacter Target, EncounterManeuver Maneuver)
        {
            if (Target == null || (!Maneuver.CanTargetSelf && Target == Character) || !Fight.Bodies.Contains(Target) || !EncounterAwareness.CanTarget(Fight, Character, Target))
            {
                return false;
            }

            // A maneuver at a corpse only asks for a dead creature, whoever it fought for.
            if (Maneuver.TargetsCorpse)
            {
                return Target.Combat.Dead && Maneuver.CanTarget(Fight, Character, Target);
            }

            bool IsHostileTarget = Fight.Relations.IsHostile(Character, Target);
            if (Target.CurrentHP <= 0 && (Target.Combat.Dead || IsHostileTarget || !Maneuver.HelpsFallen))
            {
                return false;
            }

            if ((IsHostileTarget && ConditionRules.ForbidsHostileActionAgainst(Character, Target)) || (!IsHostileTarget && !Maneuver.CanTargetNonHostile))
            {
                return false;
            }

            return Maneuver.CanTarget(Fight, Character, Target);
        }

        public bool UseStep(PlayerCharacter Character, CharacterCapability Capability, EncounterStep Step, Vector3 Destination, int Cost)
        {
            // A Step uses the extra action of a quickened condition that allows Steps first.
            bool UsesQuickenedAction = Cost == 1 && Character.Combat.CanSpendQuickenedCapability(Capability);
            if (!CanAct(Character) || !HasEncounterCapability(Character, Capability) || Character.Combat.ActionsLeft + Convert.ToInt32(UsesQuickenedAction) < Cost)
            {
                Fight.LastResult = "Cannot Step now.";
                return false;
            }
            if (!CanStepHere(Character, Step))
            {
                Fight.LastResult = "Choose a Step on solid ground.";
                return false;
            }

            int Feet = Step.GetDistance(Character);
            if (Feet <= 0)
            {
                Fight.LastResult = "Your current land Speed is too low to Step.";
                return false;
            }

            List<PathSegment> ListStep = PlanStep(Character, Step, Destination, Feet);
            if (ListStep.Count == 0)
            {
                return false;
            }

            Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" used ").AddAction("Step").AddText("."));
            EncounterGroundMovement StepMovement = new EncounterGroundMovement(Fight, Character, ListStep, CombatFrame.FrameOf(Character), 0f);
            CreatureAction StepAction = new CreatureAction(Fight, Character, CreatureAction.Kinds.Other, GetActionScope(Character), Capability, null);
            BeginGroundMovement(Character, StepMovement, Cost, false, false, UsesQuickenedAction, StepAction);
            CountActivityAction(Character);
            return true;
        }

        public bool CanStepHere(PlayerCharacter Character, EncounterStep Step)
        {
            return Step != null && !Character.Combat.Prone && !Character.Combat.Immobilized && Character.Movement.IsGroundedForCombat();
        }

        // The path of a Step to the destination. Empty, with the reason in the fight's last result, when the Step doesn't reach it.
        public List<PathSegment> PlanStep(PlayerCharacter Character, EncounterStep Step, Vector3 Destination, int Feet)
        {
            if (GroundController.IsAtGroundDestination(Character.Position, Destination, 1f))
            {
                Fight.ShowPrompt("Choose a different destination.");
                return new List<PathSegment>();
            }
            MapInfo Here = CombatFrame.FrameOf(Character);
            FollowPath Path = Character.Navigation.PlanPath(Here, Destination, false);
            StrideBudget Budget = new StrideBudget(Character, Here, PracticeMath.ToUnits(Feet), Step.RequiresClearTerrain, Character.Position, Fight.GetSpellZones());
            List<PathSegment> ListStep = GetStepPath(Path, Destination, Budget);
            if (ListStep.Count == 0)
            {
                Fight.ShowPrompt("Choose a clear destination within " + Feet + " feet.");
            }
            return ListStep;
        }

        internal bool OfferDefensiveRoll(DefensiveRollChoice Choice)
        {
            if (Ended || GetManualUser(Choice.Defender) == null)
            {
                return false;
            }
            PendingDefensiveRoll.Enqueue(Choice);
            return true;
        }

        internal DefensiveRollChoice GetDefensiveRollChoice()
        {
            if (!Ended && PendingDefensiveRoll.Count > 0)
            {
                return PendingDefensiveRoll.Peek();
            }
            return null;
        }

        internal void ChooseDefensiveRoll(DefensiveRollChoice Choice, bool UseReaction)
        {
            if (GetDefensiveRollChoice() == Choice)
            {
                PendingDefensiveRoll.Dequeue();
                Fight.CompleteDefensiveRoll(Choice, UseReaction);
            }
        }

        /// <summary>Keeps a sequence that has to wait. The encounter plays its stages again every frame until it is complete.</summary>
        public void AddActiveSequence(EncounterSequence WaitingSequence)
        {
            Fight.PlayedAct.ListActiveSequence.Add(WaitingSequence);
        }

        /// <summary>True while a Strike, a maneuver, a spell or another sequence of the rules still plays or waits for an answer, for any combatant.</summary>
        public bool HasActiveSequence()
        {
            foreach (EncounterAct CombatantAct in Fight.ListAct)
            {
                if (CombatantAct.ListActiveSequence.Count > 0)
                {
                    return true;
                }
            }

            return false;
        }

        // True while a blow, a move or a sequence of any combatant is under way.
        private bool HasActiveAct()
        {
            foreach (EncounterAct CombatantAct in Fight.ListAct)
            {
                if (CombatantAct.IsResolving())
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>True while a sequence other than this one still plays or waits for an answer, in what is under way for the same creature.</summary>
        public bool HasOtherActiveSequence(EncounterSequence PlayedSequence)
        {
            foreach (EncounterSequence ActiveSequence in Fight.PlayedAct.ListActiveSequence)
            {
                if (ActiveSequence != PlayedSequence)
                {
                    return true;
                }
            }

            return false;
        }

        // The swings go on; a swing that reached its target lets its Strike deal its damage.
        private void AdvanceStrikeContacts(double Seconds)
        {
            for (int C = ListStrikeContact.Count - 1; C >= 0; C--)
            {
                ListStrikeContact[C].SecondsLeft -= Seconds;
                if (ListStrikeContact[C].IsReached())
                {
                    ListStrikeContact.RemoveAt(C);
                }
            }
        }

        private void ContinueActiveSequences()
        {
            // Played again while a pass completes something: a sequence that waits for another one goes on in the same frame, whatever their order.
            bool CompletedSequence = true;
            while (CompletedSequence)
            {
                CompletedSequence = false;
                int S = 0;
                while (S < Fight.PlayedAct.ListActiveSequence.Count)
                {
                    EncounterSequence WaitingSequence = Fight.PlayedAct.ListActiveSequence[S];
                    WaitingSequence.PlayStages();
                    if (WaitingSequence.IsComplete)
                    {
                        Fight.PlayedAct.ListActiveSequence.RemoveAt(S);
                        CompletedSequence = true;
                    }
                    else
                    {
                        S++;
                    }
                }
            }
        }

        public bool CanBeginPairedMovement(PlayerCharacter Mover, PlayerCharacter Partner, Vector3 Offset)
        {
            return !Ended && !IsMovingAsPair(Mover) && !IsMovingAsPair(Partner) && Mover.Combat.CombatEncounter == this && Partner.Combat.CombatEncounter == this
                && EncounterPairedMovement.HasClearPath(Mover, Partner, Offset);
        }

        private bool IsMovingAsPair(PlayerCharacter Character)
        {
            foreach (EncounterAct CombatantAct in Fight.ListAct)
            {
                if (CombatantAct.PairedMovement != null && !CombatantAct.PairedMovement.IsComplete && CombatantAct.PairedMovement.IsMoving(Character))
                {
                    return true;
                }
            }

            return false;
        }

        public EncounterPairedMovement BeginPairedMovement(PlayerCharacter Mover, PlayerCharacter Partner, Vector3 Offset)
        {
            if (!CanBeginPairedMovement(Mover, Partner, Offset))
            {
                return null;
            }
            ReleasePairedMovementSupport(Mover);
            ReleasePairedMovementSupport(Partner);
            Fight.PlayedAct.PairedMovement = new EncounterPairedMovement(Mover, Partner);
            return Fight.PlayedAct.PairedMovement;
        }

        private void ReleasePairedMovementSupport(PlayerCharacter Character)
        {
            if (IsHoldingAirEndpoint(Character))
            {
                Fight.GetAct(Character).HeldAirEndpoint = null;
                Character.Movement.WallRun.Reset();
            }
            if (Character.Combat.Flight != null)
            {
                Character.Combat.Flight.Release(Character);
            }
        }

        internal bool HoldPairedMovementForPhysics(PlayerCharacter Character, PhysicsManager Physics)
        {
            foreach (EncounterAct CombatantAct in Fight.ListAct)
            {
                if (CombatantAct.PairedMovement != null && CombatantAct.PairedMovement.HoldForPhysics(Character, Physics))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Puts a yes or no question to the character. The question comes back answered when nobody has to choose: a character without a player accepts.
        /// </summary>
        public EncounterDecision AskEncounterDecision(PlayerCharacter Character, string Prompt, string AcceptLabel, string DeclineLabel)
        {
            List<string> ListAcceptLabel = new List<string>();
            ListAcceptLabel.Add(AcceptLabel);
            return AskEncounterDecision(Character, Prompt, ListAcceptLabel, DeclineLabel);
        }

        // The same with several ways to accept, of which a character without a player takes the first.
        public EncounterDecision AskEncounterDecision(PlayerCharacter Character, string Prompt, List<string> ListAcceptLabel, string DeclineLabel)
        {
            EncounterDecision Decision = new EncounterDecision(Character, Prompt, ListAcceptLabel, DeclineLabel);
            if (Ended || Character.CurrentHP <= 0)
            {
                Decision.Answer(false);
            }
            else if (GetManualUser(Character) == null)
            {
                Decision.Answer(true);
            }
            else
            {
                PendingEncounterDecision = Decision;
            }

            return Decision;
        }

        internal EncounterDecision GetEncounterDecision()
        {
            return PendingEncounterDecision;
        }

        /// <summary>
        /// Asks the chooser which creature its spell or its Strike acts on now, as the one it casts its reaction spell at. The choice comes back answered when nobody has
        /// to choose: the AI chooses at once.
        /// </summary>
        public SpellTargetChoice AskTarget(SpellTargetChoice Choice)
        {
            PlayerCharacter Character = Choice.Chooser;
            if (Ended || Character.CurrentHP <= 0)
            {
                Choice.Answer(null);
            }
            else if (GetManualUser(Character) == null)
            {
                Choice.Answer(Choice.ChooseAITarget(Fight));
            }
            else
            {
                PendingSpellTargetChoice = Choice;
            }

            return Choice;
        }

        public SpellTargetChoice GetSpellTargetChoice()
        {
            return PendingSpellTargetChoice;
        }

        public void CompleteSpellTargetChoice(SpellTargetChoice Choice, PlayerCharacter ChosenTarget)
        {
            if (Choice != null && PendingSpellTargetChoice == Choice)
            {
                PendingSpellTargetChoice = null;
                if (Ended || Choice.Chooser.CurrentHP <= 0)
                {
                    ChosenTarget = null;
                }

                Choice.Answer(ChosenTarget);
            }
        }

        public void AcceptEncounterDecision(EncounterDecision Decision, int AcceptedIndex)
        {
            Decision.AcceptedIndex = AcceptedIndex;
            CompleteEncounterDecision(Decision, true);
        }

        internal void CompleteEncounterDecision(EncounterDecision Decision, bool Accept)
        {
            if (Decision != null && PendingEncounterDecision == Decision)
            {
                PendingEncounterDecision = null;
                Decision.Answer(Accept && !Ended && Decision.Character.CurrentHP > 0);
            }
        }

        internal bool OfferAreaDamageStep(AreaSaveImpact Impact, SpellDamageArea DamageArea)
        {
            PlayerCharacter Target = Impact.Target;
            LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
            foreach (BaseAutomaticSkill TraitSkill in Target.GetTraitSkills())
            {
                AreaDamageStepChoice Choice = new AreaDamageStepChoice(TraitSkill, Impact, DamageArea);
                Params.BattleContext.Self = Target;
                Params.BattleContext.Opponent = Impact.SpellUser;
                Params.BattleContext.Roll = Impact.Roll;
                Params.BattleContext.Fight = Fight;
                Params.AreaDamageContext.OfferedStep = Choice;
                if (!TraitSkill.CanAddSkillEffectsToTarget(LifeSimRequirement.BeforeAreaDamageRequirementName))
                {
                    continue;
                }

                TraitSkill.AddSkillEffectsToTarget(LifeSimRequirement.BeforeAreaDamageRequirementName);
                if (Choice.Step != null && CanTakeAreaDamageStep(Choice))
                {
                    Fight.PlayedAct.PendingAreaDamage.Enqueue(Choice);
                    return true;
                }
            }

            return false;
        }

        internal AreaDamageStepChoice GetAreaDamageStep()
        {
            if (!Ended && Fight.PlayedAct.PendingAreaDamage.Count > 0)
            {
                return Fight.PlayedAct.PendingAreaDamage.Peek();
            }
            return null;
        }

        private bool CanTakeAreaDamageStep(AreaDamageStepChoice Choice)
        {
            PlayerCharacter Target = Choice.Impact.Target;
            return !Ended && Target.Combat.CombatEncounter == this && Target.GetTraitSkills().Contains(Choice.ReactionSkill)
                && Fight.HasReaction(Target, Choice.ReactionName) && !IsMoving(Target) && CanStepHere(Target, Choice.Step) && Choice.Step.GetDistance(Target) > 0;
        }

        internal bool ChooseAreaDamageStep(PlayerCharacter Character, Vector3 Destination)
        {
            AreaDamageStepChoice Choice = GetAreaDamageStep();
            if (Choice == null || Choice.Impact.Target != Character || Choice.Stepping || !CanTakeAreaDamageStep(Choice))
            {
                return false;
            }
            List<PathSegment> ListStep = PlanStep(Character, Choice.Step, Destination, Choice.Step.GetDistance(Character));
            if (ListStep.Count == 0 || !Fight.SpendReaction(Character, Choice.ReactionName))
            {
                return false;
            }
            Choice.Stepping = true;
            EncounterGroundMovement StepMovement = new EncounterGroundMovement(Fight, Character, ListStep, CombatFrame.FrameOf(Character), 0f);
            BeginGroundMovement(Character, StepMovement, 0, false, false, false, CreatureAction.CreateMove(Character, "Step", CreatureAction.Scopes.Reaction));
            return true;
        }

        internal void DeclineAreaDamageStep(PlayerCharacter Character)
        {
            AreaDamageStepChoice Choice = GetAreaDamageStep();
            if (Choice != null && Choice.Impact.Target == Character && !Choice.Stepping)
            {
                CompleteAreaDamageStep();
            }
        }

        private void UpdateAreaDamageStep(GameTime Time)
        {
            AreaDamageStepChoice Choice = Fight.PlayedAct.PendingAreaDamage.Peek();
            PlayerCharacter Target = Choice.Impact.Target;
            if (Choice.Stepping)
            {
                if (AdvanceMovement(Target, Time))
                {
                    CompleteAreaDamageStep();
                }
                return;
            }
            if (CanTakeAreaDamageStep(Choice))
            {
                if (GetManualUser(Target) != null || ChooseAIAreaDamageStep(Choice))
                {
                    return;
                }
            }
            CompleteAreaDamageStep();
        }

        private bool ChooseAIAreaDamageStep(AreaDamageStepChoice Choice)
        {
            PlayerCharacter Target = Choice.Impact.Target;
            if (GetManualUser(Target) != null)
            {
                return false;
            }
            Vector3 Destination = Target.Position + Choice.DamageArea.GetExitDirection(Target) * PracticeMath.ToUnits(Choice.Step.GetDistance(Target));
            return ChooseAreaDamageStep(Target, Destination);
        }

        // Moves a creature whose move the turn doesn't play, as a Step outside its turn or a Stride that is part of a spell. True once the move is over and no contest or
        // reaction it provoked holds it.
        public bool AdvanceMovement(PlayerCharacter Mover, GameTime Time)
        {
            AIObjective Objective = ObjectiveFor(Mover);
            if (IsMoving(Mover) && Mover.Orders.TopObjective() == Objective)
            {
                if (MovementWasInterrupted(Mover))
                {
                    return false;
                }
                Mover.Orders.AdvanceObjectiveSteps(Objective, Time);
                if (MovementWasInterrupted(Mover) || IsMoving(Mover))
                {
                    return false;
                }
            }
            else if (IsMoving(Mover))
            {
                CancelPlan(Mover);
            }

            if (Fight.PlayedAct.PendingMovementContest == null && !MovementWasInterrupted(Mover))
            {
                EndMovementWatch(Mover);
                return true;
            }

            return false;
        }

        private void CompleteAreaDamageStep()
        {
            AreaDamageStepChoice Choice = Fight.PlayedAct.PendingAreaDamage.Dequeue();
            int Resistance = 0;
            if (Choice.Stepping)
            {
                PlayerCharacter Target = Choice.Impact.Target;
                bool LeftArea = !Choice.DamageArea.Contains(Target);
                Resistance = Choice.GetResistance(LeftArea);
            }
            Fight.Spells.CompleteAreaSave(Choice.Impact, Resistance);
            if (Choice.Stepping)
            {
                Fight.ReportOutcome(new CombatLogLine().AddAction(Choice.ReactionName).AddText(" grants resistance ").AddNumber(Resistance).AddText("."));
            }
        }

        // Returns the start of the movement, which waits for the reactions to it.
        // A Step doesn't give its user away.
        // IsStride: the movement is a Stride, whose path a spell cast as it starts can change.
        // MoveAction: the action the character takes to move so. Null for a movement that isn't one, as the travel a spell gives.
        public EncounterSequence BeginGroundMovement(PlayerCharacter Character, EncounterGroundMovement Movement, int Cost, bool ProvokesMovementReactions, bool IsStride,
            bool UsesQuickenedAction, CreatureAction MoveAction)
        {
            if (ProvokesMovementReactions || IsStride)
            {
                Character.Combat.SpendEncounterActions(Cost, UsesQuickenedAction);
            }
            else
            {
                Character.Combat.SpendStealthyEncounterActions(Cost, UsesQuickenedAction);
            }

            EncounterMovementStepStart Start;
            if (IsStride)
            {
                Start = new EncounterMovementStepStart(this, Character, Movement, ProvokesMovementReactions);
            }
            else
            {
                Start = new EncounterMovementStepStart(this, Character, Movement, ProvokesMovementReactions, false);
            }

            return StartMove(Character, Start, MoveAction);
        }

        // Starts a movement, through the start of its action when it is one. Returns what waits for the reactions to it.
        private EncounterSequence StartMove(PlayerCharacter Character, EncounterSequence MovementStart, CreatureAction MoveAction)
        {
            if (MoveAction != null)
            {
                return Fight.StartAction(MoveAction, MovementStart);
            }

            Fight.StartSequence(MovementStart, Character);
            return MovementStart;
        }

        /// <summary>Makes the movement the character's current step and starts it.</summary>
        public void StartMovementStep(PlayerCharacter Character, AutomatedAction Movement)
        {
            List<AutomatedAction> ListMovementStep = new List<AutomatedAction>();
            ListMovementStep.Add(Movement);
            StartMovementSteps(Character, ListMovementStep);
        }

        /// <summary>Makes the steps of a move action the character's current steps and starts the first, such as a Sneak's movement and the check that ends it.</summary>
        public void StartMovementSteps(PlayerCharacter Character, List<AutomatedAction> ListMovementStep)
        {
            AIObjective Objective = DicCombatObjectiveByCharacter[Character];
            Objective.ListRemainingStep = ListMovementStep;
            Character.Orders.ListCurrentAIObjectiveStep = Objective.ListRemainingStep;
            ReleaseGrapplesFrom(Character);
            ListMovementStep[0].OnStarted();
        }

        // The movement under way goes on along another way, as toward a foe that moved. What watches the mover goes on watching.
        public void RedirectMovement(PlayerCharacter Mover, EncounterGroundMovement NewWay)
        {
            AIObjective Objective = DicCombatObjectiveByCharacter[Mover];
            Objective.ListRemainingStep[0].OnCancel();
            Objective.ListRemainingStep[0] = NewWay;
            NewWay.OnStarted();
        }

        // StrideAction: null for a real-time walk, which isn't an action.
        private bool BeginSurfaceStride(PlayerCharacter Character, Vector3 Destination, int Cost, float Distance, StrideBudget Budget, bool UsesQuickenedAction, CreatureAction StrideAction)
        {
            return BeginSurfaceStride(Character, Destination, Cost, Distance, Budget, UsesQuickenedAction, StrideAction, true);
        }

        private bool BeginSurfaceStride(PlayerCharacter Character, Vector3 Destination, int Cost, float Distance, StrideBudget Budget, bool UsesQuickenedAction, CreatureAction StrideAction,
            bool TriggersReactions)
        {
            bool CrossesWater = Character.Combat.TemporaryStrideSupport || Character.Combat.StridesOverWater();
            if (!CrossesWater || !Character.Movement.PhysicsDriven || !Character.Movement.IsGroundedForCombat())
            {
                return false;
            }
            EncounterSurfaceStride Step = EncounterSurfaceStride.GetRoute(Character, CombatFrame.FrameOf(Character), Destination, Distance, Budget);
            if (Step == null)
            {
                return false;
            }
            Character.Combat.SpendEncounterActions(Cost, UsesQuickenedAction);
            Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" used ").AddAction("Stride").AddText("."));
            // Set before the reactions to the move: it only counts once the stride is the character's current step.
            Fight.GetAct(Character).ActiveSurfaceStride = Step;
            StartMove(Character, new EncounterMovementStepStart(this, Character, Step, TriggersReactions, true), StrideAction);
            return true;
        }

        internal bool HoldSurfaceStrideForPhysics(PlayerCharacter Character, PhysicsManager Physics)
        {
            return IsSurfaceStriding(Character) && Fight.GetAct(Character).ActiveSurfaceStride.HoldForPhysics(Physics);
        }

        internal bool IsSurfaceStriding(PlayerCharacter Character)
        {
            EncounterSurfaceStride SurfaceStride = Fight.GetAct(Character).ActiveSurfaceStride;
            return SurfaceStride != null && DicCombatObjectiveByCharacter.TryGetValue(Character, out AIObjective Objective)
                && Objective.ListRemainingStep.Count > 0 && Objective.ListRemainingStep[0] == SurfaceStride;
        }

        public bool CanSustainSpell(PlayerCharacter Character, ActiveSpell SustainedSpell)
        {
            return CanAct(Character) && (Character.Combat.ActionsLeft > 0 || Character.Combat.FreeSustainsLeft > 0) && SustainedSpell.CanSustain();
        }

        public bool CanDismissSpell(PlayerCharacter Character, ActiveSpell DismissedSpell)
        {
            return CanAct(Character) && Character.Combat.ActionsLeft > 0 && DismissedSpell.CanBeDismissed;
        }

        // Spends an action to Dismiss one of the spells the character cast: it ends for every creature it affects.
        public void DismissSpell(PlayerCharacter Character, ActiveSpell DismissedSpell)
        {
            if (!CanDismissSpell(Character, DismissedSpell))
            {
                return;
            }

            Character.Combat.SpendEncounterActions(1);
            Fight.StartAction(CreatureAction.CreateConcentration(Character, "Dismiss"), new EncounterSpellDismissal(Fight, DismissedSpell));
        }

        // The bestiary creature appears in a free space beside the spell user within the range, as its minion on its side, and uses its 2 actions at once.
        // It joins the encounter without a place in the initiative order, as a minion acts on its master's turns.
        public void SummonCreature(PlayerCharacter SpellUser, BestiaryEntry Creature, ActiveSpell SummoningSpell, int RangeFeet)
        {
            BringCreature(SpellUser, Creature, SummoningSpell, RangeFeet, false);
        }

        // The likeness of a creature, which only stands there.
        public void SummonDecoy(PlayerCharacter SpellUser, BestiaryEntry Likeness, ActiveSpell SummoningSpell, int RangeFeet)
        {
            BringCreature(SpellUser, Likeness, SummoningSpell, RangeFeet, true);
        }

        private void BringCreature(PlayerCharacter SpellUser, BestiaryEntry Creature, ActiveSpell SummoningSpell, int RangeFeet, bool IsDecoy)
        {
            Vector3 SummonPosition;
            if (!Fight.Spells.GetSummonPosition(SpellUser, RangeFeet, out SummonPosition))
            {
                Fight.ReportOutcome(new CombatLogLine().AddText("There is no free space for ").AddAction(Creature.Name).AddText("."));
                return;
            }

            // The space was found in the frame of the spell user's chunk.
            NavMapGameManager Manager = SpellUser.SharedMapContex.RootMapContainer;
            MapInfo SpellUserFrame = CombatFrame.FrameOf(SpellUser);
            PlayerCharacter Summoned = new PlayerCharacter(Creature, Manager.Content, Manager, SpellUserFrame);
            SpellUserFrame.Adopt(Summoned);
            Summoned.Movement.PlaceAt(SummonPosition);
            Summoned.Movement.Body.CanJump = true;
            Summoned.Movement.Body.CanWallRun = true;
            Summoned.AI.SeedBelief();
            Summoned.Init();
            Summoned.Combat.IsDecoy = IsDecoy;
            Summoned.ActiveSpells.SummoningSpell = SummoningSpell;
            SummoningSpell.ListSummoned.Add(Summoned);
            Fight.Spells.SummonCreature(SpellUser, Summoned, Summoned.Position);
            AddToFight(Summoned);
            if (Fight.CanCommandMinion(Summoned))
            {
                Fight.CommandMinion(Summoned, 2);
            }
        }

        // The minion that just arrived beside its master fights with it.
        private void AddToFight(PlayerCharacter Summoned)
        {
            if (!Summoned.AI.HasAnyBehavior())
            {
                Summoned.AI.InitAI();
            }

            AIObjective Objective = new AIObjective { GoalName = "Fight", IsFight = true, HasFixedPlan = true };
            Summoned.Combat.CombatEncounter = this;
            Summoned.Combat.ActionHistory.StartFight();
            Summoned.Combat.Fall.Reset(Summoned, Summoned.Position.Z);
            Summoned.Animation.PrepareCombatClips();
            Summoned.Combat.UpdateOwnFlight();
            Summoned.AI.TurnBased = true;
            Summoned.Orders.PushShortTerm(Objective);
            DicCombatObjectiveByCharacter.Add(Summoned, Objective);
        }

        // The companion of the character can take the hand now (Skirmish.CanShareActions), while the character is not in the middle of an action.
        public bool CanShareActions(PlayerCharacter Master, int AddedActions)
        {
            return CanAct(Master) && !IsInActivity(Master) && Fight.CanShareActions(Master, AddedActions);
        }

        public bool ShareActions(PlayerCharacter Master, CharacterCapability Command, int AddedActions)
        {
            if (!CanShareActions(Master, AddedActions))
            {
                Fight.LastResult = "No companion can act with " + Master.Name + " now.";
                return false;
            }

            PlayerCharacter Companion = Fight.GetLifeSharer(Master);
            Fight.Report(new CombatLogLine().AddCombatant(Master).AddText(" used ").AddAction(Command.Name).AddText(" with ").AddCombatant(Companion).AddText("."));
            Fight.StartSequence(new EncounterSharedActions(Fight, Companion, AddedActions), Master);
            return true;
        }

        // True when the character can call its companion of the class now, or send it away.
        public bool CanCallCompanion(PlayerCharacter Master, CharacterCapability Call, string CompanionClassPath)
        {
            return CanAct(Master) && !IsInActivity(Master) && Master.Companions.GetCompanionOfClass(CompanionClassPath) != null
                && Master.Combat.ActionsLeft >= Master.Combat.GetDiscountedActionCost(Call) && !Master.Combat.HasAbilityCooldown(CharacterCompanion.CallCooldownKey)
                && (!Master.BattleForm.HasForm() || Fight.GetLifeSharer(Master) != null);
        }

        // The character pays for the call, then its companion appears beside it, or goes away when it was there (EncounterCompanionCall).
        public bool CallCompanion(PlayerCharacter Master, CharacterCapability Call, string CompanionClassPath, int ArrivalActions, string ArrivalActionPath)
        {
            if (!CanCallCompanion(Master, Call, CompanionClassPath))
            {
                Fight.LastResult = "No companion to call now.";
                return false;
            }

            Master.Combat.SpendEncounterActions(Master.Combat.GetDiscountedActionCost(Call));
            Fight.Report(new CombatLogLine().AddCombatant(Master).AddText(" used ").AddAction(Call.Name).AddText("."));
            Fight.StartAction(new CreatureAction(Fight, Master, CreatureAction.Kinds.Other, CreatureAction.Scopes.Whole, Call, null),
                new EncounterCompanionCall(this, Master.Companions.GetCompanionOfClass(CompanionClassPath), ArrivalActions, ArrivalActionPath));
            return true;
        }

        // The companion appears in a free space beside its master, joins the fight, and can act at once.
        public void BringCompanion(CharacterCompanion Companion, int ArrivalActions, string ArrivalActionPath)
        {
            PlayerCharacter Creature = Companion.Creature;
            PlayerCharacter Master = Creature.Combat.Owner;
            Vector3 ArrivalPosition;
            if (!Fight.Spells.GetSummonPosition(Master, CompanionArrivalFeet, out ArrivalPosition))
            {
                Fight.ReportOutcome(new CombatLogLine().AddText("There is no free space for ").AddCombatant(Creature).AddText("."));
                return;
            }

            if (!Companion.IsInWorld())
            {
                Companion.EnterWorld(Master);
            }

            Creature.Movement.PlaceAt(ArrivalPosition);
            Fight.Add(Creature);
            AddToFight(Creature);
            ListArrivingCompanion.Add(Creature);
            Fight.ReportOutcome(new CombatLogLine().AddCombatant(Creature).AddText(" appears beside ").AddCombatant(Master).AddText("."));
            if (ArrivalActionPath.Length > 0)
            {
                new CastableSpell(Creature, new Spell(ArrivalActionPath)).Cast(Fight, (PlayerCharacter)null, 0, RandomHelper.Next(20) + 1);
            }

            if (ArrivalActions > 0 && Master == Fight.Active && Fight.CommandedMinion == null)
            {
                Fight.LendActions(Creature, ArrivalActions, false);
            }
        }

        // The summoned creature leaves the field once nothing is going on with it: the encounter, the world and its physics let it go.
        public void Banish(PlayerCharacter Summoned)
        {
            if (!ListPendingBanishment.Contains(Summoned))
            {
                ListPendingBanishment.Add(Summoned);
            }
        }

        // A summoned creature reduced to 0 Hit Points ends its spell, and the creatures whose spell ended leave the field.
        private void ProcessBanishments()
        {
            foreach (PlayerCharacter Body in new List<PlayerCharacter>(Fight.Bodies))
            {
                ActiveSpell SummoningSpell = Body.ActiveSpells.SummoningSpell;
                if (SummoningSpell != null && Body.CurrentHP <= 0)
                {
                    SummoningSpell.SpellUser.ActiveSpells.EndSpell(SummoningSpell);
                }
            }

            foreach (PlayerCharacter Body in Fight.Bodies)
            {
                if (Body.LivesByMaster() && (Body.CurrentHP <= 0 || IsPastTether(Body)))
                {
                    Banish(Body);
                }
            }

            foreach (PlayerCharacter Summoned in ListPendingBanishment)
            {
                AIObjective Objective;
                if (DicCombatObjectiveByCharacter.TryGetValue(Summoned, out Objective))
                {
                    Summoned.Orders.EndCombatObjective(Objective);
                    DicCombatObjectiveByCharacter.Remove(Summoned);
                }

                Fight.Remove(Summoned);
                Summoned.ActiveSpells.EndCastSpells();
                Summoned.Combat.CombatEncounter = null;
                Summoned.ActiveSpells.SummoningSpell = null;
                if (Summoned.Movement.ResidentChunk != null)
                {
                    Summoned.Movement.ResidentChunk.Drop(Summoned);
                }

                if (Summoned.Movement.BodyPhysics != null)
                {
                    Summoned.Movement.BodyPhysics.Release(Summoned);
                }

                if (Summoned.LivesByMaster())
                {
                    Summoned.Combat.Owner.Companions.ForgetOrdersOf(Summoned);
                    Fight.Report(new CombatLogLine().AddCombatant(Summoned).AddText(" goes away."));
                    continue;
                }

                Fight.Report(new CombatLogLine().AddCombatant(Summoned).AddText(" is banished."));
            }

            ListPendingBanishment.Clear();
        }

        // True for a companion farther from the master it lives by than its tether reaches.
        private static bool IsPastTether(PlayerCharacter Companion)
        {
            return Companion.Combat.MasterTetherFeet > 0 && CombatFrame.Distance(Companion, Companion.Combat.Owner) > PracticeMath.ToUnits(Companion.Combat.MasterTetherFeet)
                && !Companion.ActiveSpells.IsUntethered();
        }

        // Spends an action to Sustain one of the spells the character cast as it chose to: its zone and its blocks move, and its skills act again (EncounterSustain).
        // False when it can't be Sustained so.
        public bool SustainSpell(PlayerCharacter Character, ActiveSpell SustainedSpell, SustainOrder Order)
        {
            if (!CanSustainSpell(Character, SustainedSpell))
            {
                Fight.LastResult = "Cannot Sustain " + SustainedSpell.CastSpell.Name + " now.";
                return false;
            }

            string OrderError = SustainOrderRules.GetOrderError(Fight, SustainedSpell, Order);
            if (OrderError.Length > 0)
            {
                Fight.LastResult = "Cannot Sustain " + SustainedSpell.CastSpell.Name + " so: " + OrderError;
                return false;
            }

            int SustainCost = 1;
            if (Character.Combat.FreeSustainsLeft > 0)
            {
                --Character.Combat.FreeSustainsLeft;
                SustainCost = 0;
            }

            Character.Combat.SpendEncounterActions(SustainCost);
            CreatureAction SustainAction = CreatureAction.CreateConcentration(Character, "Sustain");
            if (SustainedSpell.SustainRules.ChangesOption)
            {
                Fight.StartAction(SustainAction, new EncounterSpellOptionChange(Fight, SustainedSpell, Order.Choice));
                return true;
            }

            Fight.StartAction(SustainAction, new EncounterSustain(this, SustainedSpell, Order));
            return true;
        }

        // A spell that Sustains itself does so without an action or a choice, as the one time it can be Sustained in the turn.
        public void SustainWithoutAction(ActiveSpell SustainedSpell)
        {
            if (!SustainedSpell.CanSustain() || !SustainedSpell.SpellUser.ActiveSpells.IsLasting(SustainedSpell))
            {
                return;
            }

            Fight.StartSequence(new EncounterSustain(this, SustainedSpell, new SustainOrder()), SustainedSpell.SpellUser);
        }

        // What follows a Sustain once the spell acted again: a spell with a number of Sustains ends after the last, as does one Sustained with an option that ends it.
        public void FinishSustain(ActiveSpell SustainedSpell, SustainOrder Order)
        {
            bool IsLastSustain = SustainedSpell.MaxSustains > 0 && SustainedSpell.SustainCount >= SustainedSpell.MaxSustains;
            if (IsLastSustain || SustainedSpell.SustainRules.ListEndingChoice.Contains(Order.Choice))
            {
                SustainedSpell.SpellUser.ActiveSpells.EndSpell(SustainedSpell);
            }

            SustainedSpell.RaiseShieldOnSustain();

            // Sustaining a summon spell commands its creature, which uses its 2 actions.
            foreach (PlayerCharacter Summoned in SustainedSpell.ListSummoned)
            {
                if (Fight.CanCommandMinion(Summoned))
                {
                    Fight.CommandMinion(Summoned, 2);
                    break;
                }
            }
        }

        internal bool CanFly(PlayerCharacter Character)
        {
            return CanAct(Character) && Character.Combat.ActionsLeft >= 1 && Fight.AllowsMoveAction(Character) && CanFlyHere(Character);
        }

        // True when nothing about the character keeps it from Flying, whatever its actions.
        public bool CanFlyHere(PlayerCharacter Character)
        {
            return CanLeaveGround(Character) && GetFlySpeedFeet(Character) > 0;
        }

        // Nothing holds the character to the ground, whether or not it can fly.
        public static bool CanLeaveGround(PlayerCharacter Character)
        {
            return Character.Movement.PhysicsDriven && !Character.Combat.Prone && !Character.Combat.Immobilized && !Character.Combat.HasFlag(ConditionRules.CannotLeaveGroundFlag);
        }

        public static int GetFlySpeedFeet(PlayerCharacter Character)
        {
            EncounterFlight Flight = Character.Combat.Flight;
            if (Flight == null)
            {
                return 0;
            }
            return Flight.Rule.GetSpeedFeet(Character);
        }

        internal bool UseFly(PlayerCharacter Character, Vector3 Destination)
        {
            Vector3 EndPoint = LandingSpace.GetRestingPlace(Character, Destination);
            SpaceCrossing Crossing = SpaceCrossing.GetCrossingToward(Fight, Character, EndPoint);
            if (!CanFly(Character) || !HasFlightPath(Character, EndPoint, Crossing))
            {
                Fight.LastResult = "Choose a clear flight path within your fly Speed.";
                return false;
            }
            Character.Combat.SpendEncounterActions(1);
            BeginFlight(Character, EndPoint, Crossing, true, CreatureAction.CreateMove(Character, "Fly", CreatureAction.Scopes.Whole));
            return true;
        }

        // Returns the start of the flight, which waits for the reactions to it.
        public EncounterSequence BeginFlight(PlayerCharacter Character, Vector3 Destination, SpaceCrossing Crossing, bool ProvokesReactions, CreatureAction FlyAction)
        {
            FinishAirEndpoint(Character, true);
            Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" used ").AddAction("Fly").AddText("."));
            return Fight.StartAction(FlyAction, new EncounterFlightStart(this, Character, Destination, Crossing, ProvokesReactions));
        }

        /// <summary>Starts the flight of a Fly action once the reactions to it are over, when its path is still clear.</summary>
        public void StartFlightStep(PlayerCharacter Character, Vector3 Destination, SpaceCrossing Crossing)
        {
            if (!HasFlightPath(Character, Destination, Crossing))
            {
                return;
            }

            EncounterFlyStep Movement = new EncounterFlyStep(Character, CombatFrame.FrameOf(Character), Destination, Character.Combat.Flight, Fight, Crossing);
            Character.Combat.Flight.UsedFlyAction = true;
            StartMovementStep(Character, Movement);
        }

        // How far the Fly the character makes goes: that of its granted move, or its fly Speed. A move to a set destination isn't measured.
        private static float GetFlyDistance(PlayerCharacter Character)
        {
            GrantedMove Move = GrantedMoveQueue.GetMoveOf(Character);
            if (Move != null)
            {
                if (GrantedMoveDestination.IsSet(Move.Rules))
                {
                    return float.MaxValue;
                }

                return Move.GetDistanceUnits(GrantedMoveRules.Moves.Fly);
            }

            return PracticeMath.ToUnits(GetFlySpeedFeet(Character));
        }

        // How much of its distance the character spends to fly to the destination, with what the climb and the terrain add.
        public float GetFlightCost(PlayerCharacter Character, Vector3 Destination)
        {
            Vector3 Offset = Destination - Character.Position;
            float DistanceCost = Character.Combat.Flight.Rule.GetFlightDistanceCost(Offset);
            GrantedMove Move = GrantedMoveQueue.GetMoveOf(Character);
            if (Move != null && Move.Rules.IgnoredMoveCost > 0)
            {
                DistanceCost = Math.Min(DistanceCost, Offset.Length());
            }

            return DistanceCost + FlightTerrain.GetExtraCost(Fight, Character, Destination);
        }

        public bool HasFlightPath(PlayerCharacter Character, Vector3 Destination, SpaceCrossing Crossing)
        {
            if (Crossing.Holds(Destination))
            {
                return false;
            }

            Crossing.OpenPassage();
            bool HasPath = HasFlightPath(Character, Destination);
            Crossing.ClosePassage();
            return HasPath;
        }

        private bool HasFlightPath(PlayerCharacter Character, Vector3 Destination)
        {
            Vector3 Direction = Destination - Character.Position;
            float Distance = Direction.Length();
            if (Distance <= .01f)
            {
                return IsHoldingFlight(Character);
            }
            EncounterFlightRule Rule = Character.Combat.Flight.Rule;
            if (GetFlightCost(Character, Destination) > GetFlyDistance(Character) + .01f)
            {
                return false;
            }
            if (Rule.PassableThicknessFeet > 0f)
            {
                return Character.Movement.Physics.GetTraversalPointThroughSolids(Character, Destination, Rule.PassableThicknessFeet, 1f, out _);
            }

            return FlightPath.IsClear(Character, Destination);
        }

        public static bool IsHoldingFlight(PlayerCharacter Character)
        {
            return Character.Combat.Flight != null && Character.Combat.Flight.Holding;
        }

        internal bool HoldFlightForPhysics(PlayerCharacter Character, PhysicsManager Physics)
        {
            EncounterFlight Flight = Character.Combat.Flight;
            if (Flight == null)
            {
                return false;
            }
            return Flight.HoldForPhysics(Character, Physics);
        }

        // The flights of the character end with the encounter, and so do the spells that don't outlast it. The barriers that stay, as a wall of stone, become part of the
        // world.
        internal static void EndActiveSpells(PlayerCharacter Character)
        {
            Character.Combat.EndFlights();
            Character.ActiveSpells.LeavePermanentBarriers();
            Character.ActiveSpells.EndFight();
        }

        /// <summary>
        /// Starts watching a move for the combatants that can react to it, allies as well as enemies, or contest it, enemies only.
        /// OpeningReactions gets the reactions offered as the move action starts, not played yet, or null when the move provokes none.
        /// </summary>
        public void WatchMovement(PlayerCharacter Mover, bool ProvokesReactions, bool IsStride, bool IsLeap, out EncounterWatcherReactions OpeningReactions)
        {
            WatchMovement(Mover, ProvokesReactions, IsStride, IsLeap, null, out OpeningReactions);
        }

        // IgnoredReactor: a creature the move doesn't provoke, as the one a spell user flies away from once it critically failed its save. Null for none.
        public void WatchMovement(PlayerCharacter Mover, bool ProvokesReactions, bool IsStride, bool IsLeap, PlayerCharacter IgnoredReactor, out EncounterWatcherReactions OpeningReactions)
        {
            Mover.Combat.TookMoveAction = true;
            Mover.Combat.NotePlainMove(IsStride, IsLeap);
            Mover.Combat.MoveActionsStarted++;
            if (IsLeap && Mover.Combat.JumpsWithoutOpening)
            {
                ProvokesReactions = false;
            }

            Mover.Combat.MovesCarefully = !ProvokesReactions && !IsStride && !IsLeap;
            DicMovementReactionByMover.Remove(Mover);
            OpeningReactions = null;
            bool HasReactingCombatant = false;
            bool WatchesEnteredSpaces = false;
            bool WatchesEnd = false;
            List<MovementContest> ListContest = new List<MovementContest>();
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant == Mover)
                {
                    continue;
                }

                if (ProvokesReactions && Combatant.HasReactionForMoment(LifeSimRequirement.OpponentMovementRequirementName))
                {
                    HasReactingCombatant = true;
                }

                if (ProvokesReactions && Combatant.HasReactionForMoment(LifeSimRequirement.OpponentEntersSpaceRequirementName))
                {
                    WatchesEnteredSpaces = true;
                }

                if (ProvokesReactions && Combatant.HasReactionForMoment(LifeSimRequirement.OpponentMovedRequirementName))
                {
                    WatchesEnd = true;
                }

                MovementContest OpposedContest = null;
                if (Fight.Relations.IsHostile(Combatant, Mover))
                {
                    OpposedContest = CreateMovementContest(Combatant, Mover);
                }

                if (OpposedContest != null)
                {
                    ListContest.Add(OpposedContest);
                }
            }

            bool WatchesOwnEnd = Mover.HasReactionForMoment(LifeSimRequirement.FinishedMoveRequirementName);
            if (HasReactingCombatant || WatchesEnteredSpaces || WatchesEnd || WatchesOwnEnd || ListContest.Count > 0)
            {
                MovementReactionState State = new MovementReactionState(Mover, ProvokesReactions, IsStride, IsLeap, WatchesEnteredSpaces, WatchesEnd, WatchesOwnEnd, ListContest);
                if (IgnoredReactor != null)
                {
                    State.Reacted.Add(IgnoredReactor);
                }

                DicMovementReactionByMover.Add(Mover, State);
                if (ProvokesReactions)
                {
                    OpeningReactions = new EncounterWatcherReactions(this, Mover, State.Reacted, true, IsStride, IsLeap, LifeSimRequirement.OpponentMovementRequirementName);
                }
            }
        }

        // The move is over, or was stopped: the combatants that react to a creature that moved do, as one that follows it.
        private void EndMovementWatch(PlayerCharacter Mover)
        {
            if (!DicMovementReactionByMover.TryGetValue(Mover, out MovementReactionState State))
            {
                return;
            }

            DicMovementReactionByMover.Remove(Mover);
            Mover.Combat.ActionHistory.UnitsMovedThisRound += State.UnitsMoved;
            CreatureMove FinishedMove = new CreatureMove(Mover, State.Start, FramedPoint.GetPlaceOf(Mover), Mover.Combat.ActionHistory.UnitsMovedThisRound);
            FinishedMove.IsLeap = State.IsLeap;
            FinishedMove.IsStep = !State.ProvokesReactions && !State.IsLeap;
            if (State.WatchesOwnEnd)
            {
                Fight.StartSequence(new EncounterCreatureReactionOffer(Fight, EncounterCreatureReactionOffer.CreatureMoments.FinishesOwnMove, FinishedMove), Mover);
            }

            if (State.WatchesEnd && FinishedMove.HasChangedPlace())
            {
                Fight.StartSequence(new EncounterCreatureReactionOffer(Fight, FinishedMove), Mover);
            }
        }

        // The contest the skills of the protector oppose to the move of the mover. Null when they oppose none.
        private MovementContest CreateMovementContest(PlayerCharacter Protector, PlayerCharacter Mover)
        {
            if (!Protector.Combat.CanContestMovement())
            {
                return null;
            }

            LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
            LifeSimMovementContestContext ContestContext = Params.MovementContestContext;
            foreach (BaseAutomaticSkill TraitSkill in Protector.GetTraitSkills())
            {
                Params.BattleContext.Self = Protector;
                Params.BattleContext.Opponent = Mover;
                Params.BattleContext.Roll = null;
                Params.BattleContext.Fight = Fight;
                ContestContext.Reach = 0f;
                ContestContext.Difficulty = 0;
                ContestContext.ListCheck.Clear();
                if (!TraitSkill.CanAddSkillEffectsToTarget(LifeSimRequirement.OpponentMovesAwayRequirementName))
                {
                    continue;
                }

                TraitSkill.AddSkillEffectsToTarget(LifeSimRequirement.OpponentMovesAwayRequirementName);
                if (ContestContext.Reach > 0f && ContestContext.Difficulty > 0)
                {
                    return new MovementContest(Protector, TraitSkill.Description, ContestContext.Reach, ContestContext.Difficulty, ContestContext.ListCheck);
                }
            }

            return null;
        }

        // A spell cast against a Stride as it starts hinders it (SpellOutcomeRules.HinderMovement): every square counts as difficult terrain for it, or the spell user
        // chooses where it goes. Noted on the move's watch, read once the reactions to its start are over; a move nobody watches isn't hindered.
        public void HinderMovement(PlayerCharacter Mover, SpellMovementHindrance.Hindrances Hindrance, PlayerCharacter SpellUser)
        {
            if (!DicMovementReactionByMover.TryGetValue(Mover, out MovementReactionState State))
            {
                return;
            }

            if (Hindrance == SpellMovementHindrance.Hindrances.DifficultTerrain)
            {
                State.HasDifficultTerrain = true;
            }
            else
            {
                State.DestinationChooser = SpellUser;
            }
        }

        // True while the creature that chooses where a hindered Stride goes hasn't chosen yet. A chooser without a player chooses at once.
        public bool IsChoosingStrideDestination(PlayerCharacter Mover, FollowPath StridePath)
        {
            if (!DicMovementReactionByMover.TryGetValue(Mover, out MovementReactionState State) || State.DestinationChooser == null)
            {
                return false;
            }

            if (State.DestinationChoice == null)
            {
                State.DestinationChoice = new MovementDestinationChoice(State.DestinationChooser, Mover);
                if (State.DestinationChooser.CurrentHP <= 0 || GetManualUser(State.DestinationChooser) == null)
                {
                    ChooseAIStrideDestination(State.DestinationChoice, StridePath);
                }
                else
                {
                    PendingMovementDestination = State.DestinationChoice;
                }
            }

            return !State.DestinationChoice.Answered;
        }

        // The AI sends the Stride away from where the mover was going, as far as the Stride goes, or lets it go as planned when it had nowhere to go.
        private void ChooseAIStrideDestination(MovementDestinationChoice Choice, FollowPath StridePath)
        {
            PlayerCharacter Mover = Choice.Mover;
            PathSegment LastSegment = StridePath.Segments[StridePath.Segments.Count - 1];
            Vector3 Away = Mover.Position - LastSegment.Polyline[LastSegment.Polyline.Count - 1];
            Away.Z = 0f;
            if (Away.LengthSquared() < .001f)
            {
                Choice.Keep();
                return;
            }

            Away.Normalize();
            Choice.Choose(Mover.Position + Away * GetStrideDistance(Mover));
        }

        public MovementDestinationChoice GetMovementDestinationChoice()
        {
            return PendingMovementDestination;
        }

        // The destination the chooser picks for the hindered Stride, in the frame of the chooser's chunk. False when the Stride can't reach it.
        public bool ChooseMovementDestination(PlayerCharacter Chooser, Vector3 ChosenPoint)
        {
            MovementDestinationChoice Choice = PendingMovementDestination;
            if (Choice == null || Choice.Chooser != Chooser)
            {
                return false;
            }

            PlayerCharacter Mover = Choice.Mover;
            Vector3 Destination = CombatFrame.PointForCreature(Mover, ChosenPoint, CombatFrame.FrameOf(Chooser));
            MapInfo Here = CombatFrame.FrameOf(Mover);
            FollowPath Path = Mover.Navigation.PlanPath(Here, Destination, false);
            List<PathSegment> ListSegment = new StrideBudget(Mover, Here, Fight.GetSpellZones(), GetStrideDistance(Mover)).GetCoveredSegments(Path.Segments);
            if (ListSegment.Count == 0)
            {
                Fight.LastResult = "Choose a destination within " + Mover.Name + "'s Stride.";
                return false;
            }

            PendingMovementDestination = null;
            Choice.Choose(Destination);
            return true;
        }

        // Asks the chooser where it goes: a player picks the space with the pointer, the AI at once (Spellcast.FindAISpace). A chooser that can't answer declines.
        public SpaceChoice AskSpace(SpaceChoice Choice)
        {
            if (Ended || Choice.Chooser.CurrentHP <= 0)
            {
                Choice.Decline();
            }
            else if (GetManualUser(Choice.Chooser) == null)
            {
                AnswerSpaceAI(Choice);
            }
            else
            {
                PendingSpaceChoice = Choice;
            }

            return Choice;
        }

        private void AnswerSpaceAI(SpaceChoice Choice)
        {
            Vector3 ChosenSpace;
            if (Fight.Spells.FindAISpace(Choice, out ChosenSpace))
            {
                Choice.Choose(ChosenSpace);
            }
            else
            {
                Choice.Decline();
            }
        }

        public SpaceChoice GetSpaceChoice()
        {
            return PendingSpaceChoice;
        }

        // The space the chooser picks, in the frame of its chunk. False when it can't take it.
        public bool ChooseSpace(PlayerCharacter Chooser, Vector3 ChosenPoint)
        {
            SpaceChoice Choice = PendingSpaceChoice;
            if (Choice == null || Choice.Chooser != Chooser)
            {
                return false;
            }

            if (!Fight.Spells.CanOccupySpace(Choice, ChosenPoint))
            {
                Fight.LastResult = "Choose a free space you can see within " + Choice.DistanceFeet + " feet.";
                if (Choice.MovedCreature != null && !Choice.IsTeleport)
                {
                    Fight.LastResult = "Something stands in the way of " + Choice.MovedCreature.Name + " there.";
                    if (Choice.IsForbiddenAway(ChosenPoint))
                    {
                        Fight.LastResult = "You can't move " + Choice.MovedCreature.Name + " away from you.";
                    }
                }

                return false;
            }

            PendingSpaceChoice = null;
            Choice.Choose(ChosenPoint);
            return true;
        }

        public void DeclineSpace(PlayerCharacter Chooser)
        {
            SpaceChoice Choice = PendingSpaceChoice;
            if (Choice != null && Choice.Chooser == Chooser)
            {
                PendingSpaceChoice = null;
                Choice.Decline();
            }
        }

        public void KeepMovementDestination(PlayerCharacter Chooser)
        {
            MovementDestinationChoice Choice = PendingMovementDestination;
            if (Choice != null && Choice.Chooser == Chooser)
            {
                PendingMovementDestination = null;
                Choice.Keep();
            }
        }

        // The path a hindered Stride follows: toward the destination its chooser picked, and only half as far when every square counts as difficult terrain.
        // The Stride as planned when nothing hinders it, or when the hindered path leads nowhere.
        public EncounterGroundMovement GetHinderedStridePath(PlayerCharacter Mover, EncounterGroundMovement StridePath)
        {
            if (!DicMovementReactionByMover.TryGetValue(Mover, out MovementReactionState State) || (!State.HasDifficultTerrain && State.DestinationChoice == null))
            {
                return StridePath;
            }

            MapInfo Here = CombatFrame.FrameOf(Mover);
            FollowPath Path = StridePath;
            if (State.DestinationChoice != null && State.DestinationChoice.HasDestination)
            {
                Path = Mover.Navigation.PlanPath(Here, State.DestinationChoice.Destination, false);
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(State.DestinationChoice.Chooser).AddText(" chooses where ").AddCombatant(Mover).AddText(" strides."));
            }

            float Distance = GetStrideDistance(Mover);
            if (State.HasDifficultTerrain)
            {
                Distance /= 2f;
                Fight.ReportOutcome(new CombatLogLine().AddText("Every square is difficult terrain for ").AddCombatant(Mover).AddText("'s Stride."));
            }

            State.HasDifficultTerrain = false;
            State.DestinationChooser = null;
            State.DestinationChoice = null;
            List<PathSegment> ListSegment = new StrideBudget(Mover, Here, Fight.GetSpellZones(), Distance).GetCoveredSegments(Path.Segments);
            KeepOutOfOtherSpaces(Mover, ListSegment);
            if (ListSegment.Count == 0)
            {
                return StridePath;
            }

            return new EncounterGroundMovement(Fight, Mover, ListSegment, Here, Distance, StridePath.Crossing);
        }

        // A spell cast as the move started carries the mover on once it ends, as a wind at its back (EncounterPropelledMovement).
        public void PropelMovement(PlayerCharacter Mover, int DistanceFeet, PlayerCharacter SpellUser)
        {
            if (DicMovementReactionByMover.TryGetValue(Mover, out MovementReactionState State))
            {
                State.PropelledFeet = DistanceFeet;
                State.Propeller = SpellUser;
            }
        }

        // Adds the propulsion of the move after its steps, once a spell propelled it. The path of a Stride gives its direction.
        public void AddPropelledMovement(PlayerCharacter Mover, List<AutomatedAction> ListMovementStep, FollowPath StridePath)
        {
            if (DicMovementReactionByMover.TryGetValue(Mover, out MovementReactionState State) && State.PropelledFeet > 0)
            {
                ListMovementStep.Add(new EncounterPropelledMovement(this, Mover, State.Propeller, State.PropelledFeet, StridePath));
                State.PropelledFeet = 0;
            }
        }

        /// <summary>Stops watching a move that a reaction interrupted before it started.</summary>
        public void StopWatchingMovement(PlayerCharacter Mover)
        {
            DicMovementReactionByMover.Remove(Mover);
        }

        // True while the move cannot go on: a reaction or a contest is waiting for an answer, or one of them stopped the move.
        private bool MovementWasInterrupted(PlayerCharacter Mover)
        {
            if (!DicMovementReactionByMover.TryGetValue(Mover, out MovementReactionState State))
            {
                return false;
            }

            if (State.SpaceReactions == null)
            {
                Vector3 CurrentPosition = Mover.Position;
                MapInfo CurrentFrame = Mover.SharedMapContex.CurrentMapInfo;
                if (CurrentFrame != null && State.Frame != null && CurrentFrame != State.Frame)
                {
                    State.PreviousPosition = ChunkOrigin.Rebase(State.PreviousPosition, State.Frame, CurrentFrame);
                    State.Departure = ChunkOrigin.Rebase(State.Departure, State.Frame, CurrentFrame);
                }

                State.Frame = CurrentFrame;
                if (OfferMovementContest(State, State.PreviousPosition, CurrentPosition))
                {
                    return true;
                }

                if (!State.ProvokesReactions)
                {
                    State.NoteTravelTo(CurrentPosition);
                    return false;
                }

                State.StretchStart = State.PreviousPosition;
                State.StretchEnd = CurrentPosition;
            }

            return OfferReactionsToLeftSpaces(State);
        }

        // Offers the reactions of every 5-foot space the mover left along the stretch, then of the space it enters. True while a reaction waits for an answer,
        // or when one stopped the move.
        private bool OfferReactionsToLeftSpaces(MovementReactionState State)
        {
            PlayerCharacter Mover = State.Mover;
            float Space = PracticeMath.ToUnits(5f);
            float Distance = Vector3.Distance(State.StretchStart, State.StretchEnd);
            while (State.SpaceReactions != null || State.EnteredSpaceReactions != null || (Distance > 0f && State.DistanceSinceDeparture + Distance >= Space))
            {
                if (State.EnteredSpaceReactions != null)
                {
                    if (!State.EnteredSpaceReactions.IsComplete)
                    {
                        SetContestPosition(Mover, State.Departure);
                        return true;
                    }

                    State.EnteredSpaceReactions = null;
                    SetContestPosition(Mover, State.StretchEnd);
                    continue;
                }

                if (State.SpaceReactions == null && State.LeftStartingSpace)
                {
                    Mover.Position = State.Departure;
                    State.SpaceReactions = new EncounterWatcherReactions(this, Mover, State.Reacted, false, State.IsStride, State.IsLeap, LifeSimRequirement.OpponentMovementRequirementName);
                    Fight.StartSequence(State.SpaceReactions, Mover);
                    if (!State.SpaceReactions.IsComplete)
                    {
                        SetContestPosition(Mover, State.Departure);
                    }
                }

                if (State.SpaceReactions != null)
                {
                    if (!State.SpaceReactions.IsComplete)
                    {
                        return true;
                    }

                    bool Interrupted = State.SpaceReactions.IsInterrupted;
                    State.SpaceReactions = null;
                    if (Interrupted)
                    {
                        Mover.Movement.PlaceAt(State.Departure);
                        EndMovementWatch(Mover);
                        CancelPlan(Mover);
                        if (IsHoldingFlight(Mover))
                        {
                            Mover.Combat.Flight.SetPosition(Mover, false);
                        }

                        return true;
                    }

                    SetContestPosition(Mover, State.StretchEnd);
                }

                State.StretchStart = Vector3.Lerp(State.StretchStart, State.StretchEnd, (Space - State.DistanceSinceDeparture) / Distance);
                Distance = Vector3.Distance(State.StretchStart, State.StretchEnd);
                State.Departure = State.StretchStart;
                State.DistanceSinceDeparture = 0f;
                State.LeftStartingSpace = true;
                // The mover enters the next space: the combatants that react to a creature entering a space near them react, the mover standing in it.
                if (State.WatchesEnteredSpaces)
                {
                    Mover.Position = State.Departure;
                    State.EnteredSpaceReactions = new EncounterWatcherReactions(this, Mover, State.Reacted, false, State.IsStride, State.IsLeap, LifeSimRequirement.OpponentEntersSpaceRequirementName);
                    Fight.StartSequence(State.EnteredSpaceReactions, Mover);
                }
            }

            State.DistanceSinceDeparture += Distance;
            State.NoteTravelTo(State.StretchEnd);
            // The space the move ends in is entered too, however short the walk since the last one.
            if (State.WatchesEnteredSpaces && !State.FinalSpaceOffered && !IsMoving(Mover) && State.DistanceSinceDeparture > .01f)
            {
                State.FinalSpaceOffered = true;
                State.EnteredSpaceReactions = new EncounterWatcherReactions(this, Mover, State.Reacted, false, State.IsStride, State.IsLeap, LifeSimRequirement.OpponentEntersSpaceRequirementName);
                Fight.StartSequence(State.EnteredSpaceReactions, Mover);
                if (!State.EnteredSpaceReactions.IsComplete)
                {
                    return true;
                }

                State.EnteredSpaceReactions = null;
            }

            return false;
        }

        private bool OfferMovementContest(MovementReactionState State, Vector3 From, Vector3 To)
        {
            Vector3 Travel = To - From;
            float TravelSquared = Travel.LengthSquared();
            if (TravelSquared < .0001f)
            {
                return false;
            }

            foreach (MovementContest OpposedContest in State.ListContest)
            {
                PlayerCharacter Protector = OpposedContest.Protector;
                if (State.Contested.Contains(Protector) || !Fight.Relations.IsHostile(Protector, State.Mover) || !Protector.Combat.CanContestMovement())
                {
                    continue;
                }

                float Reach = OpposedContest.Reach;
                Vector3 ProtectorPosition = CombatFrame.PositionIn(Protector, State.Frame);
                float Fraction = MathHelper.Clamp(Vector3.Dot(ProtectorPosition - From, Travel) / TravelSquared, 0f, 1f);
                Vector3 Stop = Vector3.Lerp(From, To, Fraction);
                float Nearest = Vector3.DistanceSquared(Stop, ProtectorPosition);
                if (Nearest > Reach * Reach || Vector3.DistanceSquared(To, ProtectorPosition) <= Nearest + .001f)
                {
                    continue;
                }

                State.Contested.Add(Protector);
                MovementContestChoice Choice = new MovementContestChoice(OpposedContest, State.Mover, Stop, To);
                Choice.ChoosingCheck = GetManualUser(Protector) == null;
                Fight.PlayedAct.PendingMovementContest = Choice;
                if (!Choice.ChoosingCheck || GetManualUser(Choice.Mover) != null)
                {
                    SetContestPosition(Choice.Mover, Stop);
                    return true;
                }
                if (!ApplyMovementCheck(Choice, GetMovementCheckAI(Choice), RandomHelper.Next(20) + 1))
                {
                    return true;
                }
            }
            return false;
        }

        internal MovementContestChoice GetMovementContestChoice()
        {
            return Fight.PlayedAct.PendingMovementContest;
        }

        internal PlayerCharacter GetMovementContestChooser()
        {
            MovementContestChoice Choice = Fight.PlayedAct.PendingMovementContest;
            if (Choice == null)
            {
                return null;
            }
            if (Choice.ChoosingCheck)
            {
                return Choice.Mover;
            }
            return Choice.Protector;
        }

        internal void ChooseMovementContest(PlayerCharacter Character, bool Contest)
        {
            MovementContestChoice Choice = Fight.PlayedAct.PendingMovementContest;
            if (Choice == null || Choice.ChoosingCheck || Choice.Protector != Character)
            {
                return;
            }
            if (!Contest)
            {
                Fight.PlayedAct.PendingMovementContest = null;
                SetContestPosition(Choice.Mover, Choice.Resume);
                return;
            }

            Choice.ChoosingCheck = true;
            if (GetManualUser(Choice.Mover) == null)
            {
                ApplyMovementCheck(Choice, GetMovementCheckAI(Choice), RandomHelper.Next(20) + 1);
            }
        }

        internal void ChooseMovementCheck(PlayerCharacter Character, int Index)
        {
            MovementContestChoice Choice = Fight.PlayedAct.PendingMovementContest;
            if (Choice == null || !Choice.ChoosingCheck || Choice.Mover != Character)
            {
                return;
            }

            List<MovementContestCheck> ListCheck = Choice.Contest.ListCheck;
            if (Index >= 0 && Index < ListCheck.Count)
            {
                ApplyMovementCheck(Choice, ListCheck[Index], RandomHelper.Next(20) + 1);
            }
        }

        private static MovementContestCheck GetMovementCheckAI(MovementContestChoice Choice)
        {
            MovementContestCheck BestCheck = null;
            foreach (MovementContestCheck Check in Choice.Contest.ListCheck)
            {
                if (BestCheck == null || Check.Bonus - Check.Penalty > BestCheck.Bonus - BestCheck.Penalty)
                {
                    BestCheck = Check;
                }
            }
            return BestCheck;
        }

        private bool ApplyMovementCheck(MovementContestChoice Choice, MovementContestCheck Check, int Natural)
        {
            int DC = Choice.Contest.Difficulty;
            if (!Check.IsSave)
            {
                return ApplyMovementCheckDegree(Choice, Check, DC, FightRoll.RollCheck(Choice.Mover, CheckEvent.CheckKinds.Skill, Check.Name, Natural, Check.Bonus, Check.Penalty, DC));
            }

            SaveEffect ContestEffect = new SaveEffect(Choice.Protector, Choice.Contest.Name, new List<string>(), new List<string>(), false, Choice.Mover);
            DefensiveSave Save = Fight.RollDefensiveSave(ContestEffect, Choice.Mover, Check.Name, Natural, Check.Bonus, Check.Penalty, DC, 0);
            if (Save.HasResult())
            {
                return ApplyMovementCheckDegree(Choice, Check, DC, Save.GetResult().Degree);
            }

            // The mover waits where it was stopped while it chooses its reroll. The check is applied once the save has its result.
            Choice.PendingSaveCheck = Check;
            Choice.PendingSave = Save;
            SetContestPosition(Choice.Mover, Choice.Stop);
            return false;
        }

        private void ApplyPendingMovementCheck()
        {
            MovementContestChoice Choice = Fight.PlayedAct.PendingMovementContest;
            if (Choice != null && Choice.PendingSave != null && Choice.PendingSave.HasResult())
            {
                ApplyMovementCheckDegree(Choice, Choice.PendingSaveCheck, Choice.PendingSave.DC, Choice.PendingSave.GetResult().Degree);
            }
        }

        private bool ApplyMovementCheckDegree(MovementContestChoice Choice, MovementContestCheck Check, int DC, StrikeDegree Degree)
        {
            Fight.PlayedAct.PendingMovementContest = null;
            Fight.Report(new CombatLogLine().AddCombatant(Choice.Mover).AddText(" rolled ").AddAction(Check.Name).AddText(" against ").AddAction(Choice.Contest.Name).AddText(" (DC ").AddNumber(DC).AddText("): ").AddDegree(Degree).AddText("."));
            if (Degree == StrikeDegree.Success || Degree == StrikeDegree.CriticalSuccess)
            {
                SetContestPosition(Choice.Mover, Choice.Resume);
                return true;
            }

            Choice.Mover.Movement.PlaceAt(Choice.Stop);
            EndMovementWatch(Choice.Mover);
            CancelPlan(Choice.Mover);
            if (IsHoldingFlight(Choice.Mover))
            {
                Choice.Mover.Combat.Flight.SetPosition(Choice.Mover, false);
            }
            Fight.ReportOutcome(new CombatLogLine().AddText("Movement stops for this action."));
            return false;
        }

        private static void SetContestPosition(PlayerCharacter Character, Vector3 Position)
        {
            if (Character.Position != Position)
            {
                Character.Movement.SetPosition(Position);
                Character.WorldMatrix = Character.RotationMatrix * Matrix.CreateTranslation(Position);
            }
        }

        private void ReleaseGrapplesFrom(PlayerCharacter Grappler)
        {
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                Combatant.Combat.ReleaseGrapple(Grappler);
            }
        }

        private static List<PathSegment> GetStepPath(FollowPath Path, Vector3 Destination, StrideBudget Budget)
        {
            List<PathSegment> ListStep = new List<PathSegment>();
            foreach (PathSegment ActiveSegment in Path.Segments)
            {
                if ((ActiveSegment.Kind != Traversal.Walk && ActiveSegment.Kind != Traversal.Run) || ActiveSegment.Polyline.Count < 2)
                {
                    ListStep.Clear();
                    return ListStep;
                }

                for (int P = 1; P < ActiveSegment.Polyline.Count; P++)
                {
                    Vector3 From = ActiveSegment.Polyline[P - 1];
                    Vector3 To = ActiveSegment.Polyline[P];
                    if (Budget.Advance(From, To, true) < Vector3.Distance(From, To) - .001f)
                    {
                        ListStep.Clear();
                        return ListStep;
                    }
                }

                PathSegment Walk = new PathSegment();
                Walk.Kind = Traversal.Walk;
                Walk.RequiredPose = Pose.Stand;
                Walk.Surface = ActiveSegment.Surface;
                Walk.Polyline.AddRange(ActiveSegment.Polyline);
                ListStep.Add(Walk);
            }

            if (ListStep.Count > 0)
            {
                List<Vector3> ListPoint = ListStep[ListStep.Count - 1].Polyline;
                if (!GroundController.IsPathEndAtDestination(ListPoint[ListPoint.Count - 1], Destination, 1f) || !Budget.CanEndStep(Destination))
                {
                    ListStep.Clear();
                }
            }
            return ListStep;
        }

        /// <summary>
        /// A jump with no Strike at its end passes a null <paramref name="JumpStrike"/>, and a jump with ordinary falling rules a null <paramref name="LandingProtection"/>.
        /// </summary>
        public bool UseJump(PlayerCharacter Character, CharacterCapability Capability, EncounterJump Jump, Vector3 RunUpTarget, Vector3 Target,
            EncounterJumpStrike JumpStrike, bool ChooseStrike, JumpLandingProtection LandingProtection)
        {
            if (!CanAct(Character) || !HasEncounterCapability(Character, Capability) || !CanStartJump(Character, Capability))
            {
                Fight.LastResult = "Cannot use this jump now.";
                return false;
            }

            if (!CanLeapHere(Character))
            {
                Fight.LastResult = "Choose a jump from solid ground.";
                return false;
            }

            FollowPath RunUp = null;
            float RunUpUnits = 0f;
            if (Jump.HasRunUp && !GroundController.IsAtGroundDestination(Character.Position, RunUpTarget, 1f))
            {
                MapInfo Here = CombatFrame.FrameOf(Character);
                RunUp = Character.Navigation.PlanPath(Here, RunUpTarget, false);
                if (!GetGroundApproachDistance(RunUp, RunUpTarget, Target, Jump.FollowsRunUp, new StrideBudget(Character, Here, Fight.GetSpellZones()), out RunUpUnits))
                {
                    Fight.LastResult = "Choose a clear run-up within your Stride.";
                    return false;
                }
            }

            float RunUpFeet = RunUpUnits / PracticeMath.ToUnits(1f);
            EncounterJumpStep Step = new EncounterJumpStep(Character, this, Capability.Name, Jump, RunUp, RunUpFeet, Target, JumpStrike, ChooseStrike, LandingProtection);
            if (!Jump.HasRunUp && !Step.CheckStandingLanding())
            {
                Fight.LastResult = "Choose a clear landing within reach.";
                return false;
            }

            Character.Combat.SpendEncounterActions(Capability.ActionCost, Character.Combat.CanSpendQuickenedCapability(Capability));
            Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" used ").AddAction(Capability.Name).AddText("."));
            StartJump(Character, Step, true, new CreatureAction(Fight, Character, CreatureAction.Kinds.Other, CreatureAction.Scopes.Whole, Capability, null));
            return true;
        }

        private EncounterSequence StartJump(PlayerCharacter Character, EncounterJumpStep Step, bool ProvokesReactions, CreatureAction JumpAction)
        {
            // Set before the reactions to the move: it only counts once the jump is the character's current step.
            Fight.GetAct(Character).ActiveJump = Step;
            return Fight.StartAction(JumpAction, new EncounterMovementStepStart(this, Character, Step, ProvokesReactions));
        }

        // True when the character stands on the ground and nothing keeps it there.
        public bool CanLeapHere(PlayerCharacter Character)
        {
            return CanLeaveGround(Character) && (IsHoldingWall(Character) || LandingSpace.StandsOnGround(Character, 2f));
        }

        // True when the character ended a jump beside a wall it can jump off.
        public bool IsHoldingWall(PlayerCharacter Character)
        {
            return IsHoldingAirEndpoint(Character) && Fight.GetAct(Character).HeldAirEndpoint.Rules is EncounterWallHold;
        }

        // The character jumps from where it held onto a wall.
        public void LeaveAirEndpoint(PlayerCharacter Character)
        {
            if (IsHoldingAirEndpoint(Character))
            {
                Fight.GetAct(Character).HeldAirEndpoint = null;
            }
        }

        // A Leap made without its cost. Returns its start, which waits for the reactions to it, or null, with the reason in the fight's last result, when it has no landing.
        public EncounterSequence BeginLeap(PlayerCharacter Character, EncounterJump Leap, Vector3 Target, bool ProvokesReactions)
        {
            EncounterJumpStep Step = new EncounterJumpStep(Character, this, "Leap", Leap, null, 0f, Target, null, false, null);
            if (!Step.CheckStandingLanding())
            {
                Fight.ShowPrompt("Choose a clear landing within reach.");
                return null;
            }

            Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" used ").AddAction("Leap").AddText("."));
            return StartJump(Character, Step, ProvokesReactions, CreatureAction.CreateMove(Character, "Leap", CreatureAction.Scopes.Part));
        }

        // True when the character can jump with the capability now: it has the actions for it, and nothing keeps it on the ground.
        public static bool CanStartJump(PlayerCharacter Character, CharacterCapability Capability)
        {
            if (Character.Combat.HasFlag(ConditionRules.CannotLeaveGroundFlag))
            {
                return false;
            }

            return Character.Combat.ActionsLeft + Convert.ToInt32(Character.Combat.CanSpendQuickenedCapability(Capability)) >= Capability.ActionCost;
        }

        public EncounterJumpStep GetActiveJump(PlayerCharacter Character)
        {
            EncounterJumpStep Jump = Fight.GetAct(Character).ActiveJump;
            if (DicCombatObjectiveByCharacter.TryGetValue(Character, out AIObjective Objective) && Objective.ListRemainingStep.Count > 0 && Objective.ListRemainingStep[0] == Jump)
            {
                return Jump;
            }
            return null;
        }

        public bool UseWallRun(PlayerCharacter Character, CharacterCapability Capability, EncounterWallRun Rules, Vector3 Destination, Vector3 Normal)
        {
            if (!CanAct(Character) || !HasEncounterCapability(Character, Capability) || Character.Combat.ActionsLeft < Capability.ActionCost
                || !Character.Movement.PhysicsDriven || Character.Combat.Prone || Character.Combat.Immobilized || !Character.Movement.IsGroundedForCombat())
            {
                Fight.LastResult = "Start this movement on the ground.";
                return false;
            }
            MapInfo Here = CombatFrame.FrameOf(Character);
            StrideBudget Budget = new StrideBudget(Character, Here, Fight.GetSpellZones());
            CreatureAction RunAction = new CreatureAction(Fight, Character, CreatureAction.Kinds.Other, CreatureAction.Scopes.Whole, Capability, null);
            if (Normal.Z > .6f)
            {
                StrideBudget SurfaceBudget = new StrideBudget(Character, Here, Fight.GetSpellZones());
                if (BeginSurfaceStride(Character, Destination, Capability.ActionCost, PracticeMath.StrideUnits(Character), SurfaceBudget, false, RunAction))
                {
                    return true;
                }
                FollowPath Path = Character.Navigation.PlanPath(Here, Destination, false);
                List<PathSegment> ListSegment = GetStepPath(Path, Destination, Budget);
                if (ListSegment.Count == 0)
                {
                    Fight.LastResult = "Choose a destination within your Speed.";
                    return false;
                }
                Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" used ").AddAction(Capability.Name).AddText("."));
                EncounterGroundMovement Movement = new EncounterGroundMovement(Fight, Character, ListSegment, Here, PracticeMath.StrideUnits(Character));
                BeginGroundMovement(Character, Movement, Capability.ActionCost, true, false, false, RunAction);
                return true;
            }
            if (Math.Abs(Normal.Z) >= .25f || Normal.LengthSquared() < .01f)
            {
                Fight.LastResult = "Choose a wall or ground destination.";
                return false;
            }
            Normal = Vector3.Normalize(new Vector3(Normal.X, Normal.Y, 0f));
            PhysicsManager Physics = Character.Movement.Physics;
            Vector3 End = Destination + Normal * (PhysicsManager.CharacterRadius + PhysicsManager.CharacterMargin + 1f);
            Vector3 Start = Character.Position + Normal * Vector3.Dot(End - Character.Position, Normal);
            if (!Physics.GetJumpGround(Character, Start, out Start) || !Physics.HasTraversalWall(Character, Start, Normal))
            {
                Start = new Vector3(End.X, End.Y, Character.Position.Z);
                if (!Physics.GetJumpGround(Character, Start, out Start) || !Physics.HasTraversalWall(Character, Start, Normal))
                {
                    Fight.LastResult = "Choose a wall that connects to the ground.";
                    return false;
                }
            }
            FollowPath Approach = null;
            if (!GroundController.IsAtGroundDestination(Character.Position, Start, 1f))
            {
                Approach = Character.Navigation.PlanPath(Here, Start, false);
                if (!GetGroundApproachDistance(Approach, Start, End, false, Budget, out _))
                {
                    Fight.LastResult = "Choose a reachable approach to the wall.";
                    return false;
                }
            }
            float WallDistance = Vector3.Distance(Start, End);
            if (End.Z < Start.Z || WallDistance <= 1f || Budget.Advance(Start, End, false) < WallDistance
                || !Physics.HasTraversalWall(Character, End, Normal) || !Physics.IsTraversalStepClear(Character, Start, End))
            {
                Fight.LastResult = "Choose a clear route within your Speed.";
                return false;
            }
            Character.Combat.SpendEncounterActions(Capability.ActionCost);
            Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" used ").AddAction(Capability.Name).AddText("."));
            EncounterWallRunStep Step = new EncounterWallRunStep(Character, this, Capability.Name, Rules, Approach, Start, End, Normal);
            Fight.StartAction(RunAction, new EncounterMovementStepStart(this, Character, Step, true, false));
            return true;
        }

        internal void HoldAirEndpoint(PlayerCharacter Character, EncounterWallRun Rules)
        {
            Fight.GetAct(Character).HeldAirEndpoint = new EncounterAirEndpoint(Character, Rules);
        }

        private bool IsHoldingAirEndpoint(PlayerCharacter Character)
        {
            EncounterAirEndpoint HeldEndpoint = Fight.GetAct(Character).HeldAirEndpoint;
            return HeldEndpoint != null && HeldEndpoint.Character == Character;
        }

        internal void HoldAirEndpointForPhysics(PlayerCharacter Character, PhysicsManager Physics)
        {
            if (IsHoldingAirEndpoint(Character))
            {
                EncounterAirEndpoint HeldEndpoint = Fight.GetAct(Character).HeldAirEndpoint;
                Vector3 Endpoint = CombatFrame.PointForCreature(Character, HeldEndpoint.Position, HeldEndpoint.Frame);
                if (Character.CurrentHP <= 0 || Vector3.DistanceSquared(Character.Position, Endpoint) > 1f)
                {
                    FinishAirEndpoint(Character, true);
                    return;
                }
                Physics.MoveTraversalBody(Character, Endpoint);
            }
        }

        internal void FinishAirEndpoint(PlayerCharacter Character, bool TurnEnded)
        {
            EncounterAirEndpoint HeldEndpoint = Fight.GetAct(Character).HeldAirEndpoint;
            // One that crouches on the wall to jump off still holds onto it.
            if (!TurnEnded && GetActiveJump(Character) != null)
            {
                return;
            }

            if (!IsHoldingAirEndpoint(Character) || HeldEndpoint.Rules.HoldsEndpoint(HeldEndpoint.ActionsAtEndpoint, Character.Combat.EncounterActionsLeft, HeldEndpoint.UsedFreeAction, TurnEnded))
            {
                return;
            }

            Fight.GetAct(Character).HeldAirEndpoint = null;
            Character.Movement.WallRun.Reset();
        }

        private static bool GetGroundApproachDistance(FollowPath RunUp, Vector3 RunUpTarget, Vector3 Target, bool FollowsRunUp, StrideBudget Budget, out float Distance)
        {
            Distance = 0f;
            Vector3 End = Vector3.Zero;
            Vector3 Direction = Vector3.Zero;
            foreach (PathSegment ActiveSegment in RunUp.Segments)
            {
                if ((ActiveSegment.Kind != Traversal.Walk && ActiveSegment.Kind != Traversal.Run) || ActiveSegment.Polyline.Count < 2)
                {
                    return false;
                }
                for (int P = 1; P < ActiveSegment.Polyline.Count; P++)
                {
                    Vector3 From = ActiveSegment.Polyline[P - 1];
                    Vector3 To = ActiveSegment.Polyline[P];
                    float Length = Vector3.Distance(From, To);
                    if (Budget.Advance(From, To, true) < Length - .001f)
                    {
                        return false;
                    }
                    Distance += Length;
                }
                End = ActiveSegment.Polyline[ActiveSegment.Polyline.Count - 1];
                Direction = End - ActiveSegment.Polyline[ActiveSegment.Polyline.Count - 2];
            }

            if (Distance <= 0f || !GroundController.IsPathEndAtDestination(End, RunUpTarget, 2f))
            {
                return false;
            }
            if (!FollowsRunUp)
            {
                return true;
            }
            Vector2 Approach = new Vector2(Direction.X, Direction.Y);
            Vector2 Departure = new Vector2(Target.X - End.X, Target.Y - End.Y);
            return Departure.LengthSquared() > 1f && Approach.LengthSquared() > .001f && Vector2.Dot(Vector2.Normalize(Approach), Vector2.Normalize(Departure)) >= .9659f;
        }

        /// <summary>
        /// The weapons the character can throw now through the throw stance of the capability: those in hand and those already in flight.
        /// </summary>
        public List<Weapon> GetThrownStrikeWeapons(PlayerCharacter Character, CharacterCapability Capability, ReturningThrowStance Stance)
        {
            List<Weapon> ListWeapon = new List<Weapon>();
            if (!CanUseThrownStrike(Character, Capability))
            {
                return ListWeapon;
            }

            Weapon HeldWeapon = Character.Combat.Weapon;
            if (Character.Combat.IsHoldingWeapon(HeldWeapon) && Stance.GetReturningThrowRangeFeet(HeldWeapon) > 0f)
            {
                ListWeapon.Add(HeldWeapon);
            }
            Weapon OffhandWeapon = Character.Combat.OtherWeapon;
            if (OffhandWeapon != HeldWeapon && Character.Combat.IsHoldingWeapon(OffhandWeapon) && Stance.GetReturningThrowRangeFeet(OffhandWeapon) > 0f)
            {
                ListWeapon.Add(OffhandWeapon);
            }
            foreach (EncounterWeaponFlight ActiveFlight in ListWeaponFlight)
            {
                if (ActiveFlight.Thrower == Character && Stance.GetReturningThrowRangeFeet(ActiveFlight.Weapon) > 0f)
                {
                    ListWeapon.Add(ActiveFlight.Weapon);
                }
            }
            return ListWeapon;
        }

        /// <summary>
        /// True when the character is in the throw stance of the capability and has an action to throw with.
        /// </summary>
        private bool CanUseThrownStrike(PlayerCharacter Character, CharacterCapability Capability)
        {
            return CanAct(Character) && HasEncounterCapability(Character, Capability) && Character.Combat.ActionsLeft >= 1 && !Character.Combat.IsRestrained()
                && Character.Combat.IsInStance(Capability.RelativePath);
        }

        private EncounterWeaponFlight GetThrownStrikeFlight(PlayerCharacter Character, CharacterCapability Capability, ReturningThrowStance Stance, Weapon Weapon)
        {
            if (Weapon == null || !CanUseThrownStrike(Character, Capability))
            {
                return null;
            }

            float RangeFeet = Stance.GetReturningThrowRangeFeet(Weapon);
            if (RangeFeet <= 0f)
            {
                return null;
            }

            foreach (EncounterWeaponFlight ActiveFlight in ListWeaponFlight)
            {
                if (ActiveFlight.Thrower == Character && ActiveFlight.Weapon == Weapon)
                {
                    return ActiveFlight;
                }
            }
            if (Character.Combat.IsHoldingWeapon(Weapon))
            {
                return new EncounterWeaponFlight(Character, Weapon, RangeFeet, true);
            }
            return null;
        }

        public bool CanTargetWithThrownStrike(EncounterWeaponFlight Flight, PlayerCharacter Target)
        {
            if (Target == null || !Fight.Bodies.Contains(Target) || Target.CurrentHP <= 0 || !Fight.Relations.IsHostile(Flight.Thrower, Target))
            {
                return false;
            }

            return Vector3.Distance(Flight.Origin, CombatFrame.PositionIn(Target, Flight.OriginFrame)) <= PracticeMath.MaximumRangeUnits(Flight.RangeFeet, Flight.Thrower.Combat.FarShot)
                && !RangedCover.Measure(Flight.Thrower, Target, Flight.Origin, Flight.OriginFrame, Flight.OriginCreature, null).Blocked;
        }

        public List<PlayerCharacter> GetThrownStrikeTargets(PlayerCharacter Character, CharacterCapability Capability, ReturningThrowStance Stance, Weapon Weapon)
        {
            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            EncounterWeaponFlight Flight = GetThrownStrikeFlight(Character, Capability, Stance, Weapon);
            if (Flight != null)
            {
                foreach (PlayerCharacter ActiveTarget in Fight.Bodies)
                {
                    if (CanTargetWithThrownStrike(Flight, ActiveTarget))
                    {
                        ListTarget.Add(ActiveTarget);
                    }
                }
            }
            return ListTarget;
        }

        public bool UseThrownStrike(PlayerCharacter Character, CharacterCapability Capability, ReturningThrowStance Stance, Weapon Weapon, PlayerCharacter Target,
            bool UseLethalDamage)
        {
            EncounterWeaponFlight Flight = GetThrownStrikeFlight(Character, Capability, Stance, Weapon);
            if (Flight == null || !CanTargetWithThrownStrike(Flight, Target))
            {
                Fight.LastResult = "Choose a hostile target within the weapon's thrown range and line of effect.";
                return false;
            }

            return Fight.Strikes.MakeThrownStrike(Flight, Target, RandomHelper.Next(20) + 1, new StrikeChoice(UseLethalDamage, string.Empty));
        }

        internal void CommitThrownStrike(EncounterWeaponFlight Flight, PlayerCharacter Target)
        {
            CommitThrownWeapon(Flight, Target.Position, CombatFrame.FrameOf(Target), Target);
        }

        // OriginCreature: the creature at the point, or the thrower when no creature is there.
        private void CommitThrownWeapon(EncounterWeaponFlight Flight, Vector3 Point, MapInfo PointFrame, PlayerCharacter OriginCreature)
        {
            if (!ListWeaponFlight.Contains(Flight))
            {
                Flight.LeaveHand();
                ListWeaponFlight.Add(Flight);
            }

            Flight.Origin = Point;
            Flight.OriginFrame = PointFrame;
            Flight.OriginCreature = OriginCreature;
        }

        // Throws the weapon in hand at something other than a creature, as a section of a barrier or a space where no one stands, once its Strike is rolled.
        // The weapon flies to the point and lands there.
        public void ThrowAtPoint(PlayerCharacter Character, Weapon ThrownWeapon, Vector3 Point, MapInfo PointFrame, bool HitsTarget)
        {
            Vector3 AimedPoint = CombatFrame.PointForCreature(Character, Point, PointFrame);
            EncounterWeaponFlight Flight = WeaponThrow.CreateFlight(Character, ThrownWeapon);
            CommitThrownWeapon(Flight, Point, PointFrame, Character);
            FacePoint(Character, AimedPoint);
            Vector3 AbsolutePoint = ChunkOrigin.ModelWorld(Point, ChunkOrigin.Shift(PointFrame));
            float FlightSeconds = Character.Animation.ThrowWeaponAtPoint(ThrownWeapon, AbsolutePoint, Vector3.Distance(Character.Position, AimedPoint));
            Fight.StartSequence(new EncounterWeaponLanding(this, Flight, HitsTarget, AddStrikeContact(FlightSeconds)), Character);
        }

        internal void FinishThrownWeapons(PlayerCharacter Character)
        {
            for (int W = ListWeaponFlight.Count - 1; W >= 0; W--)
            {
                EncounterWeaponFlight Flight = ListWeaponFlight[W];
                if (Flight.Thrower == Character)
                {
                    ListWeaponFlight.RemoveAt(W);
                    if (Flight.ReturnsAtTurnEnd)
                    {
                        Flight.Finish();
                    }
                    else
                    {
                        Flight.Land();
                    }
                }
            }
        }

        // The Strike that threw the weapon at a creature is over: the weapon lands beside it, where the Strike left it.
        public void LandThrownWeapon(EncounterWeaponFlight Flight, PlayerCharacter Target, bool HitsTarget)
        {
            if (!Flight.ReturnsAtTurnEnd)
            {
                Flight.Origin = Target.Position;
                Flight.OriginFrame = CombatFrame.FrameOf(Target);
            }

            LandThrownWeapon(Flight, HitsTarget);
        }

        // The weapon falls to the ground at the end of its flight, or comes back to the hand when it always does that, or does it after a miss. One thrown in a returning throw stance waits there
        // for the end of the turn.
        public void LandThrownWeapon(EncounterWeaponFlight Flight, bool HitsTarget)
        {
            if (Flight.ReturnsAtTurnEnd || !ListWeaponFlight.Remove(Flight))
            {
                return;
            }

            if (Flight.ReturnsAfterStrike || Flight.Rebounds || (!HitsTarget && Flight.Weapon.ReturnsAfterMiss))
            {
                Flight.Finish();
            }
            else
            {
                Flight.Land();
            }
        }

        private bool IsInFlight(Weapon CarriedWeapon)
        {
            foreach (EncounterWeaponFlight ActiveFlight in ListWeaponFlight)
            {
                if (ActiveFlight.Weapon == CarriedWeapon)
                {
                    return true;
                }
            }

            return false;
        }

        public bool TryStrike(PlayerCharacter Character)
        {
            if (Character == null)
            {
                Fight.LastResult = "Cannot Strike now.";
                return false;
            }

            return TryStrike(Character, Fight.NearestHostile(Character));
        }

        public bool TryStrike(PlayerCharacter Character, PlayerCharacter Target)
        {
            return TryStrike(Character, Target, new StrikeChoice());
        }

        public bool TryStrike(PlayerCharacter Character, PlayerCharacter Target, StrikeChoice Choice)
        {
            return MakeEncounterStrike(Character, Target, GetEncounterStrikeWeapon(Character), Choice);
        }

        // In real time the body of the character makes the blow itself, once it finds an opening (ActionBrain). A shot and a throw go by the rules.
        public bool StrikeWithWeapon(PlayerCharacter Character, PlayerCharacter Target, Weapon Attack, StrikeChoice Choice)
        {
            if (RealTime && Attack.WeaponType != Weapon.WeaponTypes.Range && !Choice.ThrowsWeapon)
            {
                Action.GetBrain(Character).OrderStrike(Target, Attack, Choice);
                return true;
            }

            return MakeEncounterStrike(Character, Target, Attack, Choice);
        }

        public bool UseEquippedStrike(PlayerCharacter Character, PlayerCharacter Target, StrikeChoice Choice)
        {
            return MakeEncounterStrike(Character, Target, Character.Combat.CurrentWeapon(), Choice);
        }

        // A Strike with one of the attacks of the character's stance, of its battle form or of its body, or with a weapon in either hand.
        public bool UseNamedStrike(PlayerCharacter Character, PlayerCharacter Target, Weapon Attack, StrikeChoice Choice)
        {
            if (Character.BattleForm.IsFormWeapon(Attack) || Character.UnarmedAttacks.GetWeapons().Contains(Attack) || Character.Combat.IsHoldingWeapon(Attack))
            {
                return MakeEncounterStrike(Character, Target, Attack, Choice);
            }

            foreach (Weapon StanceWeapon in Character.Combat.GetStanceWeapons())
            {
                if (Attack == StanceWeapon)
                {
                    return MakeEncounterStrike(Character, Target, Attack, Choice);
                }
            }
            return false;
        }

        private bool MakeEncounterStrike(PlayerCharacter Character, PlayerCharacter Target, Weapon Attack, StrikeChoice Choice)
        {
            if (CanAct(Character) && !Character.Combat.HasStrikeAction(Attack))
            {
                Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" has no action left this turn."));
                return false;
            }
            if (!CanAct(Character) || !Fight.AllowsStrikeAction(Character))
            {
                Fight.LastResult = "Cannot Strike now.";
                return false;
            }

            if (Target == null || !Fight.Bodies.Contains(Target) || Target.CurrentHP <= 0 || !Fight.Relations.IsHostile(Character, Target))
            {
                Fight.LastResult = "No hostile target.";
                return false;
            }

            if (Attack == null)
            {
                Fight.LastResult = "No weapon equipped.";
                return false;
            }

            if (WeaponThrow.IsThrow(Character, Attack, Choice))
            {
                return Fight.Strikes.MakeThrownStrike(WeaponThrow.CreateFlight(Character, Attack), Target, RandomHelper.Next(20) + 1, Choice);
            }

            return MakeSwungStrike(Character, Target, Attack, 1, "", Choice, false);
        }

        // A Strike with the attack at a space the character guesses for a creature it can't detect (EncounterGuessedSpace): at the creature found there
        // within reach, with a DC 11 flat check before the roll, else at a zone there that damage clears, as a web, or a miss at an empty space. False when the
        // Strike wasn't made.
        public bool StrikeGuessedSpace(PlayerCharacter Character, Vector3 Point, Weapon Attack, StrikeChoice Choice)
        {
            if (!CanAct(Character) || !Character.Combat.HasStrikeAction(Attack) || !Fight.AllowsStrikeAction(Character) || Attack == null || !Character.Combat.AllowsStrike(Attack)
                || Character.Combat.IsRestrained() || !Attack.Load.IsReady())
            {
                Fight.LastResult = "Cannot Strike now.";
                return false;
            }

            if (!IsSpaceWithinStrikeReach(Character, Attack, Point, Choice))
            {
                Fight.LastResult = "Choose a space within reach.";
                return false;
            }

            PlayerCharacter GuessedCreature = EncounterGuessedSpace.GetCreatureInSpace(Fight, Character, Point);
            if (GuessedCreature != null && CombatFrame.Distance(Character, GuessedCreature) <= GetStrikeReachUnits(Character, GuessedCreature, Attack, Choice)
                && (!Attack.IsRangedStrike(Choice) || !Fight.GetRangedCover(Character, GuessedCreature).Blocked))
            {
                if (WeaponThrow.IsThrow(Character, Attack, Choice))
                {
                    return Fight.Strikes.MakeThrownStrike(WeaponThrow.CreateFlight(Character, Attack), GuessedCreature, RandomHelper.Next(20) + 1, Choice, true);
                }

                return MakeSwungStrike(Character, GuessedCreature, Attack, 1, string.Empty, Choice, true);
            }

            Character.Combat.SpendStealthyEncounterActions(1, Character.Combat.CanSpendQuickenedStrike(Attack));
            SpellZoneSquareTarget GuessedSquare = SpellZoneClearing.GetAttackedSquare(Fight, Point, CombatFrame.FrameOf(Character));
            CreatureAction StrikeAction = CreatureAction.CreateStrike(Fight, Character, null, Attack, CreatureAction.Scopes.Whole);
            Fight.StartAction(StrikeAction, new EncounterEmptySpaceStrike(this, Character, Point, GuessedSquare, Attack, Choice, RandomHelper.Next(20) + 1));
            return true;
        }

        // The Strike is rolled now and the attacker turns to the target and swings; its damage lands, and the target flinches or falls, when the swing reaches it.
        // False when the Strike wasn't made.
        // AtGuessedSpace strikes a creature the character can't detect, at the space it guessed (StrikeGuessedSpace).
        private bool MakeSwungStrike(PlayerCharacter Character, PlayerCharacter Target, Weapon Attack, int ActionCost, string Activity, StrikeChoice Choice, bool AtGuessedSpace)
        {
            int ActionsBefore = Character.Combat.EncounterActionsLeft;
            float ContactSeconds = Character.Animation.GetWeaponStrikeContactSeconds(Attack, Target);
            StrikeContact Contact = new StrikeContact(ContactSeconds);
            ListStrikeContact.Add(Contact);
            Target.Animation.HoldReactions(ContactSeconds);
            if (AtGuessedSpace)
            {
                Fight.Strikes.MakeAtGuessedSpace(Character, Target, Attack, RandomHelper.Next(20) + 1, Choice, Contact);
            }
            else
            {
                Fight.Strikes.MakeWithContact(Character, Target, Attack, RandomHelper.Next(20) + 1, ActionCost, Activity, Choice, Contact);
            }
            if (Character.Combat.EncounterActionsLeft >= ActionsBefore)
            {
                ListStrikeContact.Remove(Contact);
                Target.Animation.HoldReactions(0f);
                return false;
            }

            FaceStrikeTarget(Character, Target);
            // A Strike that waits on a reaction has no degree yet; its arrow flies to the target.
            bool HitsTarget = Fight.LastDegree == null || Fight.LastDegree == StrikeDegree.Success || Fight.LastDegree == StrikeDegree.CriticalSuccess;
            Character.Animation.PlayWeaponStrike(Attack, Target, HitsTarget);
            ShowRelease(Character, Attack.Name, ContactSeconds);
            return true;
        }

        // The motion of a Strike made as part of another action or as a reaction, once it is rolled. A thrown weapon that comes back flies from where it is.
        public StrikeContact StartStrikeMotion(StrikeContext Context, bool HitsTarget)
        {
            if (Context.ThrownWeapon == null)
            {
                return StartStrikeMotion(Context.Attacker, Context.Target, Context.Attack, HitsTarget);
            }

            FaceStrikeTarget(Context.Attacker, Context.Target);
            return AddStrikeContact(Context.Attacker.Animation.ThrowReturningWeapon(Context.Attack, Context.Target, Context.Distance, HitsTarget));
        }

        // The attacker turns to its target and swings, shoots or throws.
        public StrikeContact StartStrikeMotion(PlayerCharacter Attacker, PlayerCharacter Target, Weapon Attack, bool HitsTarget)
        {
            if (Attacker.Combat.FreedWeapon != null)
            {
                return AddStrikeContact(Attacker.Combat.FreedWeapon.StartBlow(Target, HitsTarget));
            }

            FaceStrikeTarget(Attacker, Target);
            float ContactSeconds = Attacker.Animation.PlayWeaponStrike(Attack, Target, HitsTarget);
            ShowRelease(Attacker, Attack.Name, ContactSeconds);
            return AddStrikeContact(ContactSeconds);
        }

        // The moment a motion that starts now takes effect.
        public StrikeContact AddStrikeContact(float ContactSeconds)
        {
            StrikeContact Contact = new StrikeContact(ContactSeconds);
            ListStrikeContact.Add(Contact);
            return Contact;
        }

        // The spell user turns to what its spell is aimed at and makes the motion of the spell. Returns the moment the spell leaves its hands: at once for a
        // reaction, which answers what is already happening. A spell that flies takes effect once it is there. A body that walks, falls, swims or sits keeps its motion.
        public StrikeContact StartSpellMotion(CastableSpell SpellToCast, List<PlayerCharacter> ListTarget, LifeSimSpellCastContext SpellCastContext, bool IsReaction)
        {
            PlayerCharacter SpellUser = SpellToCast.SpellUser;
            SpellCastMotion Motion = SpellCastMotion.GetMotion(SpellCastContext, SpellUser.Animation.GetHandsName());
            float NoticeSeconds = 0f;
            if (!IsReaction)
            {
                NoticeSeconds = GetAreaNoticeSeconds(SpellUser, SpellCastContext);
            }

            if (Motion == null || !JumpMotion.UsesGroundBody(SpellUser) || SpellUser.Movement.CurrentPose == Pose.MidAir || IsMoving(SpellUser))
            {
                return StartRelease(SpellToCast, ListTarget, SpellCastContext, null, NoticeSeconds);
            }

            if (ThrowsTargetAbout(SpellCastContext) && ListTarget.Count > 0)
            {
                return StartManeuverMotion(SpellUser, ManeuverMotion.Reposition, ListTarget[0]);
            }

            SpellToCast.FaceAim(ListTarget);
            float ReleaseSeconds = SpellUser.Animation.PlaySpellCast(Motion);
            if (IsReaction)
            {
                ReleaseSeconds = 0f;
            }

            return StartRelease(SpellToCast, ListTarget, SpellCastContext, Motion, Math.Max(ReleaseSeconds, NoticeSeconds));
        }

        // The spell leaves the hands of its user in that many seconds: what it does is shown until then, and it takes effect once it is there. 0 for a spell that does at once.
        // Motion: null for a body that keeps its own.
        private StrikeContact StartRelease(CastableSpell SpellToCast, List<PlayerCharacter> ListTarget, LifeSimSpellCastContext SpellCastContext, SpellCastMotion Motion,
            float ReleaseSeconds)
        {
            PlayerCharacter SpellUser = SpellToCast.SpellUser;
            SpellEffect ShownEffect = SpellEffect.Start(SpellToCast, ListTarget, SpellCastContext, Motion, ReleaseSeconds);
            SpellCastContext.Outcome.CastingSpell.ShownEffect = ShownEffect;
            StrikeContact Release = new StrikeContact(ReleaseSeconds);
            if (Motion != null || ReleaseSeconds > 0f)
            {
                ListStrikeContact.Add(Release);
            }

            if (ReleaseSeconds <= 0f)
            {
                return Release;
            }

            ShowRelease(SpellUser, SpellToCast.CastSpell.Name, ReleaseSeconds);
            if (ShownEffect != null)
            {
                Release.SecondsLeft += ShownEffect.GetFlightSeconds();
            }

            SpellDamageArea CastArea = SpellToCast.GetCastArea(ListTarget, SpellCastContext);
            if (RealTime && CastArea != null && SpellCastContext.Defense != Spell.Defenses.None)
            {
                bool FollowsUser = SpellCastContext.Area == Spell.Areas.Emanation && !SpellCastContext.AreaAroundTarget;
                Action.ListAreaWarning.Add(new ActionAreaWarning(SpellUser, CastArea, SpellToCast.GetThreatenedCreatures(Fight, SpellCastContext), FollowsUser, Release.SecondsLeft));
            }

            return Release;
        }

        // In an action fight, a creature gives its foes at least this long to leave a harmful area before it goes off, even with a body that has no gesture for it.
        private float GetAreaNoticeSeconds(PlayerCharacter SpellUser, LifeSimSpellCastContext SpellCastContext)
        {
            bool IsHarmful = SpellCastContext.Defense != Spell.Defenses.None && CastableSpell.HasArea(SpellCastContext.Area);
            if (!RealTime || !IsHarmful || ActionCombat.IsPlayed(SpellUser))
            {
                return 0f;
            }

            return AreaNoticeSeconds;
        }

        // An action that isn't a spell and that tosses its target, or batters a creature its user holds, which resists with its Fortitude.
        private static bool ThrowsTargetAbout(LifeSimSpellCastContext SpellCastContext)
        {
            if (!SpellCastContext.CastSpell.IsAction() || SpellCastContext.CastSpell.TargetType == Spell.TargetTypes.None)
            {
                return false;
            }

            foreach (SpellForcedMovement TargetMovement in SpellCastContext.Outcome.ListForcedMovement)
            {
                if (TargetMovement.Direction == SpellForcedMovement.Directions.TossChosenBySpellUser)
                {
                    return true;
                }
            }

            return SpellCastContext.Defense == Spell.Defenses.Fortitude;
        }

        // The creature turns to the target of its maneuver and makes the motion of it. Returns the moment it reaches the target: at once
        // for a maneuver without a motion. A body that walks, falls, swims or sits keeps its motion.
        public StrikeContact StartManeuverMotion(PlayerCharacter ManeuverUser, ManeuverMotion Motion, PlayerCharacter Target)
        {
            if (Motion == null || !JumpMotion.UsesGroundBody(ManeuverUser) || ManeuverUser.Movement.CurrentPose == Pose.MidAir || IsMoving(ManeuverUser))
            {
                return new StrikeContact(0d);
            }

            if (Target != null && Target != ManeuverUser)
            {
                FaceStrikeTarget(ManeuverUser, Target);
            }

            float ContactSeconds = ManeuverUser.Animation.PlayManeuver(Motion);
            StrikeContact Contact = new StrikeContact(ContactSeconds);
            ListStrikeContact.Add(Contact);
            return Contact;
        }

        // The maneuver took effect: a hand that took hold of its target keeps it, and one that moves its target waits on it while its player chooses where to.
        public void FollowManeuverResult(PlayerCharacter ManeuverUser, ManeuverMotion Motion, PlayerCharacter Target)
        {
            if (Motion == null || Target == null)
            {
                return;
            }

            if (Target.Combat.IsHeldByHand(ManeuverUser))
            {
                ManeuverUser.Animation.KeepManeuverGrip(Motion);
            }

            if (!RealTime && PendingDisplacement != null && PendingDisplacement.Chooser == ManeuverUser)
            {
                HeldManeuverUser = ManeuverUser;
                ManeuverUser.Animation.HoldManeuver();
            }
        }

        private void ReleaseHeldManeuver()
        {
            if (HeldManeuverUser != null && PendingDisplacement == null)
            {
                HeldManeuverUser.Animation.ResumeManeuver();
                HeldManeuverUser = null;
            }
        }

        // In real time the creatures go on moving while a blow is on its way. Why it reaches nobody: its user or its target fell meanwhile, or the target of a melee one moved out of its
        // reach. What helps a friend, as first aid or a healing, is not lost on one that fell: that is when it is needed. Empty when it lands, as every blow of a fight in turns.
        // Attack: null for bare hands. StartingDistance: how far the target stood as the blow started, which can be more than the reach of the attack, as for a Strike that stretches.
        public string GetLostBlowReason(PlayerCharacter BlowUser, PlayerCharacter Target, Weapon Attack, bool IsRanged, float StartingDistance)
        {
            if (!RealTime)
            {
                return string.Empty;
            }

            if (BlowUser.CurrentHP <= 0)
            {
                return "lost, its user fell first.";
            }

            bool IsAgainstFoe = Fight.Relations.IsEnemy(BlowUser, Target);
            if (Target.CurrentHP <= 0 && (IsAgainstFoe || Target.Combat.Dead))
            {
                return "lost, its target had already fallen.";
            }

            if (Action.GetFighter(BlowUser).IsReleaseLost)
            {
                return "lost, its user was thrown off its balance.";
            }

            if (IsAgainstFoe && Action.GetFighter(Target).IsEvading())
            {
                return "dodged.";
            }

            float Reach = Math.Max(GetMeleeReachUnits(BlowUser, Target, Attack), StartingDistance) + PracticeMath.ToUnits(DodgeMarginFeet);
            if (!IsRanged && CombatFrame.Distance(BlowUser, Target) > Reach)
            {
                return "missed, its target moved out of reach.";
            }

            return string.Empty;
        }

        public static CombatLogLine CreateLostBlowLine(PlayerCharacter BlowUser, string BlowName, PlayerCharacter Target, string LostBlowReason)
        {
            return new CombatLogLine().AddCombatant(BlowUser).AddText(" used ").AddAction(BlowName).AddText(" on ").AddCombatant(Target).AddText(": " + LostBlowReason);
        }

        // The attacker turns to the target it strikes. In real time, its body already comes around to it as it performs its attack (ActionFighter).
        public static void FaceStrikeTarget(PlayerCharacter Character, PlayerCharacter Target)
        {
            if (Character.Combat.CombatEncounter != null && Character.Combat.CombatEncounter.RealTime)
            {
                return;
            }

            FacePoint(Character, CombatFrame.PositionSeenBy(Character, Target));
        }

        // The character turns to a point in the frame of its chunk, such as a space it strikes.
        public static void FacePoint(PlayerCharacter Character, Vector3 Point)
        {
            Vector3 Direction = Point - Character.Position;
            if (Direction.X * Direction.X + Direction.Y * Direction.Y <= 0.0001f)
            {
                return;
            }

            Character.RotationMatrix = Matrix.CreateRotationY(MathF.Atan2(Direction.X, Direction.Y));
        }

        public static bool CanUseStrikePair(PlayerCharacter Character, int ActionCost, UnarmedStrikePair Pair)
        {
            return Pair != null && Pair.Attack != null && Character.Combat.AllowsStrike(Pair.Attack) && Character.Combat.ActionsLeft >= ActionCost
                && (!Pair.Flourish || !Character.Combat.FlourishUsed);
        }

        /// <summary>
        /// The melee weapon in hand that can replace the unarmed Strikes of the pair, or null.
        /// </summary>
        public static Weapon GetEquippedMeleeStrikePairWeapon(PlayerCharacter Character, UnarmedStrikePair BasePair)
        {
            if (!BasePair.AllowsEquippedWeapon)
            {
                return null;
            }

            return Character.Combat.GetEquippedMeleeStrikeSubstitution();
        }

        /// <summary>
        /// The pair the character strikes with now. The equipped melee weapon replaces the unarmed attack unless the base pair is asked for, then the attack of the active stance does.
        /// Null when the active stance only gives a ranged attack the pair cannot use.
        /// </summary>
        public static UnarmedStrikePair GetStrikePair(PlayerCharacter Character, UnarmedStrikePair BasePair, bool UseBasePair)
        {
            if (!UseBasePair)
            {
                Weapon Equipped = GetEquippedMeleeStrikePairWeapon(Character, BasePair);
                if (Equipped != null)
                {
                    return new UnarmedStrikePair(Equipped, BasePair.Flourish, BasePair.AllowsEquippedWeapon, string.Empty, string.Empty);
                }
            }

            CombatStance Stance = Character.Combat.GetActiveStance();
            if (Stance == null)
            {
                return BasePair;
            }

            Weapon StanceAttack = Stance.GetStrikeWeapon(Character);
            if (StanceAttack == null || Stance.GetSecondWeapon(Character) != null)
            {
                return BasePair;
            }

            if (StanceAttack.WeaponType == Weapon.WeaponTypes.Range)
            {
                if ((!BasePair.AllowsEquippedWeapon && StanceAttack.WeaponCategory != Weapon.WeaponCategories.Unarmed) || StanceAttack.Reload != 0)
                {
                    return null;
                }

                return new UnarmedStrikePair(StanceAttack, BasePair.Flourish, BasePair.AllowsEquippedWeapon, string.Empty, string.Empty);
            }

            return new UnarmedStrikePair(StanceAttack, BasePair.Flourish, BasePair.AllowsEquippedWeapon, BasePair.AnimationClip, BasePair.AnimationTimelinePath);
        }

        public bool UseStance(PlayerCharacter Character, CharacterCapability Capability)
        {
            if (!CanAct(Character) || !HasEncounterCapability(Character, Capability) || !CanEnterStance(Character, Capability))
            {
                Fight.LastResult = "Cannot use this action now.";
                return false;
            }

            EnterStance(Character, Capability, Character.Combat.GetDiscountedActionCost(Capability), true);
            return true;
        }

        /// <summary>
        /// True when the character can now enter a stance through another capability, which pays its own cost in place of the cost of the stance.
        /// </summary>
        public bool CanPayForStance(PlayerCharacter Character, CharacterCapability PayingCapability)
        {
            return CanAct(Character) && HasEncounterCapability(Character, PayingCapability) && !Character.Combat.EnteredStanceThisTurn
                && Character.Combat.ActionsLeft >= PayingCapability.ActionCost;
        }

        /// <summary>
        /// Enters a stance through another capability: that capability pays its own cost and a stance cast as a focus spell spends no Focus Point.
        /// </summary>
        public bool UseStanceWithoutFocusPoint(PlayerCharacter Character, CharacterCapability PayingCapability, CharacterCapability StanceCapability)
        {
            if (!CanPayForStance(Character, PayingCapability) || !GetEnterableStances(Character, false).Contains(StanceCapability))
            {
                Fight.LastResult = "That stance is no longer available.";
                return false;
            }

            if (PayingCapability.ActionCost == 0 && IsHoldingAirEndpoint(Character))
            {
                Fight.GetAct(Character).HeldAirEndpoint.UsedFreeAction = true;
            }

            EnterStance(Character, StanceCapability, PayingCapability.ActionCost, false);
            return true;
        }

        private void EnterStance(PlayerCharacter Character, CharacterCapability Capability, int Cost, bool SpendsFocusPoint)
        {
            CombatStance Stance = Character.Combat.GetKnownStance(Capability);
            CreatureAction StanceAction;
            if (Stance.StanceSpell == null)
            {
                Character.Combat.SpendEncounterActions(Cost);
                StanceAction = new CreatureAction(Fight, Character, CreatureAction.Kinds.Other, CreatureAction.Scopes.Whole, Capability, null);
            }
            else
            {
                Stance.StanceSpell.PayWithoutRoll(Cost, SpendsFocusPoint);
                StanceAction = Stance.StanceSpell.CreateCastActionWithoutFoe();
            }

            // One stance action a turn, even one its start wastes.
            Character.Combat.EnteredStanceThisTurn = true;
            Fight.StartSequence(new EncounterStanceEntry(this, Character, Capability, StanceAction), Character);
        }

        public void ActivateStanceUseSkills(PlayerCharacter Character, CharacterCapability Capability)
        {
            LifeSimBattleContext BattleContext = LifeSimCharacterParams.GlobalParams.BattleContext;
            foreach (BaseAutomaticSkill ActiveSkill in Character.GetTraitSkills())
            {
                BattleContext.Self = Character;
                BattleContext.Opponent = null;
                BattleContext.Roll = null;
                BattleContext.Fight = Fight;
                BattleContext.UsedCapability = Capability;
                ActiveSkill.AddSkillEffectsToTarget(LifeSimRequirement.AfterStanceUseRequirementName);
            }
        }

        internal void OfferTemporaryHitPoints(PlayerCharacter Recipient, int Amount, string Source, bool ExpiresAtTurnStart)
        {
            PendingTemporaryHitPoints.Enqueue(new TemporaryHitPointOffer(Recipient, Amount, Source, ExpiresAtTurnStart));
        }

        internal TemporaryHitPointOffer GetTemporaryHitPointOffer()
        {
            if (!Ended && PendingTemporaryHitPoints.Count > 0)
            {
                return PendingTemporaryHitPoints.Peek();
            }
            return null;
        }

        internal void ChooseTemporaryHitPoints(PlayerCharacter Recipient, bool AcceptOffer)
        {
            TemporaryHitPointOffer Offer = GetTemporaryHitPointOffer();
            if (Offer == null || Offer.Recipient != Recipient)
            {
                return;
            }
            if (AcceptOffer)
            {
                Recipient.Combat.SetTemporaryHitPoints(Offer.Amount, Offer.ExpiresAtTurnStart);
            }
            PendingTemporaryHitPoints.Dequeue();
            if (Fight.Active == null && !Fight.IsComplete)
            {
                ContinueInitiative();
            }
        }

        public static bool CanEnterStance(PlayerCharacter Character, CharacterCapability Capability)
        {
            CombatStance Stance = Character.Combat.GetKnownStance(Capability);

            return Stance != null && !Character.Combat.EnteredStanceThisTurn && Character.Combat.ActionsLeft >= Character.Combat.GetDiscountedActionCost(Capability)
                && CanEnterStance(Character, Stance, true);
        }

        private static bool CanEnterStance(PlayerCharacter Character, CombatStance Stance, bool SpendsFocusPoint)
        {
            return Stance != null && Character.Combat.GetActiveStance() != Stance && Stance.CanMaintain(Character)
                && (Stance.StanceSpell == null || Stance.StanceSpell.CanCast(SpendsFocusPoint));
        }

        public bool DismissStance(PlayerCharacter Character)
        {
            if (!CanAct(Character) || Character.Combat.ActionsLeft < 1 || Character.Combat.GetActiveStance() == null || !Fight.AllowsOtherAction(Character))
            {
                Fight.LastResult = "Cannot dismiss a stance now.";
                return false;
            }

            Character.Combat.SpendEncounterActions(1);
            Fight.StartAction(CreatureAction.CreateConcentration(Character, "Dismiss"), new EncounterStanceDismissal(Fight, Character));
            return true;
        }

        /// <summary>
        /// One Strike with the unarmed attack of a capability, for the cost of the capability.
        /// </summary>
        public bool UseUnarmedStrike(PlayerCharacter Character, CharacterCapability Capability, Weapon Attack, PlayerCharacter Target, bool UseLethalDamage)
        {
            if (!CanAct(Character) || !HasEncounterCapability(Character, Capability) || Capability.ActionCost == 0 || Character.Combat.ActionsLeft < Capability.ActionCost)
            {
                Fight.LastResult = "Cannot use this action now.";
                return false;
            }

            if (!IsStrikeTarget(Character, Target, Attack))
            {
                Fight.LastResult = "Choose a hostile target within unarmed reach.";
                return false;
            }

            return MakeSwungStrike(Character, Target, Attack, Capability.ActionCost, Capability.Name, new StrikeChoice(UseLethalDamage, string.Empty), false);
        }

        /// <summary>
        /// The capabilities the character can use in the encounter: its own, then the shared ones and those of its weapon it does not already have.
        /// </summary>
        public List<CharacterCapability> GetCapabilitiesInEncounter(PlayerCharacter Character)
        {
            List<CharacterCapability> ListCharacterCapability = new List<CharacterCapability>(Character.GetEncounterCapabilities());
            List<CharacterCapability> ListCapability = new List<CharacterCapability>();
            foreach (CharacterCapability OwnCapability in ListCharacterCapability)
            {
                if (OwnCapability != null)
                {
                    ListCapability.Add(OwnCapability);
                }
            }

            AddCapabilitiesNotKnown(ListCapability, ListSharedCapability, ListCharacterCapability);
            foreach (Weapon UsedWeapon in GetWeaponsInUse(Character))
            {
                // Its traits can give some.
                UsedWeapon.EnsureTraits();
                if (UsedWeapon.ArrayCapability != null)
                {
                    AddCapabilitiesNotKnown(ListCapability, UsedWeapon.ArrayCapability, new List<CharacterCapability>(ListCapability));
                }
            }

            // Each carried item gives its own capabilities, such as every scroll casting the spell it holds.
            Character.Inventory.CopyCarriedItemCapabilities(ListCapability);
            for (int C = ListCapability.Count - 1; C >= 0; C--)
            {
                if (!Fight.AllowsCapabilityAction(Character, ListCapability[C]))
                {
                    ListCapability.RemoveAt(C);
                }
            }

            return ListCapability;
        }

        // True when the character has a capability with the trait and the cost that it could use now if it had the actions for it: it is checked as if it had them. The
        // moment that asks keeps its own creatures.
        public bool HasUsableCapability(PlayerCharacter Character, string TraitPath, int ActionCost)
        {
            LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
            LifeSimBattleContext BattleContext = Params.BattleContext;
            PlayerCharacter MomentSelf = BattleContext.Self;
            PlayerCharacter MomentOpponent = BattleContext.Opponent;
            StrikeRoll MomentRoll = BattleContext.Roll;
            int ActionsLeft = Character.Combat.ActionsLeft;
            Params.SpellCasts.BeginNestedCast();
            Character.Combat.ActionsLeft = ActionCost;
            bool IsUsable = false;
            foreach (CharacterCapability ActiveCapability in GetCapabilitiesInEncounter(Character))
            {
                if (!IsUsable && ActiveCapability.ActionCost == ActionCost && ActiveCapability.HasTraitAsset(TraitPath))
                {
                    IsUsable = CanActivateCapability(Character, ActiveCapability);
                }
            }

            Character.Combat.ActionsLeft = ActionsLeft;
            Params.SpellCasts.EndNestedCast();
            BattleContext.Self = MomentSelf;
            BattleContext.Opponent = MomentOpponent;
            BattleContext.Roll = MomentRoll;
            return IsUsable;
        }

        private static bool CanActivateCapability(PlayerCharacter Character, CharacterCapability ActiveCapability)
        {
            ActiveCapability.Init(Character.SharedMapContex);
            foreach (ActionEffect ActiveEffect in ActiveCapability.ListActionEffect)
            {
                if (ActiveEffect.CanActivate(ActiveCapability))
                {
                    return true;
                }
            }

            return false;
        }

        // A minion of the master that the master can command now, while the master is not in the middle of an action, or null.
        public PlayerCharacter GetCommandableMinion(PlayerCharacter Master)
        {
            if (!CanAct(Master) || IsInActivity(Master))
            {
                return null;
            }

            return Fight.GetCommandableMinion(Master);
        }

        // The master spends the actions of its command and gives the minion the hand, with the actions the command grants.
        public bool CommandMinion(PlayerCharacter Master, CharacterCapability Command, int MinionActions)
        {
            int ActionCost = Master.Combat.GetDiscountedActionCost(Command);
            PlayerCharacter Minion = GetCommandableMinion(Master);
            if (Minion == null || Master.Combat.ActionsLeft < ActionCost)
            {
                Fight.LastResult = "No minion to command now.";
                return false;
            }

            Master.Combat.SpendEncounterActions(ActionCost);
            Fight.Report(new CombatLogLine().AddCombatant(Master).AddText(" used ").AddAction(Command.Name).AddText(" on ").AddCombatant(Minion).AddText("."));
            CreatureAction CommandAction = new CreatureAction(Fight, Master, CreatureAction.Kinds.Other, CreatureAction.Scopes.Whole, Command, null);
            Fight.StartAction(CommandAction, new EncounterMinionCommand(Fight, Minion, MinionActions));
            return true;
        }

        // A minion of the master that would act now on its own, such as a mature animal companion, while the master is not in the middle of an action, or null.
        public PlayerCharacter GetUncommandedMinion(PlayerCharacter Master)
        {
            if (!CanAct(Master) || IsInActivity(Master))
            {
                return null;
            }

            return Fight.GetUncommandedMinion(Master);
        }

        // The minion takes the hand without being commanded; its master can no longer command it on this turn.
        public bool LetMinionAct(PlayerCharacter Master)
        {
            PlayerCharacter Minion = GetUncommandedMinion(Master);
            if (Minion == null)
            {
                Fight.LastResult = "No minion can act on its own now.";
                return false;
            }

            Fight.Report(new CombatLogLine().AddCombatant(Minion).AddText(" acts on its own."));
            Fight.LetMinionActUncommanded(Minion);
            return true;
        }

        // The attack of a battle form or the weapon in the main hand, then the one in the other hand.
        private static List<Weapon> GetWeaponsInUse(PlayerCharacter Character)
        {
            List<Weapon> ListUsedWeapon = new List<Weapon>();
            if (Character.Combat.CurrentWeapon() != null)
            {
                ListUsedWeapon.Add(Character.Combat.CurrentWeapon());
            }

            if (!Character.BattleForm.HasForm() && Character.Combat.OtherWeapon != Character.Combat.Weapon && Character.Combat.IsHoldingWeapon(Character.Combat.OtherWeapon))
            {
                ListUsedWeapon.Add(Character.Combat.OtherWeapon);
            }

            return ListUsedWeapon;
        }

        private static void AddCapabilitiesNotKnown(List<CharacterCapability> ListCapability, IEnumerable<CharacterCapability> ListAddedCapability, List<CharacterCapability> ListCharacterCapability)
        {
            foreach (CharacterCapability AddedCapability in ListAddedCapability)
            {
                if (AddedCapability != null && !IsKnownCapability(AddedCapability, ListCharacterCapability))
                {
                    ListCapability.Add(AddedCapability);
                }
            }
        }

        // Whether the character already has the capability, or one loaded from the same file.
        private static bool IsKnownCapability(CharacterCapability Capability, List<CharacterCapability> ListCharacterCapability)
        {
            foreach (CharacterCapability KnownCapability in ListCharacterCapability)
            {
                if (KnownCapability == Capability || (KnownCapability != null && Capability.RelativePath.Length > 0 && KnownCapability.RelativePath == Capability.RelativePath))
                {
                    return true;
                }
            }

            return false;
        }

        public bool HasEncounterCapability(PlayerCharacter Character, CharacterCapability Capability)
        {
            if (Capability == null)
            {
                return false;
            }

            if (ListSharedCapability.Contains(Capability))
            {
                return true;
            }

            foreach (CharacterCapability ActiveCapability in Character.GetEncounterCapabilities())
            {
                if (ActiveCapability == Capability)
                {
                    return true;
                }
            }

            if (Capability.SourceItem != null && Character.Inventory.CarriesItem(Capability.SourceItem))
            {
                return true;
            }

            foreach (Weapon UsedWeapon in GetWeaponsInUse(Character))
            {
                if (UsedWeapon.GivesCapability(Capability))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Two Strikes with the pair, each against its own target, for the cost of the capability.
        /// </summary>
        public bool UseStrikePair(PlayerCharacter Character, CharacterCapability Capability, UnarmedStrikePair Pair, PlayerCharacter FirstTarget, PlayerCharacter SecondTarget,
            bool FirstLethal, bool SecondLethal)
        {
            if (!CanAct(Character) || !HasEncounterCapability(Character, Capability) || !CanUseStrikePair(Character, Capability.ActionCost, Pair))
            {
                Fight.LastResult = "Cannot use this action now.";
                return false;
            }

            if (!IsStrikeTarget(Character, FirstTarget, Pair.Attack) || !IsStrikeTarget(Character, SecondTarget, Pair.Attack))
            {
                Fight.LastResult = "Choose a hostile target within range.";
                return false;
            }

            return BeginStrikePair(Character, FirstTarget, SecondTarget, Capability, Pair, Capability.ActionCost, FirstLethal, SecondLethal, null, null, Capability.RelativePath, null);
        }

        /// <summary>
        /// One Strike that delivers a spell, for the cost given, with the extra damage type chosen for it. The Strike spends the slot or Focus Point of the spell.
        /// </summary>
        public bool UseSpellStrike(PlayerCharacter Character, CharacterCapability Capability, CastableSpell StrikeSpell, Weapon Attack, int ActionCost, PlayerCharacter Target,
            bool UseLethalDamage, string DamageType)
        {
            if (!CanAct(Character) || !HasEncounterCapability(Character, Capability) || !StrikeSpell.CanCast() || Character.Combat.ActionsLeft < ActionCost)
            {
                Fight.LastResult = "Cannot use this action now.";
                return false;
            }

            if (!IsStrikeTarget(Character, Target, Attack))
            {
                Fight.LastResult = "Choose a hostile target within range.";
                return false;
            }

            LifeSimSpellCastContext SpellCastContext = StrikeSpell.Prepare(StrikeSpell.GetCastRank(), ActionCost, Target);
            StrikeAugmentation Augmentation = CastableSpell.CreateStrikeAugmentation(SpellCastContext, DamageType);
            return Fight.Strikes.MakeSpellStrike(Character, Target, Attack, RandomHelper.Next(20) + 1, ActionCost, Capability.Name, UseLethalDamage, Augmentation, StrikeSpell);
        }

        /// <summary>
        /// Two Strikes with the pair that deliver a spell, for the cost given, each with the extra damage type chosen for it. The pair spends the slot or Focus Point of the spell.
        /// The rules attached to the Strike pair at the path apply.
        /// </summary>
        public bool UseSpellStrikePair(PlayerCharacter Character, CharacterCapability Capability, CastableSpell StrikeSpell, UnarmedStrikePair Pair, int ActionCost,
            string StrikePairPath, PlayerCharacter FirstTarget, PlayerCharacter SecondTarget, bool FirstLethal, bool SecondLethal, string FirstDamageType, string SecondDamageType)
        {
            if (!CanAct(Character) || !HasEncounterCapability(Character, Capability) || !StrikeSpell.CanCast() || !CanUseStrikePair(Character, ActionCost, Pair))
            {
                Fight.LastResult = "Cannot use this action now.";
                return false;
            }

            if (!IsStrikeTarget(Character, FirstTarget, Pair.Attack) || !IsStrikeTarget(Character, SecondTarget, Pair.Attack))
            {
                Fight.LastResult = "Choose a hostile target within range.";
                return false;
            }

            LifeSimSpellCastContext SpellCastContext = StrikeSpell.Prepare(StrikeSpell.GetCastRank(), ActionCost, FirstTarget);
            StrikeAugmentation FirstAugmentation = CastableSpell.CreateStrikeAugmentation(SpellCastContext, FirstDamageType);
            StrikeAugmentation SecondAugmentation = CastableSpell.CreateStrikeAugmentation(SpellCastContext, SecondDamageType);
            return BeginStrikePair(Character, FirstTarget, SecondTarget, Capability, Pair, ActionCost, FirstLethal, SecondLethal, FirstAugmentation, SecondAugmentation, StrikePairPath,
                StrikeSpell);
        }

        /// <summary>
        /// Begins both Strikes of the pair. A pair that delivers a spell carries the spell's augmentations and spends the spell's slot or Focus Point; StrikeSpell is null otherwise.
        /// </summary>
        private bool BeginStrikePair(PlayerCharacter Character, PlayerCharacter FirstTarget, PlayerCharacter SecondTarget, CharacterCapability Capability, UnarmedStrikePair Pair,
            int ActionCost, bool FirstLethal, bool SecondLethal, StrikeAugmentation FirstAugmentation, StrikeAugmentation SecondAugmentation, string StrikePairPath,
            CastableSpell StrikeSpell)
        {
            UnarmedStrikePairPlayback Playback = null;
            if (Character.Animation.BodyModel != null && (!string.IsNullOrEmpty(Pair.AnimationClip) || !string.IsNullOrEmpty(Pair.AnimationTimelinePath)))
            {
                Playback = UnarmedStrikePairPlayback.Prepare(Character, FirstTarget, SecondTarget, Pair);
                if (Playback == null)
                {
                    Fight.LastResult = "Cannot use " + Capability.Name + ". Check its animation clip and two Strike Contact markers.";
                    return false;
                }
            }

            int FirstNatural = RandomHelper.Next(20) + 1;
            int SecondNatural = RandomHelper.Next(20) + 1;
            EncounterStrikePair Strikes;
            // Its Strikes are the hostile actions.
            CreatureAction PairAction;
            if (StrikeSpell == null)
            {
                PairAction = new CreatureAction(Fight, Character, CreatureAction.Kinds.Other, CreatureAction.Scopes.Whole, Capability, null);
                Strikes = Fight.Actions.BeginUnarmedStrikePair(Character, FirstTarget, SecondTarget, Pair, Capability.Name, ActionCost,
                    FirstNatural, SecondNatural, 0, 0, FirstLethal, SecondLethal, StrikePairPath);
            }
            else
            {
                PairAction = StrikeSpell.CreateCastActionWithoutFoe();
                Strikes = Fight.Actions.BeginAugmentedStrikePair(Character, FirstTarget, SecondTarget, Pair, Capability.Name, ActionCost, FirstNatural, SecondNatural, 0, 0,
                    FirstLethal, SecondLethal, FirstAugmentation, SecondAugmentation, StrikePairPath, StrikeSpell.CastSpell.ListTraitsRelativePath);
            }
            if (Strikes == null)
            {
                return false;
            }
            if (StrikeSpell != null)
            {
                StrikeSpell.SpendCastResource(StrikeSpell.GetCastRank());
            }

            if (Playback == null)
            {
                Fight.StartAction(PairAction, new EncounterStrikePairContacts(Strikes, FirstTarget, SecondTarget));
            }
            else
            {
                Fight.StartAction(PairAction, new EncounterStrikePairPlaybackStart(this, Character, Capability.Name, Strikes, Playback));
            }

            return true;
        }

        public void StartStrikePairPlayback(UnarmedStrikePairPlayback Playback, EncounterStrikePair Strikes)
        {
            Playback.Begin(Strikes);
            Fight.PlayedAct.ActiveStrikePair = Playback;
        }

        public bool IsStrikeTarget(PlayerCharacter Character, PlayerCharacter Target, Weapon Attack)
        {
            return IsStrikeTarget(Character, Target, Attack, new StrikeChoice());
        }

        public bool IsStrikeTarget(PlayerCharacter Character, PlayerCharacter Target, Weapon Attack, StrikeChoice Choice)
        {
            return Target != null && Attack != null && IsStrikeTargetWithin(Character, Target, Attack, Attack.IsRangedStrike(Choice), GetStrikeReachUnits(Character, Target, Attack, Choice));
        }

        // ReachUnits: the farthest the target's center can be, for a Strike that doesn't reach as far as its weapon does, as one a spell has its user make.
        public bool IsStrikeTargetWithin(PlayerCharacter Character, PlayerCharacter Target, Weapon Attack, bool IsRanged, float ReachUnits)
        {
            if (!Character.Combat.AllowsStrike(Attack) || !Fight.Bodies.Contains(Target) || Target.CurrentHP <= 0 || !EncounterAwareness.CanTarget(Fight, Character, Target))
            {
                return false;
            }
            if (!Fight.Relations.IsHostile(Character, Target) || ConditionRules.ForbidsHostileActionAgainst(Character, Target) || Target.ActiveSpells.BarsAttacksOf(Character)
                || CombatFrame.Distance(Character, Target) > ReachUnits)
            {
                return false;
            }

            // A ranged Strike needs a clear line through the world and the barriers; a melee one, no barrier that stops effects between them.
            if (IsRanged)
            {
                return !Fight.GetRangedCover(Character, Target).Blocked;
            }

            return !Fight.IsEffectBlockedByBarrier(Character, Target);
        }

        // The farthest the target's center can be for the Strike.
        public float GetStrikeReachUnits(PlayerCharacter Character, PlayerCharacter Target, Weapon Attack)
        {
            return GetStrikeReachUnits(Character, Target, Attack, new StrikeChoice());
        }

        public float GetStrikeReachUnits(PlayerCharacter Character, PlayerCharacter Target, Weapon Attack, StrikeChoice Choice)
        {
            if (Attack.IsRangedStrike(Choice))
            {
                return GetStrikeRange(Character, Attack, Choice);
            }

            return GetMeleeReachUnits(Character, Target, Attack);
        }

        // The farthest the target's center can be for a melee Strike, or for what the character does with its bare hands when the attack is null. The reach counts from the edge of the attacker's space to the edge of the target's,
        // which a creature larger than Medium extends, and it takes in the creatures diagonal to the attacker.
        // The margin keeps a target exactly at the reach within it despite rounding.
        public static float GetMeleeReachUnits(PlayerCharacter Character, PlayerCharacter Target, Weapon Attack)
        {
            return GetReachUnits(Character, Target, MeleeReach.GetFeet(Character, Attack));
        }

        // The distance between the centers of two creatures within the reach of one, as a reach is counted: larger spaces add to it, and a diagonal neighbor
        // of a Medium creature is within 5 feet.
        public static float GetReachUnits(PlayerCharacter Character, PlayerCharacter Target, float ReachFeet)
        {
            float Range = PracticeMath.ToUnits(ReachFeet) + .01f;
            float MediumRadius = PracticeMath.ToUnits(2.5f);
            float LargerSpace = Math.Max(0f, Character.CreatureSize.GetSpaceRadiusUnits() - MediumRadius) + Math.Max(0f, Target.CreatureSize.GetSpaceRadiusUnits() - MediumRadius);
            return Range + LargerSpace + PracticeMath.ToUnits(DiagonalReachFeet);
        }

        // How far from the center of the creature's space the center of another stands within an emanation of that size: an emanation starts from the edges of the
        // space, and a 5-foot one takes in the creatures diagonal to its source.
        public static float GetEmanationUnits(PlayerCharacter EmanationSource, float RadiusFeet)
        {
            float LargerSpace = Math.Max(0f, EmanationSource.CreatureSize.GetSpaceRadiusUnits() - PracticeMath.ToUnits(2.5f));
            return PracticeMath.ToUnits(RadiusFeet + DiagonalReachFeet) + LargerSpace;
        }

        // True when a Medium creature standing on the point, in the frame of the character's chunk, would be within the Strike's reach or range:
        // a ranged Strike also needs a clear line to it.
        public bool IsSpaceWithinStrikeReach(PlayerCharacter Character, Weapon Attack, Vector3 Point, StrikeChoice Choice)
        {
            Vector3 Offset = Point - Character.Position;
            Offset.Z = 0f;
            float Range = GetStrikeRange(Character, Attack, Choice);
            if (Attack.IsRangedStrike(Choice))
            {
                return Offset.Length() <= Range && RangedCover.HasClearSight(Character, Point);
            }

            float LargerSpace = Math.Max(0f, Character.CreatureSize.GetSpaceRadiusUnits() - PracticeMath.ToUnits(2.5f));
            return Offset.Length() <= Range + LargerSpace + PracticeMath.ToUnits(DiagonalReachFeet);
        }

        public float GetStrikeRange(PlayerCharacter Character, Weapon Attack)
        {
            return GetStrikeRange(Character, Attack, new StrikeChoice());
        }

        public float GetStrikeRange(PlayerCharacter Character, Weapon Attack, StrikeChoice Choice)
        {
            if (Choice.ThrowsWeapon)
            {
                return PracticeMath.MaximumRangeUnits(WeaponThrow.GetRangeFeet(Character, Attack), Character.Combat.FarShot);
            }

            if (Attack.WeaponType == Weapon.WeaponTypes.Range)
            {
                Attack.EnsureTraits();
                if (Attack.MaximumStrikeRangeFeet > 0f)
                {
                    return PracticeMath.ToUnits(Attack.MaximumStrikeRangeFeet) + .01f;
                }
                return Fight.GetRangeIncrement(Character, Attack) * 6f;
            }
            // The margin keeps a target exactly at the reach within it despite rounding, as for a ranged weapon.
            return PracticeMath.ToUnits(MeleeReach.GetFeet(Character, Attack)) + .01f;
        }

        /// <summary>
        /// The weapon of a basic Strike: the attack of the active stance, the weapon in hand, then the unarmed attack of the character.
        /// </summary>
        // The first attack of the character's battle form, otherwise the strike of its stance, its weapon or its unarmed attack.
        public static Weapon GetEncounterStrikeWeapon(PlayerCharacter Character)
        {
            if (Character.BattleForm.HasForm())
            {
                return Character.Combat.CurrentWeapon();
            }

            CombatStance Stance = Character.Combat.GetActiveStance();
            if (Stance != null)
            {
                Weapon StanceAttack = Stance.GetStrikeWeapon(Character);
                if (StanceAttack != null)
                {
                    return StanceAttack;
                }
            }

            Weapon Attack = Character.Combat.CurrentWeapon();
            if (Attack != null)
            {
                return Attack;
            }

            return Character.Combat.UnarmedAttack;
        }

        /// <summary>
        /// The weapon the AI strikes the target with now, or null when none reaches it: its usual one, or a stronger attack of its body, as claws a spell gives.
        /// </summary>
        public Weapon GetAIStrikeWeapon(PlayerCharacter Character, PlayerCharacter Target)
        {
            Weapon StrongestAttack = GetAIUsualStrikeWeapon(Character, Target);
            foreach (Weapon BodyAttack in Character.UnarmedAttacks.GetAIWeapons())
            {
                if (IsStrikeTarget(Character, Target, BodyAttack) && SpellStrikeEstimate.IsStrongerAIAttack(Fight, Character, BodyAttack, StrongestAttack, Target))
                {
                    StrongestAttack = BodyAttack;
                }
            }

            return StrongestAttack;
        }

        // The attack of a stance, a form or the bare hands is used as it is. Among the weapons in hand, a melee weapon that reaches comes first, then a ranged weapon
        // within its first range increment.
        private Weapon GetAIUsualStrikeWeapon(PlayerCharacter Character, PlayerCharacter Target)
        {
            List<Weapon> ListHeldWeapon = GetReadyWeapons(Character);
            Weapon EncounterWeapon = GetEncounterStrikeWeapon(Character);
            if (!ListHeldWeapon.Contains(EncounterWeapon))
            {
                if (IsStrikeTarget(Character, Target, EncounterWeapon))
                {
                    return EncounterWeapon;
                }

                return null;
            }

            // Of a pair of the same weapon, one that hasn't attacked yet this turn comes first, as the second of twin blades.
            Weapon MeleeWeapon = null;
            foreach (Weapon HeldWeapon in ListHeldWeapon)
            {
                if (HeldWeapon.WeaponType == Weapon.WeaponTypes.Range || !IsStrikeTarget(Character, Target, HeldWeapon))
                {
                    continue;
                }

                if (MeleeWeapon == null || (HeldWeapon.IsSameTypeAs(MeleeWeapon) && Character.Combat.HasAttackedWith(MeleeWeapon) && !Character.Combat.HasAttackedWith(HeldWeapon)))
                {
                    MeleeWeapon = HeldWeapon;
                }
            }

            if (MeleeWeapon != null)
            {
                return MeleeWeapon;
            }

            foreach (Weapon HeldWeapon in ListHeldWeapon)
            {
                if (HeldWeapon.WeaponType == Weapon.WeaponTypes.Range && IsStrikeTarget(Character, Target, HeldWeapon)
                    && CombatFrame.Distance(Character, Target) <= Fight.GetRangeIncrement(Character, HeldWeapon) && WeaponLoading.CanFireAgain(Fight, Character, HeldWeapon))
                {
                    return HeldWeapon;
                }
            }

            return null;
        }

        // The weapons the character can Strike with now, without one it carries out of its hands: a creature uses all its printed strikes.
        private static List<Weapon> GetReadyWeapons(PlayerCharacter Character)
        {
            List<Weapon> ListReadyWeapon = FightRoll.WeaponsOf(Character);
            foreach (Weapon PutAwayWeapon in CarriedWeapons.GetPutAwayWeapons(Character))
            {
                ListReadyWeapon.Remove(PutAwayWeapon);
            }

            return ListReadyWeapon;
        }

        /// <summary>
        /// The weapon the AI moves into position for when nothing reaches its target: its usual one, or a stronger attack of its body than a melee weapon.
        /// </summary>
        public Weapon GetAIApproachWeapon(PlayerCharacter Character)
        {
            Weapon ApproachWeapon = GetAIUsualApproachWeapon(Character);
            if (ApproachWeapon != null && ApproachWeapon.WeaponType == Weapon.WeaponTypes.Range)
            {
                return ApproachWeapon;
            }

            return SpellStrikeEstimate.GetAIStrongestAttack(Fight, Character, ApproachWeapon, null);
        }

        // The weapon in hand with the best attack bonus, a ranged weapon on a tie because it strikes from farther. The attack of a stance, a form or the bare hands is
        // used as it is. One that can't be loaded again is left for another.
        private Weapon GetAIUsualApproachWeapon(PlayerCharacter Character)
        {
            List<Weapon> ListHeldWeapon = GetReadyWeapons(Character);
            Weapon EncounterWeapon = GetEncounterStrikeWeapon(Character);
            if (!ListHeldWeapon.Contains(EncounterWeapon))
            {
                return EncounterWeapon;
            }

            Weapon ApproachWeapon = EncounterWeapon;
            int BestAttackBonus = PracticeMath.AttackBonus(Character, EncounterWeapon);
            if (!WeaponLoading.CanFireAgain(Fight, Character, EncounterWeapon))
            {
                BestAttackBonus = int.MinValue;
            }

            foreach (Weapon HeldWeapon in ListHeldWeapon)
            {
                if (!WeaponLoading.CanFireAgain(Fight, Character, HeldWeapon))
                {
                    continue;
                }

                int HeldAttackBonus = PracticeMath.AttackBonus(Character, HeldWeapon);
                if (HeldAttackBonus > BestAttackBonus || (HeldAttackBonus == BestAttackBonus && HeldWeapon.WeaponType == Weapon.WeaponTypes.Range))
                {
                    ApproachWeapon = HeldWeapon;
                    BestAttackBonus = HeldAttackBonus;
                }
            }

            return ApproachWeapon;
        }

        internal bool HasNonlethalStrike(PlayerCharacter Character)
        {
            return IsNonlethalAttack(Character, GetEncounterStrikeWeapon(Character));
        }

        internal bool HasCriticalSpecialization(PlayerCharacter Character)
        {
            return HasCriticalSpecialization(Character, GetEncounterStrikeWeapon(Character)) || HasCriticalSpecialization(Character, Character.Combat.UnarmedAttack);
        }

        private bool HasCriticalSpecialization(PlayerCharacter Character, Weapon Attack)
        {
            if (Attack == null || Character.ActiveSpells.ForcesLethalStrikes())
            {
                return false;
            }

            Attack.EnsureTraits();
            StrikeRoll Roll = PracticeMath.Prepare(Character, Attack, 0, 0, false, 0f);
            // Some characters only have it against an off-guard target.
            Roll.OffGuard = true;
            FightRoll.PlayStrikeMoment(Fight, null, Roll, LifeSimRequirement.BeforeStrikeRollRequirementName);
            return Roll.CriticalSpecializationAvailable;
        }

        public static bool IsNonlethalAttack(PlayerCharacter Character, Weapon Attack)
        {
            if (Attack == null)
            {
                return false;
            }

            Attack.EnsureTraits();
            StrikeRoll Roll = PracticeMath.Prepare(Character, Attack, 0, 0, false, 0f);
            FightRoll.RunTraits(Attack.ListTraits, Roll);
            return Roll.NonlethalStrike;
        }

        // In turns, a guard is a shield that goes up. In real time a weapon parries too.
        public bool CanGuard(PlayerCharacter Character)
        {
            if (!CanAct(Character))
            {
                return false;
            }

            if (RealTime)
            {
                Weapon GuardWeapon = ActionMoveset.GetWeapon(Character);
                return ShieldBlock.HasShieldToRaise(Character) || (Character.Combat.IsHoldingWeapon(GuardWeapon) && GuardWeapon.WeaponType != Weapon.WeaponTypes.Range);
            }

            return !Character.Combat.RaisedShield && Character.Combat.ActionsLeft > 0 && ShieldBlock.HasShieldToRaise(Character);
        }

        public bool StartGuard(PlayerCharacter Character)
        {
            if (!CanGuard(Character))
            {
                Fight.LastResult = "Cannot guard now.";
                return false;
            }

            // Its body does it (ActionBrain).
            if (RealTime)
            {
                Action.GetBrain(Character).OrderGuard();
                return true;
            }

            return TryRaiseShield(Character);
        }

        public bool TryRaiseShield(PlayerCharacter Character)
        {
            if (!CanAct(Character) || Character.Combat.ActionsLeft < 1 || !Fight.AllowsOtherAction(Character))
            {
                Fight.LastResult = "Cannot Raise a Shield now.";
                return false;
            }

            int Before = Character.Combat.ActionsLeft;
            Fight.RaiseShield(Character);
            return Character.Combat.ActionsLeft < Before;
        }

        internal PlayerCharacter GetTurnEndConditionChooser()
        {
            if (!Ended && TurnEndConditionChooser == Fight.Active)
            {
                return TurnEndConditionChooser;
            }
            return null;
        }

        // The conditions the skills of the character let it end as its turn ends. OfferName is the name of the first skill that offers one, empty when none does.
        internal List<ActiveCondition> GetTurnEndConditions(PlayerCharacter Character, out string OfferName)
        {
            List<ActiveCondition> ListCondition = new List<ActiveCondition>();
            OfferName = string.Empty;
            if (Character.CurrentHP <= 0 || Character.Combat.PreventsActions() || Character.Combat.WaitsForActionRecovery())
            {
                return ListCondition;
            }

            LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
            List<ActiveCondition> ListEndableCondition = Params.TurnEndContext.ListEndableCondition;
            ListEndableCondition.Clear();
            foreach (BaseAutomaticSkill TraitSkill in Character.GetTraitSkills())
            {
                Params.BattleContext.Self = Character;
                Params.BattleContext.Opponent = null;
                Params.BattleContext.Roll = null;
                Params.BattleContext.Fight = Fight;
                if (!TraitSkill.CanAddSkillEffectsToTarget(LifeSimRequirement.TurnEndRequirementName))
                {
                    continue;
                }

                TraitSkill.AddSkillEffectsToTarget(LifeSimRequirement.TurnEndRequirementName);
                if (OfferName.Length == 0 && ListEndableCondition.Count > 0)
                {
                    OfferName = TraitSkill.Description;
                }
            }

            foreach (ActiveCondition EndableCondition in ListEndableCondition)
            {
                if (EndableCondition.PersistentDamage == null && !ListCondition.Contains(EndableCondition))
                {
                    ListCondition.Add(EndableCondition);
                }
            }

            return ListCondition;
        }

        private static ActiveCondition ChooseTurnEndConditionAI(List<ActiveCondition> ListCondition)
        {
            ActiveCondition SelectedCondition = ListCondition[0];
            foreach (ActiveCondition EndableCondition in ListCondition)
            {
                int Priority = GetTurnEndConditionPriorityAI(EndableCondition);
                int SelectedPriority = GetTurnEndConditionPriorityAI(SelectedCondition);
                if (Priority > SelectedPriority || (Priority == SelectedPriority && (EndableCondition.Actions > SelectedCondition.Actions
                    || EndableCondition.Speed > SelectedCondition.Speed)))
                {
                    SelectedCondition = EndableCondition;
                }
            }

            return SelectedCondition;
        }

        // The AI first ends what costs it actions, then what keeps it in place, then what slows its Speed.
        private static int GetTurnEndConditionPriorityAI(ActiveCondition EndableCondition)
        {
            if (EndableCondition.Name == "Slowed" && EndableCondition.Actions > 0)
            {
                return 3;
            }

            if (BattleCondition.Listed(EndableCondition.Flag, "Immobilized"))
            {
                return 2;
            }

            return 1;
        }

        internal bool OfferTurnEndCondition(PlayerCharacter Character)
        {
            if (TurnEndConditionChooser != null)
            {
                return true;
            }
            if (!HasHostilePair())
            {
                return false;
            }

            List<ActiveCondition> ListCondition = GetTurnEndConditions(Character, out string OfferName);
            if (ListCondition.Count == 0)
            {
                return false;
            }
            if (GetManualUser(Character) != null)
            {
                TurnEndConditionChooser = Character;
                return true;
            }

            Character.Combat.EndCondition(ChooseTurnEndConditionAI(ListCondition));
            return false;
        }

        internal bool ChooseTurnEndCondition(PlayerCharacter Character, ActiveCondition SelectedCondition)
        {
            if (Character == null || Character != GetTurnEndConditionChooser())
            {
                return false;
            }
            if (SelectedCondition != null)
            {
                if (!GetTurnEndConditions(Character, out string OfferName).Contains(SelectedCondition))
                {
                    Fight.LastResult = "That condition is no longer available.";
                    return false;
                }
                Character.Combat.EndCondition(SelectedCondition);
                Character.Logs.AddLog(Character.Name + " ends " + SelectedCondition.Name + ".");
            }

            TurnEndConditionChooser = null;
            Fight.CompleteTurn();
            return true;
        }

        public void EndTurn(PlayerCharacter Character)
        {
            // In real time there is no turn to end: a combatant whose action failed decides again.
            if (RealTime)
            {
                return;
            }

            if (!Ended && PendingDefensiveRoll.Count == 0 && !Fight.PlayedAct.IsWaiting() && PendingTemporaryHitPoints.Count == 0
                && StartTurnStanceChooser == null && TurnEndConditionChooser == null && Character == Fight.Acting && !IsMoving(Character) && !Character.Combat.ChoosingQuickenedActionLoss)
            {
                ClearDisplacementChoice();
                Fight.PlayedAct.ActiveActivity = null;
                if (Character.Combat.ActionsLeft > 0 || !GoesOnAfterLastAction(Character))
                {
                    EndActingTurn();
                }
            }
        }

        public bool HasMovementContest()
        {
            return Fight.PlayedAct.PendingMovementContest != null;
        }

        // The AI answers the contest at once. The mover stays where it is while a player chooses.
        public void AnswerMovementContest()
        {
            PlayerCharacter Chooser = GetMovementContestChooser();
            if (GetManualUser(Chooser) != null)
            {
                SetContestPosition(Fight.PlayedAct.PendingMovementContest.Mover, Fight.PlayedAct.PendingMovementContest.Stop);
            }
            else if (Fight.PlayedAct.PendingMovementContest.ChoosingCheck)
            {
                ApplyMovementCheck(Fight.PlayedAct.PendingMovementContest, GetMovementCheckAI(Fight.PlayedAct.PendingMovementContest), RandomHelper.Next(20) + 1);
            }
            else
            {
                ChooseMovementContest(Chooser, true);
            }
        }

        public void Update(GameTime gameTime)
        {
            if (!RealTime)
            {
                UpdateTurnAnnouncement(gameTime.ElapsedGameTime.TotalSeconds);
            }
            foreach (EncounterAct CombatantAct in Fight.ListAct)
            {
                if (CombatantAct.PairedMovement != null)
                {
                    CombatantAct.PairedMovement.Update(gameTime);
                    if (CombatantAct.PairedMovement.IsComplete)
                    {
                        CombatantAct.PairedMovement = null;
                    }
                }
            }
            ProcessBanishments();
            Fight.UpdateSpellZones();
            BlockBarrierRules.CrumbleFarBlocks(Fight);
            ConditionRules.EndConditionsOnMove(Fight.Bodies);
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                Combatant.Combat.EndStanceOnMove();
            }

            CompanionShelter.MoveCarriedCompanions(Fight);
            SpaceSharing.Follow(this);
            Cover.Update(this);
            Fight.Awareness.ExposeUncovered(Fight);
            FreedWeapons.Update(gameTime.ElapsedGameTime.TotalSeconds);
            LodgedWeapons.Update();
            AdvanceStrikeContacts(gameTime.ElapsedGameTime.TotalSeconds);
            bool IsWaiting = ContinueAct(gameTime);
            if (!IsWaiting)
            {
                UpdateStrikeSounds(gameTime);
                IsWaiting = ContinueStrikePair(gameTime);
            }
            if (RealTime)
            {
                // The free stances and actions of the initiative come first, then what the shared act waits for holds nobody.
                if (Fight.Active != null)
                {
                    UpdateRealTime(gameTime);
                }
                return;
            }
            if (!IsWaiting)
            {
                UpdateTurn(gameTime);
            }
        }

        // Goes on with what is under way for the creature the rules play now. True while something waits, as a blow that hasn't landed or a question asked to a player.
        private bool ContinueAct(GameTime gameTime)
        {
            ContinueActiveSequences();
            ReleaseHeldManeuver();
            ApplyPendingMovementCheck();
            DefensiveRollChoice DefensiveRoll = GetDefensiveRollChoice();
            if (DefensiveRoll != null)
            {
                if (DefensiveRoll.Defender.CurrentHP <= 0 || GetManualUser(DefensiveRoll.Defender) == null)
                {
                    ChooseDefensiveRoll(DefensiveRoll, DefensiveRoll.Defender.CurrentHP > 0);
                }
                return true;
            }
            EncounterDecision Decision = GetEncounterDecision();
            if (Decision != null)
            {
                if (Decision.Character.CurrentHP <= 0 || GetManualUser(Decision.Character) == null)
                {
                    CompleteEncounterDecision(Decision, Decision.Character.CurrentHP > 0);
                }
                return true;
            }
            MovementDestinationChoice DestinationChoice = GetMovementDestinationChoice();
            if (DestinationChoice != null)
            {
                if (DestinationChoice.Chooser.CurrentHP <= 0 || GetManualUser(DestinationChoice.Chooser) == null)
                {
                    KeepMovementDestination(DestinationChoice.Chooser);
                }
                return true;
            }
            SpaceChoice WaitingSpaceChoice = GetSpaceChoice();
            if (WaitingSpaceChoice != null)
            {
                if (WaitingSpaceChoice.Chooser.CurrentHP <= 0)
                {
                    DeclineSpace(WaitingSpaceChoice.Chooser);
                }
                else if (GetManualUser(WaitingSpaceChoice.Chooser) == null)
                {
                    PendingSpaceChoice = null;
                    AnswerSpaceAI(WaitingSpaceChoice);
                }
                return true;
            }
            SpellTargetChoice TargetChoice = GetSpellTargetChoice();
            if (TargetChoice != null)
            {
                if (TargetChoice.Chooser.CurrentHP <= 0)
                {
                    CompleteSpellTargetChoice(TargetChoice, null);
                }
                else if (GetManualUser(TargetChoice.Chooser) == null)
                {
                    CompleteSpellTargetChoice(TargetChoice, TargetChoice.ChooseAITarget(Fight));
                }
                return true;
            }
            // A granted move is made while the sequence that gave it waits.
            if (GrantedMoves.GetCurrent() != null)
            {
                GrantedMoves.Update(gameTime);
                return true;
            }
            if (Fight.PlayedAct.ListActiveSequence.Count > 0)
            {
                return true;
            }

            TemporaryHitPointOffer TemporaryHitPoints = GetTemporaryHitPointOffer();
            if (TemporaryHitPoints != null)
            {
                if (TemporaryHitPoints.Recipient.Combat.TempHP <= 0)
                {
                    ChooseTemporaryHitPoints(TemporaryHitPoints.Recipient, true);
                }
                else if (GetManualUser(TemporaryHitPoints.Recipient) == null)
                {
                    Skirmish.KeepBestTemporaryHitPoints(TemporaryHitPoints.Recipient, TemporaryHitPoints.Amount, TemporaryHitPoints.ExpiresAtTurnStart);
                    ChooseTemporaryHitPoints(TemporaryHitPoints.Recipient, false);
                }
                return true;
            }
            if (HasMovementContest())
            {
                AnswerMovementContest();
                return true;
            }
            if (!Ended && Fight.PlayedAct.PendingAreaDamage.Count > 0)
            {
                UpdateAreaDamageStep(gameTime);
                return true;
            }
            if (GetInitiativeChooser() != null)
            {
                ContinueInitiative();
                return true;
            }
            if (ListArrivingCompanion.Count > 0)
            {
                UseArrivalAction();
                return true;
            }
            if (TurnEndConditionChooser != null)
            {
                if (GetManualUser(TurnEndConditionChooser) == null || GetTurnEndConditions(TurnEndConditionChooser, out string OfferName).Count == 0)
                {
                    ChooseTurnEndCondition(TurnEndConditionChooser, null);
                }
                return true;
            }
            if (StartTurnStanceChooser != null)
            {
                if (GetManualUser(StartTurnStanceChooser) != null && GetFreeStances(StartTurnStanceChooser).Count > 0)
                {
                    return true;
                }
                StartTurnStanceChooser = null;
            }

            return false;
        }

        private void UpdateStrikeSounds(GameTime gameTime)
        {
            for (int S = ListStrikePlayback.Count - 1; S >= 0; S--)
            {
                if (!ListStrikePlayback[S].UpdateSoundTail(gameTime))
                {
                    ListStrikePlayback.RemoveAt(S);
                }
            }
        }

        // Goes on with the two blows of the creature the rules play now. True while they are under way.
        private bool ContinueStrikePair(GameTime gameTime)
        {
            if (Fight.PlayedAct.ActiveStrikePair == null)
            {
                return false;
            }

            if (Fight.PlayedAct.ActiveStrikePair.Update(gameTime))
            {
                ListStrikePlayback.Add(Fight.PlayedAct.ActiveStrikePair);
                Fight.PlayedAct.ActiveStrikePair = null;
                FinishAirEndpoint(Fight.Acting, false);
            }

            return true;
        }

        // A fight in turns: the turn of the active combatant goes on.
        private void UpdateTurn(GameTime gameTime)
        {
            PlayerCharacter Active = Fight.Acting;
            if (Fight.PlayedAct.ActiveActivity != null && (Fight.PlayedAct.ActiveActivity.Character != Active || Active.CurrentHP <= 0 || Fight.PlayedAct.ActiveActivity.Round != Fight.Round))
            {
                Fight.PlayedAct.ActiveActivity = null;
            }
            if (Ended || Active == null)
            {
                return;
            }

            if (AnnouncingTurn)
            {
                return;
            }

            // The turn goes on once the active combatant's swing has finished. A leap is a movement: its step plays it.
            if (Active.Animation.CombatMotionPlaying && !IsMoving(Active))
            {
                return;
            }

            if (Active.CurrentHP <= 0 || Active.Combat.PreventsActions())
            {
                CancelPlan(Active);
                EndTurn(Active);
                return;
            }

            AIObjective Objective = DicCombatObjectiveByCharacter[Active];
            if (Active.Orders.TopObjective() != Objective)
            {
                CancelPlan(Active);
                EndActingTurn();
                return;
            }

            if (MovementWasInterrupted(Active))
            {
                return;
            }
            if (IsMoving(Active))
            {
                Active.Orders.AdvanceObjectiveSteps(Objective, gameTime);
                if (!MovementWasInterrupted(Active) && !IsMoving(Active))
                {
                    EndMovementWatch(Active);
                }
                return;
            }
            EndMovementWatch(Active);

            if ((Fight.PlayedAct.ActiveActivity != null && Fight.PlayedAct.ActiveActivity.UsedActionCount > 0) || (IsHoldingAirEndpoint(Active) && HasDisplacementChoice()))
            {
                return;
            }
            FinishAirEndpoint(Active, false);

            // A player's turn waits for its choices, and ends on its own once no action is left, as an AI turn does.
            if (GetManualUser(Active) != null)
            {
                if (IsOfferedMovement(Active))
                {
                    return;
                }

                if (Active.Combat.ActionsLeft <= 0 && !Active.Combat.QuickenedActionLeft && !Active.Combat.ChoosingQuickenedActionLoss && PendingDefensiveRoll.Count == 0
                    && !Fight.PlayedAct.IsWaiting() && PendingTemporaryHitPoints.Count == 0 && !GoesOnAfterLastAction(Active) && !HasUsableFreeAction(Active))
                {
                    EndActingTurn();
                }
                return;
            }

            if (Active.Combat.ChoosingQuickenedActionLoss)
            {
                ChooseQuickenedActionToKeep(Active, false);
            }

            if (Active.Combat.ActionsLeft <= 0 && !Active.Combat.CanSpendQuickenedStride(1) && !Active.Combat.CanSpendQuickenedStrike())
            {
                if (!GoesOnAfterLastAction(Active))
                {
                    EndActingTurn();
                }
                return;
            }

            AIBehavior Chosen = Active.AISelection.PickAICombatBehavior();
            FightAIDecisionRecord DecisionRecord = RecordAIDecision(Active);
            if (Chosen == null)
            {
                // The fight log says what players see; the reason stays in the combatant's own log.
                Active.Logs.AddLog("No eligible combat behavior: the turn ends with " + Active.Combat.ActionsLeft + " actions left.");
                Fight.Report(new CombatLogLine().AddCombatant(Active).AddText(" ends its turn."));
                EndActingTurn();
                return;
            }

            Objective.ChosenBehavior = Chosen;
            Objective.ListRemainingStep = Chosen.GetAIExecutionPlan(Active.SharedMapContex.RootMapContainer);
            Active.Orders.ListCurrentAIObjectiveStep = Objective.ListRemainingStep;
            RecordAIPlan(DecisionRecord, Objective.ListRemainingStep);
            if (Objective.ListRemainingStep.Count == 0)
            {
                Active.Logs.AddLog("Could not plan selected combat behavior " + Chosen.BehaviorName + ".");
                EndActingTurn();
                return;
            }

            Objective.ListRemainingStep[0].OnStarted();
            Active.Orders.AdvanceObjectiveSteps(Objective, gameTime);
            if (PendingDefensiveRoll.Count == 0 && Fight.PlayedAct.ListActiveSequence.Count == 0 && Fight.PlayedAct.ActiveStrikePair == null && Fight.PlayedAct.PendingAreaDamage.Count == 0
                && Active == Fight.Acting && Active.Combat.ActionsLeft <= 0
                && !Active.Combat.CanSpendQuickenedStride(1) && !Active.Combat.CanSpendQuickenedStrike() && !IsMoving(Active) && !GoesOnAfterLastAction(Active))
            {
                EndActingTurn();
            }
        }

        // The creature completed the last action of its turn: once, before the turn ends, it can answer it (Completes Last Action), as with one more reckless attack. True
        // while it answers, or when it has an action again.
        private bool GoesOnAfterLastAction(PlayerCharacter Active)
        {
            if (Active.Combat.HasCompletedActions || !Active.Combat.HasActedThisTurn)
            {
                return false;
            }

            Active.Combat.HasCompletedActions = true;
            Fight.StartSequence(new EncounterCreatureReactionOffer(Fight, EncounterCreatureReactionOffer.CreatureMoments.CompletesLastAction, Active), Active);
            return Fight.PlayedAct.ListActiveSequence.Count > 0 || Active.Combat.ActionsLeft > 0;
        }

        // The combat decision the combatant's AI just made goes in the fight record.
        private FightAIDecisionRecord RecordAIDecision(PlayerCharacter Decider)
        {
            FightAIDecisionRecord DecisionRecord = new FightAIDecisionRecord(Fight.Round, Decider, Decider.AISelection.LastAIDecision);
            Fight.Record.ListAIDecision.Add(DecisionRecord);
            return DecisionRecord;
        }

        private static void RecordAIPlan(FightAIDecisionRecord DecisionRecord, List<AutomatedAction> ListPlannedStep)
        {
            foreach (AutomatedAction PlannedStep in ListPlannedStep)
            {
                DecisionRecord.ListPlannedStep.Add(PlannedStep.ActionName);
            }
        }

        public void PauseForOrders()
        {
            if (RealTime && !Ended)
            {
                PausedForOrders = true;
            }
        }

        public void ResumeFromOrders()
        {
            PausedForOrders = false;
        }

        public bool IsPausedForOrders()
        {
            return PausedForOrders;
        }

        // Every combatant acts in the same frame, each in its own act: one whose blow hasn't landed, or that waits for the reactions to what it does, holds nobody else.
        private void UpdateRealTime(GameTime gameTime)
        {
            if (Ended)
            {
                return;
            }

            if (!Fight.IsComplete)
            {
                RealTimeRoundElapsed += gameTime.ElapsedGameTime.TotalSeconds;
                if (RealTimeRoundElapsed >= RealTimeRoundSeconds)
                {
                    RealTimeRoundElapsed -= RealTimeRoundSeconds;
                    Fight.AdvanceRealTimeRound();
                }
            }

            foreach (PlayerCharacter Combatant in Fight.Order)
            {
                Fight.SetActing(Combatant);
                UpdateRealTimeAct(Combatant, gameTime);
                UpdateFightingMinions(Combatant, gameTime);
            }

            Fight.PlaySharedAct();
            Action.Update(gameTime.ElapsedGameTime.TotalSeconds);
            Action.Reinforcements.Update(gameTime.ElapsedGameTime.TotalSeconds);
            Action.Pursuit.Update(gameTime.ElapsedGameTime.TotalSeconds);
        }

        // A minion doesn't wait for its master to command it.
        private void UpdateFightingMinions(PlayerCharacter Master, GameTime gameTime)
        {
            foreach (PlayerCharacter Minion in new List<PlayerCharacter>(Fight.Bodies))
            {
                if (Minion.Combat.Owner == Master && DicCombatObjectiveByCharacter.ContainsKey(Minion) && Fight.CommandedMinion == null)
                {
                    Fight.PlayedAct.CommandedMinion = Minion;
                    bool DecisionDue = Minion.RealTimeAction.AdvanceDecisionClock(gameTime.ElapsedGameTime.TotalSeconds);
                    Action.GetFighter(Minion).Update(gameTime.ElapsedGameTime.TotalSeconds);
                    UpdateActionCombatant(Minion, DecisionDue, gameTime);
                    Fight.PlayedAct.CommandedMinion = null;
                }
            }
        }

        // The combatant fights with its body: the AI decides where it goes and when it strikes (ActionBrain), without actions to spend. A player drives its own.
        private void UpdateActionCombatant(PlayerCharacter Combatant, bool DecisionDue, GameTime gameTime)
        {
            if (Combatant.CurrentHP <= 0 || Fight.IsComplete)
            {
                StopWalk(Combatant);
                return;
            }

            AIObjective Objective = DicCombatObjectiveByCharacter[Combatant];
            if (!ActionCombat.IsPlayed(Combatant))
            {
                Action.GetBrain(Combatant).Update(DecisionDue, gameTime);
            }

            if (Objective.ListRemainingStep.Count > 0)
            {
                Combatant.Orders.AdvanceObjectiveSteps(Objective, gameTime);
            }
        }

        // What the combatant does goes on. Once nothing of it waits, its turn follows the round, then the combatant decides, or the minion that has its hand.
        private void UpdateRealTimeAct(PlayerCharacter Combatant, GameTime gameTime)
        {
            PlayerCharacter ActingCreature = Fight.Acting;
            bool DecisionDue = ActingCreature.RealTimeAction.AdvanceDecisionClock(gameTime.ElapsedGameTime.TotalSeconds);
            Action.GetFighter(ActingCreature).Update(gameTime.ElapsedGameTime.TotalSeconds);
            if (ContinueAct(gameTime) || ContinueStrikePair(gameTime) || Fight.IsComplete || IsMovedByAnother(ActingCreature))
            {
                return;
            }

            if (Fight.PlayedAct.IsTurnDue)
            {
                Fight.StartNextRealTimeTurn(Combatant);
                DicActionsPerDecisionByCombatant[Combatant] = Combatant.Combat.ActionsLeft;
                return;
            }

            UpdateActionCombatant(ActingCreature, DecisionDue, gameTime);
            TakeHandBack(ActingCreature);
        }

        // A minion with nothing more to do gives the hand back to its master, which goes on.
        private void TakeHandBack(PlayerCharacter Combatant)
        {
            if (Combatant == Fight.CommandedMinion)
            {
                Fight.ReleaseMinion();
            }
        }

        private void RecordActionsPerDecision()
        {
            foreach (PlayerCharacter Combatant in Fight.Order)
            {
                DicActionsPerDecisionByCombatant[Combatant] = Combatant.Combat.ActionsLeft;
            }
        }

        // True while what another combatant does moves the creature, as a throw or a Step a reaction gives: it does nothing on its own until it is over.
        private bool IsMovedByAnother(PlayerCharacter Creature)
        {
            foreach (EncounterAct CombatantAct in Fight.ListAct)
            {
                if (CombatantAct != Fight.PlayedAct && CombatantAct.IsMoving(Creature))
                {
                    return true;
                }
            }

            return false;
        }

        public void End()
        {
            if (Ended)
            {
                return;
            }

            Ended = true;
            PausedForOrders = false;
            if (RealTime)
            {
                Action.End();
            }

            foreach (EncounterAct EndedAct in Fight.ListAct)
            {
                Fight.PlayAct(EndedAct);
                EndAct();
            }

            Fight.PlaySharedAct();
            foreach (UnarmedStrikePairPlayback StrikePlayback in ListStrikePlayback)
            {
                StrikePlayback.StopSounds();
            }
            ListStrikePlayback.Clear();
            Fight.ClearSourceEndConditions();
            FreedWeapons.ReturnAll();
            LodgedWeapons.DropAll();

            foreach (KeyValuePair<PlayerCharacter, AIObjective> CombatObjectiveEntry in DicCombatObjectiveByCharacter)
            {
                ReleaseFromFight(CombatObjectiveEntry.Key, CombatObjectiveEntry.Value);
            }

            ProcessBanishments();
        }

        private void ReleaseFromFight(PlayerCharacter Combatant, AIObjective Objective)
        {
            FinishThrownWeapons(Combatant);
            Combatant.Combat.EndStance();
            // Out of the fight, nothing keeps a creature on the ground or behind its shield.
            Combatant.Combat.Prone = false;
            ShieldBlock.Lower(Combatant);
            Combatant.Combat.Tactics.Reset();
            Combatant.AI.LeavePartyFight();
            CancelPlan(Combatant);
            EndActiveSpells(Combatant);
            // A spell that just ended can start a cooldown: out of the fight, it runs by the hour and no longer by the turn.
            Combatant.Combat.ClearEncounterCooldowns();
            Combatant.Orders.EndCombatObjective(Objective);
        }

        // The combatant gets out of a real-time fight that goes on without it, and its minions with it.
        public void Leave(PlayerCharacter Combatant)
        {
            foreach (PlayerCharacter Minion in new List<PlayerCharacter>(Fight.Bodies))
            {
                if (Minion.Combat.Owner == Combatant && DicCombatObjectiveByCharacter.ContainsKey(Minion))
                {
                    Leave(Minion);
                }
            }

            if (Combatant.Combat.Owner == null)
            {
                Fight.PlayAct(Fight.GetAct(Combatant));
                EndAct();
                Fight.PlaySharedAct();
            }

            ReleaseFromFight(Combatant, DicCombatObjectiveByCharacter[Combatant]);
            DicCombatObjectiveByCharacter.Remove(Combatant);
            Action.Dismiss(Combatant);
            Fight.RemoveLeaver(Combatant);
        }

        // The encounter ends: nothing that was under way for the creature waits anymore.
        private void EndAct()
        {
            if (Fight.PlayedAct.PairedMovement != null)
            {
                Fight.PlayedAct.PairedMovement.Release();
                Fight.PlayedAct.PairedMovement = null;
            }
            CompleteEncounterDecision(PendingEncounterDecision, false);
            while (PendingDefensiveRoll.Count > 0)
            {
                Fight.CompleteDefensiveRoll(PendingDefensiveRoll.Dequeue(), false);
            }
            ContinueActiveSequences();
            ApplyPendingMovementCheck();
            List<MovementReactionState> ListMovementReaction = new List<MovementReactionState>(DicMovementReactionByMover.Values);
            foreach (MovementReactionState WatchedMovement in ListMovementReaction)
            {
                if (WatchedMovement.SpaceReactions != null)
                {
                    MovementWasInterrupted(WatchedMovement.Mover);
                }
            }

            PendingTemporaryHitPoints.Clear();
            StartTurnStanceChooser = null;
            TurnEndConditionChooser = null;
            ClearDisplacementChoice();
            ReleaseHeldManeuver();
            Fight.PlayedAct.PendingMovementContest = null;
            while (Fight.PlayedAct.PendingAreaDamage.Count > 0)
            {
                CompleteAreaDamageStep();
            }
            GrantedMoves.CompleteAll();
            CompleteSpellTargetChoice(PendingSpellTargetChoice, null);
            PendingMovementDestination = null;
            Fight.PlayedAct.ActiveActivity = null;
            if (Fight.PlayedAct.HeldAirEndpoint != null)
            {
                FinishAirEndpoint(Fight.PlayedAct.HeldAirEndpoint.Character, true);
            }
            if (Fight.PlayedAct.ActiveStrikePair != null)
            {
                Fight.PlayedAct.ActiveStrikePair.Cancel();
                Fight.PlayedAct.ActiveStrikePair = null;
            }
        }

        private void CancelPlan(PlayerCharacter Character)
        {
            AIObjective Objective = DicCombatObjectiveByCharacter[Character];
            foreach (AutomatedAction ActiveStep in Objective.ListRemainingStep)
            {
                ActiveStep.OnCancel();
                if (ActiveStep == Fight.GetAct(Character).ActiveJump)
                {
                    Fight.GetAct(Character).ActiveJump = null;
                }
                if (ActiveStep == Fight.GetAct(Character).ActiveSurfaceStride)
                {
                    Fight.GetAct(Character).ActiveSurfaceStride = null;
                }
            }

            Objective.ListRemainingStep.Clear();
        }

        // Two creatures side by side stand as far apart as the radii of their spaces add up to, as 5 feet for two Medium creatures.
        // True when the target is within the range: a range counts from space to space, as between two Medium creatures, so a creature adjacent to a larger or a
        // smaller one is within 5 feet of it. A half-foot margin covers the height of uneven ground between them. A touch reaches as far as a 5-foot reach, which takes
        // in the creatures diagonal to the one that touches.
        public static bool IsWithinRange(PlayerCharacter From, PlayerCharacter Target, float RangeFeet)
        {
            float Reach = PracticeMath.ToUnits(RangeFeet) + GetAdjacentDistanceUnits(From, Target) - PracticeMath.ToUnits(5f) + PracticeMath.ToUnits(.5f);
            if (RangeFeet <= 5f)
            {
                Reach = Math.Max(Reach, GetReachUnits(From, Target, RangeFeet));
            }

            return CombatFrame.Distance(From, Target) <= Reach;
        }

        public static float GetAdjacentDistanceUnits(PlayerCharacter First, PlayerCharacter Second)
        {
            return First.CreatureSize.GetSpaceRadiusUnits() + Second.CreatureSize.GetSpaceRadiusUnits();
        }

        // True when the point lies in the space of a combatant other than the mover, alive or not yet dead: a move doesn't end there.
        // Finds where a creature growing to the size stands, as one turned into a Large tree: its bigger space keeps the space it has and grows to any side,
        // so its center stays or moves toward one corner. False when another creature takes every such space.
        public bool FindRoomForSize(PlayerCharacter Creature, CharacterAncestry.CharacterSizes Size, out Vector3 GrownPosition)
        {
            float Growth = Math.Max(0f, CharacterSize.GetSpaceRadiusUnits(Size) - Creature.CreatureSize.GetSpaceRadiusUnits());
            GrownPosition = Creature.Position;
            if (IsRoomForSize(Creature, Size, GrownPosition))
            {
                return true;
            }

            for (int X = -1; X <= 1; X += 2)
            {
                for (int Y = -1; Y <= 1; Y += 2)
                {
                    GrownPosition = Creature.Position + new Vector3(X * Growth, Y * Growth, 0f);
                    if (IsRoomForSize(Creature, Size, GrownPosition))
                    {
                        return true;
                    }
                }
            }

            GrownPosition = Creature.Position;
            return false;
        }

        private bool IsRoomForSize(PlayerCharacter Creature, CharacterAncestry.CharacterSizes Size, Vector3 Center)
        {
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant == Creature || Combatant.Combat.Dead || Combatant.Combat.HasFlag(ConditionRules.TakesNoSpaceFlag))
                {
                    continue;
                }

                Vector3 CombatantPosition = CombatFrame.PositionSeenBy(Creature, Combatant);
                float DeltaX = CombatantPosition.X - Center.X;
                float DeltaY = CombatantPosition.Y - Center.Y;
                float Adjacent = CharacterSize.GetSpaceRadiusUnits(Size) + Combatant.CreatureSize.GetSpaceRadiusUnits() - SpaceTolerance;
                if (DeltaX * DeltaX + DeltaY * DeltaY < Adjacent * Adjacent)
                {
                    return false;
                }
            }

            return true;
        }

        public bool IsInOtherSpace(PlayerCharacter Mover, Vector3 Point)
        {
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant == Mover || Combatant.Combat.Dead || Combatant.Combat.HasFlag(ConditionRules.TakesNoSpaceFlag))
                {
                    continue;
                }

                bool IsInSpace = IsInSpaceOf(Mover, Point, Combatant, SpaceTolerance);
                if (IsInSpace && !SpaceSharing.CanShare(Fight, Mover, Combatant) && !MakingRoom.IsAllowed(this, Mover, Point, Combatant))
                {
                    return true;
                }
            }

            return false;
        }

        // True when the mover would stand in the space of the creature at the point, deeper than the tolerance. The heights aren't compared.
        public static bool IsInSpaceOf(PlayerCharacter Mover, Vector3 Point, PlayerCharacter Creature, float ToleranceUnits)
        {
            Vector3 CreaturePosition = CombatFrame.PositionSeenBy(Mover, Creature);
            float DeltaX = CreaturePosition.X - Point.X;
            float DeltaY = CreaturePosition.Y - Point.Y;
            float Adjacent = GetAdjacentDistanceUnits(Mover, Creature) - ToleranceUnits;
            return DeltaX * DeltaX + DeltaY * DeltaY < Adjacent * Adjacent;
        }

        // A move doesn't end in another creature's space: the end of its walk goes back along the path until it is clear. A leap or a climb that would end there
        // is left out. The list is empty when no part of the walk ends clear.
        private void KeepOutOfOtherSpaces(PlayerCharacter Mover, List<PathSegment> ListSegment)
        {
            float Step = PracticeMath.ToUnits(1f);
            while (ListSegment.Count > 0)
            {
                PathSegment LastSegment = ListSegment[ListSegment.Count - 1];
                List<Vector3> ListPoint = LastSegment.Polyline;
                Vector3 End = ListPoint[ListPoint.Count - 1];
                if (!IsInOtherSpace(Mover, End))
                {
                    return;
                }

                bool Ground = LastSegment.Kind == Traversal.Walk || LastSegment.Kind == Traversal.Run;
                Vector3 Previous = ListPoint[ListPoint.Count - 2];
                float Length = Vector3.Distance(Previous, End);
                if (Ground && Length > Step)
                {
                    ListPoint[ListPoint.Count - 1] = Vector3.Lerp(End, Previous, Step / Length);
                }
                else if (Ground && ListPoint.Count > 2)
                {
                    ListPoint.RemoveAt(ListPoint.Count - 1);
                }
                else
                {
                    ListSegment.RemoveAt(ListSegment.Count - 1);
                }
            }
        }
    }

    [FirstUpdateMethods(nameof(Update), nameof(TryStart))]
    public sealed class OverworldEncounterManager
    {
        private enum Prompts { Turn, FreeAction, AreaDamageStep, GrantedMove, ReactionTarget, MovementDestination, Space, MovementContest, TurnEndCondition, TemporaryHitPoints,
            DefensiveRoll, EncounterDecision, Displacement }

        public readonly CombatRelations Relations;
        public OverworldEncounter Current;
        // How often the others around a real-time fight look whether they join it.
        private const double WitnessSeconds = .5d;
        // One that gave up a fight takes it up again with a foe this close.
        private const float TruceMeters = 6f;

        // The encounters that start from now on play in real time instead of in turns.
        public bool RealTimeEncounters;
        private double WitnessRemaining;
        // Local players who watch the current encounter without a combatant, such as after Remote Control started one.
        public readonly List<PlayerOverseer> ListSpectator;
        // Every fight of the session, oldest first, kept in memory so its log can be read after it ends.
        public readonly List<FightRecord> ListFightRecord;
        private readonly SpellFieldEffects FieldEffects;

        public OverworldEncounterManager()
        {
            FieldEffects = new SpellFieldEffects();
            Relations = new CombatRelations();
            ListSpectator = new List<PlayerOverseer>();
            ListFightRecord = new List<FightRecord>();
        }

        // The encounter becomes the current one and its record joins the fights of the session.
        public void StartEncounter(OverworldEncounter Encounter)
        {
            Current = Encounter;
            Encounter.Fight.Record.Number = ListFightRecord.Count + 1;
            ListFightRecord.Add(Encounter.Fight.Record);
        }


        // A local player whose controlled or assigned character fights in the current encounter.
        private bool HasLocalCombatant(NavMapGameManager MapManager)
        {
            return GetLocalCombatants(MapManager).Count > 0;
        }

        // The combatant of each local player who fights in the current encounter.
        private List<PlayerCharacter> GetLocalCombatants(NavMapGameManager MapManager)
        {
            List<PlayerCharacter> ListLocalCombatant = new List<PlayerCharacter>();
            foreach (PlayerOverseer LocalPlayer in MapManager.ListLocalPlayer)
            {
                PlayerCharacter LocalCombatant = GetLocalCombatant(LocalPlayer);
                if (LocalCombatant != null)
                {
                    ListLocalCombatant.Add(LocalCombatant);
                }
            }

            return ListLocalCombatant;
        }

        // The controlled character of the player in the current encounter, or else the first of its assigned ones there. Null when none of them fights.
        private PlayerCharacter GetLocalCombatant(PlayerOverseer LocalPlayer)
        {
            if (LocalPlayer == null || LocalPlayer.Session == null)
            {
                return null;
            }

            if (LocalPlayer.Session.Controlled != null && Current.Fight.Bodies.Contains(LocalPlayer.Session.Controlled))
            {
                return LocalPlayer.Session.Controlled;
            }

            foreach (PlayerCharacter AssignedCharacter in LocalPlayer.Session.Assigned)
            {
                if (Current.Fight.Bodies.Contains(AssignedCharacter))
                {
                    return AssignedCharacter;
                }
            }

            return null;
        }

        // The zones and the barriers the spells leave on the field of the fight, shown each frame once the overlays of the last frame are cleared.
        public void AddFieldOverlays(NavMapGameManager MapManager)
        {
            if (Current != null && Current.HasHostilePair())
            {
                EncounterSpellZoneOutlines.Add(Current.Fight, GetLocalCombatants(MapManager), MapManager);
                EncounterSpellBarrierDrawing.Add(Current.Fight, MapManager);
                FieldEffects.Play(Current.Fight, GetLocalCombatants(MapManager));
                if (Current.RealTime)
                {
                    ActionAreaWarningDrawing.Add(Current.Action, GetLocalCombatants(MapManager), MapManager);
                }
            }
        }

        public void Update(NavMapGameManager MapManager, IEnumerable<MapInfo> Areas, GameTime gameTime)
        {
            if (Current != null)
            {
                if (!Current.HasHostilePair())
                {
                    // A Strike's damage lands when its swing reaches the target; the fight waits for the last swings to end and the fallen to finish falling.
                    Current.UpdateLastBlows(gameTime.ElapsedGameTime.TotalSeconds);
                    if (Current.IsShowingLastBlows())
                    {
                        return;
                    }

                    End(MapManager);
                }
                else
                {
                    Current.AnnouncesTurns = HasLocalCombatant(MapManager);
                    Current.Update(gameTime);
                    if (Current.RealTime)
                    {
                        TakeInWitnesses(new List<MapInfo>(Areas), gameTime.ElapsedGameTime.TotalSeconds);
                        UpdateRealTimePanels(MapManager);
                    }
                    else
                    {
                        UpdatePlayerPanels(MapManager);
                    }
                    UpdateSpectatorPanels(MapManager);
                    return;
                }
            }

            List<MapInfo> ListSimulatedChunk = new List<MapInfo>(Areas);
            foreach (MapInfo ActiveArea in ListSimulatedChunk)
            {
                if (TryStart(ActiveArea, ListSimulatedChunk))
                {
                    UpdatePlayerPanels(MapManager);
                    return;
                }
            }
        }

        // Starts an encounter when someone in the chunk sees a hostile character, in this chunk or in another one.
        public bool TryStart(MapInfo Area, List<MapInfo> ListSimulatedChunk)
        {
            if (Current != null || Area == null || Area.People == null)
            {
                return false;
            }

            PlayerCharacter Observer = null;
            PlayerCharacter Target = null;
            for (int P = 0; P < Area.People.Count && Observer == null; P++)
            {
                PlayerCharacter ActiveCharacter = Area.People[P];
                if (!CanJoinEncounter(ActiveCharacter, Area) || ActiveCharacter.AI.Belief == null)
                {
                    continue;
                }

                foreach (PlayerCharacter ActiveSeenCharacter in ActiveCharacter.AI.Belief.ListVisibleCharacter)
                {
                    if (ActiveSeenCharacter != null && ActiveSeenCharacter.SharedMapContex != null && ListSimulatedChunk.Contains(ActiveSeenCharacter.SharedMapContex.CurrentMapInfo)
                        && !ActiveSeenCharacter.Combat.HiddenFromBattle && !ActiveSeenCharacter.Combat.InPractice && ActiveSeenCharacter.DungeonMind == null && ActiveSeenCharacter.SceneHold == null
                        && Relations.IsHostile(ActiveCharacter, ActiveSeenCharacter) && !IsAtTruce(ActiveCharacter, ActiveSeenCharacter))
                    {
                        Observer = ActiveCharacter;
                        Target = ActiveSeenCharacter;
                        break;
                    }
                }
            }

            if (Observer == null)
            {
                return false;
            }

            List<PlayerCharacter> ListParticipants = ParticipantsVisibleTo(ListSimulatedChunk, Observer, Target);
            if (ListParticipants.Count < 2)
            {
                return false;
            }

            bool HasTurnParticipant = false;
            foreach (PlayerCharacter ActiveParticipant in ListParticipants)
            {
                if (!ActiveParticipant.Combat.SkipTurn && ActiveParticipant.Combat.Owner == null)
                {
                    HasTurnParticipant = true;
                    break;
                }
            }

            if (!HasTurnParticipant)
            {
                return false;
            }

            OverworldEncounter StartedEncounter = new OverworldEncounter(ListParticipants, Relations, RealTimeEncounters);
            StartedEncounter.IsOpenToOthers = RealTimeEncounters;
            StartEncounter(StartedEncounter);
            return true;
        }

        // Those in sight of a foe that fights join it, with the others who guard the same room. One that only sees friends run by stays where it is.
        private void TakeInWitnesses(List<MapInfo> ListSimulatedChunk, double Seconds)
        {
            WitnessRemaining -= Seconds;
            if (WitnessRemaining > 0d || !Current.IsOpenToOthers)
            {
                return;
            }

            WitnessRemaining = WitnessSeconds;
            List<PlayerCharacter> ListOutsider = GetOutsiders(ListSimulatedChunk);
            List<PlayerCharacter> ListWitness = new List<PlayerCharacter>();
            foreach (PlayerCharacter Outsider in ListOutsider)
            {
                if (IsInSightOfFoe(Outsider))
                {
                    ListWitness.Add(Outsider);
                }
            }

            foreach (PlayerCharacter Witness in new List<PlayerCharacter>(ListWitness))
            {
                foreach (PlayerCharacter Outsider in ListOutsider)
                {
                    if (!ListWitness.Contains(Outsider) && WorldStream.DungeonPlaces.GuardTogether(Witness, Outsider))
                    {
                        ListWitness.Add(Outsider);
                    }
                }
            }

            Current.TakeIn(ListWitness);
        }

        // Everyone in the simulated chunks who could join the fight and isn't in it.
        private List<PlayerCharacter> GetOutsiders(List<MapInfo> ListSimulatedChunk)
        {
            List<PlayerCharacter> ListOutsider = new List<PlayerCharacter>();
            foreach (MapInfo SimulatedChunk in ListSimulatedChunk)
            {
                if (SimulatedChunk == null || SimulatedChunk.People == null)
                {
                    continue;
                }

                foreach (PlayerCharacter NearbyCharacter in SimulatedChunk.People)
                {
                    if (CanJoinEncounter(NearbyCharacter, SimulatedChunk) && NearbyCharacter.Combat.CombatEncounter == null)
                    {
                        ListOutsider.Add(NearbyCharacter);
                    }
                }
            }

            return ListOutsider;
        }

        // True when one of the two just gave up a fight, and the other one doesn't come right up to it.
        private static bool IsAtTruce(PlayerCharacter First, PlayerCharacter Second)
        {
            return (First.AI.TruceRemaining > 0d || Second.AI.TruceRemaining > 0d) && CombatFrame.Distance(First, Second) > TruceMeters * PracticeMath.UnitsPerMeter;
        }

        private bool IsInSightOfFoe(PlayerCharacter Outsider)
        {
            foreach (PlayerCharacter Combatant in Current.Fight.Bodies)
            {
                if (Combatant.CurrentHP > 0 && Combatant.AI.Belief != null && Combatant.AI.Belief.ListVisibleCharacter.Contains(Outsider) && Relations.IsHostile(Combatant, Outsider)
                    && !IsAtTruce(Combatant, Outsider))
                {
                    return true;
                }
            }

            return false;
        }

        // A living character filed in the chunk that can take part in a fight of the world, rather than a practice, a dungeon or a scene.
        private static bool CanJoinEncounter(PlayerCharacter Character, MapInfo Chunk)
        {
            return Character != null && Character.SharedMapContex != null && Character.SharedMapContex.CurrentMapInfo == Chunk && !Character.Combat.HiddenFromBattle
                && !Character.Combat.InPractice && Character.DungeonMind == null && Character.SceneHold == null && Character.CurrentHP > 0;
        }

        // The observer, its target, and everyone in the simulated chunks that a participant is hostile or allied to, and sees or goes through a dungeon with, until no one
        // else joins. In a real-time fight, all those who guard the same room of a dungeon are in it from the start.
        private List<PlayerCharacter> ParticipantsVisibleTo(List<MapInfo> ListSimulatedChunk, PlayerCharacter Observer, PlayerCharacter Target)
        {
            List<PlayerCharacter> ListParticipants = new List<PlayerCharacter>();
            ListParticipants.Add(Observer);
            if (!ListParticipants.Contains(Target))
            {
                ListParticipants.Add(Target);
            }

            bool Added;
            do
            {
                Added = false;
                foreach (MapInfo SimulatedChunk in ListSimulatedChunk)
                {
                    if (SimulatedChunk == null || SimulatedChunk.People == null)
                    {
                        continue;
                    }

                    foreach (PlayerCharacter NearbyCharacter in SimulatedChunk.People)
                    {
                        if (!CanJoinEncounter(NearbyCharacter, SimulatedChunk) || ListParticipants.Contains(NearbyCharacter))
                        {
                            continue;
                        }

                        foreach (PlayerCharacter ActiveParticipant in ListParticipants)
                        {
                            bool Visible = ActiveParticipant.AI.Belief != null && ActiveParticipant.AI.Belief.ListVisibleCharacter.Contains(NearbyCharacter);
                            bool Together = WorldStream.DungeonPlaces.AreTogether(ActiveParticipant, NearbyCharacter)
                                || (RealTimeEncounters && WorldStream.DungeonPlaces.GuardTogether(ActiveParticipant, NearbyCharacter));
                            bool Related = Relations.IsHostile(ActiveParticipant, NearbyCharacter) || Relations.IsAllied(ActiveParticipant, NearbyCharacter);
                            if ((Visible || Together) && Related)
                            {
                                ListParticipants.Add(NearbyCharacter);
                                Added = true;
                                break;
                            }
                        }
                    }
                }
            }
            while (Added);

            return ListParticipants;
        }

        private void UpdatePlayerPanels(NavMapGameManager MapManager)
        {
            PlayerCharacter Active = null;
            Prompts Prompt = Prompts.Turn;
            if (Current != null)
            {
                AreaDamageStepChoice Reaction = Current.GetAreaDamageStep();
                GrantedMove Move = Current.GrantedMoves.GetCurrent();
                SpellTargetChoice ReactionTarget = Current.GetSpellTargetChoice();
                MovementDestinationChoice MovementDestination = Current.GetMovementDestinationChoice();
                SpaceChoice PendingSpace = Current.GetSpaceChoice();
                DefensiveRollChoice DefensiveRoll = Current.GetDefensiveRollChoice();
                EncounterDecision Decision = Current.GetEncounterDecision();
                TemporaryHitPointOffer TemporaryHitPoints = Current.GetTemporaryHitPointOffer();
                Active = Current.GetMovementContestChooser();
                if (DefensiveRoll != null)
                {
                    Active = DefensiveRoll.Defender;
                    Prompt = Prompts.DefensiveRoll;
                }
                else if (Decision != null)
                {
                    Active = Decision.Character;
                    Prompt = Prompts.EncounterDecision;
                }
                else if (ReactionTarget != null)
                {
                    Active = ReactionTarget.Chooser;
                    Prompt = Prompts.ReactionTarget;
                }
                else if (MovementDestination != null)
                {
                    Active = MovementDestination.Chooser;
                    Prompt = Prompts.MovementDestination;
                }
                else if (PendingSpace != null)
                {
                    Active = PendingSpace.Chooser;
                    Prompt = Prompts.Space;
                }
                else if (Move != null && (Active == null || !Move.HasStarted()))
                {
                    // A contest against the move is answered while it is made.
                    Active = Move.Mover;
                    Prompt = Prompts.GrantedMove;
                }
                else if (TemporaryHitPoints != null)
                {
                    Active = TemporaryHitPoints.Recipient;
                    Prompt = Prompts.TemporaryHitPoints;
                }
                else if (Active != null)
                {
                    Prompt = Prompts.MovementContest;
                }
                else if (Reaction != null)
                {
                    Prompt = Prompts.AreaDamageStep;
                    Active = Reaction.Impact.Target;
                }
                else if (Current.GetTurnEndConditionChooser() != null)
                {
                    Active = Current.GetTurnEndConditionChooser();
                    Prompt = Prompts.TurnEndCondition;
                }
                else if (Current.HasPendingDisplacement() && Current.DisplacementChooser() != Current.Fight.Acting)
                {
                    Active = Current.DisplacementChooser();
                    Prompt = Prompts.Displacement;
                }
                else
                {
                    Active = Current.GetFreeActionChooser();
                    if (Active != null)
                    {
                        Prompt = Prompts.FreeAction;
                    }
                    else
                    {
                        Active = Current.Fight.Acting;
                    }
                }
            }
            PlayerOverseer ActiveUser = OverworldEncounter.GetManualUser(Active);

            foreach (PlayerOverseer ActivePlayer in MapManager.ListLocalPlayer)
            {
                if (ActivePlayer == null || ActivePlayer.Session == null || ActivePlayer.ActionHolder == null)
                {
                    continue;
                }

                RemoveStalePanels(ActivePlayer, ActiveUser, Active, Prompt);
                if (Prompt == Prompts.MovementContest && ActivePlayer != ActiveUser)
                {
                    if (ActivePlayer.ActionHolder.HasMainPanel && ActivePlayer.ActionHolder.Last() is OverworldEncounterPanel)
                    {
                        EnsureMovementContestPanel(MapManager, ActivePlayer, Active);
                    }
                    continue;
                }
                if (ActivePlayer != ActiveUser || Active == null)
                {
                    continue;
                }

                ActivePlayer.Session.WatchFight(Active);
                if (Prompt == Prompts.MovementContest)
                {
                    EnsureMovementContestPanel(MapManager, ActivePlayer, Active);
                    continue;
                }
                bool HasPanel = false;
                foreach (ActionPanel ActivePanel in ActivePlayer.ActionHolder.GetActionPanels())
                {
                    OverworldEncounterPanel EncounterPanel = ActivePanel as OverworldEncounterPanel;
                    if (EncounterPanel != null && EncounterPanel.Encounter == Current && EncounterPanel.Character == Active)
                    {
                        HasPanel = true;
                        break;
                    }
                }

                // The new turn's announcement plays before its choices open.
                if (!HasPanel && (Prompt == Prompts.Turn || Prompt == Prompts.FreeAction) && Current.AnnouncingTurn)
                {
                    continue;
                }

                if (!HasPanel)
                {
                    OverworldEncounterPanel Panel;
                    if (Prompt == Prompts.FreeAction)
                    {
                        Panel = new ActionPanelOverworldEncounterFreeAction(ActivePlayer, MapManager, ActivePlayer.ActionHolder, Current, Active);
                    }
                    else if (Prompt == Prompts.TurnEndCondition)
                    {
                        Panel = new ActionPanelOverworldEncounterTurnEndCondition(ActivePlayer, MapManager, ActivePlayer.ActionHolder, Current, Active);
                    }
                    else if (Prompt == Prompts.AreaDamageStep)
                    {
                        Panel = new ActionPanelOverworldEncounterAreaStep(ActivePlayer, MapManager, ActivePlayer.ActionHolder, Current, Active);
                    }
                    else if (Prompt == Prompts.GrantedMove)
                    {
                        Panel = new ActionPanelOverworldEncounterGrantedMove(ActivePlayer, MapManager, ActivePlayer.ActionHolder, Current, Current.GrantedMoves.GetCurrent());
                    }
                    else if (Prompt == Prompts.ReactionTarget)
                    {
                        Panel = new ActionPanelOverworldEncounterSpellTarget(ActivePlayer, MapManager, ActivePlayer.ActionHolder, Current, Active);
                    }
                    else if (Prompt == Prompts.MovementDestination)
                    {
                        Panel = new ActionPanelOverworldEncounterMovementDestination(ActivePlayer, MapManager, ActivePlayer.ActionHolder, Current, Active);
                    }
                    else if (Prompt == Prompts.Space)
                    {
                        Panel = new ActionPanelOverworldEncounterSpace(ActivePlayer, MapManager, ActivePlayer.ActionHolder, Current, Active);
                    }
                    else if (Prompt == Prompts.DefensiveRoll)
                    {
                        Panel = new ActionPanelOverworldEncounterDefensiveRoll(ActivePlayer, MapManager, ActivePlayer.ActionHolder, Current, Active);
                    }
                    else if (Prompt == Prompts.EncounterDecision)
                    {
                        Panel = new ActionPanelOverworldEncounterDecision(ActivePlayer, MapManager, ActivePlayer.ActionHolder, Current, Active);
                    }
                    else if (Prompt == Prompts.TemporaryHitPoints)
                    {
                        Panel = new ActionPanelOverworldEncounterTemporaryHitPoints(ActivePlayer, MapManager, ActivePlayer.ActionHolder, Current, Active);
                    }
                    else if (Prompt == Prompts.Displacement)
                    {
                        Panel = new ActionPanelOverworldEncounterDisplacement(ActivePlayer, MapManager, ActivePlayer.ActionHolder, Current, Active);
                    }
                    else
                    {
                        // No panel of the turn is left, for example after a prompt: an activity that was in progress lost its panel and cannot go on.
                        Current.EndInterruptedActivity();
                        Panel = new ActionPanelOverworldEncounter(ActivePlayer, MapManager, ActivePlayer.ActionHolder, Current, Active);
                    }
                    ActivePlayer.ActionHolder.AddToPanelListAndSelect(Panel);
                }

                // A maneuver or a spell that lets the player choose where it moves a creature opens that choice over the turn's panel.
                if (Prompt == Prompts.Turn && Current.IsChoosingDisplacement(ActivePlayer) && !HasDisplacementPanel(ActivePlayer))
                {
                    ActivePlayer.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterDisplacement(ActivePlayer, MapManager, ActivePlayer.ActionHolder, Current, Active));
                }
            }
        }

        private static bool HasDisplacementPanel(PlayerOverseer User)
        {
            foreach (ActionPanel ActivePanel in User.ActionHolder.GetActionPanels())
            {
                if (ActivePanel is ActionPanelOverworldEncounterDisplacement)
                {
                    return true;
                }
            }

            return false;
        }

        // In real time no choice waits for a player: each local player with a combatant in the fight follows it in the real-time view.
        private void UpdateRealTimePanels(NavMapGameManager MapManager)
        {
            foreach (PlayerOverseer ActivePlayer in MapManager.ListLocalPlayer)
            {
                PlayerCharacter LocalCombatant = GetLocalCombatant(ActivePlayer);
                if (LocalCombatant == null || ActivePlayer.ActionHolder == null)
                {
                    continue;
                }

                if (ActionCombat.HasPlayer(LocalCombatant))
                {
                    ShowActionPanel(MapManager, ActivePlayer, LocalCombatant);
                    continue;
                }

                ActivePlayer.Session.WatchFight(LocalCombatant);
                bool HasPanel = false;
                foreach (ActionPanel ActivePanel in ActivePlayer.ActionHolder.GetActionPanels())
                {
                    if (ActivePanel is ActionPanelOverworldEncounterRealTime)
                    {
                        HasPanel = true;
                        break;
                    }
                }

                if (!HasPanel)
                {
                    ActivePlayer.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterRealTime(ActivePlayer, MapManager, ActivePlayer.ActionHolder, Current, LocalCombatant));
                }
            }
        }

        // A player drives its own character in the fight, seen from behind it.
        private void ShowActionPanel(NavMapGameManager MapManager, PlayerOverseer ActivePlayer, PlayerCharacter LocalCombatant)
        {
            foreach (ActionPanel ActivePanel in ActivePlayer.ActionHolder.GetActionPanels())
            {
                if (ActivePanel is ActionPanelOverworldEncounterAction)
                {
                    return;
                }
            }

            ActivePlayer.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterAction(ActivePlayer, MapManager, ActivePlayer.ActionHolder, Current, LocalCombatant));
        }

        private void UpdateSpectatorPanels(NavMapGameManager MapManager)
        {
            foreach (PlayerOverseer Spectator in ListSpectator)
            {
                if (Spectator.ActionHolder == null)
                {
                    continue;
                }

                // End removes every spectator panel, so one still shown belongs to the current encounter.
                bool HasPanel = false;
                foreach (ActionPanel ActivePanel in Spectator.ActionHolder.GetActionPanels())
                {
                    if (ActivePanel is ActionPanelOverworldEncounterSpectator)
                    {
                        HasPanel = true;
                        break;
                    }
                }

                if (!HasPanel)
                {
                    Spectator.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterSpectator(Spectator, MapManager, Spectator.ActionHolder, Current));
                }
            }
        }

        private void RemoveSpectatorPanels()
        {
            foreach (PlayerOverseer Spectator in ListSpectator)
            {
                if (Spectator.ActionHolder == null)
                {
                    continue;
                }

                List<ActionPanel> ListPanels = Spectator.ActionHolder.GetActionPanels();
                for (int P = ListPanels.Count - 1; P >= 0; P--)
                {
                    if (ListPanels[P] is ActionPanelOverworldEncounterSpectator)
                    {
                        Spectator.ActionHolder.Remove(ListPanels[P]);
                    }
                }
            }

            ListSpectator.Clear();
        }

        private void EnsureMovementContestPanel(NavMapGameManager MapManager, PlayerOverseer User, PlayerCharacter Chooser)
        {
            if (!User.ActionHolder.HasMainPanel || !(User.ActionHolder.Last() is ActionPanelOverworldMovementContest))
            {
                User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldMovementContest(User, MapManager, User.ActionHolder, Current, Chooser));
            }
        }

        private void RemoveStalePanels(PlayerOverseer User, PlayerOverseer ActiveUser, PlayerCharacter Active, Prompts Prompt)
        {
            List<ActionPanel> ListPanels = User.ActionHolder.GetActionPanels();
            for (int P = ListPanels.Count - 1; P >= 0; P--)
            {
                OverworldEncounterPanel EncounterPanel = ListPanels[P] as OverworldEncounterPanel;
                bool IsFreeActionPanel = EncounterPanel is ActionPanelOverworldEncounterFreeAction;
                bool IsTurnEndConditionPanel = EncounterPanel is ActionPanelOverworldEncounterTurnEndCondition;
                bool IsAreaStepPanel = EncounterPanel is ActionPanelOverworldEncounterAreaStep;
                bool IsGrantedMovePanel = EncounterPanel is ActionPanelOverworldEncounterGrantedMove || EncounterPanel is ActionPanelOverworldEncounterGrantedDestination;
                bool IsSpellTargetPanel = EncounterPanel is ActionPanelOverworldEncounterSpellTarget;
                bool IsMovementDestinationPanel = EncounterPanel is ActionPanelOverworldEncounterMovementDestination;
                bool IsSpacePanel = EncounterPanel is ActionPanelOverworldEncounterSpace;
                bool IsContestPanel = EncounterPanel is ActionPanelOverworldMovementContest;
                bool IsTemporaryHitPointsPanel = EncounterPanel is ActionPanelOverworldEncounterTemporaryHitPoints;
                bool IsDefensiveRollPanel = EncounterPanel is ActionPanelOverworldEncounterDefensiveRoll;
                bool IsEncounterDecisionPanel = EncounterPanel is ActionPanelOverworldEncounterDecision;
                bool IsDisplacementPanel = EncounterPanel is ActionPanelOverworldEncounterDisplacement;
                if (EncounterPanel != null && EncounterPanel.Encounter == Current && Prompt == Prompts.MovementContest)
                {
                    if (IsContestPanel && EncounterPanel.Character != Active)
                    {
                        User.ActionHolder.Remove(ListPanels[P]);
                    }
                    continue;
                }
                // The panel answers another prompt than the one open now.
                bool ShowsOtherPrompt = IsFreeActionPanel != (Prompt == Prompts.FreeAction) || IsAreaStepPanel != (Prompt == Prompts.AreaDamageStep);
                ShowsOtherPrompt = ShowsOtherPrompt || IsGrantedMovePanel != (Prompt == Prompts.GrantedMove) || IsSpellTargetPanel != (Prompt == Prompts.ReactionTarget);
                ShowsOtherPrompt = ShowsOtherPrompt || IsMovementDestinationPanel != (Prompt == Prompts.MovementDestination) || IsSpacePanel != (Prompt == Prompts.Space);
                ShowsOtherPrompt = ShowsOtherPrompt || IsTurnEndConditionPanel != (Prompt == Prompts.TurnEndCondition) || IsTemporaryHitPointsPanel != (Prompt == Prompts.TemporaryHitPoints);
                ShowsOtherPrompt = ShowsOtherPrompt || IsDefensiveRollPanel != (Prompt == Prompts.DefensiveRoll) || IsEncounterDecisionPanel != (Prompt == Prompts.EncounterDecision);
                // During the turn of the creature that chooses, the choice is open over the turn's panel.
                ShowsOtherPrompt = ShowsOtherPrompt || (Prompt == Prompts.Displacement && !IsDisplacementPanel);
                if (EncounterPanel != null && (User != ActiveUser || EncounterPanel.Encounter != Current || EncounterPanel.Character != Active || ShowsOtherPrompt || IsContestPanel))
                {
                    User.ActionHolder.Remove(ListPanels[P]);
                }
            }
        }

        public void End(NavMapGameManager MapManager)
        {
            foreach (PlayerCharacter Combatant in Current.Fight.Bodies)
            {
                Combatant.Combat.HiddenFromBattle = false;
            }

            Current.End();
            Current.Fight.Record.Ended = true;
            Current = null;
            RemoveSpectatorPanels();
            foreach (PlayerOverseer ActivePlayer in MapManager.ListLocalPlayer)
            {
                if (ActivePlayer == null)
                {
                    continue;
                }

                RemoveStalePanels(ActivePlayer, null, null, Prompts.Turn);
                ActivePlayer.EndActionView();
                if (ActivePlayer.Session != null && ActivePlayer.Session.Fighting)
                {
                    ActivePlayer.Session.WatchFight(ActivePlayer.Session.Controlled);
                }
            }
        }
    }
}
