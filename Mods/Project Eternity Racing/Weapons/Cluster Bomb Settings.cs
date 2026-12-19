using System.Globalization;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The cluster bomb's own settings, read from the Cluster section of the racing weapons ini. The big cluster uses them too.
    /// Distances and speeds are in simulation units and times in seconds. The magnets the bomb releases use the magnet's settings.
    /// </summary>
    public class ClusterBombSettings
    {
        /// <summary>
        /// Speed of a bomb fired ahead, on top of its owner's velocity.
        /// </summary>
        public readonly float MuzzleVelocity;
        /// <summary>
        /// Speed of a bomb dropped behind, on top of this share of its owner's velocity.
        /// </summary>
        public readonly float DropVelocity;
        public readonly float DropOwnerVelocityMultiplier;
        /// <summary>
        /// Time after the launch before the owner can set the bomb off.
        /// </summary>
        public readonly float OwnerBufferTime;
        /// <summary>
        /// An armed bomb explodes this long after its launch if nothing has set it off.
        /// </summary>
        public readonly float MineTime;
        /// <summary>
        /// An armed bomb explodes when a ship, a magnet or a rocket comes this close.
        /// </summary>
        public readonly float MineTriggerDistance;
        /// <summary>
        /// The released magnets leave at one and a half times this speed, on top of the bomb's velocity.
        /// </summary>
        public readonly float ClusterVelocity;

        /// <summary>
        /// The bomb's look in the race effects file: its mesh at the draw scale and the explosion that throws its magnets.
        /// </summary>
        public readonly string BombMesh;
        public readonly float DrawScale;
        public readonly string ExplosionEffect;
        /// <summary>
        /// Loop a cluster bomb plays from itself once armed. A cue of Content/Racing/Sounds named by its path without extension; empty plays nothing.
        /// </summary>
        public readonly string ArmedSound;
        /// <summary>
        /// Played where a cluster bomb explodes. A cue of Content/Racing/Sounds named by its path without extension; empty plays nothing.
        /// </summary>
        public readonly string ExplosionSound;

        public ClusterBombSettings(Dictionary<string, string> DicValueByField)
        {
            MuzzleVelocity = ReadFloat(DicValueByField, "MuzzleVelocity");
            DropVelocity = ReadFloat(DicValueByField, "DropVelocity");
            DropOwnerVelocityMultiplier = ReadFloat(DicValueByField, "DropOwnerVelocityMultiplier");
            OwnerBufferTime = ReadFloat(DicValueByField, "OwnerBufferTime");
            MineTime = ReadFloat(DicValueByField, "MineTime");
            MineTriggerDistance = ReadFloat(DicValueByField, "MineTriggerDistance");
            ClusterVelocity = ReadFloat(DicValueByField, "ClusterVelocity");
            BombMesh = DicValueByField["BombMesh"];
            DrawScale = ReadFloat(DicValueByField, "DrawScale");
            ExplosionEffect = DicValueByField["ExplosionEffect"];
            ArmedSound = DicValueByField["ArmedSound"];
            ExplosionSound = DicValueByField["ExplosionSound"];
        }

        private static float ReadFloat(Dictionary<string, string> DicValueByField, string FieldName)
        {
            return float.Parse(DicValueByField[FieldName], CultureInfo.InvariantCulture);
        }
    }
}
