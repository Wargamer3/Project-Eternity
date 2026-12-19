using System.Globalization;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The cable's own settings, read from the Cable section of the racing weapons ini.
    /// Times are in seconds and the spear velocity is in simulation units. Where the cable leaves each ship is in its vehicle's CableMountConstants.
    /// The rope settings keep the original physics units, which are world units: masses, spring force and damping, joint length and joint force.
    /// </summary>
    public class CableSettings
    {
        public readonly float FlightTime;
        public readonly float DeadTime;
        public readonly float SpearVelocity;
        public readonly float SpearRadius;
        public readonly float SpearMass;
        public readonly float NodeMass;
        public readonly float NodeDamp;
        public readonly float SpringDistanceMax;
        public readonly float SpringForce;
        public readonly float SpringDamp;
        public readonly float MaxSpearJointForce;
        public readonly float OwnerBufferTime;
        public readonly float OwnerAttachedTime;
        public readonly float AttachedTime;
        public readonly float LaunchSpringForceGoal;
        public readonly float LaunchRetractionSpeed;
        public readonly float RetractForceGoal;
        public readonly float RetractSpeed;
        /// <summary>
        /// Combat points the owner earns when a spear hooks another ship.
        /// </summary>
        public readonly int CombatPoints;
        /// <summary>
        /// Combat points a player owner earns when one spear is in a ship and the other in the track.
        /// </summary>
        public readonly int CombatPointsSnagBonus;
        /// <summary>
        /// Combat points a player owner earns when the spears are in two ships other than its own.
        /// </summary>
        public readonly int CombatPointsTwoVehiclesBonus;

        /// <summary>
        /// The cable's look in the race effects file: each spear's mesh with its spikes, placed at the spikes offset at the spikes scale on the spear's axes,
        /// and the rope as one segment mesh between each pair of its points, stretched from the segment length and widened to the rope radius,
        /// in the vampire segment mesh for a vampire cable. Lengths are in the original's units.
        /// </summary>
        public readonly string SpearMesh;
        public readonly string SpikesMesh;
        public readonly Microsoft.Xna.Framework.Vector3 SpikesOffset;
        public readonly float SpikesScale;
        public readonly string SegmentMesh;
        public readonly string VampireSegmentMesh;
        public readonly float SegmentLength;
        public readonly float SegmentRadius;
        public readonly float RopeRadius;
        /// <summary>
        /// Played at the back spear as the cable starts retracting with both spears hooked. A cue of Content/Racing/Sounds named by its path without extension; empty plays nothing.
        /// </summary>
        public readonly string TightenSound;
        /// <summary>
        /// Played from a spear as it hooks a ship. A cue of Content/Racing/Sounds named by its path without extension; empty plays nothing.
        /// </summary>
        public readonly string SpearShipAttachSound;
        /// <summary>
        /// Played from a spear as it sticks in the ground. A cue of Content/Racing/Sounds named by its path without extension; empty plays nothing.
        /// </summary>
        public readonly string SpearGroundAttachSound;
        /// <summary>
        /// Played from a spear as it lets go of what it held. A cue of Content/Racing/Sounds named by its path without extension; empty plays nothing.
        /// </summary>
        public readonly string SpearDetachSound;

        public CableSettings(Dictionary<string, string> DicValueByField)
        {
            FlightTime = ReadFloat(DicValueByField, "FlightTime");
            DeadTime = ReadFloat(DicValueByField, "DeadTime");
            SpearVelocity = ReadFloat(DicValueByField, "SpearVelocity");
            SpearRadius = ReadFloat(DicValueByField, "NxSpearRad");
            SpearMass = ReadFloat(DicValueByField, "NxSpearMass");
            NodeMass = ReadFloat(DicValueByField, "NxNodeMass");
            NodeDamp = ReadFloat(DicValueByField, "NxNodeDamp");
            SpringDistanceMax = ReadFloat(DicValueByField, "NxSpringDistMax");
            SpringForce = ReadFloat(DicValueByField, "NxSpringForce");
            SpringDamp = ReadFloat(DicValueByField, "NxSpringDamp");
            MaxSpearJointForce = ReadFloat(DicValueByField, "NxMaxSpearJointForce");
            OwnerBufferTime = ReadFloat(DicValueByField, "OwnerBufferTime");
            OwnerAttachedTime = ReadFloat(DicValueByField, "OwnerAttachedTime");
            AttachedTime = ReadFloat(DicValueByField, "AttachedTime");
            LaunchSpringForceGoal = ReadFloat(DicValueByField, "LaunchSpringForceGoal");
            LaunchRetractionSpeed = ReadFloat(DicValueByField, "LaunchRetractionSpeed");
            RetractForceGoal = ReadFloat(DicValueByField, "RetractForceGoal");
            RetractSpeed = ReadFloat(DicValueByField, "RetractSpeed");
            CombatPoints = ReadInt(DicValueByField, "CombatPoints");
            CombatPointsSnagBonus = ReadInt(DicValueByField, "CombatPointsSnagBonus");
            CombatPointsTwoVehiclesBonus = ReadInt(DicValueByField, "CombatPointsTwoVehiclesBonus");
            SpearMesh = DicValueByField["SpearMesh"];
            SpikesMesh = DicValueByField["SpikesMesh"];
            SpikesOffset = ReadVector3(DicValueByField, "SpikesOffset");
            SpikesScale = ReadFloat(DicValueByField, "SpikesScale");
            SegmentMesh = DicValueByField["SegmentMesh"];
            VampireSegmentMesh = DicValueByField["VampireSegmentMesh"];
            SegmentLength = ReadFloat(DicValueByField, "SegmentLength");
            SegmentRadius = ReadFloat(DicValueByField, "SegmentRadius");
            RopeRadius = ReadFloat(DicValueByField, "RopeRadius");
            TightenSound = DicValueByField["TightenSound"];
            SpearShipAttachSound = DicValueByField["SpearShipAttachSound"];
            SpearGroundAttachSound = DicValueByField["SpearGroundAttachSound"];
            SpearDetachSound = DicValueByField["SpearDetachSound"];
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
