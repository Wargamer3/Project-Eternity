using System;
using System.IO;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// The time a light takes to change and the hours it is for, as a scene file stores them on the frame of the light and after it. A light that changes at once and is for every hour
    /// doesn't have one.
    /// </summary>
    public sealed class SceneLightTiming : SceneEvent
    {
        private int _Frame;
        // The light's place among those of its frame.
        private int LightIndex;
        private int BlendFrames;
        private SceneLight.Hours Hour;

        public SceneLightTiming()
            : base("LightTiming")
        {
        }

        public SceneLightTiming(SceneLight Light, int LightIndex)
            : this()
        {
            _Frame = Light.Frame;
            this.LightIndex = LightIndex;
            BlendFrames = Light.BlendFrames;
            Hour = Light.Hour;
        }

        public override void Load(BinaryReader BR)
        {
            LightIndex = BR.ReadInt32();
            BlendFrames = BR.ReadInt32();
            Hour = Enum.Parse<SceneLight.Hours>(BR.ReadString());
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(LightIndex);
            BW.Write(BlendFrames);
            BW.Write(Hour.ToString());
        }

        public override SceneEvent Copy()
        {
            return new SceneLightTiming();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            int LightCount = 0;
            foreach (SceneLight Light in Scene.ListLight)
            {
                if (Light.Frame != Frame)
                {
                    continue;
                }

                if (LightCount == LightIndex)
                {
                    Light.BlendFrames = BlendFrames;
                    Light.Hour = Hour;
                    return;
                }

                LightCount++;
            }
        }

        #region Properties

        public override int Frame
        {
            get
            {
                return _Frame;
            }
            set
            {
                _Frame = value;
            }
        }

        #endregion
    }
}
