using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Xna.Framework.Input;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The world editor's World tab: the saved camera views, and generating a new map or rebuilding this one from its seed. The views
    // themselves move the editor's camera, so the editor applies them; this keeps the list and its prompts.
    internal sealed class WorldPage
    {
        internal const string NewMap = "Generate New Map";
        internal const string Regenerate = "Regenerate";
        internal const string Views = "Camera bookmarks";
        public const string Villages = "Generation / Villages";
        public const string Regions = "Generation / Regions";
        public const string Buildings = "Generation / Buildings";
        public const string RegionRow = "Regenerate region";
        const string ViewPrefix = "View / ";

        // Index in WorldGenerator.Sizes of the size a new map is generated at.
        internal int MapSize;
        // The name prompt for a new or renamed view, until the player answers it.
        Task<string> BookmarkName;
        // The view the name prompt renames, or null for a new one.
        CameraBookmark RenamingView;
        // The view waiting for the player to confirm its deletion.
        internal CameraBookmark DeletingView;
        public readonly GenerationPreview Generation;
        public readonly RegionRegeneration Region;
        readonly EditorTextPrompt TextPrompt;

        internal WorldPage(EditorTextPrompt TextPrompt)
        {
            this.TextPrompt = TextPrompt;
            MapSize = 1;
            Generation = new GenerationPreview();
            Region = new RegionRegeneration();
        }

        internal void AddRows(List<string> ListRows, string Search)
        {
            if (Views.IndexOf(Search, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                ListRows.Add(Views);
            }
            foreach (CameraBookmark SavedView in WorldStream.Slot.ListBookmarks)
            {
                if (SavedView.Name.IndexOf(Search, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    ListRows.Add(GetRow(SavedView));
                }
            }
            if (NewMap.IndexOf(Search, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                ListRows.Add(NewMap);
            }
            string[] ArraySettingRows = { Villages, Regions, Buildings };
            foreach (string SettingRow in ArraySettingRows)
            {
                if (SettingRow.IndexOf(Search, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    ListRows.Add(SettingRow);
                }
            }
            if (WorldStream.Slot != null && WorldStream.Slot.Seed != 0 && Regenerate.IndexOf(Search, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                ListRows.Add(Regenerate);
            }
            if (WorldStream.Slot != null && WorldStream.Slot.Seed != 0 && Region.HasTowns() && RegionRow.IndexOf(Search, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                ListRows.Add(RegionRow);
            }
        }

        internal static string GetRow(CameraBookmark SavedView)
        {
            return ViewPrefix + SavedView.Name;
        }

        // Any row but the map generation ones shows the island map and the views.
        internal static bool ShowsViews(string SelectedRow)
        {
            return !IsGenerationRow(SelectedRow) && SelectedRow != RegionRow;
        }

        // The generation rows show the seed preview in place of the world.
        public static bool IsGenerationRow(string SelectedRow)
        {
            return SelectedRow == NewMap || SelectedRow == Regenerate || IsSettingsRow(SelectedRow);
        }

        public static bool IsSettingsRow(string SelectedRow)
        {
            return SelectedRow == Villages || SelectedRow == Regions || SelectedRow == Buildings;
        }

        // Builds the preview of what the selected generation row would generate, or drops it on other rows.
        public void StepPreview(string SelectedRow)
        {
            if (IsGenerationRow(SelectedRow))
            {
                Generation.Step(GetGenerationSeed(SelectedRow), GetGenerationSize(SelectedRow));
            }
            else
            {
                Generation.Release();
            }
        }

        internal static CameraBookmark GetBookmark(string Row)
        {
            foreach (CameraBookmark SavedView in WorldStream.Slot.ListBookmarks)
            {
                if (Row == GetRow(SavedView))
                {
                    return SavedView;
                }
            }
            return null;
        }

        // A name prompt or a deletion waits for the player.
        internal bool IsAsking()
        {
            return BookmarkName != null || DeletingView != null;
        }

        internal bool IsNaming()
        {
            return BookmarkName != null;
        }

        internal void AskNewName()
        {
            RenamingView = null;
            BookmarkName = TextPrompt.Show("Save camera bookmark", "Name this view", "");
        }

        internal void AskRename(string SelectedRow)
        {
            RenamingView = GetBookmark(SelectedRow);
            if (RenamingView != null)
            {
                BookmarkName = TextPrompt.Show("Rename camera bookmark", "Rename this view", RenamingView.Name);
            }
        }

        // Returns the question to show, or nothing when no view is selected.
        internal string AskDelete(string SelectedRow)
        {
            DeletingView = GetBookmark(SelectedRow);
            if (DeletingView == null)
            {
                return "";
            }

            return "Delete " + DeletingView.Name + "?";
        }

        // Once the player answered the name prompt, gives the name, or null when they cancelled, and the view it renames.
        internal bool HasAnsweredName(out string Name, out CameraBookmark Original)
        {
            Name = null;
            Original = RenamingView;
            if (!BookmarkName.IsCompleted)
            {
                return false;
            }

            Name = BookmarkName.GetAwaiter().GetResult();
            BookmarkName = null;
            RenamingView = null;
            return true;
        }

        // The reason the name cannot be used, or nothing when it can.
        internal static string GetNameProblem(string Name, CameraBookmark Original)
        {
            if (Name.Length == 0 || Name.Length > 60)
            {
                return "Enter a view name between 1 and 60 characters.";
            }
            foreach (char Letter in Name)
            {
                if (char.IsControl(Letter) || !ProjectEternity.Core.TextHelper.fntShadowFont.Characters.Contains(Letter))
                {
                    return "The menu cannot display that character.";
                }
            }
            foreach (CameraBookmark Existing in WorldStream.Slot.ListBookmarks)
            {
                if (Existing != Original && string.Equals(Name, Existing.Name, StringComparison.OrdinalIgnoreCase))
                {
                    return "A view with that name already exists.";
                }
            }
            return "";
        }

        // Replaces, adds or deletes a view in place and writes the save's slot, then says what it did.
        internal static string ChangeBookmark(CameraBookmark Original, CameraBookmark Replacement)
        {
            WorldSlot World = WorldStream.Slot;
            int Index = World.ListBookmarks.Count;
            if (Original != null)
            {
                Index = World.ListBookmarks.IndexOf(Original);
                World.ListBookmarks.RemoveAt(Index);
            }
            if (Replacement != null)
            {
                World.ListBookmarks.Insert(Index, Replacement);
            }
            World.Write();
            if (Replacement != null)
            {
                return "Saved " + Replacement.Name + ".";
            }

            return "Deleted " + Original.Name + ".";
        }

        internal int GetGenerationSeed(string SelectedRow)
        {
            if (SelectedRow == Regenerate)
            {
                return WorldStream.Slot.Seed;
            }

            return Generation.Seed;
        }

        internal WorldGenerator.WorldSize GetGenerationSize(string SelectedRow)
        {
            if (SelectedRow == Regenerate)
            {
                return WorldGenerator.FromSlot(WorldStream.Slot);
            }

            return WorldGenerator.Sizes[MapSize];
        }

        internal string GetDetails(string SelectedRow)
        {
            if (ShowsViews(SelectedRow))
            {
                return Views;
            }

            return SelectedRow;
        }

        internal string GetLocation(string SelectedRow, int Floor)
        {
            if (SelectedRow == Regenerate)
            {
                return "Seed " + WorldStream.Slot.Seed;
            }
            if (SelectedRow == RegionRow)
            {
                return Region.GetTownLabel() + ", " + Region.GetProtectedCount() + " of " + Region.ListBuildings.Count + " buildings protected";
            }
            if (ShowsViews(SelectedRow))
            {
                return "Floor " + Floor;
            }

            return "Seed " + Generation.Seed + "  " + WorldGenerator.Sizes[MapSize].Label;
        }

        internal string GetHint(string SelectedRow)
        {
            if (SelectedRow == Regenerate)
            {
                return "Rebuild " + WorldGenerator.FromSlot(WorldStream.Slot).Label + " from this seed with the generation settings, in a new save.";
            }
            if (ShowsViews(SelectedRow))
            {
                return "Click the map to jump. Choose a named view to return.";
            }
            if (IsSettingsRow(SelectedRow))
            {
                return "Changes show on the preview at once and apply to the next generated map.";
            }
            if (SelectedRow == RegionRow)
            {
                return "Rebuilds the ringed area from seed " + WorldStream.Slot.Seed + " with the generation settings. Protected buildings keep their lot, pieces and ground. One undo step.";
            }

            return "Choose a size and a seed, check the preview, then generate a new save.";
        }
    }
}
