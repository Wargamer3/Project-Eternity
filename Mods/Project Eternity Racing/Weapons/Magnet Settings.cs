using System.Globalization;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The magnet's own settings, read from the Magnet section of the racing weapons ini. The big magnet uses them too.
    /// Distances and speeds are in simulation units and times in seconds. The explosion force keeps the original physics units, which are world units.
    /// The range values belong to the original game's magnetism, which draws magnets toward ships.
    /// </summary>
    public class MagnetSettings
    {
        /// <summary>
        /// Speed of a magnet fired ahead, on top of its owner's velocity.
        /// </summary>
        public readonly float MuzzleVelocity;
        /// <summary>
        /// Speed of a mine dropped behind, on top of this share of its owner's velocity.
        /// </summary>
        public readonly float DropVelocity;
        public readonly float DropOwnerVelocityMultiplier;
        /// <summary>
        /// A magnet fired ahead that has flown this long without hooking a ship falls dead. A mine lasts the mine time instead.
        /// </summary>
        public readonly float FlightTime;
        public readonly float MineTime;
        /// <summary>
        /// Time a dead magnet falls before it disappears.
        /// </summary>
        public readonly float DeadTime;
        /// <summary>
        /// Added to the forward drag coefficient of the ship the magnet is hooked to.
        /// </summary>
        public readonly float AttachResistance;
        /// <summary>
        /// A hooked magnet explodes after the attached time plus up to the variation, drawn when it is fired.
        /// </summary>
        public readonly float AttachedTime;
        public readonly float AttachedTimeVariation;
        /// <summary>
        /// The exploding magnet pushes its ship at its own place with this force for one frame, down when it sits above the ship's center, up otherwise.
        /// </summary>
        public readonly float ExplosionForce;
        /// <summary>
        /// Share of the ship's damage capacity the explosion does to the ship the magnet is hooked to.
        /// </summary>
        public readonly float MaxDamageToVehicles;
        /// <summary>
        /// A ship draws an armed magnet in from the magnet range, widened by the stage range for each magnet already hooked to it, up to the max stage.
        /// </summary>
        public readonly float MagnetRange;
        public readonly float MagnetStageRange;
        /// <summary>
        /// The closeness to the ship, 1 at its center and 0 at the magnet range, raised to these powers weights the pull toward the ship
        /// and the share of the magnet's velocity taken away.
        /// </summary>
        public readonly float MagnetForceCurvePower;
        public readonly float MagnetDampCurvePower;
        /// <summary>
        /// Combat points the owner earns for each ship hit.
        /// </summary>
        public readonly int CombatPoints;
        /// <summary>
        /// In a magnet race, the magnet gains one ammo each time this many seconds pass.
        /// </summary>
        public readonly float MagnetMayhemReloadInterval;

        /// <summary>
        /// The magnet's look in the race effects file: its mesh at the draw scale, the trail it leaves in flight, and its explosion at the explosion scale
        /// with the blast mesh, of the blast mesh radius, growing over the blast time to the final blast radius along the blast curve from its start offset
        /// and fading by the opacity curve power through the opacity parameter, as the original's magnet blast does. Distances are in simulation units.
        /// </summary>
        public readonly string MagnetMesh;
        public readonly float DrawScale;
        public readonly string TrailEffect;
        public readonly string ExplosionEffect;
        public readonly float ExplosionScale;
        public readonly string BlastMesh;
        public readonly float BlastMeshRadius;
        public readonly float BlastTime;
        public readonly float FinalBlastRadius;
        public readonly float BlastCurvePower;
        public readonly float BlastCurveStartOffset;
        public readonly float OpacityCurvePower;
        public readonly string OpacityParameter;
        /// <summary>
        /// Loop an armed magnet plays from itself while it flies free, given its speed share for the pitch and volume parameters. A cue of Content/Racing/Sounds named by its path without extension; empty plays nothing.
        /// </summary>
        public readonly string FlyingSound;
        /// <summary>
        /// Parameter of the flying cue given the speed share for its pitch. A cue of Content/Racing/Sounds named by its path without extension; empty plays nothing.
        /// </summary>
        public readonly string FlyingPitchParameter;
        /// <summary>
        /// Parameter of the flying cue given the speed share for its volume. A cue of Content/Racing/Sounds named by its path without extension; empty plays nothing.
        /// </summary>
        public readonly string FlyingVolumeParameter;
        /// <summary>
        /// Played from a magnet as it is armed. A cue of Content/Racing/Sounds named by its path without extension; empty plays nothing.
        /// </summary>
        public readonly string ArmingSound;
        /// <summary>
        /// Played from a magnet as it sticks to a ship. A cue of Content/Racing/Sounds named by its path without extension; empty plays nothing.
        /// </summary>
        public readonly string AttachSound;
        /// <summary>
        /// Played from a magnet as it lets go of its ship. A cue of Content/Racing/Sounds named by its path without extension; empty plays nothing.
        /// </summary>
        public readonly string DetachSound;

        public MagnetSettings(Dictionary<string, string> DicValueByField)
        {
            MuzzleVelocity = ReadFloat(DicValueByField, "MuzzleVelocity");
            DropVelocity = ReadFloat(DicValueByField, "DropVelocity");
            DropOwnerVelocityMultiplier = ReadFloat(DicValueByField, "DropOwnerVelocityMultiplier");
            FlightTime = ReadFloat(DicValueByField, "FlightTime");
            MineTime = ReadFloat(DicValueByField, "MineTime");
            DeadTime = ReadFloat(DicValueByField, "DeadTime");
            AttachResistance = ReadFloat(DicValueByField, "AttachResistance");
            AttachedTime = ReadFloat(DicValueByField, "AttachedTime");
            AttachedTimeVariation = ReadFloat(DicValueByField, "AttachedTimeVariation");
            ExplosionForce = ReadFloat(DicValueByField, "ExplosionForce");
            MaxDamageToVehicles = ReadFloat(DicValueByField, "MaxDamageToVehicles");
            MagnetRange = ReadFloat(DicValueByField, "MagnetRange");
            MagnetStageRange = ReadFloat(DicValueByField, "MagnetStageRange");
            MagnetForceCurvePower = ReadFloat(DicValueByField, "MagnetForceCurvePower");
            MagnetDampCurvePower = ReadFloat(DicValueByField, "MagnetDampCurvePower");
            CombatPoints = ReadInt(DicValueByField, "CombatPoints");
            MagnetMayhemReloadInterval = ReadFloat(DicValueByField, "MagnetMayhemReloadInterval");
            MagnetMesh = DicValueByField["MagnetMesh"];
            DrawScale = ReadFloat(DicValueByField, "DrawScale");
            TrailEffect = DicValueByField["TrailEffect"];
            ExplosionEffect = DicValueByField["ExplosionEffect"];
            ExplosionScale = ReadFloat(DicValueByField, "ExplosionScale");
            BlastMesh = DicValueByField["BlastMesh"];
            BlastMeshRadius = ReadFloat(DicValueByField, "BlastMeshRadius");
            BlastTime = ReadFloat(DicValueByField, "BlastTime");
            FinalBlastRadius = ReadFloat(DicValueByField, "FinalBlastRadius");
            BlastCurvePower = ReadFloat(DicValueByField, "BlastCurvePower");
            BlastCurveStartOffset = ReadFloat(DicValueByField, "BlastCurveStartOffset");
            OpacityCurvePower = ReadFloat(DicValueByField, "OpacityCurvePower");
            OpacityParameter = DicValueByField["OpacityParameter"];
            FlyingSound = DicValueByField["FlyingSound"];
            FlyingPitchParameter = DicValueByField["FlyingPitchParameter"];
            FlyingVolumeParameter = DicValueByField["FlyingVolumeParameter"];
            ArmingSound = DicValueByField["ArmingSound"];
            AttachSound = DicValueByField["AttachSound"];
            DetachSound = DicValueByField["DetachSound"];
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
