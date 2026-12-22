using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A scene's cfg in opdat (OPAnalyz and OPMdsLoad in game/title/opening.cpp): its lights, ambient light, fog, projection, background colour,
    /// fires and the scenery it places itself, positions in tenths of the world's units and angles in degrees. The sky, the collision and the
    /// drawing distances are not used by the opening.
    /// </summary>
    public class OpeningConfig
    {
        private const float PlaceScale = 10f;
        private const string ModelExtension = ".mds";
        private const int GlowFlag = 1;

        public readonly DungeonLighting Lighting;
        public readonly List<OpeningModelPlace> ListGround;
        public readonly List<OpeningModelPlace> ListBuilding;
        public readonly List<DungeonFirePoint> ListFire;

        /// <summary>
        /// The fires' flag (the last value of their line): what it means is the scene's.
        /// </summary>
        public readonly List<bool> ListFireFlag;

        public float ProjectionScale;
        public Color BackgroundColor;
        public bool HasFog;
        public float FogNear;
        public float FogFar;
        public Vector3 FogColor;
        public float FogNearAmount;
        public float FogFarAmount;

        public OpeningConfig(byte[] ArrayFile)
        {
            Lighting = new DungeonLighting();
            ListGround = new List<OpeningModelPlace>();
            ListBuilding = new List<OpeningModelPlace>();
            ListFire = new List<DungeonFirePoint>();
            ListFireFlag = new List<bool>();
            ProjectionScale = DungeonCamera.ProjectionScale;
            BackgroundColor = Color.Black;
            HasFog = false;
            FogNear = 0f;
            FogFar = 0f;
            FogColor = Vector3.Zero;
            FogNearAmount = 0f;
            FogFarAmount = 0f;
            OpeningModelPlace LastPlace = null;

            foreach (OpeningCommand Command in OpeningCommandReader.Read(ArrayFile))
            {
                switch (Command.Name)
                {
                    case "AMBIENT":
                        Lighting.Ambient = GetVector(Command, 0);
                        break;

                    case "LIGHT_C":
                        Lighting.SetLight(Command.GetInteger(6), GetVector(Command, 0), GetVector(Command, 3));
                        break;

                    case "FOG":
                        HasFog = true;
                        FogNear = Command.GetValue(0);
                        FogFar = Command.GetValue(1);
                        FogColor = GetVector(Command, 2) / byte.MaxValue;
                        FogFarAmount = Command.GetValue(5);
                        FogNearAmount = Command.GetValue(6);
                        break;

                    case "BG_COL":
                        BackgroundColor = new Color(Command.GetInteger(0), Command.GetInteger(1), Command.GetInteger(2));
                        break;

                    case "PROJECTION":
                        ProjectionScale = Command.GetValue(0);
                        break;

                    case "GND":
                        LastPlace = CreatePlace(Command);
                        ListGround.Add(LastPlace);
                        break;

                    case "BLD":
                        LastPlace = CreatePlace(Command);
                        ListBuilding.Add(LastPlace);
                        break;

                    case "OBJ_ROT":
                        if (LastPlace != null)
                        {
                            LastPlace.ListTurn.Add(new OpeningNodeTurn(Command.Text, GetVector(Command, 0), GetVector(Command, 3)));
                        }
                        break;

                    case "FIRE":
                        Vector3 FirePosition = GetVector(Command, 0) * PlaceScale;
                        bool IsFlagged = Command.GetInteger(4) == GlowFlag;
                        ListFire.Add(new DungeonFirePoint(FirePosition, FirePosition, DungeonFirePoint.TorchLayers, Command.GetValue(3)));
                        ListFireFlag.Add(IsFlagged);
                        break;
                }
            }
        }

        /// <summary>
        /// The glTF of a model the game names by its file, such as opdat/dungeon/i01h12.mds.
        /// </summary>
        public static string GetModelPath(string GameModelPath)
        {
            if (GameModelPath.EndsWith(ModelExtension))
            {
                GameModelPath = GameModelPath.Substring(0, GameModelPath.Length - ModelExtension.Length);
            }

            return BrightSkyContent.GetLooseModelPath(GameModelPath);
        }

        private static OpeningModelPlace CreatePlace(OpeningCommand Command)
        {
            return new OpeningModelPlace(GetModelPath(Command.Text), string.Empty, GetVector(Command, 0) * PlaceScale,
                GetVector(Command, 3) * (MathHelper.Pi / 180f));
        }

        private static Vector3 GetVector(OpeningCommand Command, int FirstValue)
        {
            return new Vector3(Command.GetValue(FirstValue), Command.GetValue(FirstValue + 1), Command.GetValue(FirstValue + 2));
        }
    }
}
