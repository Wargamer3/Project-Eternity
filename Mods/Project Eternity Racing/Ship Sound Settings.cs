using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The sounds a ship plays, as the original's vehicle keeps them: each is a cue of Content/Racing/Sounds, named by its path without extension,
    /// and an empty name plays nothing. The engine loops follow the values the ship's simulation computes each tick through the cue parameters named here.
    /// A local player's ship plays its full set of loops, unplaced since the player hears their own ship; a bot's or another player's plays the simple set at its sockets.
    /// </summary>
    [TypeConverter(typeof(SummaryObjectConverter))]
    public class ShipSoundSettings
    {
        private string _EngineSpeedSound = "";
        private string _EngineSpeedSimpleSound = "";
        private string _EngineThrustSound = "";
        private string _EngineThrustSimpleSound = "";
        private string _EngineHoverSound = "";
        private string _StrafeSound = "";
        private string _WingSpeedLeftSound = "";
        private string _WingSpeedRightSound = "";
        private string _BrakeBoostChargingSound = "";
        private string _BrakeBoostSound = "";
        private string _OverheatSound = "";
        private string _ReignitionSound = "";
        private string _RollSound = "";
        private string _ResetDisassemblySound = "";
        private string _ResetReassemblySound = "";
        private string _ResetFailedSound = "";
        private string _CriticalDamageSound = "";
        private string _ExplosionSound = "";
        private string _MagnetAttachedSound = "";
        private string _CombatPoints100Sound = "";
        private string _EngineSpeedSocket = "";
        private string _EngineThrustSocket = "";
        private string _WingSpeedLeftSocket = "";
        private string _WingSpeedRightSocket = "";
        private string _PitchParameter = "";
        private string _VolumeParameter = "";
        private string _DirectThrustParameter = "";
        private string _StrafeParameter = "";

        public ShipSoundSettings()
        {
        }

        public ShipSoundSettings(BinaryReader BR)
        {
            _EngineSpeedSound = BR.ReadString();
            _EngineSpeedSimpleSound = BR.ReadString();
            _EngineThrustSound = BR.ReadString();
            _EngineThrustSimpleSound = BR.ReadString();
            _EngineHoverSound = BR.ReadString();
            _StrafeSound = BR.ReadString();
            _WingSpeedLeftSound = BR.ReadString();
            _WingSpeedRightSound = BR.ReadString();
            _BrakeBoostChargingSound = BR.ReadString();
            _BrakeBoostSound = BR.ReadString();
            _OverheatSound = BR.ReadString();
            _ReignitionSound = BR.ReadString();
            _RollSound = BR.ReadString();
            _ResetDisassemblySound = BR.ReadString();
            _ResetReassemblySound = BR.ReadString();
            _ResetFailedSound = BR.ReadString();
            _CriticalDamageSound = BR.ReadString();
            _ExplosionSound = BR.ReadString();
            _MagnetAttachedSound = BR.ReadString();
            _CombatPoints100Sound = BR.ReadString();
            _EngineSpeedSocket = BR.ReadString();
            _EngineThrustSocket = BR.ReadString();
            _WingSpeedLeftSocket = BR.ReadString();
            _WingSpeedRightSocket = BR.ReadString();
            _PitchParameter = BR.ReadString();
            _VolumeParameter = BR.ReadString();
            _DirectThrustParameter = BR.ReadString();
            _StrafeParameter = BR.ReadString();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_EngineSpeedSound);
            BW.Write(_EngineSpeedSimpleSound);
            BW.Write(_EngineThrustSound);
            BW.Write(_EngineThrustSimpleSound);
            BW.Write(_EngineHoverSound);
            BW.Write(_StrafeSound);
            BW.Write(_WingSpeedLeftSound);
            BW.Write(_WingSpeedRightSound);
            BW.Write(_BrakeBoostChargingSound);
            BW.Write(_BrakeBoostSound);
            BW.Write(_OverheatSound);
            BW.Write(_ReignitionSound);
            BW.Write(_RollSound);
            BW.Write(_ResetDisassemblySound);
            BW.Write(_ResetReassemblySound);
            BW.Write(_ResetFailedSound);
            BW.Write(_CriticalDamageSound);
            BW.Write(_ExplosionSound);
            BW.Write(_MagnetAttachedSound);
            BW.Write(_CombatPoints100Sound);
            BW.Write(_EngineSpeedSocket);
            BW.Write(_EngineThrustSocket);
            BW.Write(_WingSpeedLeftSocket);
            BW.Write(_WingSpeedRightSocket);
            BW.Write(_PitchParameter);
            BW.Write(_VolumeParameter);
            BW.Write(_DirectThrustParameter);
            BW.Write(_StrafeParameter);
        }

        #region Properties

        [Category("Engine"),
        Description("Loop the ship's own engine plays at its nose socket, following the speed, while a local player drives it. Empty plays nothing."),
        DefaultValue("")]
        public string EngineSpeedSound
        {
            get
            {
                return _EngineSpeedSound;
            }
            set
            {
                _EngineSpeedSound = value;
            }
        }

        [Category("Engine"),
        Description("Loop the engine plays at its nose socket, following the speed, while a bot or another player drives the ship. Empty plays nothing."),
        DefaultValue("")]
        public string EngineSpeedSimpleSound
        {
            get
            {
                return _EngineSpeedSimpleSound;
            }
            set
            {
                _EngineSpeedSimpleSound = value;
            }
        }

        [Category("Engine"),
        Description("Loop the engine plays at its thrust socket, following the thrust and the camera's angle to the tail, while a local player drives the ship. Empty plays nothing."),
        DefaultValue("")]
        public string EngineThrustSound
        {
            get
            {
                return _EngineThrustSound;
            }
            set
            {
                _EngineThrustSound = value;
            }
        }

        [Category("Engine"),
        Description("Loop the engine plays at its thrust socket, following the thrust and the camera's angle to the tail, while a bot or another player drives the ship. Empty plays nothing."),
        DefaultValue("")]
        public string EngineThrustSimpleSound
        {
            get
            {
                return _EngineThrustSimpleSound;
            }
            set
            {
                _EngineThrustSimpleSound = value;
            }
        }

        [Category("Engine"),
        Description("Loop following the hover, louder near the ground, while a local player drives the ship. Empty plays nothing."),
        DefaultValue("")]
        public string EngineHoverSound
        {
            get
            {
                return _EngineHoverSound;
            }
            set
            {
                _EngineHoverSound = value;
            }
        }

        [Category("Engine"),
        Description("Loop following the roll at speed, while a local player drives the ship. Empty plays nothing."),
        DefaultValue("")]
        public string StrafeSound
        {
            get
            {
                return _StrafeSound;
            }
            set
            {
                _StrafeSound = value;
            }
        }

        [Category("Engine"),
        Description("Loop the left wing plays, following the speed, while a local player drives the ship. Empty plays nothing."),
        DefaultValue("")]
        public string WingSpeedLeftSound
        {
            get
            {
                return _WingSpeedLeftSound;
            }
            set
            {
                _WingSpeedLeftSound = value;
            }
        }

        [Category("Engine"),
        Description("Loop the right wing plays, following the speed, while a local player drives the ship. Empty plays nothing."),
        DefaultValue("")]
        public string WingSpeedRightSound
        {
            get
            {
                return _WingSpeedRightSound;
            }
            set
            {
                _WingSpeedRightSound = value;
            }
        }

        [Category("Brake boost"),
        Description("Loop at the thrust socket while a brake boost charge is held or spent, following the charge's share of its maximum. Empty plays nothing."),
        DefaultValue("")]
        public string BrakeBoostChargingSound
        {
            get
            {
                return _BrakeBoostChargingSound;
            }
            set
            {
                _BrakeBoostChargingSound = value;
            }
        }

        [Category("Brake boost"),
        Description("Played again at the thrust socket each time a charge is let go. Empty plays nothing."),
        DefaultValue("")]
        public string BrakeBoostSound
        {
            get
            {
                return _BrakeBoostSound;
            }
            set
            {
                _BrakeBoostSound = value;
            }
        }

        [Category("Brake boost"),
        Description("Played when a charge held too long stalls the engine. Empty plays nothing."),
        DefaultValue("")]
        public string OverheatSound
        {
            get
            {
                return _OverheatSound;
            }
            set
            {
                _OverheatSound = value;
            }
        }

        [Category("Brake boost"),
        Description("Played when the engine starts again after a stall. Empty plays nothing."),
        DefaultValue("")]
        public string ReignitionSound
        {
            get
            {
                return _ReignitionSound;
            }
            set
            {
                _ReignitionSound = value;
            }
        }

        [Category("Moves"),
        Description("Played when a barrel roll starts. Empty plays nothing."),
        DefaultValue("")]
        public string RollSound
        {
            get
            {
                return _RollSound;
            }
            set
            {
                _RollSound = value;
            }
        }

        [Category("Moves"),
        Description("Played when a reset starts and the ship breaks apart. Empty plays nothing."),
        DefaultValue("")]
        public string ResetDisassemblySound
        {
            get
            {
                return _ResetDisassemblySound;
            }
            set
            {
                _ResetDisassemblySound = value;
            }
        }

        [Category("Moves"),
        Description("Played when a reset moves the ship back on the track and it builds itself again. Empty plays nothing."),
        DefaultValue("")]
        public string ResetReassemblySound
        {
            get
            {
                return _ResetReassemblySound;
            }
            set
            {
                _ResetReassemblySound = value;
            }
        }

        [Category("Moves"),
        Description("Played when the player asks for a reset the ship cannot take: tumbling, hooked by a spear or held by its weapon. Empty plays nothing."),
        DefaultValue("")]
        public string ResetFailedSound
        {
            get
            {
                return _ResetFailedSound;
            }
            set
            {
                _ResetFailedSound = value;
            }
        }

        [Category("Damage"),
        Description("Loop while the ship has high damage. Empty plays nothing."),
        DefaultValue("")]
        public string CriticalDamageSound
        {
            get
            {
                return _CriticalDamageSound;
            }
            set
            {
                _CriticalDamageSound = value;
            }
        }

        [Category("Damage"),
        Description("Played when the ship explodes. Empty plays nothing."),
        DefaultValue("")]
        public string ExplosionSound
        {
            get
            {
                return _ExplosionSound;
            }
            set
            {
                _ExplosionSound = value;
            }
        }

        [Category("Damage"),
        Description("Loop while magnets hold the ship, louder with more magnets, a tenth per magnet. Empty plays nothing."),
        DefaultValue("")]
        public string MagnetAttachedSound
        {
            get
            {
                return _MagnetAttachedSound;
            }
            set
            {
                _MagnetAttachedSound = value;
            }
        }

        [Category("Damage"),
        Description("Played to the ship's player when one award gives them exactly 100 combat points. Empty plays nothing."),
        DefaultValue("")]
        public string CombatPoints100Sound
        {
            get
            {
                return _CombatPoints100Sound;
            }
            set
            {
                _CombatPoints100Sound = value;
            }
        }

        [Category("Sockets"),
        Description("Socket of the ship's parts where the speed loops play."),
        DefaultValue("")]
        public string EngineSpeedSocket
        {
            get
            {
                return _EngineSpeedSocket;
            }
            set
            {
                _EngineSpeedSocket = value;
            }
        }

        [Category("Sockets"),
        Description("Socket of the ship's parts where the thrust and brake boost sounds play."),
        DefaultValue("")]
        public string EngineThrustSocket
        {
            get
            {
                return _EngineThrustSocket;
            }
            set
            {
                _EngineThrustSocket = value;
            }
        }

        [Category("Sockets"),
        Description("Socket of the ship's parts where the left wing's loop plays."),
        DefaultValue("")]
        public string WingSpeedLeftSocket
        {
            get
            {
                return _WingSpeedLeftSocket;
            }
            set
            {
                _WingSpeedLeftSocket = value;
            }
        }

        [Category("Sockets"),
        Description("Socket of the ship's parts where the right wing's loop plays."),
        DefaultValue("")]
        public string WingSpeedRightSocket
        {
            get
            {
                return _WingSpeedRightSocket;
            }
            set
            {
                _WingSpeedRightSocket = value;
            }
        }

        [Category("Parameters"),
        Description("Parameter of the engine cues given the loop's value for their pitch."),
        DefaultValue("")]
        public string PitchParameter
        {
            get
            {
                return _PitchParameter;
            }
            set
            {
                _PitchParameter = value;
            }
        }

        [Category("Parameters"),
        Description("Parameter of the engine cues given the loop's value for their volume, the same value as the pitch's."),
        DefaultValue("")]
        public string VolumeParameter
        {
            get
            {
                return _VolumeParameter;
            }
            set
            {
                _VolumeParameter = value;
            }
        }

        [Category("Parameters"),
        Description("Parameter of the thrust cues given the camera's angle to the tail, 0 right behind it."),
        DefaultValue("")]
        public string DirectThrustParameter
        {
            get
            {
                return _DirectThrustParameter;
            }
            set
            {
                _DirectThrustParameter = value;
            }
        }

        [Category("Parameters"),
        Description("Parameter of the strafe cue given the roll at speed, from -1 to 1."),
        DefaultValue("")]
        public string StrafeParameter
        {
            get
            {
                return _StrafeParameter;
            }
            set
            {
                _StrafeParameter = value;
            }
        }

        #endregion
    }
}
