using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The lists of the inventions: the recipes (inv6.lst), the ideas (neta2.lst) and the scoops of Donny's memo (scoop_table with scoop.cfg's texts).
    /// </summary>
    public class InventionTables
    {
        public readonly List<InventionRecipe> ListRecipe;
        public readonly List<ScoopNote> ListScoop;
        public readonly List<PhotoIdea> ListIdea;
        private readonly Dictionary<int, PhotoIdea> DicIdeaByNumber;

        public InventionTables(List<string> ListLoadError)
        {
            ListRecipe = new List<InventionRecipe>();
            ListIdea = new List<PhotoIdea>();
            DicIdeaByNumber = new Dictionary<int, PhotoIdea>();
            ListScoop = CreateScoops();
            foreach (GridMapStatement ActiveStatement in ReadList(BrightSky2Content.InventionRecipeName, ListLoadError))
            {
                if (ActiveStatement.Tag == "DATASET")
                {
                    ListRecipe.Add(new InventionRecipe(ActiveStatement));
                }
            }

            foreach (GridMapStatement ActiveStatement in ReadList(BrightSky2Content.InventionIdeaName, ListLoadError))
            {
                if (ActiveStatement.Tag == "PIC_NAME")
                {
                    PhotoIdea NewIdea = new PhotoIdea(ActiveStatement.GetInteger(0), ActiveStatement.GetText(1), ActiveStatement.GetInteger(2));
                    ListIdea.Add(NewIdea);
                    DicIdeaByNumber[NewIdea.Number] = NewIdea;
                }
            }

            foreach (GridMapStatement ActiveStatement in ReadList(BrightSky2Content.ScoopNoteName, ListLoadError))
            {
                ScoopNote ActiveNote = GetScoop(ActiveStatement.GetInteger(0));
                if (ActiveStatement.Tag == "STR" && ActiveNote != null)
                {
                    ActiveNote.Text = ActiveStatement.GetText(1).Replace("\\n", "\n");
                }
            }
        }

        private static List<GridMapStatement> ReadList(string ListName, List<string> ListLoadError)
        {
            string ListPath = BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + ListName;
            if (!File.Exists(ListPath))
            {
                ListLoadError.Add("Missing " + ListPath);
                return new List<GridMapStatement>();
            }

            return GridMapStatement.Split(CodePagesEncodingProvider.Instance.GetEncoding(932).GetString(File.ReadAllBytes(ListPath)));
        }

        /// <summary>
        /// scoop_table, in the order of the memo.
        /// </summary>
        private static List<ScoopNote> CreateScoops()
        {
            return new List<ScoopNote>
            {
                new ScoopNote(1000, 300), new ScoopNote(1001, 300), new ScoopNote(1002, 300), new ScoopNote(1003, 300), new ScoopNote(1004, 300), new ScoopNote(1005, 500),
                new ScoopNote(1006, 100), new ScoopNote(1007, 201), new ScoopNote(1009, 300), new ScoopNote(1010, 300), new ScoopNote(1011, 201), new ScoopNote(1012, 201),
                new ScoopNote(1013, 54), new ScoopNote(1014, 54), new ScoopNote(1016, 408), new ScoopNote(1017, 520), new ScoopNote(1018, 100), new ScoopNote(1019, 201),
                new ScoopNote(1021, 300), new ScoopNote(1022, 201), new ScoopNote(1023, 500), new ScoopNote(1024, 804), new ScoopNote(1026, 600), new ScoopNote(1027, 438),
                new ScoopNote(2000, 250), new ScoopNote(2001, 250), new ScoopNote(2002, 348), new ScoopNote(2003, 456), new ScoopNote(2004, 556), new ScoopNote(2005, 54),
                new ScoopNote(2006, 402), new ScoopNote(2007, 408), new ScoopNote(2008, 54), new ScoopNote(2009, 209), new ScoopNote(2010, 340), new ScoopNote(2011, 500),
                new ScoopNote(2012, 448), new ScoopNote(2013, 708), new ScoopNote(2014, 604), new ScoopNote(2015, 616), new ScoopNote(2016, 556), new ScoopNote(2017, 616),
                new ScoopNote(2018, 616), new ScoopNote(2019, 616), new ScoopNote(2020, 616), new ScoopNote(2021, 700), new ScoopNote(2022, 700), new ScoopNote(2023, 524),
                new ScoopNote(2025, 520), new ScoopNote(2026, 300), new ScoopNote(2027, 400), new ScoopNote(2028, 500), new ScoopNote(1015, 209)
            };
        }

        /// <summary>
        /// The idea of that number, or null.
        /// </summary>
        public PhotoIdea GetIdea(int IdeaNumber)
        {
            PhotoIdea FoundIdea;
            DicIdeaByNumber.TryGetValue(IdeaNumber, out FoundIdea);
            return FoundIdea;
        }

        /// <summary>
        /// The scoop of that number, or null.
        /// </summary>
        public ScoopNote GetScoop(int ScoopNumber)
        {
            foreach (ScoopNote ActiveNote in ListScoop)
            {
                if (ActiveNote.Number == ScoopNumber)
                {
                    return ActiveNote;
                }
            }

            return null;
        }

        /// <summary>
        /// The recipe of that item, or null.
        /// </summary>
        public InventionRecipe GetRecipe(int ItemNumber)
        {
            foreach (InventionRecipe ActiveRecipe in ListRecipe)
            {
                if (ActiveRecipe.ItemNumber == ItemNumber)
                {
                    return ActiveRecipe;
                }
            }

            return null;
        }

        /// <summary>
        /// CheckInventEnable: the invention those ideas lead to, or null.
        /// </summary>
        public InventionRecipe FindRecipe(List<int> ListIdea)
        {
            foreach (InventionRecipe ActiveRecipe in ListRecipe)
            {
                if (ActiveRecipe.CountIdeas(ListIdea) == InventionRecipe.IdeaCount)
                {
                    return ActiveRecipe;
                }
            }

            return null;
        }
    }
}
