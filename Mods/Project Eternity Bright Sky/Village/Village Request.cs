using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A part of the future the village brings back once its conditions are met (ANALYZE of geo1.cfg): the map's parts it shows and hides there, and its
    /// share of the whole.
    /// </summary>
    public class VillageRequest
    {
        private const char PartSeparator = ';';

        public readonly string Name;
        public readonly int Geostone;
        public readonly List<int> ListCondition;
        public readonly List<string> ListShownPart;
        public readonly List<string> ListHiddenPart;
        public int Percent;

        public VillageRequest(string Name, int Geostone)
        {
            this.Name = Name;
            this.Geostone = Geostone;
            ListCondition = new List<int>();
            ListShownPart = new List<string>();
            ListHiddenPart = new List<string>();
            Percent = 0;
        }

        public void Read(GridMapStatement Statement)
        {
            switch (Statement.Tag)
            {
                case "CON_NO":
                    for (int A = 0; A < Statement.ListArgument.Count; ++A)
                    {
                        ListCondition.Add(Statement.GetInteger(A));
                    }

                    break;

                case "ON_PARTS":
                    ListShownPart.AddRange(Statement.GetText(0).Split(PartSeparator, StringSplitOptions.RemoveEmptyEntries));
                    break;

                case "OFF_PARTS":
                    ListHiddenPart.AddRange(Statement.GetText(0).Split(PartSeparator, StringSplitOptions.RemoveEmptyEntries));
                    break;

                case "PERCENT":
                    Percent = Statement.GetInteger(0);
                    break;
            }
        }
    }
}
