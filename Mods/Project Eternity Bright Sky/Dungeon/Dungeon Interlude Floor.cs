using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A floor among a dungeon's random ones that its event script gives a fixed map instead (program 100's _SET_DUNGEON_MAP(name, 0)), such as
    /// the Wise Owl Forest's d02inter on floor 9. No monster is loaded and no box is placed (only random maps get them); the map's own event
    /// places (PT_MARKER, PT_HIT_MARKER) run the dungeon script's programs, its exit among them.
    /// The player arrives the way the dungeon's arrival puts them: ArrivalOffset from the start frame (in_2), turned as that frame is, which
    /// also becomes the script's world coord (F_129a8's F_8ef8).
    /// The script moves some objects of the map (_SET_OBJHDL_POS), whose names ListSwitchObjectName gives, and the floor start already moves
    /// some (DicStartOffsetByObject), such as the exit door's collision raised out of the way.
    /// The floor start switches off the event places of a program once a story flag is set (DicSwitchedOffProgramByGameFlag), such as the
    /// Killer Snake's (program 111) once it was beaten (game flag 111), and places the boxes ListStartBox gives (_SET_IBOX), such as the
    /// Divine Beast Cave's gate key on floor 8, and the Atla balls ListStartAtla gives (_SET_ATRA) once their flag is set and while the town
    /// lacks them (_CHK_ATRA_HAVE), such as the cave's Stray Cat on floor 8. No Atla is drawn for it: only random maps get them.
    /// Some floor starts run functions of the script in turn (ListStartFunction, by their offset from the start of the code, as program 100
    /// calls them), such as the Shipwreck's door reset and crane ride. Then StartProgram runs while its story flag is not set, such as the
    /// Shipwreck's floor 9 scene of the three pirates (program 198, which sets flag 121 and places them), and once it is set the floor places
    /// the monsters ListStartMonster gives whose own flag is not set.
    /// </summary>
    public class DungeonInterludeFloor
    {
        public const int NoProgram = -1;

        public readonly int FloorNumber;
        public readonly string PartPackPath;
        public readonly string PartConfigPath;
        public readonly string StartMarkerName;
        public readonly Vector3 ArrivalOffset;
        public readonly List<string> ListSwitchObjectName;
        public readonly Dictionary<string, Vector3> DicStartOffsetByObject;
        public readonly Dictionary<int, int> DicSwitchedOffProgramByGameFlag;

        /// <summary>
        /// The event places the floor start switches on or off, by program, whatever the flags (_SET_EVENT_SW): the Sun and Moon Temple's floor 9
        /// opens with its gate open, its key place (161) off and its exit (160) on.
        /// </summary>
        public readonly Dictionary<int, bool> DicStartSwitchByProgram;
        public readonly List<DungeonStartBox> ListStartBox;
        public readonly List<DungeonStartAtla> ListStartAtla;
        public readonly List<int> ListStartFunction;
        public int StartProgram;
        public int StartProgramFlag;
        public readonly List<DungeonStartMonster> ListStartMonster;

        public DungeonInterludeFloor(int FloorNumber, string PartPackPath, string PartConfigPath, string StartMarkerName, Vector3 ArrivalOffset)
        {
            this.FloorNumber = FloorNumber;
            this.PartPackPath = PartPackPath;
            this.PartConfigPath = PartConfigPath;
            this.StartMarkerName = StartMarkerName;
            this.ArrivalOffset = ArrivalOffset;
            ListSwitchObjectName = new List<string>();
            DicStartOffsetByObject = new Dictionary<string, Vector3>();
            DicSwitchedOffProgramByGameFlag = new Dictionary<int, int>();
            DicStartSwitchByProgram = new Dictionary<int, bool>();
            ListStartBox = new List<DungeonStartBox>();
            ListStartAtla = new List<DungeonStartAtla>();
            ListStartFunction = new List<int>();
            StartProgram = NoProgram;
            StartProgramFlag = 0;
            ListStartMonster = new List<DungeonStartMonster>();
        }
    }
}
