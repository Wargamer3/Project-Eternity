using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The fights of the world: it starts one when two sides see each other, and ends it once nobody is left to fight. In real time several go on at once, each on its own, until two of
    /// them meet and become one. A fight in turns has the world for itself.
    /// </summary>
    [FirstUpdateMethods(nameof(Update), nameof(TryStart))]
    public sealed class OverworldEncounterManager
    {
        private enum Prompts { Turn, FreeAction, AreaDamageStep, GrantedMove, ReactionTarget, MovementDestination, Space, MovementContest, TurnEndCondition, TemporaryHitPoints,
            DefensiveRoll, EncounterDecision, Displacement }

        public readonly CombatRelations Relations;
        // How often the others around a real-time fight look whether they join it, and whether two fights meet.
        private const double WitnessSeconds = .5d;
        // One that gave up a fight takes it up again with a foe this close.
        private const float TruceMeters = 6f;
        // A creature that sees a fight doesn't keep out of it with a foe this close.
        private const float ThreatMeters = 9f;

        // How long a creature of a real-time fight thinks in one frame. The rest of its decision waits for the next one.
        private const double LongestThoughtMilliseconds = 4d;

        // The encounters that start from now on play in real time instead of in turns.
        public bool RealTimeEncounters;
        private double WitnessRemaining;
        // The fights that go on now, oldest first.
        public readonly List<OverworldEncounter> ListEncounter;
        // The one of them whose creatures may decide in this frame.
        private int DecidingEncounterIndex;
        // Every fight of the session, oldest first, kept in memory so its log can be read after it ends.
        public readonly List<FightRecord> ListFightRecord;

        public OverworldEncounterManager()
        {
            Relations = new CombatRelations();
            ListEncounter = new List<OverworldEncounter>();
            ListFightRecord = new List<FightRecord>();
        }

        // The encounter goes on from now, and its record joins the fights of the session.
        public void StartEncounter(OverworldEncounter Encounter)
        {
            ListEncounter.Add(Encounter);
            Encounter.Fight.Record.Number = ListFightRecord.Count + 1;
            ListFightRecord.Add(Encounter.Fight.Record);
        }


        // The fight of the player: the one its character is in, or else one of its other characters, or the one it watches. Null without one.
        public OverworldEncounter GetFollowedEncounter(PlayerOverseer Player)
        {
            if (Player == null || Player.Session == null)
            {
                return null;
            }

            if (Player.Session.Controlled != null && ListEncounter.Contains(Player.Session.Controlled.Combat.CombatEncounter))
            {
                return Player.Session.Controlled.Combat.CombatEncounter;
            }

            foreach (OverworldEncounter ActiveEncounter in ListEncounter)
            {
                if (GetLocalCombatant(ActiveEncounter, Player) != null || ActiveEncounter.ListSpectator.Contains(Player))
                {
                    return ActiveEncounter;
                }
            }

            return null;
        }

        // The world stands still while a player gives orders, in whichever fight.
        public bool IsPausedForOrders()
        {
            foreach (OverworldEncounter ActiveEncounter in ListEncounter)
            {
                if (ActiveEncounter.IsPausedForOrders())
                {
                    return true;
                }
            }

            return false;
        }

        // The walls the spells of every fight raised.
        public List<SpellBarrier> GetSpellBarriers()
        {
            List<SpellBarrier> ListBarrier = new List<SpellBarrier>();
            foreach (OverworldEncounter ActiveEncounter in ListEncounter)
            {
                ListBarrier.AddRange(ActiveEncounter.Fight.GetSpellBarriers());
            }

            return ListBarrier;
        }

        // The combatant of each local player who fights in the encounter.
        private static List<PlayerCharacter> GetLocalCombatants(OverworldEncounter Encounter, NavMapGameManager MapManager)
        {
            List<PlayerCharacter> ListLocalCombatant = new List<PlayerCharacter>();
            foreach (PlayerOverseer LocalPlayer in MapManager.ListLocalPlayer)
            {
                PlayerCharacter LocalCombatant = GetLocalCombatant(Encounter, LocalPlayer);
                if (LocalCombatant != null)
                {
                    ListLocalCombatant.Add(LocalCombatant);
                }
            }

            return ListLocalCombatant;
        }

        // The controlled character of the player in the encounter, or else the first of its assigned ones there. Null when none of them fights in it.
        private static PlayerCharacter GetLocalCombatant(OverworldEncounter Encounter, PlayerOverseer LocalPlayer)
        {
            if (LocalPlayer == null || LocalPlayer.Session == null)
            {
                return null;
            }

            if (LocalPlayer.Session.Controlled != null && Encounter.Fight.Bodies.Contains(LocalPlayer.Session.Controlled))
            {
                return LocalPlayer.Session.Controlled;
            }

            foreach (PlayerCharacter AssignedCharacter in LocalPlayer.Session.Assigned)
            {
                if (Encounter.Fight.Bodies.Contains(AssignedCharacter))
                {
                    return AssignedCharacter;
                }
            }

            return null;
        }

        // The zones and the barriers the spells leave on the field of each fight, shown each frame once the overlays of the last frame are cleared.
        public void AddFieldOverlays(NavMapGameManager MapManager)
        {
            foreach (OverworldEncounter ActiveEncounter in ListEncounter)
            {
                if (!ActiveEncounter.HasHostilePair())
                {
                    continue;
                }

                List<PlayerCharacter> ListLocalCombatant = GetLocalCombatants(ActiveEncounter, MapManager);
                EncounterSpellZoneOutlines.Add(ActiveEncounter.Fight, ListLocalCombatant, MapManager);
                EncounterLeashDrawing.Add(ActiveEncounter.Fight, MapManager);
                EncounterSpellBarrierDrawing.Add(ActiveEncounter.Fight, MapManager);
                ActiveEncounter.FieldEffects.Play(ActiveEncounter.Fight, ListLocalCombatant);
                if (ActiveEncounter.RealTime)
                {
                    ActionAreaWarningDrawing.Add(ActiveEncounter.Action, ListLocalCombatant, MapManager);
                }
            }
        }

        public void Update(NavMapGameManager MapManager, IEnumerable<MapInfo> Areas, GameTime gameTime)
        {
            List<MapInfo> ListSimulatedChunk = new List<MapInfo>(Areas);
            ShareDecisions();
            foreach (OverworldEncounter ActiveEncounter in new List<OverworldEncounter>(ListEncounter))
            {
                UpdateEncounter(MapManager, ActiveEncounter, ListSimulatedChunk, gameTime);
            }

            BringTogether(MapManager, ListSimulatedChunk, gameTime.ElapsedGameTime.TotalSeconds);
            foreach (MapInfo ActiveArea in ListSimulatedChunk)
            {
                if (TryStart(ActiveArea, ListSimulatedChunk))
                {
                    UpdatePlayerPanels(MapManager, ListEncounter[ListEncounter.Count - 1]);
                    return;
                }
            }
        }

        // A decision takes a moment to think out: one creature decides in a frame, and the fights take turns.
        private void ShareDecisions()
        {
            DecidingEncounterIndex = (DecidingEncounterIndex + 1) % Math.Max(1, ListEncounter.Count);
            for (int E = 0; E < ListEncounter.Count; E++)
            {
                if (!ListEncounter[E].RealTime)
                {
                    continue;
                }

                ListEncounter[E].Action.LongestThoughtMilliseconds = LongestThoughtMilliseconds;
                if (E != DecidingEncounterIndex)
                {
                    ListEncounter[E].Action.SkipDecisionTurn();
                }
            }
        }

        private void UpdateEncounter(NavMapGameManager MapManager, OverworldEncounter ActiveEncounter, List<MapInfo> ListSimulatedChunk, GameTime gameTime)
        {
            if (!ActiveEncounter.HasHostilePair())
            {
                // A Strike's damage lands when its swing reaches the target; the fight waits for the last swings to end and the fallen to finish falling.
                ActiveEncounter.UpdateLastBlows(gameTime.ElapsedGameTime.TotalSeconds);
                if (!ActiveEncounter.IsShowingLastBlows())
                {
                    End(MapManager, ActiveEncounter);
                }

                return;
            }

            // Nobody is around anymore: they see each other again, and start over, when somebody comes back.
            if (ActiveEncounter.RealTime && !IsSimulated(ActiveEncounter, ListSimulatedChunk))
            {
                End(MapManager, ActiveEncounter);
                return;
            }

            ActiveEncounter.AnnouncesTurns = GetLocalCombatants(ActiveEncounter, MapManager).Count > 0;
            ActiveEncounter.Update(gameTime);
            if (ActiveEncounter.RealTime)
            {
                UpdateRealTimePanels(MapManager, ActiveEncounter);
            }
            else
            {
                UpdatePlayerPanels(MapManager, ActiveEncounter);
            }

            UpdateSpectatorPanels(MapManager, ActiveEncounter);
        }

        private static bool IsSimulated(OverworldEncounter Encounter, List<MapInfo> ListSimulatedChunk)
        {
            foreach (PlayerCharacter Combatant in Encounter.Fight.Bodies)
            {
                if (Combatant.CurrentHP > 0 && Combatant.SharedMapContex != null && ListSimulatedChunk.Contains(Combatant.SharedMapContex.CurrentMapInfo))
                {
                    return true;
                }
            }

            return false;
        }

        // Now and then, those in sight of a fight in real time come to it, and two fights in sight of each other become one.
        private void BringTogether(NavMapGameManager MapManager, List<MapInfo> ListSimulatedChunk, double Seconds)
        {
            WitnessRemaining -= Seconds;
            if (WitnessRemaining > 0d)
            {
                return;
            }

            WitnessRemaining = WitnessSeconds;
            foreach (OverworldEncounter ActiveEncounter in ListEncounter)
            {
                if (IsOpen(ActiveEncounter))
                {
                    TakeInWitnesses(ActiveEncounter, ListSimulatedChunk);
                }
            }

            for (int E = 0; E < ListEncounter.Count; E++)
            {
                for (int O = E + 1; O < ListEncounter.Count; O++)
                {
                    if (IsOpen(ListEncounter[E]) && IsOpen(ListEncounter[O]) && HaveMet(ListEncounter[E], ListEncounter[O]))
                    {
                        // The others look again next time.
                        Merge(MapManager, ListEncounter[E], ListEncounter[O]);
                        return;
                    }
                }
            }
        }

        private static bool IsOpen(OverworldEncounter Encounter)
        {
            return Encounter.RealTime && Encounter.IsOpenToOthers && Encounter.HasHostilePair();
        }

        private bool HaveMet(OverworldEncounter FirstEncounter, OverworldEncounter SecondEncounter)
        {
            return IsAnybodyInSightOfFoe(FirstEncounter, SecondEncounter) || IsAnybodyInSightOfFoe(SecondEncounter, FirstEncounter);
        }

        private bool IsAnybodyInSightOfFoe(OverworldEncounter Encounter, OverworldEncounter OtherEncounter)
        {
            foreach (PlayerCharacter Combatant in OtherEncounter.Fight.Bodies)
            {
                if (Combatant.CurrentHP > 0 && IsInSightOfFoe(Encounter, Combatant))
                {
                    return true;
                }
            }

            return false;
        }

        // The older one goes on, unless only the other one has a player, whose view then stays as it is.
        private void Merge(NavMapGameManager MapManager, OverworldEncounter OlderEncounter, OverworldEncounter NewerEncounter)
        {
            OverworldEncounter KeptEncounter = OlderEncounter;
            OverworldEncounter MetEncounter = NewerEncounter;
            if (GetLocalCombatants(OlderEncounter, MapManager).Count == 0 && GetLocalCombatants(NewerEncounter, MapManager).Count > 0)
            {
                KeptEncounter = NewerEncounter;
                MetEncounter = OlderEncounter;
            }

            KeptEncounter.TakeOver(MetEncounter);
            foreach (PlayerOverseer ActivePlayer in MapManager.ListLocalPlayer)
            {
                RemovePanelsOf(ActivePlayer, MetEncounter);
            }

            foreach (PlayerOverseer Spectator in MetEncounter.ListSpectator)
            {
                if (!KeptEncounter.ListSpectator.Contains(Spectator))
                {
                    KeptEncounter.ListSpectator.Add(Spectator);
                }
            }

            End(MapManager, MetEncounter);
        }

        private static void RemovePanelsOf(PlayerOverseer Player, OverworldEncounter Encounter)
        {
            if (Player == null || Player.ActionHolder == null)
            {
                return;
            }

            List<ActionPanel> ListPanels = Player.ActionHolder.GetActionPanels();
            for (int P = ListPanels.Count - 1; P >= 0; P--)
            {
                OverworldEncounterPanel EncounterPanel = ListPanels[P] as OverworldEncounterPanel;
                if (EncounterPanel != null && EncounterPanel.Encounter == Encounter)
                {
                    Player.ActionHolder.Remove(ListPanels[P]);
                }
            }
        }

        // In real time, a fight somewhere doesn't keep another one from starting. In turns, there is one at a time.
        private bool CanStartEncounter()
        {
            foreach (OverworldEncounter ActiveEncounter in ListEncounter)
            {
                if (!RealTimeEncounters || !ActiveEncounter.RealTime)
                {
                    return false;
                }
            }

            return true;
        }

        // Starts an encounter when someone in the chunk sees a hostile character, in this chunk or in another one, and neither of them fights yet.
        public bool TryStart(MapInfo Area, List<MapInfo> ListSimulatedChunk)
        {
            if (!CanStartEncounter() || Area == null || Area.People == null)
            {
                return false;
            }

            PlayerCharacter Observer = null;
            PlayerCharacter Target = null;
            for (int P = 0; P < Area.People.Count && Observer == null; P++)
            {
                PlayerCharacter ActiveCharacter = Area.People[P];
                if (!CanJoinEncounter(ActiveCharacter, Area) || ActiveCharacter.Combat.CombatEncounter != null || ActiveCharacter.AI.Belief == null)
                {
                    continue;
                }

                foreach (PlayerCharacter ActiveSeenCharacter in ActiveCharacter.AI.Belief.ListVisibleCharacter)
                {
                    if (ActiveSeenCharacter != null && ActiveSeenCharacter.SharedMapContex != null && ListSimulatedChunk.Contains(ActiveSeenCharacter.SharedMapContex.CurrentMapInfo)
                        && ActiveSeenCharacter.Combat.CombatEncounter == null && !ActiveSeenCharacter.Combat.HiddenFromBattle && !ActiveSeenCharacter.Combat.InPractice && ActiveSeenCharacter.SceneHold == null
                        && Relations.IsHostile(ActiveCharacter, ActiveSeenCharacter) && !IsAtTruce(ActiveCharacter, ActiveSeenCharacter) && !ThingDisguise.Fools(ActiveSeenCharacter, ActiveCharacter))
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

        // Those in sight of a foe that fights join it, with the others who guard the same room or go the same round. One that only sees friends run by stays where it is, and those
        // the group of the player can't face yet keep out of it until some of its foes are down.
        private void TakeInWitnesses(OverworldEncounter Encounter, List<MapInfo> ListSimulatedChunk)
        {
            List<PlayerCharacter> ListOutsider = GetOutsiders(ListSimulatedChunk);
            List<PlayerCharacter> ListWitness = new List<PlayerCharacter>();
            foreach (PlayerCharacter Outsider in ListOutsider)
            {
                bool HasReason = IsInSightOfFoe(Encounter, Outsider) || Bystanders.ComesToHelpAnyone(Outsider, Encounter.Fight.Bodies);
                if (ListWitness.Contains(Outsider) || !HasReason || Bystanders.StaysOut(Outsider, Encounter.Fight.Bodies))
                {
                    continue;
                }

                List<PlayerCharacter> ListArrival = new List<PlayerCharacter>(ListWitness);
                ListArrival.Add(Outsider);
                foreach (PlayerCharacter Companion in ListOutsider)
                {
                    if (!ListArrival.Contains(Companion) && WorldStream.DungeonPlaces.GuardTogether(Outsider, Companion))
                    {
                        ListArrival.Add(Companion);
                    }
                }

                if (HasToFight(Encounter, Outsider) || Encounter.Action.Reinforcements.CanBeFaced(ListArrival))
                {
                    ListWitness = ListArrival;
                }
            }

            Encounter.TakeIn(ListWitness);
        }

        // Only the creatures of a dungeon keep out of a fight they see, unless those they guard with are in it or a foe comes right up to them.
        private bool HasToFight(OverworldEncounter Encounter, PlayerCharacter Witness)
        {
            if (!WorldStream.DungeonPlaces.GuardTogether(Witness, Witness))
            {
                return true;
            }

            foreach (PlayerCharacter Combatant in Encounter.Fight.Bodies)
            {
                if (Combatant.CurrentHP <= 0)
                {
                    continue;
                }

                bool IsClose = CombatFrame.Distance(Combatant, Witness) <= ThreatMeters * PracticeMath.UnitsPerMeter;
                if (WorldStream.DungeonPlaces.GuardTogether(Witness, Combatant) || (IsClose && Relations.IsHostile(Combatant, Witness)))
                {
                    return true;
                }
            }

            return false;
        }

        // Everyone in the simulated chunks who could join a fight and isn't in one.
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

        private bool IsInSightOfFoe(OverworldEncounter Encounter, PlayerCharacter Outsider)
        {
            foreach (PlayerCharacter Combatant in Encounter.Fight.Bodies)
            {
                if (Combatant.CurrentHP > 0 && Combatant.AI.Belief != null && Combatant.AI.Belief.ListVisibleCharacter.Contains(Outsider) && Relations.IsHostile(Combatant, Outsider)
                    && !IsAtTruce(Combatant, Outsider) && !ThingDisguise.Fools(Outsider, Combatant))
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
                && !Character.Combat.InPractice && Character.SceneHold == null && Character.CurrentHP > 0;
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
                        if (!CanJoinEncounter(NearbyCharacter, SimulatedChunk) || NearbyCharacter.Combat.CombatEncounter != null || ListParticipants.Contains(NearbyCharacter))
                        {
                            continue;
                        }

                        // Someone who sides with both stays out of it, as the neighbors of a villager attacked by one of the household.
                        if (Relations.IsAllied(NearbyCharacter, Observer) && Relations.IsAllied(NearbyCharacter, Target))
                        {
                            continue;
                        }

                        if (Bystanders.StaysOut(NearbyCharacter, ListParticipants))
                        {
                            continue;
                        }

                        foreach (PlayerCharacter ActiveParticipant in ListParticipants)
                        {
                            bool Visible = ActiveParticipant.AI.Belief != null && ActiveParticipant.AI.Belief.ListVisibleCharacter.Contains(NearbyCharacter);
                            bool Together = WorldStream.DungeonPlaces.AreTogether(ActiveParticipant, NearbyCharacter)
                                || (RealTimeEncounters && WorldStream.DungeonPlaces.GuardTogether(ActiveParticipant, NearbyCharacter));
                            bool Related = Relations.IsHostile(ActiveParticipant, NearbyCharacter) || Relations.IsAllied(ActiveParticipant, NearbyCharacter);
                            if ((Visible || Together || Bystanders.ComesToHelp(NearbyCharacter, ActiveParticipant)) && Related)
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

        private void UpdatePlayerPanels(NavMapGameManager MapManager, OverworldEncounter Encounter)
        {
            PlayerCharacter Active = null;
            Prompts Prompt = Prompts.Turn;
            AreaDamageStepChoice Reaction = Encounter.GetAreaDamageStep();
            GrantedMove Move = Encounter.GrantedMoves.GetCurrent();
            SpellTargetChoice ReactionTarget = Encounter.GetSpellTargetChoice();
            MovementDestinationChoice MovementDestination = Encounter.GetMovementDestinationChoice();
            SpaceChoice PendingSpace = Encounter.GetSpaceChoice();
            DefensiveRollChoice DefensiveRoll = Encounter.GetDefensiveRollChoice();
            EncounterDecision Decision = Encounter.GetEncounterDecision();
            TemporaryHitPointOffer TemporaryHitPoints = Encounter.GetTemporaryHitPointOffer();
            Active = Encounter.GetMovementContestChooser();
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
            else if (Encounter.GetTurnEndConditionChooser() != null)
            {
                Active = Encounter.GetTurnEndConditionChooser();
                Prompt = Prompts.TurnEndCondition;
            }
            else if (Encounter.HasPendingDisplacement() && Encounter.DisplacementChooser() != Encounter.Fight.Acting)
            {
                Active = Encounter.DisplacementChooser();
                Prompt = Prompts.Displacement;
            }
            else
            {
                Active = Encounter.GetFreeActionChooser();
                if (Active != null)
                {
                    Prompt = Prompts.FreeAction;
                }
                else
                {
                    Active = Encounter.Fight.Acting;
                }
            }

            PlayerOverseer ActiveUser = OverworldEncounter.GetManualUser(Active);

            foreach (PlayerOverseer ActivePlayer in MapManager.ListLocalPlayer)
            {
                if (ActivePlayer == null || ActivePlayer.Session == null || ActivePlayer.ActionHolder == null)
                {
                    continue;
                }

                OverworldEncounter FollowedEncounter = GetFollowedEncounter(ActivePlayer);
                if (FollowedEncounter != null && FollowedEncounter != Encounter)
                {
                    continue;
                }

                RemoveStalePanels(ActivePlayer, Encounter, ActiveUser, Active, Prompt);
                if (Prompt == Prompts.MovementContest && ActivePlayer != ActiveUser)
                {
                    if (ActivePlayer.ActionHolder.HasMainPanel && ActivePlayer.ActionHolder.Last() is OverworldEncounterPanel)
                    {
                        EnsureMovementContestPanel(MapManager, Encounter, ActivePlayer, Active);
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
                    EnsureMovementContestPanel(MapManager, Encounter, ActivePlayer, Active);
                    continue;
                }
                bool HasPanel = false;
                foreach (ActionPanel ActivePanel in ActivePlayer.ActionHolder.GetActionPanels())
                {
                    OverworldEncounterPanel EncounterPanel = ActivePanel as OverworldEncounterPanel;
                    if (EncounterPanel != null && EncounterPanel.Encounter == Encounter && EncounterPanel.Character == Active)
                    {
                        HasPanel = true;
                        break;
                    }
                }

                // The new turn's announcement plays before its choices open.
                if (!HasPanel && (Prompt == Prompts.Turn || Prompt == Prompts.FreeAction) && Encounter.AnnouncingTurn)
                {
                    continue;
                }

                if (!HasPanel)
                {
                    OverworldEncounterPanel Panel;
                    if (Prompt == Prompts.FreeAction)
                    {
                        Panel = new ActionPanelOverworldEncounterFreeAction(ActivePlayer, MapManager, ActivePlayer.ActionHolder, Encounter, Active);
                    }
                    else if (Prompt == Prompts.TurnEndCondition)
                    {
                        Panel = new ActionPanelOverworldEncounterTurnEndCondition(ActivePlayer, MapManager, ActivePlayer.ActionHolder, Encounter, Active);
                    }
                    else if (Prompt == Prompts.AreaDamageStep)
                    {
                        Panel = new ActionPanelOverworldEncounterAreaStep(ActivePlayer, MapManager, ActivePlayer.ActionHolder, Encounter, Active);
                    }
                    else if (Prompt == Prompts.GrantedMove)
                    {
                        Panel = new ActionPanelOverworldEncounterGrantedMove(ActivePlayer, MapManager, ActivePlayer.ActionHolder, Encounter, Encounter.GrantedMoves.GetCurrent());
                    }
                    else if (Prompt == Prompts.ReactionTarget)
                    {
                        Panel = new ActionPanelOverworldEncounterSpellTarget(ActivePlayer, MapManager, ActivePlayer.ActionHolder, Encounter, Active);
                    }
                    else if (Prompt == Prompts.MovementDestination)
                    {
                        Panel = new ActionPanelOverworldEncounterMovementDestination(ActivePlayer, MapManager, ActivePlayer.ActionHolder, Encounter, Active);
                    }
                    else if (Prompt == Prompts.Space)
                    {
                        Panel = new ActionPanelOverworldEncounterSpace(ActivePlayer, MapManager, ActivePlayer.ActionHolder, Encounter, Active);
                    }
                    else if (Prompt == Prompts.DefensiveRoll)
                    {
                        Panel = new ActionPanelOverworldEncounterDefensiveRoll(ActivePlayer, MapManager, ActivePlayer.ActionHolder, Encounter, Active);
                    }
                    else if (Prompt == Prompts.EncounterDecision)
                    {
                        Panel = new ActionPanelOverworldEncounterDecision(ActivePlayer, MapManager, ActivePlayer.ActionHolder, Encounter, Active);
                    }
                    else if (Prompt == Prompts.TemporaryHitPoints)
                    {
                        Panel = new ActionPanelOverworldEncounterTemporaryHitPoints(ActivePlayer, MapManager, ActivePlayer.ActionHolder, Encounter, Active);
                    }
                    else if (Prompt == Prompts.Displacement)
                    {
                        Panel = new ActionPanelOverworldEncounterDisplacement(ActivePlayer, MapManager, ActivePlayer.ActionHolder, Encounter, Active);
                    }
                    else
                    {
                        // No panel of the turn is left, for example after a prompt: an activity that was in progress lost its panel and cannot go on.
                        Encounter.EndInterruptedActivity();
                        Panel = new ActionPanelOverworldEncounter(ActivePlayer, MapManager, ActivePlayer.ActionHolder, Encounter, Active);
                    }
                    ActivePlayer.ActionHolder.AddToPanelListAndSelect(Panel);
                }

                // A maneuver or a spell that lets the player choose where it moves a creature opens that choice over the turn's panel.
                if (Prompt == Prompts.Turn && Encounter.IsChoosingDisplacement(ActivePlayer) && !HasDisplacementPanel(ActivePlayer))
                {
                    ActivePlayer.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterDisplacement(ActivePlayer, MapManager, ActivePlayer.ActionHolder, Encounter, Active));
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
        private void UpdateRealTimePanels(NavMapGameManager MapManager, OverworldEncounter Encounter)
        {
            foreach (PlayerOverseer ActivePlayer in MapManager.ListLocalPlayer)
            {
                PlayerCharacter LocalCombatant = GetLocalCombatant(Encounter, ActivePlayer);
                if (LocalCombatant == null || ActivePlayer.ActionHolder == null || GetFollowedEncounter(ActivePlayer) != Encounter)
                {
                    continue;
                }

                if (ActionCombat.HasPlayer(LocalCombatant))
                {
                    ShowActionPanel(MapManager, Encounter, ActivePlayer, LocalCombatant);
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
                    ActivePlayer.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterRealTime(ActivePlayer, MapManager, ActivePlayer.ActionHolder, Encounter, LocalCombatant));
                }
            }
        }

        // A player drives its own character in the fight, seen from behind it.
        private void ShowActionPanel(NavMapGameManager MapManager, OverworldEncounter Encounter, PlayerOverseer ActivePlayer, PlayerCharacter LocalCombatant)
        {
            foreach (ActionPanel ActivePanel in ActivePlayer.ActionHolder.GetActionPanels())
            {
                if (ActivePanel is ActionPanelOverworldEncounterAction)
                {
                    return;
                }
            }

            ActivePlayer.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterAction(ActivePlayer, MapManager, ActivePlayer.ActionHolder, Encounter, LocalCombatant));
        }

        private void UpdateSpectatorPanels(NavMapGameManager MapManager, OverworldEncounter Encounter)
        {
            foreach (PlayerOverseer Spectator in Encounter.ListSpectator)
            {
                if (Spectator.ActionHolder == null)
                {
                    continue;
                }

                // End removes the spectator panels of a fight, so one still shown belongs to this encounter.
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
                    Spectator.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterSpectator(Spectator, MapManager, Spectator.ActionHolder, Encounter));
                }
            }
        }

        private void RemoveSpectatorPanels(OverworldEncounter Encounter)
        {
            foreach (PlayerOverseer Spectator in Encounter.ListSpectator)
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

            Encounter.ListSpectator.Clear();
        }

        private void EnsureMovementContestPanel(NavMapGameManager MapManager, OverworldEncounter Encounter, PlayerOverseer User, PlayerCharacter Chooser)
        {
            if (!User.ActionHolder.HasMainPanel || !(User.ActionHolder.Last() is ActionPanelOverworldMovementContest))
            {
                User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldMovementContest(User, MapManager, User.ActionHolder, Encounter, Chooser));
            }
        }

        // Encounter: the fight the player follows, null once it follows none: then no panel of a fight stays.
        private void RemoveStalePanels(PlayerOverseer User, OverworldEncounter Encounter, PlayerOverseer ActiveUser, PlayerCharacter Active, Prompts Prompt)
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
                if (EncounterPanel != null && EncounterPanel.Encounter == Encounter && Prompt == Prompts.MovementContest)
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
                if (EncounterPanel != null && (User != ActiveUser || EncounterPanel.Encounter != Encounter || EncounterPanel.Character != Active || ShowsOtherPrompt || IsContestPanel))
                {
                    User.ActionHolder.Remove(ListPanels[P]);
                }
            }
        }

        public void End(NavMapGameManager MapManager, OverworldEncounter Encounter)
        {
            if (MapManager.HasCrimes)
            {
                TownFavors.NoteFight(Encounter);
            }

            foreach (PlayerCharacter Combatant in Encounter.Fight.Bodies)
            {
                Combatant.Combat.HiddenFromBattle = false;
            }

            Encounter.End();
            Encounter.Fight.Record.Ended = true;
            ListEncounter.Remove(Encounter);
            RemoveSpectatorPanels(Encounter);
            foreach (PlayerOverseer ActivePlayer in MapManager.ListLocalPlayer)
            {
                // One that fights elsewhere goes on with it.
                if (ActivePlayer == null || GetFollowedEncounter(ActivePlayer) != null)
                {
                    continue;
                }

                RemoveStalePanels(ActivePlayer, null, null, null, Prompts.Turn);
                ActivePlayer.EndActionView();
                if (ActivePlayer.Session != null && ActivePlayer.Session.Fighting)
                {
                    ActivePlayer.Session.WatchFight(ActivePlayer.Session.Controlled);
                }
            }
        }
    }
}
