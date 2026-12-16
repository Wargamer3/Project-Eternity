using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Scripts;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Turns a platform of the board to its next angle when linked to the Map Change Switch event.
    /// The switch plays the turn after all its triggers ran, with the other platforms and models they asked for.
    /// </summary>
    public sealed class RotatePlatformTrigger : BattleTrigger
    {
        private readonly SorcererStreetMap BoardMap;
        private string _PlatformMapPath;
        private float[] _ArrayAngle;
        private string _RotationSoundPath;

        public RotatePlatformTrigger(SorcererStreetMap Map)
            : base(Map, 140, 70, "Rotate Platform", new string[] { "Rotate" }, new string[0])
        {
            BoardMap = Map;
            _PlatformMapPath = string.Empty;
            _ArrayAngle = new float[0];
            _RotationSoundPath = string.Empty;
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(_PlatformMapPath);
            BW.Write(_ArrayAngle.Length);
            for (int A = 0; A < _ArrayAngle.Length; ++A)
            {
                BW.Write(_ArrayAngle[A]);
            }
            BW.Write(_RotationSoundPath);
        }

        public override void Load(BinaryReader BR)
        {
            _PlatformMapPath = BR.ReadString();
            _ArrayAngle = new float[BR.ReadInt32()];
            for (int A = 0; A < _ArrayAngle.Length; ++A)
            {
                _ArrayAngle[A] = BR.ReadSingle();
            }
            _RotationSoundPath = BR.ReadString();
        }

        public override void Update(int Index)
        {
            foreach (BoardPlatform TurningPlatform in BoardMap.ListBoardPlatform)
            {
                if (TurningPlatform.PlatformMap.BattleMapPath == _PlatformMapPath)
                {
                    float StartYaw = TurningPlatform.Platform.Yaw;
                    BoardMap.ListPlatformRotation.Add(new PlatformRotation(TurningPlatform, StartYaw, BoardRotationAngles.GetEndYaw(StartYaw, _ArrayAngle), _RotationSoundPath));
                }
            }
        }

        public override MapScript CopyScript()
        {
            return new RotatePlatformTrigger(BoardMap);
        }

        #region Properties

        [Category("Rotation")]
        [Description("The map of the platform to turn, as its platform prop loads it: the map path without the map type folder.")]
        [DefaultValue("")]
        public string PlatformMapPath
        {
            get
            {
                return _PlatformMapPath;
            }
            set
            {
                _PlatformMapPath = value;
            }
        }

        [Category("Rotation")]
        [Description("The yaws of the platform in degrees, in the order each switch goes through them. The platform turns to the next one by the shortest way.")]
        public float[] ArrayAngle
        {
            get
            {
                return _ArrayAngle;
            }
            set
            {
                _ArrayAngle = value;
            }
        }

        [Category("Rotation")]
        [Description("The sound the board plays when the platform starts to turn, as a path under Content such as SFX/Sorcerer Street/Terrain/Platform Rotation.wav. Leave it empty for no sound.")]
        [DefaultValue("")]
        public string RotationSoundPath
        {
            get
            {
                return _RotationSoundPath;
            }
            set
            {
                _RotationSoundPath = value;
            }
        }

        #endregion
    }
}
