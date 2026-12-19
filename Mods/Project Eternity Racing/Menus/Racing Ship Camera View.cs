using System.Globalization;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A place and turn of the menu's camera that shows part of a ship class, as the original's FICustomizationGameInfo keeps them:
    /// m_vPartViewCamLocation and m_rPartViewCamRotation, eleven a class, Body to Hull then the whole ship, in Unreal's coordinates and rotation
    /// units. SwitchVehiclePartView (default.xex 0x82d01b10) takes the view of a part's VehicleComponentType, the wings' for both wings.
    /// The views are written as x,y,z,pitch,yaw.
    /// </summary>
    public class RacingShipCameraView
    {
        public enum Views { Body, Front, Tail, Cockpit, Sides, Spoiler, Wings, Brakes, Engine, Hull, Overview }

        public readonly Vector3 Location;
        public readonly float Pitch;
        public readonly float Yaw;

        public RacingShipCameraView(string Value)
        {
            string[] ArrayComponent = Value.Split(',');
            Location = new Vector3(ReadFloat(ArrayComponent[0]), ReadFloat(ArrayComponent[1]), ReadFloat(ArrayComponent[2]));
            Pitch = ReadFloat(ArrayComponent[3]);
            Yaw = ReadFloat(ArrayComponent[4]);
        }

        private static float ReadFloat(string Value)
        {
            return float.Parse(Value, CultureInfo.InvariantCulture);
        }
    }
}
