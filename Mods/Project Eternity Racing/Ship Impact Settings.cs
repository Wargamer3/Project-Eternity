using System.IO;
using System.ComponentModel;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// What the ship's own physical material gives the hits it takes part in, as the original's vehicle keeps it: its impact type, which picks what
    /// a hit material plays and spawns, and what another ship hitting it plays and spawns. It also keeps the sparks the vehicle spawns itself
    /// in place of a terrain's second impact effect, named as the race's effects file names them, and their colors, blue while its barrier is up.
    /// </summary>
    [TypeConverter(typeof(SummaryObjectConverter))]
    public class ShipImpactSettings
    {
        private string _ImpactType = "";
        private string _HitByShipSound = "";
        private string _HitByShipEffect = "";
        private string _TerrainImpactType = "";
        private string _ContactSparkEffect = "";
        private string _AttachedSparkEffect = "";
        private string _SparkColorParameter = "";
        private string _SparkVelocityParameter = "";
        private float _SparkColorRed = 2f;
        private float _SparkColorGreen = 1.5f;
        private float _SparkColorBlue = 1.5f;
        private float _BarrierSparkColorRed = 0.25f;
        private float _BarrierSparkColorGreen = 0.25f;
        private float _BarrierSparkColorBlue = 8f;

        public ShipImpactSettings()
        {
        }

        public ShipImpactSettings(BinaryReader BR)
        {
            _ImpactType = BR.ReadString();
            _HitByShipSound = BR.ReadString();
            _HitByShipEffect = BR.ReadString();
            _TerrainImpactType = BR.ReadString();
            _ContactSparkEffect = BR.ReadString();
            _AttachedSparkEffect = BR.ReadString();
            _SparkColorParameter = BR.ReadString();
            _SparkVelocityParameter = BR.ReadString();
            _SparkColorRed = BR.ReadSingle();
            _SparkColorGreen = BR.ReadSingle();
            _SparkColorBlue = BR.ReadSingle();
            _BarrierSparkColorRed = BR.ReadSingle();
            _BarrierSparkColorGreen = BR.ReadSingle();
            _BarrierSparkColorBlue = BR.ReadSingle();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_ImpactType);
            BW.Write(_HitByShipSound);
            BW.Write(_HitByShipEffect);
            BW.Write(_TerrainImpactType);
            BW.Write(_ContactSparkEffect);
            BW.Write(_AttachedSparkEffect);
            BW.Write(_SparkColorParameter);
            BW.Write(_SparkVelocityParameter);
            BW.Write(_SparkColorRed);
            BW.Write(_SparkColorGreen);
            BW.Write(_SparkColorBlue);
            BW.Write(_BarrierSparkColorRed);
            BW.Write(_BarrierSparkColorGreen);
            BW.Write(_BarrierSparkColorBlue);
        }

        public Vector3 GetSparkColor(bool HasActiveBarrier)
        {
            if (HasActiveBarrier)
            {
                return new Vector3(_BarrierSparkColorRed, _BarrierSparkColorGreen, _BarrierSparkColorBlue);
            }

            return new Vector3(_SparkColorRed, _SparkColorGreen, _SparkColorBlue);
        }

        #region Properties

        [Category("Impacts"),
        Description("Impact type of the ship's own physical material: a hit plays the sounds and spawns the particle systems the hit material gives this type, as the scenery's impactSounds and impactEffects name them."),
        DefaultValue("")]
        public string ImpactType
        {
            get
            {
                return _ImpactType;
            }
            set
            {
                _ImpactType = value;
            }
        }

        [Category("Impacts"),
        Description("Played where another ship hits this one, the sound the ship's own physical material gives a hit by a ship. Empty plays nothing."),
        DefaultValue("")]
        public string HitByShipSound
        {
            get
            {
                return _HitByShipSound;
            }
            set
            {
                _HitByShipSound = value;
            }
        }

        [Category("Impacts"),
        Description("Particle system spawned where another ship hits this one, the one the ship's own physical material gives a hit by a ship. Empty spawns nothing."),
        DefaultValue("")]
        public string HitByShipEffect
        {
            get
            {
                return _HitByShipEffect;
            }
            set
            {
                _HitByShipEffect = value;
            }
        }

        [Category("Sparks"),
        Description("Impact type of the terrain materials: where a hit material of this type names a second particle system for the ship, the ship spawns its own sparks in its place."),
        DefaultValue("")]
        public string TerrainImpactType
        {
            get
            {
                return _TerrainImpactType;
            }
            set
            {
                _TerrainImpactType = value;
            }
        }

        [Category("Sparks"),
        Description("Sparks spawned at the contact in place of a terrain's second effect, when the bodies meet slower than 3000 units a second. Empty spawns nothing."),
        DefaultValue("")]
        public string ContactSparkEffect
        {
            get
            {
                return _ContactSparkEffect;
            }
            set
            {
                _ContactSparkEffect = value;
            }
        }

        [Category("Sparks"),
        Description("Sparks attached to the ship in place of a terrain's second effect, when the bodies meet at 3000 units a second or faster. Empty spawns nothing."),
        DefaultValue("")]
        public string AttachedSparkEffect
        {
            get
            {
                return _AttachedSparkEffect;
            }
            set
            {
                _AttachedSparkEffect = value;
            }
        }

        [Category("Sparks"),
        Description("Parameter of the sparks given their color."),
        DefaultValue("")]
        public string SparkColorParameter
        {
            get
            {
                return _SparkColorParameter;
            }
            set
            {
                _SparkColorParameter = value;
            }
        }

        [Category("Sparks"),
        Description("Parameter of the attached sparks given the velocity they fly off at, away from the ship's motion and from the contact."),
        DefaultValue("")]
        public string SparkVelocityParameter
        {
            get
            {
                return _SparkVelocityParameter;
            }
            set
            {
                _SparkVelocityParameter = value;
            }
        }

        [Category("Sparks"),
        Description("Red of the sparks' color."),
        DefaultValue(2f)]
        public float SparkColorRed
        {
            get
            {
                return _SparkColorRed;
            }
            set
            {
                _SparkColorRed = value;
            }
        }

        [Category("Sparks"),
        Description("Green of the sparks' color."),
        DefaultValue(1.5f)]
        public float SparkColorGreen
        {
            get
            {
                return _SparkColorGreen;
            }
            set
            {
                _SparkColorGreen = value;
            }
        }

        [Category("Sparks"),
        Description("Blue of the sparks' color."),
        DefaultValue(1.5f)]
        public float SparkColorBlue
        {
            get
            {
                return _SparkColorBlue;
            }
            set
            {
                _SparkColorBlue = value;
            }
        }

        [Category("Sparks"),
        Description("Red of the sparks' color while the ship's barrier is up."),
        DefaultValue(0.25f)]
        public float BarrierSparkColorRed
        {
            get
            {
                return _BarrierSparkColorRed;
            }
            set
            {
                _BarrierSparkColorRed = value;
            }
        }

        [Category("Sparks"),
        Description("Green of the sparks' color while the ship's barrier is up."),
        DefaultValue(0.25f)]
        public float BarrierSparkColorGreen
        {
            get
            {
                return _BarrierSparkColorGreen;
            }
            set
            {
                _BarrierSparkColorGreen = value;
            }
        }

        [Category("Sparks"),
        Description("Blue of the sparks' color while the ship's barrier is up."),
        DefaultValue(8f)]
        public float BarrierSparkColorBlue
        {
            get
            {
                return _BarrierSparkColorBlue;
            }
            set
            {
                _BarrierSparkColorBlue = value;
            }
        }

        #endregion
    }
}
