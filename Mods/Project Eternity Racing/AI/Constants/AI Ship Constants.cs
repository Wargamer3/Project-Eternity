using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Bot tuning that depends on the ship type: desired speed range and controller gains.
    /// Controller errors are in degrees for Turn, simulation units per second for Thrust and simulation units for Roll.
    /// </summary>
    [TypeConverter(typeof(SummaryObjectConverter))]
    public class AIShipConstants
    {
        private float _SpeedDesiredMinimum = 4000f;
        private float _SpeedDesiredRange = 6500f;
        private float _ThrustP = 0.00025f;
        private float _ThrustI = 0.0002f;
        private float _ThrustD = 0.00025f;
        private float _TurnP = 0.025f;
        private float _TurnI = 0.0125f;
        private float _TurnD = 0.002f;
        private float _RollP = 0.0005f;
        private float _RollI = 0.0001f;
        private float _RollD = 0.00005f;
        private float _PitchDampMultiplier = 1f;
        private float _PitchingTorqueMultiplier = 1f;
        private float _BeginnerTurningModifier = 10f;
        private float _StandardTurningModifier = 10f;
        private float _ExpertTurningModifier = 10f;
        private float _MasterTurningModifier = 10f;
        private float _TopMasterTurningModifier = 10f;
        private float _ExpertDoNotUseBrakeBoostThreshold = 0.95f;
        private float _MasterDoNotUseBrakeBoostThreshold = 0.85f;
        private float _TopMasterDoNotUseBrakeBoostThreshold = 0.8f;
        private bool _HasRollPrediction = true;
        private float _BeginnerImpactForceDampening = 1f;
        private float _StandardImpactForceDampening = 1f;
        private float _ExpertImpactForceDampening = 1f;
        private float _MasterImpactForceDampening = 1f;
        private float _TopMasterImpactForceDampening = 1f;
        private float _VelocityRankingSkillOffset = 0f;
        private int _TooManyMagnets = 10;

        public AIShipConstants()
        {
        }

        public AIShipConstants(BinaryReader BR)
        {
            _SpeedDesiredMinimum = BR.ReadSingle();
            _SpeedDesiredRange = BR.ReadSingle();
            _ThrustP = BR.ReadSingle();
            _ThrustI = BR.ReadSingle();
            _ThrustD = BR.ReadSingle();
            _TurnP = BR.ReadSingle();
            _TurnI = BR.ReadSingle();
            _TurnD = BR.ReadSingle();
            _RollP = BR.ReadSingle();
            _RollI = BR.ReadSingle();
            _RollD = BR.ReadSingle();
            _PitchDampMultiplier = BR.ReadSingle();
            _PitchingTorqueMultiplier = BR.ReadSingle();
            _BeginnerTurningModifier = BR.ReadSingle();
            _StandardTurningModifier = BR.ReadSingle();
            _ExpertTurningModifier = BR.ReadSingle();
            _MasterTurningModifier = BR.ReadSingle();
            _TopMasterTurningModifier = BR.ReadSingle();
            _ExpertDoNotUseBrakeBoostThreshold = BR.ReadSingle();
            _MasterDoNotUseBrakeBoostThreshold = BR.ReadSingle();
            _TopMasterDoNotUseBrakeBoostThreshold = BR.ReadSingle();
            _HasRollPrediction = BR.ReadBoolean();
            _BeginnerImpactForceDampening = BR.ReadSingle();
            _StandardImpactForceDampening = BR.ReadSingle();
            _ExpertImpactForceDampening = BR.ReadSingle();
            _MasterImpactForceDampening = BR.ReadSingle();
            _TopMasterImpactForceDampening = BR.ReadSingle();
            _VelocityRankingSkillOffset = BR.ReadSingle();
            _TooManyMagnets = BR.ReadInt32();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_SpeedDesiredMinimum);
            BW.Write(_SpeedDesiredRange);
            BW.Write(_ThrustP);
            BW.Write(_ThrustI);
            BW.Write(_ThrustD);
            BW.Write(_TurnP);
            BW.Write(_TurnI);
            BW.Write(_TurnD);
            BW.Write(_RollP);
            BW.Write(_RollI);
            BW.Write(_RollD);
            BW.Write(_PitchDampMultiplier);
            BW.Write(_PitchingTorqueMultiplier);
            BW.Write(_BeginnerTurningModifier);
            BW.Write(_StandardTurningModifier);
            BW.Write(_ExpertTurningModifier);
            BW.Write(_MasterTurningModifier);
            BW.Write(_TopMasterTurningModifier);
            BW.Write(_ExpertDoNotUseBrakeBoostThreshold);
            BW.Write(_MasterDoNotUseBrakeBoostThreshold);
            BW.Write(_TopMasterDoNotUseBrakeBoostThreshold);
            BW.Write(_HasRollPrediction);
            BW.Write(_BeginnerImpactForceDampening);
            BW.Write(_StandardImpactForceDampening);
            BW.Write(_ExpertImpactForceDampening);
            BW.Write(_MasterImpactForceDampening);
            BW.Write(_TopMasterImpactForceDampening);
            BW.Write(_VelocityRankingSkillOffset);
            BW.Write(_TooManyMagnets);
        }

        #region Properties

        [Category("AI"),
        Description("Speed a bot aims for off the prediction in the sharpest turns."),
        DefaultValue(4000f)]
        public float SpeedDesiredMinimum
        {
            get
            {
                return _SpeedDesiredMinimum;
            }
            set
            {
                _SpeedDesiredMinimum = value;
            }
        }

        [Category("AI"),
        Description("Speed a bot adds off the prediction as the path ahead straightens."),
        DefaultValue(6500f)]
        public float SpeedDesiredRange
        {
            get
            {
                return _SpeedDesiredRange;
            }
            set
            {
                _SpeedDesiredRange = value;
            }
        }

        [Category("AI"),
        Description("Thrust per unit of speed error off the prediction."),
        DefaultValue(0.00025f)]
        public float ThrustP
        {
            get
            {
                return _ThrustP;
            }
            set
            {
                _ThrustP = value;
            }
        }

        [Category("AI"),
        Description("Thrust per unit of accumulated speed error off the prediction."),
        DefaultValue(0.0002f)]
        public float ThrustI
        {
            get
            {
                return _ThrustI;
            }
            set
            {
                _ThrustI = value;
            }
        }

        [Category("AI"),
        Description("Thrust per unit of speed error change off the prediction."),
        DefaultValue(0.00025f)]
        public float ThrustD
        {
            get
            {
                return _ThrustD;
            }
            set
            {
                _ThrustD = value;
            }
        }

        [Category("AI"),
        Description("Steering per degree of heading error off the prediction."),
        DefaultValue(0.025f)]
        public float TurnP
        {
            get
            {
                return _TurnP;
            }
            set
            {
                _TurnP = value;
            }
        }

        [Category("AI"),
        Description("Steering per accumulated degree of heading error off the prediction."),
        DefaultValue(0.0125f)]
        public float TurnI
        {
            get
            {
                return _TurnI;
            }
            set
            {
                _TurnI = value;
            }
        }

        [Category("AI"),
        Description("Steering per change of heading error off the prediction."),
        DefaultValue(0.002f)]
        public float TurnD
        {
            get
            {
                return _TurnD;
            }
            set
            {
                _TurnD = value;
            }
        }

        [Category("AI"),
        Description("Roll per unit of distance beyond the track edge off the prediction."),
        DefaultValue(0.0005f)]
        public float RollP
        {
            get
            {
                return _RollP;
            }
            set
            {
                _RollP = value;
            }
        }

        [Category("AI"),
        Description("Roll per unit of accumulated distance beyond the track edge off the prediction."),
        DefaultValue(0.0001f)]
        public float RollI
        {
            get
            {
                return _RollI;
            }
            set
            {
                _RollI = value;
            }
        }

        [Category("AI"),
        Description("Roll per unit of change of the distance beyond the track edge off the prediction."),
        DefaultValue(0.00005f)]
        public float RollD
        {
            get
            {
                return _RollD;
            }
            set
            {
                _RollD = value;
            }
        }

        [Category("AI"),
        Description("Multiplies the pitch damping of a ship a bot drives."),
        DefaultValue(1f)]
        public float PitchDampMultiplier
        {
            get
            {
                return _PitchDampMultiplier;
            }
            set
            {
                _PitchDampMultiplier = value;
            }
        }

        [Category("AI"),
        Description("Multiplies the pitching torque of a ship a bot drives, which levels it in the air."),
        DefaultValue(1f)]
        public float PitchingTorqueMultiplier
        {
            get
            {
                return _PitchingTorqueMultiplier;
            }
            set
            {
                _PitchingTorqueMultiplier = value;
            }
        }

        [Category("AI"),
        Description("Multiplies the turning weight of a ship a Beginner bot drives, so its velocity follows the nose sooner."),
        DefaultValue(10f)]
        public float BeginnerTurningModifier
        {
            get
            {
                return _BeginnerTurningModifier;
            }
            set
            {
                _BeginnerTurningModifier = value;
            }
        }

        [Category("AI"),
        Description("Multiplies the turning weight of a ship a Standard bot drives."),
        DefaultValue(10f)]
        public float StandardTurningModifier
        {
            get
            {
                return _StandardTurningModifier;
            }
            set
            {
                _StandardTurningModifier = value;
            }
        }

        [Category("AI"),
        Description("Multiplies the turning weight of a ship an Expert bot drives."),
        DefaultValue(10f)]
        public float ExpertTurningModifier
        {
            get
            {
                return _ExpertTurningModifier;
            }
            set
            {
                _ExpertTurningModifier = value;
            }
        }

        [Category("AI"),
        Description("Multiplies the turning weight of a ship a Master bot drives."),
        DefaultValue(10f)]
        public float MasterTurningModifier
        {
            get
            {
                return _MasterTurningModifier;
            }
            set
            {
                _MasterTurningModifier = value;
            }
        }

        [Category("AI"),
        Description("Multiplies the turning weight of a ship a Top Master bot drives."),
        DefaultValue(10f)]
        public float TopMasterTurningModifier
        {
            get
            {
                return _TopMasterTurningModifier;
            }
            set
            {
                _TopMasterTurningModifier = value;
            }
        }

        [Category("AI"),
        Description("An Expert bot brake boosts only while its rubber banding keeps more than this share of its lap speed."),
        DefaultValue(0.95f)]
        public float ExpertDoNotUseBrakeBoostThreshold
        {
            get
            {
                return _ExpertDoNotUseBrakeBoostThreshold;
            }
            set
            {
                _ExpertDoNotUseBrakeBoostThreshold = value;
            }
        }

        [Category("AI"),
        Description("A Master bot brake boosts only while its rubber banding keeps more than this share of its lap speed."),
        DefaultValue(0.85f)]
        public float MasterDoNotUseBrakeBoostThreshold
        {
            get
            {
                return _MasterDoNotUseBrakeBoostThreshold;
            }
            set
            {
                _MasterDoNotUseBrakeBoostThreshold = value;
            }
        }

        [Category("AI"),
        Description("A Top Master bot brake boosts only while its rubber banding keeps more than this share of its lap speed."),
        DefaultValue(0.8f)]
        public float TopMasterDoNotUseBrakeBoostThreshold
        {
            get
            {
                return _TopMasterDoNotUseBrakeBoostThreshold;
            }
            set
            {
                _TopMasterDoNotUseBrakeBoostThreshold = value;
            }
        }

        [Category("AI"),
        Description("Whether the bot predicts its roll on the track. Without it, the ship stays level there."),
        DefaultValue(true)]
        public bool HasRollPrediction
        {
            get
            {
                return _HasRollPrediction;
            }
            set
            {
                _HasRollPrediction = value;
            }
        }

        [Category("AI"),
        Description("Multiplies the damage that impacts and weapons do to a ship a Beginner bot drives, before the velocity race and the bot's desired rank change it."),
        DefaultValue(1f)]
        public float BeginnerImpactForceDampening
        {
            get
            {
                return _BeginnerImpactForceDampening;
            }
            set
            {
                _BeginnerImpactForceDampening = value;
            }
        }

        [Category("AI"),
        Description("Multiplies the damage that impacts and weapons do to a ship a Standard bot drives, before the velocity race and the bot's desired rank change it."),
        DefaultValue(1f)]
        public float StandardImpactForceDampening
        {
            get
            {
                return _StandardImpactForceDampening;
            }
            set
            {
                _StandardImpactForceDampening = value;
            }
        }

        [Category("AI"),
        Description("Multiplies the damage that impacts and weapons do to a ship an Expert bot drives, before the velocity race and the bot's desired rank change it."),
        DefaultValue(1f)]
        public float ExpertImpactForceDampening
        {
            get
            {
                return _ExpertImpactForceDampening;
            }
            set
            {
                _ExpertImpactForceDampening = value;
            }
        }

        [Category("AI"),
        Description("Multiplies the damage that impacts and weapons do to a ship a Master bot drives, before the velocity race and the bot's desired rank change it."),
        DefaultValue(1f)]
        public float MasterImpactForceDampening
        {
            get
            {
                return _MasterImpactForceDampening;
            }
            set
            {
                _MasterImpactForceDampening = value;
            }
        }

        [Category("AI"),
        Description("Multiplies the damage that impacts and weapons do to a ship a Top Master bot drives, before the velocity race and the bot's desired rank change it."),
        DefaultValue(1f)]
        public float TopMasterImpactForceDampening
        {
            get
            {
                return _TopMasterImpactForceDampening;
            }
            set
            {
                _TopMasterImpactForceDampening = value;
            }
        }

        [Category("AI"),
        Description("Added to the driver skill of a bot that drives this ship when the bots' desired places are ordered in a velocity race. The bots with more skill aim for better places."),
        DefaultValue(0f)]
        public float VelocityRankingSkillOffset
        {
            get
            {
                return _VelocityRankingSkillOffset;
            }
            set
            {
                _VelocityRankingSkillOffset = value;
            }
        }

        [Category("AI"),
        Description("A bot on this ship stops predicting its flight with more magnets stuck on it than this. With more than this times its difficulty's TooManyMagnetsMultiplier, it brake boosts to shake them off."),
        DefaultValue(10)]
        public int TooManyMagnets
        {
            get
            {
                return _TooManyMagnets;
            }
            set
            {
                _TooManyMagnets = value;
            }
        }

        #endregion
    }
}
