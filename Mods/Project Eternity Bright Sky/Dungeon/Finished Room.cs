using System;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A finished map of the game a floor can stand on: a boss room of the dungeon, or a place of the town its scenes go through.
    /// </summary>
    public class FinishedRoom
    {
        /// <summary>
        /// The room's folder and the name of its .map and its pack, such as map/s/s06 and s06.
        /// </summary>
        public readonly string Folder;
        public readonly string Name;

        /// <summary>
        /// The names _LOAD_SCRIPT gives the room's scripts, the first being the one the floor starts with.
        /// </summary>
        public readonly string[] ArrayScriptName;

        /// <summary>
        /// The room keeps event boxes in a .cfg beside its .map; without one they are all in the .map.
        /// </summary>
        public readonly bool HasEventFile;

        /// <summary>
        /// The bank of its ambience, empty for none, and the music it starts with, ActionMusic.NoMusic when only its script starts one.
        /// </summary>
        public readonly string AmbienceBank;
        public readonly int Music;

        /// <summary>
        /// Another map whose parts and models the room also uses (GetAddMapPath), such as the train of the channel; both empty for none.
        /// </summary>
        public readonly string AddedMapFolder;
        public readonly string AddedMapName;

        /// <summary>
        /// The maps shown together with the room's own, such as map/m/m02 for the station's district of Palm Brinks: the game loads them as the party nears.
        /// </summary>
        public readonly string[] ArrayDistrictFolder;

        /// <summary>
        /// The hour the room is shown at.
        /// </summary>
        public readonly int ShownHour;

        /// <summary>
        /// The cells of its collision grid each way, and how far its parts are drawn.
        /// </summary>
        public readonly int CellCount;
        public readonly float DrawDistance;

        protected FinishedRoom(string Folder, string Name, string[] ArrayScriptName, bool HasEventFile, string AmbienceBank, int Music, string AddedMapFolder,
            string AddedMapName, int ShownHour, int CellCount, float DrawDistance)
            : this(Folder, Name, ArrayScriptName, HasEventFile, AmbienceBank, Music, AddedMapFolder, AddedMapName, Array.Empty<string>(), ShownHour, CellCount,
                DrawDistance)
        {
        }

        protected FinishedRoom(string Folder, string Name, string[] ArrayScriptName, bool HasEventFile, string AmbienceBank, int Music, string AddedMapFolder,
            string AddedMapName, string[] ArrayDistrictFolder, int ShownHour, int CellCount, float DrawDistance)
        {
            this.Folder = Folder;
            this.Name = Name;
            this.ArrayScriptName = ArrayScriptName;
            this.HasEventFile = HasEventFile;
            this.AmbienceBank = AmbienceBank;
            this.Music = Music;
            this.AddedMapFolder = AddedMapFolder;
            this.AddedMapName = AddedMapName;
            this.ArrayDistrictFolder = ArrayDistrictFolder;
            this.ShownHour = ShownHour;
            this.CellCount = CellCount;
            this.DrawDistance = DrawDistance;
        }

        /// <summary>
        /// The English script of the room _LOAD_SCRIPT names, such as map/s/s06/s06b_1.stb for s06b.
        /// </summary>
        public virtual string GetRoomScriptPath(string ScriptName)
        {
            return Folder + "/" + ScriptName + BrightSky2Content.StoryScriptEnd;
        }
    }
}
