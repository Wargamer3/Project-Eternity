using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// geo1.cfg, read and written: the future of each village with its conditions and what it brings back, and who can live in the villages. The WANTED lines
    /// after the conditions and the RESIDENT blocks at the end are not the game's: it has what they say in its program (AnalyzeSharlot and the others,
    /// CheckLiveChara).
    /// </summary>
    public class VillageConditionFile
    {
        private const string FutureTag = "GEO_ANALYZE";
        private const string FutureEndTag = "END_GEO_ANALYZE";
        private const string ConditionTag = "CONDITION";
        private const string RuleTag = "WANTED";
        private const string RequestTag = "ANALYZE";
        private const string NeedTag = "CON_NO";
        private const string PercentTag = "PERCENT";
        private const string ResidentTag = "RESIDENT";
        private const string WishTag = "WISH";
        private const string ResidentEndTag = "END_RESIDENT";

        private readonly DarkCloud2TableText Table;
        public readonly List<VillageFuture> ListFuture;
        public readonly List<VillageResident> ListResident;

        public VillageConditionFile(string FilePath, List<string> ListLoadError)
        {
            Table = new DarkCloud2TableText(FilePath, ListLoadError);
            ListFuture = new List<VillageFuture>();
            ListResident = new List<VillageResident>();
            VillageFuture ReadFuture = null;
            VillageRequest ReadRequest = null;
            VillageResident ReadResident = null;
            for (int L = 0; L < Table.LineCount; ++L)
            {
                GridMapStatement ActiveStatement = Table.GetStatement(L);
                if (ActiveStatement == null)
                {
                    continue;
                }

                switch (ActiveStatement.Tag)
                {
                    case FutureTag:
                        ReadFuture = new VillageFuture(ActiveStatement.GetInteger(0));
                        ReadRequest = null;
                        ListFuture.Add(ReadFuture);
                        break;

                    case ConditionTag:
                        ReadFuture.ListCondition.Add(new VillageCondition(ActiveStatement.GetText(1), ActiveStatement.GetInteger(2)));
                        break;

                    case RuleTag:
                        ReadFuture.ListCondition[ReadFuture.ListCondition.Count - 1].Rule = ReadRule(ActiveStatement);
                        break;

                    case RequestTag:
                        ReadRequest = new VillageRequest(ActiveStatement.GetText(2), ActiveStatement.GetInteger(3));
                        ReadFuture.ListRequest.Add(ReadRequest);
                        break;

                    case ResidentTag:
                        ReadResident = new VillageResident(ActiveStatement.GetInteger(0), (VillageResident.HouseInsides)ActiveStatement.GetInteger(1),
                            ActiveStatement.GetInteger(2));
                        ListResident.Add(ReadResident);
                        break;

                    case WishTag:
                        ReadResident.ListWish.Add(ReadWish(ActiveStatement));
                        break;

                    default:
                        if (ReadRequest != null)
                        {
                            ReadRequest.Read(ActiveStatement);
                        }

                        break;
                }
            }
        }

        private static VillageRule ReadRule(GridMapStatement RuleStatement)
        {
            VillageRule ReadRule = new VillageRule(Enum.Parse<VillageRule.Kinds>(RuleStatement.GetText(0)));
            for (int V = 0; V < ReadRule.ValueCount; ++V)
            {
                ReadRule.ArrayValue[V] = RuleStatement.GetInteger(1 + V);
            }

            return ReadRule;
        }

        private static VillageWish ReadWish(GridMapStatement WishStatement)
        {
            VillageWish ReadWish = new VillageWish(Enum.Parse<VillageWish.Kinds>(WishStatement.GetText(0)));
            for (int V = 0; V < ReadWish.ValueCount; ++V)
            {
                ReadWish.ArrayValue[V] = WishStatement.GetInteger(1 + V);
            }

            return ReadWish;
        }

        public VillageFuture GetFuture(int VillageNumber)
        {
            foreach (VillageFuture ActiveFuture in ListFuture)
            {
                if (ActiveFuture.VillageNumber == VillageNumber)
                {
                    return ActiveFuture;
                }
            }

            return null;
        }

        public void Save()
        {
            int Line = 0;
            foreach (VillageFuture ActiveFuture in ListFuture)
            {
                Line = Table.FindLine(Line, FutureTag) + 1;
                foreach (VillageCondition ActiveCondition in ActiveFuture.ListCondition)
                {
                    Line = WriteCondition(Table.FindLine(Line, ConditionTag), ActiveCondition);
                }

                foreach (VillageRequest ActiveRequest in ActiveFuture.ListRequest)
                {
                    Line = WriteRequest(Table.FindLine(Line, RequestTag), ActiveRequest);
                }
            }

            WriteResidents();
            Table.Save();
        }

        /// <summary>
        /// Returns the line after those of the condition. A line whose values did not change stays as it is.
        /// </summary>
        private int WriteCondition(int Line, VillageCondition WrittenCondition)
        {
            GridMapStatement OldStatement = Table.GetStatement(Line);
            if (OldStatement.GetText(1) != WrittenCondition.Name || OldStatement.GetInteger(2) != WrittenCondition.Geostone)
            {
                List<string> ListArgument = new List<string> { OldStatement.GetText(0), DarkCloud2TableText.Quote(WrittenCondition.Name) };
                AddGeostone(ListArgument, WrittenCondition.Geostone);
                Table.SetLine(Line, ConditionTag, ListArgument);
            }

            GridMapStatement NextStatement = Table.GetStatement(Line + 1);
            if (NextStatement != null && NextStatement.Tag == RuleTag)
            {
                Table.RemoveLine(Line + 1);
            }

            VillageRule WrittenRule = WrittenCondition.Rule;
            Table.InsertLine(Line + 1, 2, RuleTag, GetArguments(WrittenRule.Kind.ToString(), WrittenRule.ArrayValue, WrittenRule.ValueCount));
            return Line + 2;
        }

        private int WriteRequest(int Line, VillageRequest WrittenRequest)
        {
            GridMapStatement OldStatement = Table.GetStatement(Line);
            if (OldStatement.GetText(2) != WrittenRequest.Name || OldStatement.GetInteger(3) != WrittenRequest.Geostone)
            {
                List<string> ListArgument = new List<string>
                {
                    OldStatement.GetText(0), OldStatement.GetText(1), DarkCloud2TableText.Quote(WrittenRequest.Name)
                };
                AddGeostone(ListArgument, WrittenRequest.Geostone);
                Table.SetLine(Line, RequestTag, ListArgument);
            }

            int NeedLine = Table.FindLine(Line, NeedTag);
            List<string> ListNeed = new List<string>();
            foreach (int ConditionNumber in WrittenRequest.ListCondition)
            {
                ListNeed.Add(ConditionNumber.ToString());
            }

            if (string.Join(",", Table.GetStatement(NeedLine).ListArgument) != string.Join(",", ListNeed))
            {
                Table.SetLine(NeedLine, NeedTag, ListNeed);
            }

            int PercentLine = Table.FindLine(NeedLine, PercentTag);
            if (Table.GetStatement(PercentLine).GetInteger(0) != WrittenRequest.Percent)
            {
                Table.SetLine(PercentLine, PercentTag, new List<string> { WrittenRequest.Percent.ToString() });
            }

            return PercentLine + 1;
        }

        /// <summary>
        /// A geostone of 0 is not written.
        /// </summary>
        private static void AddGeostone(List<string> ListArgument, int Geostone)
        {
            if (Geostone != 0)
            {
                ListArgument.Add(Geostone.ToString());
            }
        }

        /// <summary>
        /// The residents come after the last village.
        /// </summary>
        private void WriteResidents()
        {
            int OldLine = Table.FindLine(0, ResidentTag);
            while (OldLine >= 0)
            {
                bool IsEnd = false;
                while (!IsEnd)
                {
                    GridMapStatement RemovedStatement = Table.GetStatement(OldLine);
                    IsEnd = RemovedStatement != null && RemovedStatement.Tag == ResidentEndTag;
                    Table.RemoveLine(OldLine);
                }

                OldLine = Table.FindLine(OldLine, ResidentTag);
            }

            int Line = 0;
            for (int F = 0; F < ListFuture.Count; ++F)
            {
                Line = Table.FindLine(Line, FutureEndTag) + 1;
            }

            foreach (VillageResident ActiveResident in ListResident)
            {
                Table.InsertLine(Line, 0, ResidentTag, new List<string>
                {
                    ActiveResident.Number.ToString(), ((int)ActiveResident.HouseInside).ToString(), ActiveResident.FirstChapter.ToString()
                });
                ++Line;
                foreach (VillageWish ActiveWish in ActiveResident.ListWish)
                {
                    Table.InsertLine(Line, 1, WishTag, GetArguments(ActiveWish.Kind.ToString(), ActiveWish.ArrayValue, ActiveWish.ValueCount));
                    ++Line;
                }

                Table.InsertLine(Line, 0, ResidentEndTag, new List<string>());
                ++Line;
            }
        }

        private static List<string> GetArguments(string KindName, int[] ArrayValue, int ValueCount)
        {
            List<string> ListArgument = new List<string> { DarkCloud2TableText.Quote(KindName) };
            for (int V = 0; V < ValueCount; ++V)
            {
                ListArgument.Add(ArrayValue[V].ToString());
            }

            return ListArgument;
        }
    }
}
