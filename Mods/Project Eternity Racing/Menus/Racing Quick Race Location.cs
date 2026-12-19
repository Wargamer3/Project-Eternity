using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A location of the quick race. Its maps are in a folder for each of its conditions, named by the location's key and the condition,
    /// and each of its courses races one track of those folders. Each condition has its name in the condition box and its picture.
    /// </summary>
    public class RacingQuickRaceLocation
    {
        private const string TrackFilePrefix = "/Track ";

        public readonly string Key;
        public readonly string Name;
        public readonly List<string> ListCourseName;
        public readonly List<int> ListCourseTrackNumber;
        public readonly List<string> ListCondition;
        public readonly List<string> ListConditionName;
        public readonly List<Texture2D> ListConditionPicture;

        public RacingQuickRaceLocation(string Key, string Name)
        {
            this.Key = Key;
            this.Name = Name;
            ListCourseName = new List<string>();
            ListCourseTrackNumber = new List<int>();
            ListCondition = new List<string>();
            ListConditionName = new List<string>();
            ListConditionPicture = new List<Texture2D>();
        }

        /// <summary>
        /// The folder of the location's maps in the condition, which is also its picture's name.
        /// </summary>
        public string GetConditionFolder(int ConditionIndex)
        {
            return Key + " " + ListCondition[ConditionIndex];
        }

        /// <summary>
        /// The map of the course in the condition, relative to the maps folder and without its extension.
        /// </summary>
        public string GetMapPath(int CourseIndex, int ConditionIndex)
        {
            return GetConditionFolder(ConditionIndex) + TrackFilePrefix + ListCourseTrackNumber[CourseIndex];
        }
    }
}
