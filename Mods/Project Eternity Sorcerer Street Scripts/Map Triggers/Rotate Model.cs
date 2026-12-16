using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Scripts;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Turns a rotating model of the board, such as a gear, to its next angle when linked to the Map Change Switch event.
    /// The switch plays the turn with the platforms, so a gear turns at the same time as the platform it drives.
    /// </summary>
    public sealed class RotateModelTrigger : BattleTrigger
    {
        private readonly SorcererStreetMap BoardMap;
        private string _ModelName;
        private float[] _ArrayAngle;

        public RotateModelTrigger(SorcererStreetMap Map)
            : base(Map, 140, 70, "Rotate Model", new string[] { "Rotate" }, new string[0])
        {
            BoardMap = Map;
            _ModelName = string.Empty;
            _ArrayAngle = new float[0];
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(_ModelName);
            BW.Write(_ArrayAngle.Length);
            for (int A = 0; A < _ArrayAngle.Length; ++A)
            {
                BW.Write(_ArrayAngle[A]);
            }
        }

        public override void Load(BinaryReader BR)
        {
            _ModelName = BR.ReadString();
            _ArrayAngle = new float[BR.ReadInt32()];
            for (int A = 0; A < _ArrayAngle.Length; ++A)
            {
                _ArrayAngle[A] = BR.ReadSingle();
            }
        }

        public override void Update(int Index)
        {
            foreach (BattleMapRotatingModel TurningModel in BoardMap.ListRotatingModel)
            {
                if (TurningModel.Name == _ModelName)
                {
                    float StartYaw = TurningModel.Yaw;
                    BoardMap.ListModelRotation.Add(new ModelRotation(TurningModel, StartYaw, BoardRotationAngles.GetEndYaw(StartYaw, _ArrayAngle)));
                }
            }
        }

        public override MapScript CopyScript()
        {
            return new RotateModelTrigger(BoardMap);
        }

        #region Properties

        [Category("Rotation")]
        [Description("The name of the Rotating 3D model prop to turn.")]
        [DefaultValue("")]
        public string ModelName
        {
            get
            {
                return _ModelName;
            }
            set
            {
                _ModelName = value;
            }
        }

        [Category("Rotation")]
        [Description("The yaws of the model in degrees, added to the prop's own rotation, in the order each switch goes through them. The model turns to the next one by the shortest way.")]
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

        #endregion
    }
}
