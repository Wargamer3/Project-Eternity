using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Text;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Remote Control server's fight commands: places characters and bestiary creatures beside the character the first player controls,
    // reports the encounter with its result log, and ends the encounter or takes the placed characters away again.
    // The game starts the encounter itself once a hero and a monster see each other, or /encounter/start starts it with everything placed,
    // and the local players watch it as spectators.
    public sealed class RemoteEncounterCommands
    {
        // The characters and creatures the commands placed, for /spawn/clear.
        readonly List<PlayerCharacter> ListSpawned;
        // The latest encounter, kept after it ends so its combatants and its log can still be reported.
        OverworldEncounter WatchedEncounter;

        public RemoteEncounterCommands()
        {
            ListSpawned = new List<PlayerCharacter>();
        }

        // Called every update while the server runs.
        public void WatchEncounter(NavMapGameManager Manager)
        {
            if (Manager.Encounters.ListEncounter.Count > 0)
            {
                WatchedEncounter = Manager.Encounters.ListEncounter[Manager.Encounters.ListEncounter.Count - 1];
            }
        }

        public string GetEncounterReport(NavMapGameManager Manager)
        {
            StringBuilder Report = new StringBuilder();
            if (WatchedEncounter == null)
            {
                Report.AppendLine("No encounter.");
                return Report.ToString();
            }

            if (!Manager.Encounters.ListEncounter.Contains(WatchedEncounter))
            {
                Report.AppendLine("The last encounter ended.");
            }

            Report.AppendLine("Encounters under way: " + Manager.Encounters.ListEncounter.Count + ". The latest one:");

            Skirmish Fight = WatchedEncounter.Fight;
            if (Fight.Acting == null)
            {
                Report.AppendLine("Round " + Fight.Round + ", nobody's turn");
            }
            else
            {
                Report.AppendLine("Round " + Fight.Round + ", turn of " + Fight.Acting.Name + " (" + Fight.Acting.Combat.ActionsLeft + " actions left)");
            }

            Report.AppendLine("Real time " + WatchedEncounter.RealTime + ", announcing turn " + WatchedEncounter.AnnouncingTurn + ", paused for orders " + WatchedEncounter.IsPausedForOrders());
            Report.AppendLine("Last: " + Fight.LastResult);
            int StandingHeroes = 0;
            int StandingMonsters = 0;
            foreach (PlayerCharacter Combatant in Fight.Order)
            {
                if (Combatant.CurrentHP > 0 && Combatant.Combat.Side == SkirmishSide.Hero)
                {
                    StandingHeroes++;
                }
                else if (Combatant.CurrentHP > 0)
                {
                    StandingMonsters++;
                }

                Report.AppendLine(GetCombatantLine(Combatant));
            }

            Report.AppendLine("Standing: " + StandingHeroes + " heroes, " + StandingMonsters + " monsters");
            Report.AppendLine();
            Report.AppendLine("Log:");
            foreach (ActionLogHolder.ActionLog ReportedLog in Fight.ResultLog.ListLog)
            {
                Report.AppendLine(ReportedLog.TextLogged);
            }

            return Report.ToString();
        }

        // name=<combatant>; without it, those of everyone.
        public string GetDecisionReport(NameValueCollection Query)
        {
            if (WatchedEncounter == null)
            {
                return "No encounter.";
            }

            StringBuilder Report = new StringBuilder();
            foreach (FightAIDecisionRecord ActiveDecision in WatchedEncounter.Fight.Record.ListAIDecision)
            {
                if (string.IsNullOrEmpty(Query["name"]) || ActiveDecision.Decider.Name == Query["name"])
                {
                    WriteDecision(Report, ActiveDecision);
                }
            }

            if (Report.Length == 0)
            {
                Report.AppendLine("The computer decided nothing for them.");
            }

            return Report.ToString();
        }

        static void WriteDecision(StringBuilder Report, FightAIDecisionRecord ReportedDecision)
        {
            Report.Append("Round " + ReportedDecision.Round + ", " + ReportedDecision.Decider.Name + ", " + ReportedDecision.ActionsLeft + " actions left: ");
            AIDecisionTrace Decision = ReportedDecision.Decision;
            if (Decision == null || Decision.ChosenBehaviorName.Length == 0)
            {
                Report.AppendLine("nothing, the turn ends");
            }
            else
            {
                Report.AppendLine(Decision.ChosenBehaviorName);
            }

            if (Decision != null)
            {
                if (Decision.Outcome.Length > 0)
                {
                    Report.AppendLine("  " + Decision.Outcome);
                }

                foreach (AIBehaviorEvaluation ConsideredBehavior in Decision.ListBehaviorEvaluation)
                {
                    Report.AppendLine("  " + ConsideredBehavior.BehaviorName + ": weight " + ConsideredBehavior.FinalWeight + ", urgency " + ConsideredBehavior.Urgency + ", " + ConsideredBehavior.SuppressionReason);
                }
            }

            Report.AppendLine("  plan: " + string.Join(", ", ReportedDecision.ListPlannedStep));
        }

        // The controlled character leaves the rest of their turn.
        public string EndTurn(NavMapGameManager Manager, out int StatusCode)
        {
            PlayerCharacter ControlledCharacter = RemoteQuery.GetControlledCharacter(Manager);
            if (ControlledCharacter == null || ControlledCharacter.Combat.CombatEncounter == null || ControlledCharacter.Combat.CombatEncounter.Fight.Acting != ControlledCharacter)
            {
                StatusCode = 409;
                return "It is not the turn of the controlled character.";
            }

            StatusCode = 200;
            ControlledCharacter.Combat.CombatEncounter.EndTurn(ControlledCharacter);
            return ControlledCharacter.Name + " ends their turn.";
        }

        static string GetCombatantLine(PlayerCharacter Combatant)
        {
            StringBuilder Line = new StringBuilder();
            Line.Append(Combatant.Name + "  " + Combatant.Combat.Side + "  HP " + Combatant.CurrentHP + "/" + Combatant.MaxHP + "  AC " + Combatant.Combat.AC);
            Line.Append("  at " + RemoteControlServer.FormatVector(Combatant.Position));
            string SlotText = "";
            for (int R = 1; R < Combatant.Combat.Slots.Length; R++)
            {
                if (Combatant.Combat.Slots[R] > 0)
                {
                    SlotText += " " + R + ":" + Combatant.Combat.Slots[R];
                }
            }

            foreach (KeyValuePair<string, int[]> ReservedSlots in Combatant.Combat.DicReservedSlotsBySpellListName)
            {
                for (int R = 1; R < ReservedSlots.Value.Length; R++)
                {
                    if (ReservedSlots.Value[R] > 0)
                    {
                        SlotText += " " + ReservedSlots.Key + " " + R + ":" + ReservedSlots.Value[R];
                    }
                }
            }

            if (SlotText.Length > 0)
            {
                Line.Append("  slots" + SlotText);
            }

            return Line.ToString();
        }

        // character=<path under Characters> or bestiary=<path under Bestiary>, count (bestiary only, default 1),
        // x and y in feet from the controlled character, or from the ground at the center of the camera when nobody is controlled, ai=0 to leave a character to its player.
        public string Spawn(NavMapGameManager Manager, NameValueCollection Query, out int StatusCode)
        {
            StatusCode = 400;
            MapInfo Here;
            Vector3 AnchorPosition;
            if (!RemoteQuery.GetAnchor(Manager, RemoteQuery.GetControlledCharacter(Manager), out Here, out AnchorPosition))
            {
                return "Nobody is controlled and the center of the camera shows no ground to spawn on.";
            }

            float OffsetXFeet;
            float OffsetYFeet;
            int Count;
            if (!RemoteQuery.ParseFloat(Query["x"], 0f, out OffsetXFeet) || !RemoteQuery.ParseFloat(Query["y"], 0f, out OffsetYFeet) || !RemoteQuery.ParseInt(Query["count"], 1, out Count)
                || Count < 1)
            {
                return "x and y must be numbers of feet and count a positive whole number.";
            }

            string CharacterPath = Query["character"];
            string BestiaryPath = Query["bestiary"];
            if (string.IsNullOrEmpty(CharacterPath) && string.IsNullOrEmpty(BestiaryPath))
            {
                return "Give character=<path> or bestiary=<path>.";
            }

            if (!string.IsNullOrEmpty(CharacterPath))
            {
                Count = 1;
            }

            // The spots are in the anchor's frame; each character stands in the loaded chunk under its spot.
            Vector3 Center = AnchorPosition + new Vector3(PracticeMath.ToUnits(OffsetXFeet), PracticeMath.ToUnits(OffsetYFeet), 0f);
            int Columns = Convert.ToInt32(Math.Ceiling(Math.Sqrt(Count)));
            float Spacing = PracticeMath.ToUnits(5f);
            List<Vector3> ListSpot = new List<Vector3>();
            for (int S = 0; S < Count; S++)
            {
                Vector3 Spot = new Vector3(Center.X + (S % Columns - (Columns - 1) * .5f) * Spacing, Center.Y + (S / Columns) * Spacing, Center.Z);
                MapInfo SpotChunk = RemoteQuery.GetChunkUnder(Here, Spot);
                if (SpotChunk == null)
                {
                    return "A spot falls outside the loaded chunks.";
                }

                if (SpotChunk.Heights != null)
                {
                    Vector3 SpotInChunk = ChunkOrigin.Rebase(Spot, Here, SpotChunk);
                    Spot.Z = HeightField.Stand(SpotChunk, SpotInChunk.X, SpotInChunk.Y);
                }

                ListSpot.Add(Spot);
            }

            List<PlayerCharacter> ListPlaced = new List<PlayerCharacter>();
            if (!string.IsNullOrEmpty(CharacterPath))
            {
                PlayerCharacter Hero = new PlayerCharacter(CharacterPath, Manager.Content, Manager, RemoteQuery.GetChunkUnder(Here, ListSpot[0]));
                Hero.Combat.Side = SkirmishSide.Hero;
                ListPlaced.Add(Hero);
            }
            else
            {
                BestiaryEntry Entry = new BestiaryEntry(BestiaryPath);
                for (int C = 0; C < Count; C++)
                {
                    ListPlaced.Add(new PlayerCharacter(Entry, Manager.Content, Manager, RemoteQuery.GetChunkUnder(Here, ListSpot[C])));
                }
            }

            bool AIControlled = Query["ai"] != "0";
            for (int P = 0; P < ListPlaced.Count; P++)
            {
                PlayerCharacter Placed = ListPlaced[P];
                MapInfo SpotChunk = RemoteQuery.GetChunkUnder(Here, ListSpot[P]);
                SpotChunk.Adopt(Placed);
                Placed.Movement.SetPosition(ChunkOrigin.Rebase(ListSpot[P], Here, SpotChunk));
                Placed.Movement.Body.CanJump = true;
                Placed.Movement.Body.CanWallRun = true;
                Placed.AI.AIControlled = AIControlled;
                Placed.AI.SeedBelief();
                Placed.Init();
                ListSpawned.Add(Placed);
            }

            StatusCode = 200;
            return "Spawned " + ListPlaced.Count + " " + ListPlaced[0].Name + " at " + RemoteControlServer.FormatVector(Center) + ".";
        }

        // Ends the encounters first, so no turn is left with a combatant that is gone.
        public string ClearSpawned(NavMapGameManager Manager)
        {
            EndEveryEncounter(Manager);
            // Leaving the chunk is not enough: a body still in the physics world keeps moving, gets adopted again and goes on seeing and fighting.
            int Removed = 0;
            foreach (PlayerCharacter SpawnedCharacter in ListSpawned)
            {
                bool WasPlaced = false;
                if (SpawnedCharacter.Movement.ResidentChunk != null)
                {
                    SpawnedCharacter.Movement.ResidentChunk.Drop(SpawnedCharacter);
                    WasPlaced = true;
                }

                if (SpawnedCharacter.Movement.BodyPhysics != null)
                {
                    SpawnedCharacter.Movement.BodyPhysics.Release(SpawnedCharacter);
                    WasPlaced = true;
                }

                if (WasPlaced)
                {
                    Removed++;
                }
            }

            ListSpawned.Clear();
            return "Removed " + Removed + " spawned characters.";
        }

        // Starts an encounter with every living character /spawn placed, whichever chunks they stand in, without waiting for one of them to see an enemy.
        // The local players watch it unless the query has watch=0. It plays in real time with realtime=1.
        public string StartEncounter(NavMapGameManager Manager, NameValueCollection Query, out int StatusCode)
        {
            StatusCode = 400;
            List<PlayerCharacter> ListParticipant = new List<PlayerCharacter>();
            foreach (PlayerCharacter SpawnedCharacter in ListSpawned)
            {
                if (SpawnedCharacter.CurrentHP > 0 && SpawnedCharacter.Combat.CombatEncounter == null && SpawnedCharacter.SharedMapContex != null
                    && SpawnedCharacter.SharedMapContex.CurrentMapInfo != null)
                {
                    ListParticipant.Add(SpawnedCharacter);
                }
            }

            if (ListParticipant.Count < 2)
            {
                return "Spawn at least two living characters that don't fight yet first.";
            }

            bool RealTime = Manager.Encounters.RealTimeEncounters || Query["realtime"] == "1";
            if (Manager.Encounters.ListEncounter.Count > 0 && !RealTime)
            {
                return "An encounter is already running, and one in turns has the world for itself.";
            }

            OverworldEncounter StartedEncounter = new OverworldEncounter(ListParticipant, Manager.Encounters.Relations, RealTime);
            Manager.Encounters.StartEncounter(StartedEncounter);
            if (Query["watch"] != "0")
            {
                foreach (PlayerOverseer ActivePlayer in Manager.ListLocalPlayer)
                {
                    if (ActivePlayer != null)
                    {
                        StartedEncounter.ListSpectator.Add(ActivePlayer);
                    }
                }
            }

            StatusCode = 200;
            return "Encounter started with " + ListParticipant.Count + " characters. " + StartedEncounter.Fight.LastResult;
        }

        public string EndEncounter(NavMapGameManager Manager)
        {
            int EndedCount = Manager.Encounters.ListEncounter.Count;
            if (EndedCount == 0)
            {
                return "No encounter.";
            }

            EndEveryEncounter(Manager);
            return EndedCount + " encounters ended.";
        }

        static void EndEveryEncounter(NavMapGameManager Manager)
        {
            foreach (OverworldEncounter ActiveEncounter in new List<OverworldEncounter>(Manager.Encounters.ListEncounter))
            {
                Manager.Encounters.End(Manager, ActiveEncounter);
            }
        }
    }
}
