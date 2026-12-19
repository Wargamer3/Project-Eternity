using System.Globalization;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The rocket's own settings, read from the Rockets section of the racing weapons ini. The big rockets use them too.
    /// Distances and speeds are in simulation units and times in seconds. The boost force keeps the original physics units, which are world units.
    /// The magnet values belong to the original game's magnetism, which draws rockets toward ships.
    /// </summary>
    public class RocketSettings
    {
        public readonly float MuzzleVelocity;
        /// <summary>
        /// From its launch, the rocket cannot hook its owner.
        /// </summary>
        public readonly float OwnerBufferTime;
        /// <summary>
        /// A rocket that has flown this long without hooking a ship falls dead.
        /// </summary>
        public readonly float IdleTime;
        /// <summary>
        /// Time from the ignition to the end of the thrust, its ramp up included.
        /// </summary>
        public readonly float ThrustTime;
        /// <summary>
        /// Time a hooked rocket waits before it ignites, by race difficulty. The other difficulties use the standard delay.
        /// </summary>
        public readonly float StandardIgniteDelay;
        public readonly float ExpertIgniteDelay;
        public readonly float MasterIgniteDelay;
        /// <summary>
        /// Time from the end of the thrust until the rocket lets go of its ship.
        /// </summary>
        public readonly float RemainAttachedTime;
        /// <summary>
        /// Time a dead rocket falls before it disappears.
        /// </summary>
        public readonly float DeadTime;
        /// <summary>
        /// Added to the forward drag coefficient of the ship the rocket is hooked to.
        /// </summary>
        public readonly float AttachResistance;
        /// <summary>
        /// The boost rocket pushes its ship for this long, with this force scaled by the ship's boost rocket force multiplier.
        /// </summary>
        public readonly float BoostTime;
        public readonly float BoostForce;
        /// <summary>
        /// A ship draws an armed rocket in from the magnet range, widened by the stage range for each magnet already hooked to it, up to the max stage.
        /// </summary>
        public readonly float MagnetRange;
        public readonly float MagnetStageRange;
        /// <summary>
        /// The closeness to the ship, 1 at its center and 0 at the magnet range, raised to these powers weights the pull toward the ship
        /// and the share of the rocket's velocity taken away.
        /// </summary>
        public readonly float MagnetForceCurvePower;
        public readonly float MagnetDampCurvePower;
        /// <summary>
        /// Combat points the owner earns for each ship hit.
        /// </summary>
        public readonly int CombatPoints;
        /// <summary>
        /// The rocket's look in the race effects file: its mesh at the draw scale, the trail it leaves in flight and the boost trail it leaves once hooked,
        /// at the boost trail scale. The thruster mesh sits at the thruster socket on the rocket's axes, in the original's units before the draw scale,
        /// sized by the thruster that drives the push and squeezed on the rocket's right by the thruster's Y scale. The thruster lights up with the glow colour
        /// at the glow strength, less a unit for each second of its ramp up.
        /// </summary>
        public readonly string RocketMesh;
        public readonly float DrawScale;
        public readonly string TrailEffect;
        public readonly string BoostEffect;
        public readonly float BoostEffectScale;
        public readonly string ThrusterMesh;
        public readonly Microsoft.Xna.Framework.Vector3 ThrusterSocket;
        public readonly float ThrusterScaleY;
        public readonly string ThrusterGlowParameter;
        public readonly Microsoft.Xna.Framework.Vector3 ThrusterGlowColour;
        public readonly float ThrusterGlowStrength;
        /// <summary>
        /// Loop a rocket plays from itself while it flies free. A cue of Content/Racing/Sounds named by its path without extension; empty plays nothing.
        /// </summary>
        public readonly string FlyingSound;
        /// <summary>
        /// Loop a rocket or boost rocket plays from itself while its thrust ramps up or is full; it fades out as the thrust ends. A cue of Content/Racing/Sounds named by its path without extension; empty plays nothing.
        /// </summary>
        public readonly string BoostingSound;
        /// <summary>
        /// Played from a rocket or boost rocket as it hooks a ship. A cue of Content/Racing/Sounds named by its path without extension; empty plays nothing.
        /// </summary>
        public readonly string AttachSound;
        /// <summary>
        /// Played from a rocket or boost rocket as it lets go of its ship. A cue of Content/Racing/Sounds named by its path without extension; empty plays nothing.
        /// </summary>
        public readonly string DetachSound;

        public RocketSettings(Dictionary<string, string> DicValueByField)
        {
            MuzzleVelocity = ReadFloat(DicValueByField, "MuzzleVelocity");
            OwnerBufferTime = ReadFloat(DicValueByField, "OwnerBufferTime");
            IdleTime = ReadFloat(DicValueByField, "IdleTime");
            ThrustTime = ReadFloat(DicValueByField, "ThrustTime");
            StandardIgniteDelay = ReadFloat(DicValueByField, "StandardIgniteDelay");
            ExpertIgniteDelay = ReadFloat(DicValueByField, "ExpertIgniteDelay");
            MasterIgniteDelay = ReadFloat(DicValueByField, "MasterIgniteDelay");
            RemainAttachedTime = ReadFloat(DicValueByField, "RemainAttachedTime");
            DeadTime = ReadFloat(DicValueByField, "DeadTime");
            AttachResistance = ReadFloat(DicValueByField, "AttachResistance");
            BoostTime = ReadFloat(DicValueByField, "BoostTime");
            BoostForce = ReadFloat(DicValueByField, "BoostForce");
            MagnetRange = ReadFloat(DicValueByField, "MagnetRange");
            MagnetStageRange = ReadFloat(DicValueByField, "MagnetStageRange");
            MagnetForceCurvePower = ReadFloat(DicValueByField, "MagnetForceCurvePower");
            MagnetDampCurvePower = ReadFloat(DicValueByField, "MagnetDampCurvePower");
            CombatPoints = ReadInt(DicValueByField, "CombatPoints");
            RocketMesh = DicValueByField["RocketMesh"];
            DrawScale = ReadFloat(DicValueByField, "DrawScale");
            TrailEffect = DicValueByField["TrailEffect"];
            BoostEffect = DicValueByField["BoostEffect"];
            BoostEffectScale = ReadFloat(DicValueByField, "BoostEffectScale");
            ThrusterMesh = DicValueByField["ThrusterMesh"];
            ThrusterSocket = ReadVector3(DicValueByField, "ThrusterSocket");
            ThrusterScaleY = ReadFloat(DicValueByField, "ThrusterScaleY");
            ThrusterGlowParameter = DicValueByField["ThrusterGlowParameter"];
            ThrusterGlowColour = ReadVector3(DicValueByField, "ThrusterGlowColour");
            ThrusterGlowStrength = ReadFloat(DicValueByField, "ThrusterGlowStrength");
            FlyingSound = DicValueByField["FlyingSound"];
            BoostingSound = DicValueByField["BoostingSound"];
            AttachSound = DicValueByField["AttachSound"];
            DetachSound = DicValueByField["DetachSound"];
        }

        private static float ReadFloat(Dictionary<string, string> DicValueByField, string FieldName)
        {
            return float.Parse(DicValueByField[FieldName], CultureInfo.InvariantCulture);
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

        private static int ReadInt(Dictionary<string, string> DicValueByField, string FieldName)
        {
            return int.Parse(DicValueByField[FieldName], CultureInfo.InvariantCulture);
        }
    }
}
