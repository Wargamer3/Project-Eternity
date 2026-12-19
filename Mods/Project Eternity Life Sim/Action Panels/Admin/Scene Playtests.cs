using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Xna.Framework.Input;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The saved NPC playtests of the Scene tab: the route being recorded, the runs, the step editor, and the rows listing the tests.
    internal sealed class ScenePlaytests
    {
        internal readonly SceneRoute Route;
        internal readonly ScenePlaytestBatch Runner;
        internal readonly PlaytestEditor Steps;
        internal readonly PlaytestStaleness Staleness;
        internal readonly PlaytestSpawn Spawn;
        // The tests that use the structure shown in Scene.
        internal readonly List<SavedNpcPlaytest> ListNearbyTests;
        internal readonly Dictionary<int, SavedNpcPlaytest> DicPlaytestByRow;
        Task<string> PlaytestName;
        readonly EditorTextPrompt TextPrompt;

        internal ScenePlaytests(EditorTextPrompt TextPrompt)
        {
            this.TextPrompt = TextPrompt;
            Route = new SceneRoute();
            Runner = new ScenePlaytestBatch();
            Steps = new PlaytestEditor();
            Staleness = new PlaytestStaleness();
            Spawn = new PlaytestSpawn();
            ListNearbyTests = new List<SavedNpcPlaytest>();
            DicPlaytestByRow = new Dictionary<int, SavedNpcPlaytest>();
        }

        internal void ClearRows()
        {
            DicPlaytestByRow.Clear();
        }

        // Lists the tests after the hierarchy. With a structure shown, only the tests that use it.
        internal void AddRows(List<string> ListRows, string Search, Structure SceneHouse, SceneHierarchy Hierarchy)
        {
            ListNearbyTests.Clear();
            foreach (SavedNpcPlaytest Test in WorldStream.Slot.Playtests)
            {
                if (SceneHouse != null && SceneHouse.Alive)
                {
                    if (!Test.UsesStructure(SceneHouse, WorldStream.Slot.ChunkSize))
                    {
                        continue;
                    }
                    ListNearbyTests.Add(Test);
                }
                if (Test.Name.IndexOf(Search, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    DicPlaytestByRow.Add(ListRows.Count, Test);
                    string Label = Runner.Row(Test);
                    if (Staleness.IsStale(Test))
                    {
                        Label = "Stale - " + Label;
                    }
                    Hierarchy.AddRow(ListRows, Label, null);
                }
            }
        }

        internal SavedNpcPlaytest GetTestAt(int Row)
        {
            SavedNpcPlaytest Test;
            if (DicPlaytestByRow.TryGetValue(Row, out Test))
            {
                return Test;
            }

            return null;
        }

        // Stops the runs and the route being recorded.
        internal void Cancel()
        {
            Runner.Cancel(Route);
            Route.Clear();
        }

        internal void AskName()
        {
            if (Route.CanSave)
            {
                PlaytestName = TextPrompt.Show("Save NPC playtest", "Name this route", "");
            }
        }

        internal bool IsNaming()
        {
            return PlaytestName != null;
        }

        // Saves the route once the name prompt closes. Returns true when a playtest was added.
        internal bool SaveAnsweredName()
        {
            if (!PlaytestName.IsCompleted)
            {
                return false;
            }

            Task<string> Answer = PlaytestName;
            PlaytestName = null;
            if (!Answer.IsCompletedSuccessfully || Answer.Result == null)
            {
                return false;
            }

            return Save(Answer.Result.Trim());
        }

        bool Save(string Name)
        {
            if (Name.Length == 0 || Name.Length > 60)
            {
                Route.Status = "Enter a playtest name between 1 and 60 characters.";
                return false;
            }
            foreach (char Letter in Name)
            {
                if (char.IsControl(Letter) || !ProjectEternity.Core.TextHelper.fntShadowFont.Characters.Contains(Letter))
                {
                    Route.Status = "The menu cannot display that character.";
                    return false;
                }
            }

            WorldSlot Slot = WorldStream.Slot;
            foreach (SavedNpcPlaytest Existing in Slot.Playtests)
            {
                if (string.Equals(Name, Existing.Name, StringComparison.OrdinalIgnoreCase))
                {
                    Route.Status = "A playtest with that name already exists.";
                    return false;
                }
            }

            SavedNpcPlaytest Test = Route.Capture(Name);
            if (Test == null)
            {
                Route.Status = "Pick an NPC and a seat or tavern bar counter first.";
                return false;
            }

            Slot.Playtests.Add(Test);
            string Error = WorldStream.SaveWorld();
            if (!string.IsNullOrEmpty(Error))
            {
                Slot.Playtests.Remove(Test);
                Route.Status = Error;
                return false;
            }

            Route.Status = "Saved playtest " + Name + ". Select its Run row to replay.";
            return true;
        }

        // Requires a marker's check, replacing the check of the same kind, or removes the check at Remove. Returns the timeline hint.
        internal static string ChangeTimelineCheck(SavedNpcPlaytest Timeline, PlaytestMarker Required, int Remove)
        {
            List<PlaytestMarker> ListChecks = Timeline.ListChecks;
            List<PlaytestMarker> ListPreviousChecks = new List<PlaytestMarker>(ListChecks);
            string Hint;
            if (Required != null)
            {
                for (int C = ListChecks.Count - 1; C >= 0; C--)
                {
                    if (ListChecks[C].Kind == Required.Kind)
                    {
                        ListChecks.RemoveAt(C);
                    }
                }
                ListChecks.Add(Required);
                Hint = "Each participant must pass: " + Required.CheckLabel();
            }
            else
            {
                Hint = "Removed check: " + ListChecks[Remove].CheckLabel();
                ListChecks.RemoveAt(Remove);
            }

            string Error = WorldStream.SaveWorld();
            if (!string.IsNullOrEmpty(Error))
            {
                ListChecks.Clear();
                ListChecks.AddRange(ListPreviousChecks);
                return Error;
            }

            return Hint;
        }

        // Applies a step editor command. Returns true when the editor closed, with the status line in Hint.
        internal bool EditStep(PlaytestEditor.Commands Command, int Floor, int VisibleRows, out string Hint)
        {
            Hint = "";
            if (Command == PlaytestEditor.Commands.Save)
            {
                if (!Steps.Save())
                {
                    return false;
                }

                Runner.ForgetResult(Steps.Test);
                Hint = "Saved steps for " + Steps.Test.Name + ".";
                Steps.Close();
                return true;
            }
            if (Command == PlaytestEditor.Commands.Cancel)
            {
                Steps.Close();
                return true;
            }

            int Delta = 1;
            if (Command == PlaytestEditor.Commands.Up || Command == PlaytestEditor.Commands.FloorDown || Command == PlaytestEditor.Commands.ScrollUp)
            {
                Delta = -1;
            }
            Steps.Edit(Command, Delta, Floor);
            if (Command != PlaytestEditor.Commands.ScrollUp && Command != PlaytestEditor.Commands.ScrollDown && Steps.Selected >= 0)
            {
                Steps.First = Math.Clamp(Steps.First, Math.Max(0, Steps.Selected - VisibleRows + 1), Steps.Selected);
            }
            return false;
        }
    }
}
