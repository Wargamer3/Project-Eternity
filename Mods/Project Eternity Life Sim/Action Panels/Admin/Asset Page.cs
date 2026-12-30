using System;
using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Assets tab: the saved groups, the houses, and every catalog and wall piece that can be dragged into the world.
    // Its rows are filtered by search, category, pack, favorites, recent use, usability and model problems.
    // The full list is grouped in the folders of their tags; a search, favorites, recent use and model problems list flat.
    public sealed class AssetPage
    {
        internal enum Shows { All, Favorites, Recent, ModelProblems }

        // The filter whose values the rows list in place of assets.
        internal enum Choices { None, Category, Pack }

        const int RecentCount = 12;
        const string HouseCategory = "Houses";
        const string GroupCategory = "Saved groups";

        readonly List<AssetEntry> ListAssets;
        readonly List<string> ListCategories;
        readonly List<string> ListPacks;
        // The filter value each choice row applies, in row order. Empty applies no filter.
        readonly List<string> ListChoiceValues;
        // The pack and marks shown under or beside each row, in row order.
        internal readonly List<string> ListRowDetails;
        // The folders the full list is grouped in. Favorites, recent assets and model problems list flat.
        internal readonly TagFolders Folders;
        // Empty shows every category or pack.
        internal string Category = "";
        internal string Pack = "";
        internal Shows Show;
        internal bool UsableOnly;
        internal bool Thumbnails = true;
        internal Choices Choosing;
        // The search, scroll and asset to restore when the Assets tab opens again.
        internal string LastSearch = "";
        internal int LastFirst;
        internal string LastSelectedRow = "";

        public AssetPage()
        {
            ListAssets = new List<AssetEntry>();
            ListCategories = new List<string>();
            ListPacks = new List<string>();
            ListChoiceValues = new List<string>();
            ListRowDetails = new List<string>();
            Folders = new TagFolders();
            foreach (string HouseName in CatalogLayout.ArrayHouse)
            {
                ListAssets.Add(new AssetEntry(HouseName, HouseCategory));
            }
            foreach (CatalogPage CatalogCategory in BuildCatalog.Pages)
            {
                foreach (CatalogItem Item in BuildCatalog.In(CatalogCategory))
                {
                    ListAssets.Add(new AssetEntry(Item.Name, BuildCatalog.Title(CatalogCategory), Item.Tags, Item.Model, Item.ReachTiles > 0));
                }
            }
            foreach (SurfacePage SurfaceCategory in WallCatalog.Pages)
            {
                foreach (SurfaceItem Item in WallCatalog.In(SurfaceCategory))
                {
                    ListAssets.Add(new AssetEntry(Item.Name, WallCatalog.Title(SurfaceCategory), Item.Tags, Item.Model, false));
                }
            }

            ListCategories.Add(GroupCategory);
            foreach (AssetEntry Asset in ListAssets)
            {
                if (!ListCategories.Contains(Asset.Category))
                {
                    ListCategories.Add(Asset.Category);
                }
                if (!ListPacks.Contains(Asset.Pack))
                {
                    ListPacks.Add(Asset.Pack);
                }
            }
            ListPacks.Add(GroupCategory);
            ListPacks.Sort(StringComparer.OrdinalIgnoreCase);
        }

        // Lists the filter values while a filter is being chosen, otherwise the assets that pass the search and filters.
        public void AddRows(List<string> ListRows, string Search)
        {
            ListRowDetails.Clear();
            ListChoiceValues.Clear();
            Folders.Start(false);
            List<AssetEntry> ListShown = GetAssets();
            if (Choosing != Choices.None)
            {
                AddChoiceRows(ListRows, ListShown);
                return;
            }

            if (Show == Shows.Recent)
            {
                foreach (string RecentName in WorldStream.Slot.ListRecentAssets)
                {
                    AssetEntry RecentAsset = FindAsset(ListShown, RecentName);
                    if (RecentAsset != null && IsShown(RecentAsset, Search))
                    {
                        AddAssetRow(ListRows, RecentAsset);
                    }
                }
                return;
            }

            Folders.Start(Search.Length == 0 && Show == Shows.All);
            foreach (AssetEntry ShownAsset in ListShown)
            {
                if (IsShown(ShownAsset, Search) && Folders.Shows(ShownAsset.Name, ShownAsset.Tags))
                {
                    AddAssetRow(ListRows, ShownAsset);
                }
            }
        }

        // The saved groups first, sorted by file name, then the houses and catalog pieces.
        List<AssetEntry> GetAssets()
        {
            List<AssetEntry> ListShown = new List<AssetEntry>();
            if (Directory.Exists(SceneGroup.GroupFolder))
            {
                string[] ArrayFiles = Directory.GetFiles(SceneGroup.GroupFolder, "*.bin");
                Array.Sort(ArrayFiles, StringComparer.OrdinalIgnoreCase);
                foreach (string GroupFile in ArrayFiles)
                {
                    ListShown.Add(new AssetEntry(CatalogLayout.Prefix + Path.GetFileNameWithoutExtension(GroupFile), GroupCategory));
                }
            }
            ListShown.AddRange(ListAssets);
            return ListShown;
        }

        static AssetEntry FindAsset(List<AssetEntry> ListShown, string AssetName)
        {
            foreach (AssetEntry ShownAsset in ListShown)
            {
                if (ShownAsset.Name == AssetName)
                {
                    return ShownAsset;
                }
            }
            return null;
        }

        bool IsShown(AssetEntry ShownAsset, string Search)
        {
            if (ShownAsset.Name.IndexOf(Search, StringComparison.OrdinalIgnoreCase) < 0)
            {
                return false;
            }
            if (Category.Length > 0 && ShownAsset.Category != Category)
            {
                return false;
            }
            if (Pack.Length > 0 && ShownAsset.Pack != Pack)
            {
                return false;
            }
            if (UsableOnly && !ShownAsset.Usable)
            {
                return false;
            }
            if (Show == Shows.Favorites && !WorldStream.Slot.ListFavoriteAssets.Contains(ShownAsset.Name))
            {
                return false;
            }
            if (Show == Shows.ModelProblems && !ShownAsset.HasModelProblem())
            {
                return false;
            }
            return true;
        }

        void AddAssetRow(List<string> ListRows, AssetEntry ShownAsset)
        {
            ListRows.Add(ShownAsset.Name);
            string Marks = ShownAsset.Pack;
            if (WorldStream.Slot.ListFavoriteAssets.Contains(ShownAsset.Name))
            {
                Marks += "   Favorite";
            }
            if (ShownAsset.Usable)
            {
                Marks += "   Usable";
            }
            if (ShownAsset.ModelState == AssetEntry.ModelStates.Missing)
            {
                Marks += "   Missing model";
            }
            ListRowDetails.Add(Marks);
        }

        // One row to clear the filter, then each category or pack with its number of assets.
        void AddChoiceRows(List<string> ListRows, List<AssetEntry> ListShown)
        {
            List<string> ListValues = ListCategories;
            string AllLabel = "All categories";
            if (Choosing == Choices.Pack)
            {
                ListValues = ListPacks;
                AllLabel = "All packs";
            }

            ListRows.Add(AllLabel + " (" + ListShown.Count + ")");
            ListChoiceValues.Add("");
            ListRowDetails.Add("");
            foreach (string ChoiceValue in ListValues)
            {
                int Count = 0;
                foreach (AssetEntry ShownAsset in ListShown)
                {
                    if ((Choosing == Choices.Category && ShownAsset.Category == ChoiceValue) || (Choosing == Choices.Pack && ShownAsset.Pack == ChoiceValue))
                    {
                        Count++;
                    }
                }
                ListRows.Add(ChoiceValue + " (" + Count + ")");
                ListChoiceValues.Add(ChoiceValue);
                ListRowDetails.Add("");
            }
        }

        // Lists the values of a filter in place of the assets, or goes back to the assets when that filter is already listed.
        internal void OpenChoice(Choices Choice)
        {
            if (Choosing == Choice)
            {
                Choosing = Choices.None;
                return;
            }
            Choosing = Choice;
        }

        // Applies the chosen filter value and lists the assets again. Returns the status line.
        internal string Choose(int Row)
        {
            string ChosenValue = ListChoiceValues[Row];
            if (Choosing == Choices.Category)
            {
                Category = ChosenValue;
            }
            else
            {
                Pack = ChosenValue;
            }
            Choosing = Choices.None;
            return "Showing " + GetFilterSummary() + ".";
        }

        internal void CycleShow()
        {
            switch (Show)
            {
                case Shows.All:
                    Show = Shows.Favorites;
                    break;

                case Shows.Favorites:
                    Show = Shows.Recent;
                    break;

                case Shows.Recent:
                    Show = Shows.ModelProblems;
                    break;

                default:
                    Show = Shows.All;
                    break;
            }
        }

        // Adds the asset to the favorites or takes it out, and saves the list with the map's camera views. Returns the status line.
        internal string ToggleFavorite(string AssetName)
        {
            List<string> ListFavorites = WorldStream.Slot.ListFavoriteAssets;
            string Result = AssetName + " added to favorites.";
            if (ListFavorites.Contains(AssetName))
            {
                ListFavorites.Remove(AssetName);
                Result = AssetName + " removed from favorites.";
            }
            else
            {
                ListFavorites.Add(AssetName);
            }
            WorldStream.Slot.Write();
            return Result;
        }

        // Puts a placed asset first in the recent list. The list is saved with the map.
        internal static void RememberUse(string AssetName)
        {
            List<string> ListRecent = WorldStream.Slot.ListRecentAssets;
            ListRecent.Remove(AssetName);
            ListRecent.Insert(0, AssetName);
            if (ListRecent.Count > RecentCount)
            {
                ListRecent.RemoveRange(RecentCount, ListRecent.Count - RecentCount);
            }
        }

        internal bool ShowsThumbnails()
        {
            return Thumbnails && Choosing == Choices.None;
        }

        internal static bool IsFavorite(string AssetName)
        {
            return WorldStream.Slot.ListFavoriteAssets.Contains(AssetName);
        }

        internal string GetCategoryLabel()
        {
            if (Category.Length == 0)
            {
                return "Category: All";
            }
            return Category;
        }

        internal string GetPackLabel()
        {
            if (Pack.Length == 0)
            {
                return "Pack: All";
            }
            return Pack;
        }

        internal string GetShowLabel()
        {
            switch (Show)
            {
                case Shows.Favorites:
                    return "Favorites";

                case Shows.Recent:
                    return "Recent";

                case Shows.ModelProblems:
                    return "Model problems";

                default:
                    return "Show: All";
            }
        }

        // The filters in effect, for the status line.
        internal string GetFilterSummary()
        {
            string Summary = "all assets";
            switch (Show)
            {
                case Shows.Favorites:
                    Summary = "favorites";
                    break;

                case Shows.Recent:
                    Summary = "recently placed assets";
                    break;

                case Shows.ModelProblems:
                    Summary = "assets with a missing model or no model";
                    break;
            }
            if (UsableOnly)
            {
                Summary = "usable " + Summary;
            }
            if (Category.Length > 0)
            {
                Summary += " in " + Category;
            }
            if (Pack.Length > 0)
            {
                Summary += " from the " + Pack + " pack";
            }
            return Summary;
        }

        // The category, pack and use of the asset, for the inspector. Saved groups are not kept in ListAssets.
        internal string GetDetails(string AssetName)
        {
            AssetEntry Asset = FindAsset(ListAssets, AssetName);
            if (Asset == null)
            {
                return GroupCategory;
            }

            string Details = Asset.Category;
            if (Asset.Pack != Asset.Category)
            {
                Details += ", " + Asset.Pack + " pack";
            }
            if (Asset.Usable)
            {
                Details += ", usable";
            }
            return Details;
        }

        // The model diagnostic for the inspector: the model file, or why the asset draws as a box.
        internal string GetModelStatus(string AssetName)
        {
            AssetEntry Asset = FindAsset(ListAssets, AssetName);
            if (Asset == null)
            {
                return "Layout of placed pieces";
            }

            switch (Asset.ModelState)
            {
                case AssetEntry.ModelStates.Missing:
                    return "Missing model, drawn as a box: " + Asset.ModelPath;

                case AssetEntry.ModelStates.Box:
                    return "No model. Drawn as a colored box.";

                case AssetEntry.ModelStates.Layout:
                    return "Layout of placed pieces";

                default:
                    return Path.GetFileName(Asset.ModelPath);
            }
        }
    }
}
