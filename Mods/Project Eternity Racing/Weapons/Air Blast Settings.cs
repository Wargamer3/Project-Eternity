using System.Globalization;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The air blast's own settings, read from the AirBlast section of the racing weapons ini. The big air blast uses them too.
    /// Distances and speeds are in simulation units and times in seconds. The forces keep the original physics units, which are world units.
    /// </summary>
    public class AirBlastSettings
    {
        /// <summary>
        /// How far behind the ship's center of mass the blast starts.
        /// </summary>
        public readonly float CenterOfMassOffset;
        /// <summary>
        /// The speed of the cannon ball shot by the forward fire.
        /// </summary>
        public readonly float MuzzleVelocity;
        public readonly float BlastForce;
        public readonly float BoostForce;
        public readonly float BlastTime;
        public readonly float FinalBlastRadius;
        public readonly float BlastCurvePower;
        public readonly float MaxBoostSpeed;
        public readonly float OpacityCurvePower;
        /// <summary>
        /// Combat points the owner earns for each ship hit.
        /// </summary>
        public readonly int CombatPoints;

        /// <summary>
        /// The blast's look in the race effects file: the blast mesh, of the blast mesh radius, at the blast's radius, fading through the opacity parameter,
        /// and the explosion at the explosion scale where the blast starts.
        /// </summary>
        public readonly string BlastMesh;
        public readonly float BlastMeshRadius;
        public readonly string OpacityParameter;
        public readonly string ExplosionEffect;
        public readonly float ExplosionScale;

        public AirBlastSettings(Dictionary<string, string> DicValueByField)
        {
            CenterOfMassOffset = ReadFloat(DicValueByField, "COMOffset");
            MuzzleVelocity = ReadFloat(DicValueByField, "MuzzleVelocity");
            BlastForce = ReadFloat(DicValueByField, "BlastForce");
            BoostForce = ReadFloat(DicValueByField, "BoostForce");
            BlastTime = ReadFloat(DicValueByField, "BlastTime");
            FinalBlastRadius = ReadFloat(DicValueByField, "FinalBlastRadius");
            BlastCurvePower = ReadFloat(DicValueByField, "BlastCurvePower");
            MaxBoostSpeed = ReadFloat(DicValueByField, "MaxBoostSpeed");
            OpacityCurvePower = ReadFloat(DicValueByField, "OpacityCurvePower");
            CombatPoints = ReadInt(DicValueByField, "CombatPoints");
            BlastMesh = DicValueByField["BlastMesh"];
            BlastMeshRadius = ReadFloat(DicValueByField, "BlastMeshRadius");
            OpacityParameter = DicValueByField["OpacityParameter"];
            ExplosionEffect = DicValueByField["ExplosionEffect"];
            ExplosionScale = ReadFloat(DicValueByField, "ExplosionScale");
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
