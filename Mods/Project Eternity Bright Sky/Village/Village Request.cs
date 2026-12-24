using System;
using System.ComponentModel;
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

        private string _Name;
        private int _Geostone;
        private readonly List<int> _ListCondition;
        private int _Percent;

        public readonly List<string> ListShownPart;
        public readonly List<string> ListHiddenPart;

        public VillageRequest(string Name, int Geostone)
        {
            _Name = Name;
            _Geostone = Geostone;
            _ListCondition = new List<int>();
            _Percent = 0;
            ListShownPart = new List<string>();
            ListHiddenPart = new List<string>();
        }

        public void Read(GridMapStatement Statement)
        {
            switch (Statement.Tag)
            {
                case "CON_NO":
                    for (int A = 0; A < Statement.ListArgument.Count; ++A)
                    {
                        _ListCondition.Add(Statement.GetInteger(A));
                    }

                    break;

                case "ON_PARTS":
                    ListShownPart.AddRange(Statement.GetText(0).Split(PartSeparator, StringSplitOptions.RemoveEmptyEntries));
                    break;

                case "OFF_PARTS":
                    ListHiddenPart.AddRange(Statement.GetText(0).Split(PartSeparator, StringSplitOptions.RemoveEmptyEntries));
                    break;

                case "PERCENT":
                    _Percent = Statement.GetInteger(0);
                    break;
            }
        }

        #region Properties

        [Category("Future"),
        Description("What the menu says is brought back.")]
        public string Name
        {
            get
            {
                return _Name;
            }
            set
            {
                _Name = value;
            }
        }

        [Category("Future"),
        Description("The geostone that tells of it: the dungeon times 100, plus the floor. 0 when it is always known.")]
        public int Geostone
        {
            get
            {
                return _Geostone;
            }
            set
            {
                _Geostone = value;
            }
        }

        [Category("Future"),
        Description("How much of the future of the village it is, in percents.")]
        public int Percent
        {
            get
            {
                return _Percent;
            }
            set
            {
                _Percent = value;
            }
        }

        [Category("Future"),
        DisplayName("Conditions"),
        Description("The numbers of the conditions it needs, all of them.")]
        public List<int> ListCondition
        {
            get
            {
                return _ListCondition;
            }
        }

        #endregion
    }
}
