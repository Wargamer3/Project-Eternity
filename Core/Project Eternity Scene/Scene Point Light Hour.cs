using System;
using System.IO;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// The hours a point light is for, as a scene file stores them on the frame of the light and after it. A light for every hour doesn't have one.
    /// </summary>
    public sealed class ScenePointLightHour : SceneEvent
    {
        private int _Frame;
        // The light's place among those of its frame.
        private int LightIndex;
        private SceneLight.Hours Hour;

        public ScenePointLightHour()
            : base("PointLightHour")
        {
        }

        public ScenePointLightHour(ScenePointLight Light, int LightIndex)
            : this()
        {
            _Frame = Light.Frame;
            this.LightIndex = LightIndex;
            Hour = Light.Hour;
        }

        public override void Load(BinaryReader BR)
        {
            LightIndex = BR.ReadInt32();
            Hour = Enum.Parse<SceneLight.Hours>(BR.ReadString());
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(LightIndex);
            BW.Write(Hour.ToString());
        }

        public override SceneEvent Copy()
        {
            return new ScenePointLightHour();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            int LightCount = 0;
            foreach (ScenePointLight Light in Scene.ListPointLight)
            {
                if (Light.Frame != Frame)
                {
                    continue;
                }

                if (LightCount == LightIndex)
                {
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
