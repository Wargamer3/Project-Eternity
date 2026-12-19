using System.Globalization;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The EMP blast's own settings, read from the EMP section of the racing weapons ini. Distances are in simulation units and times in seconds.
    /// </summary>
    public class EMPSettings
    {
        /// <summary>
        /// The blast grows for this long, then it is gone.
        /// </summary>
        public readonly float BlastTime;
        /// <summary>
        /// The radius is the final radius times the elapsed share of the blast time raised to this power.
        /// </summary>
        public readonly float BlastCurvePower;
        /// <summary>
        /// The blast's opacity is one minus the elapsed share of the blast time raised to this power.
        /// </summary>
        public readonly float OpacityCurvePower;
        /// <summary>
        /// A ship caught as the blast starts is shut down for the max time, and one caught as it ends for the min time.
        /// The time leaves the max as the elapsed share of the blast time raised to the disable curve power.
        /// </summary>
        public readonly float MaxVehicleDisableTime;
        public readonly float MinVehicleDisableTime;
        public readonly float VehicleDisableCurvePower;
        /// <summary>
        /// Radius the blast reaches at the end of the blast time.
        /// </summary>
        public readonly float FinalBlastRadius;
        /// <summary>
        /// Combat points the owner earns for each ship hit.
        /// </summary>
        public readonly int CombatPoints;

        /// <summary>
        /// The blast's look in the race effects file: the blast mesh, of the blast mesh radius, at the blast's radius, fading through the opacity parameter.
        /// </summary>
        public readonly string BlastMesh;
        public readonly float BlastMeshRadius;
        public readonly string OpacityParameter;

        public EMPSettings(Dictionary<string, string> DicValueByField)
        {
            BlastTime = ReadFloat(DicValueByField, "BlastTime");
            BlastCurvePower = ReadFloat(DicValueByField, "BlastCurvePower");
            OpacityCurvePower = ReadFloat(DicValueByField, "OpacityCurvePower");
            MaxVehicleDisableTime = ReadFloat(DicValueByField, "MaxVehicleDisableTime");
            MinVehicleDisableTime = ReadFloat(DicValueByField, "MinVehicleDisableTime");
            VehicleDisableCurvePower = ReadFloat(DicValueByField, "VehicleDisableCurvePower");
            FinalBlastRadius = ReadFloat(DicValueByField, "FinalBlastRadius");
            CombatPoints = ReadInt(DicValueByField, "CombatPoints");
            BlastMesh = DicValueByField["BlastMesh"];
            BlastMeshRadius = ReadFloat(DicValueByField, "BlastMeshRadius");
            OpacityParameter = DicValueByField["OpacityParameter"];
        }

        private static float ReadFloat(Dictionary<string, string> DicValueByField, string FieldName)
        {
            return float.Parse(DicValueByField[FieldName], CultureInfo.InvariantCulture);
        }

        private static int ReadInt(Dictionary<string, string> DicValueByField, string FieldName)
        {
            return int.Parse(DicValueByField[FieldName], CultureInfo.InvariantCulture);
        }
    }
}
