using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.SorcererStreetScreen.Rendering
{
    public class BoardLighting
    {
        public Vector3 Ambient;
        public List<BoardDirectionalLight> ListDirectionalLight;

        public BoardLighting()
        {
            Ambient = Vector3.One;
            ListDirectionalLight = new List<BoardDirectionalLight>();
        }

        public BoardLighting(BinaryReader BR)
        {
            Ambient = new Vector3(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle());

            int DirectionalLightCount = BR.ReadInt32();
            ListDirectionalLight = new List<BoardDirectionalLight>(DirectionalLightCount);
            for (int L = 0; L < DirectionalLightCount; L++)
            {
                ListDirectionalLight.Add(new BoardDirectionalLight(BR));
            }
        }

        public BoardLighting(BoardLighting Clone)
        {
            Ambient = Clone.Ambient;

            ListDirectionalLight = new List<BoardDirectionalLight>(Clone.ListDirectionalLight.Count);
            foreach (BoardDirectionalLight SourceDirectionalLight in Clone.ListDirectionalLight)
            {
                ListDirectionalLight.Add(new BoardDirectionalLight(SourceDirectionalLight));
            }
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(Ambient.X);
            BW.Write(Ambient.Y);
            BW.Write(Ambient.Z);

            BW.Write(ListDirectionalLight.Count);
            foreach (BoardDirectionalLight ActiveDirectionalLight in ListDirectionalLight)
            {
                ActiveDirectionalLight.Save(BW);
            }
        }

        public void UpdateSceneLighting(SceneLighting BoardSceneLighting)
        {
            Vector4[] ArrayLightDirection = new Vector4[ListDirectionalLight.Count];
            Vector3[] ArrayLightColor = new Vector3[ListDirectionalLight.Count];

            for (int L = 0; L < ListDirectionalLight.Count; L++)
            {
                BoardDirectionalLight ActiveDirectionalLight = ListDirectionalLight[L];
                //Alcyon's captured shader constant holds the unit light vector with w = 1.
                ArrayLightDirection[L] = new Vector4(SorcererStreetModelLighting.GetLightDirection(ActiveDirectionalLight.Pitch, ActiveDirectionalLight.Yaw, 1f), 1f);
                ArrayLightColor[L] = ActiveDirectionalLight.Color;
            }

            BoardSceneLighting.Ambient = Ambient;
            BoardSceneLighting.LightDirections = ArrayLightDirection;
            BoardSceneLighting.LightColors = ArrayLightColor;
        }
    }
}
