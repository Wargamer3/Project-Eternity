using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The quick race's events, leagues and locations, in the order its boxes show them, read from the content's quick race file with their pictures.
    /// Each list is a header of numbered fields, from 0 until a number is missing; a location's courses and conditions are under the location's key.
    /// </summary>
    public class RacingQuickRaceCatalog
    {
        private const string QuickRaceIniPath = "Content/Racing/Racing Quick Race.ini";
        private const string MenuFolder = "Racing/Menus/";
        private const string ConditionPictureSuffix = " Picture";

        public readonly List<RacingQuickRaceEvent> ListEvent;
        public readonly List<RacingQuickRaceLeague> ListLeague;
        public readonly List<RacingQuickRaceLocation> ListLocation;

        public RacingQuickRaceCatalog(ContentManager Content)
        {
            ListEvent = new List<RacingQuickRaceEvent>();
            ListLeague = new List<RacingQuickRaceLeague>();
            ListLocation = new List<RacingQuickRaceLocation>();

            IniFile QuickRaceIni = IniFile.ReadFromFile(QuickRaceIniPath);
            ReadEvents(Content, QuickRaceIni.ReadHeader("Events"));
            ReadLeagues(Content, QuickRaceIni.ReadHeader("Leagues"));

            Dictionary<string, string> DicLocationKeyByField = QuickRaceIni.ReadHeader("Locations");
            for (int L = 0; DicLocationKeyByField.ContainsKey("Location" + L); ++L)
            {
                string LocationKey = DicLocationKeyByField["Location" + L];
                ListLocation.Add(ReadLocation(Content, LocationKey, QuickRaceIni.ReadHeader(LocationKey)));
            }
        }

        private void ReadEvents(ContentManager Content, Dictionary<string, string> DicEventValueByField)
        {
            for (int E = 0; DicEventValueByField.ContainsKey("RaceMode" + E); ++E)
            {
                RacingMap.RaceModes RaceMode = Enum.Parse<RacingMap.RaceModes>(DicEventValueByField["RaceMode" + E]);
                Texture2D sprPicture = Content.Load<Texture2D>(MenuFolder + DicEventValueByField["Picture" + E]);
                ListEvent.Add(new RacingQuickRaceEvent(RaceMode, DicEventValueByField["Name" + E], sprPicture));
            }
        }

        private void ReadLeagues(ContentManager Content, Dictionary<string, string> DicLeagueValueByField)
        {
            for (int L = 0; DicLeagueValueByField.ContainsKey("Difficulty" + L); ++L)
            {
                BotDifficultyConstants.Difficulties Difficulty = Enum.Parse<BotDifficultyConstants.Difficulties>(DicLeagueValueByField["Difficulty" + L]);
                Texture2D sprBadge = Content.Load<Texture2D>(MenuFolder + DicLeagueValueByField["Picture" + L]);
                ListLeague.Add(new RacingQuickRaceLeague(Difficulty, DicLeagueValueByField["Name" + L], sprBadge));
            }
        }

        private static RacingQuickRaceLocation ReadLocation(ContentManager Content, string LocationKey, Dictionary<string, string> DicLocationValueByField)
        {
            RacingQuickRaceLocation NewLocation = new RacingQuickRaceLocation(LocationKey, DicLocationValueByField["Name"]);

            for (int C = 0; DicLocationValueByField.ContainsKey("Course" + C); ++C)
            {
                NewLocation.ListCourseName.Add(DicLocationValueByField["Course" + C]);
                NewLocation.ListCourseTrackNumber.Add(int.Parse(DicLocationValueByField["Track" + C]));
            }

            for (int C = 0; DicLocationValueByField.ContainsKey("Condition" + C); ++C)
            {
                NewLocation.ListCondition.Add(DicLocationValueByField["Condition" + C]);
                NewLocation.ListConditionName.Add(DicLocationValueByField["ConditionName" + C]);
                NewLocation.ListConditionPicture.Add(Content.Load<Texture2D>(MenuFolder + NewLocation.GetConditionFolder(C) + ConditionPictureSuffix));
            }

            return NewLocation;
        }
    }
}
