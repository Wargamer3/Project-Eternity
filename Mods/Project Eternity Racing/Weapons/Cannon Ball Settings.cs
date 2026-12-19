using System.Globalization;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The cannon ball's own settings, read from the CannonBall section of the racing weapons ini. The air blast's forward fire uses them too.
    /// Distances and speeds are in simulation units and times in seconds. The blast force keeps the original physics units, which are world units.
    /// </summary>
    public class CannonBallSettings
    {
        public readonly float MuzzleVelocity;
        /// <summary>
        /// The ball explodes by itself once it has flown this long.
        /// </summary>
        public readonly float FlightTime;
        /// <summary>
        /// From its launch, the ball only explodes when it touches the track or a ship other than its owner.
        /// </summary>
        public readonly float OwnerBufferTime;
        /// <summary>
        /// After the owner buffer time, a ship this close to the ball sets it off.
        /// </summary>
        public readonly float ProximityTriggerRadius;
        public readonly float MaxBlastForce;
        public readonly float BlastTime;
        public readonly float FinalBlastRadius;
        public readonly float BlastCurvePower;
        /// <summary>
        /// The radius curve starts at this fraction of the blast time, so the blast is already large on its first frame.
        /// </summary>
        public readonly float BlastCurveStartOffset;
        public readonly float OpacityCurvePower;
        /// <summary>
        /// Combat points the owner earns for each ship hit.
        /// </summary>
        public readonly int CombatPoints;

        /// <summary>
        /// The ball's look in the race effects file: its mesh at the ball scale and the trail it leaves in flight. Its blast shows the blast mesh,
        /// of the blast mesh radius, at the blast's radius in the blast colour, fading through the opacity parameter, and plays the explosion
        /// at the explosion scale and the sparks.
        /// </summary>
        public readonly string BallMesh;
        public readonly float BallScale;
        public readonly string TrailEffect;
        public readonly string BlastMesh;
        public readonly float BlastMeshRadius;
        public readonly string BlastColourParameter;
        public readonly Microsoft.Xna.Framework.Vector3 BlastColour;
        public readonly string OpacityParameter;
        public readonly string ExplosionEffect;
        public readonly float ExplosionScale;
        /// <summary>
        /// Played from a cannon ball as it blasts. A cue of Content/Racing/Sounds named by its path without extension; empty plays nothing.
        /// </summary>
        public readonly string BlastSound;

        public CannonBallSettings(Dictionary<string, string> DicValueByField)
        {
            MuzzleVelocity = ReadFloat(DicValueByField, "MuzzleVelocity");
            FlightTime = ReadFloat(DicValueByField, "FlightTime");
            OwnerBufferTime = ReadFloat(DicValueByField, "OwnerBufferTime");
            ProximityTriggerRadius = ReadFloat(DicValueByField, "ProximityTriggerRadius");
            MaxBlastForce = ReadFloat(DicValueByField, "MaxBlastForce");
            BlastTime = ReadFloat(DicValueByField, "BlastTime");
            FinalBlastRadius = ReadFloat(DicValueByField, "FinalBlastRadius");
            BlastCurvePower = ReadFloat(DicValueByField, "BlastCurvePower");
            BlastCurveStartOffset = ReadFloat(DicValueByField, "BlastCurveStartOffset");
            OpacityCurvePower = ReadFloat(DicValueByField, "OpacityCurvePower");
            CombatPoints = ReadInt(DicValueByField, "CombatPoints");
            BallMesh = DicValueByField["BallMesh"];
            BallScale = ReadFloat(DicValueByField, "BallScale");
            TrailEffect = DicValueByField["TrailEffect"];
            BlastMesh = DicValueByField["BlastMesh"];
            BlastMeshRadius = ReadFloat(DicValueByField, "BlastMeshRadius");
            BlastColourParameter = DicValueByField["BlastColourParameter"];
            BlastColour = ReadVector3(DicValueByField, "BlastColour");
            OpacityParameter = DicValueByField["OpacityParameter"];
            ExplosionEffect = DicValueByField["ExplosionEffect"];
            ExplosionScale = ReadFloat(DicValueByField, "ExplosionScale");
            BlastSound = DicValueByField["BlastSound"];
        }

        /// <summary>
        /// Reads three numbers separated by commas.
        /// </summary>
        private static Microsoft.Xna.Framework.Vector3 ReadVector3(Dictionary<string, string> DicValueByField, string FieldName)
        {
            string[] ArrayComponent = DicValueByField[FieldName].Split(',');
            return new Microsoft.Xna.Framework.Vector3(float.Parse(ArrayComponent[0], CultureInfo.InvariantCulture), float.Parse(ArrayComponent[1], CultureInfo.InvariantCulture),
                float.Parse(ArrayComponent[2], CultureInfo.InvariantCulture));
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
