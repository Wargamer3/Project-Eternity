using System.Collections.Generic;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// One of the controller's three sets of buttons, the original's control sets (FIUIDataStore_PlayerProfile): the button of each command the set
    /// moves, read from the content's control sets file. The left stick turns and pitches, the directional pad's down discards the weapon, Back
    /// changes the camera and Start pauses in every set.
    /// </summary>
    public class RacingControlSet
    {
        public const int ControlSetCount = 3;
        private const string ControlSetsIniPath = "Content/Racing/Racing Control Sets.ini";

        /// <summary>
        /// The game pad's button of each button name the sets give a command. A name missing here fails where it is read.
        /// </summary>
        private static readonly Dictionary<string, Buttons> DicButtonByName = new Dictionary<string, Buttons>()
        {
            { "A", Buttons.A },
            { "B", Buttons.B },
            { "X", Buttons.X },
            { "Y", Buttons.Y },
            { "RT", Buttons.RightTrigger },
            { "LT", Buttons.LeftTrigger },
            { "RB", Buttons.RightShoulder },
            { "LB", Buttons.LeftShoulder },
        };

        public readonly Dictionary<string, string> DicButtonNameByCommand;
        /// <summary>
        /// The buttons every set gives the same command.
        /// </summary>
        private readonly Dictionary<string, string> DicFixedCommandByButtonName;

        public RacingControlSet(int ControlSetIndex)
        {
            IniFile ControlSetsIni = IniFile.ReadFromFile(ControlSetsIniPath);
            DicButtonNameByCommand = ControlSetsIni.ReadHeader("Control Set " + ControlSetIndex);
            DicFixedCommandByButtonName = ControlSetsIni.ReadHeader("Fixed Buttons");
        }

        /// <summary>
        /// The command the set or every set gives the button, or an empty text when it has none.
        /// </summary>
        public string GetCommand(string ButtonName)
        {
            foreach (KeyValuePair<string, string> ActiveBinding in DicButtonNameByCommand)
            {
                if (ActiveBinding.Value == ButtonName)
                {
                    return ActiveBinding.Key;
                }
            }

            if (DicFixedCommandByButtonName.ContainsKey(ButtonName))
            {
                return DicFixedCommandByButtonName[ButtonName];
            }

            return string.Empty;
        }

        /// <summary>
        /// The game pad's button of the command. A command the set does not give, or a button name it does not know, fails here.
        /// </summary>
        public Buttons GetButton(string Command)
        {
            return DicButtonByName[DicButtonNameByCommand[Command]];
        }
    }
}
