using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The time gate of a village and of its future (CScene::LoadGameObject): a red one toward the future, a blue one back, which the scripts show and hide as
    /// characters of the map.
    /// </summary>
    public class TimeGate
    {
        /// <summary>
        /// The program every map with a time gate has for it.
        /// </summary>
        public const int TravelEvent = 300;

        /// <summary>
        /// The gate and the light on the ground under it among the characters of the map.
        /// </summary>
        private const int GateCharacter = 120;
        private const int LightCharacter = 121;
        private const float NearDistance = 20f;
        private const string GateMotion = "ループ";
        private const string LightMotion = "下";

        /// <summary>
        /// GameObjInfo's time gates, by the number of their map.
        /// </summary>
        private static readonly int[] ArrayMapNumber = { TownRoom.VillageMap, TownRoom.MallMap, TownRoom.BalanceMap, TownRoom.TempleMap, TownRoom.VeniccioMap, TownRoom.LabMap,
            TownRoom.HeimRadaMap, TownRoom.WorkshopMap };
        private static readonly bool[] ArrayIsRed = { true, false, true, false, true, false, true, false };
        private static readonly Vector3[] ArrayPosition =
        {
            new Vector3(-697.8f, 0f, -1087.4f), new Vector3(107.5f, 24.7f, 1527.8f), new Vector3(-741.2f, 1f, -709.9f), new Vector3(-620.5f, 151f, -899.2f),
            new Vector3(-138.5f, 166f, 1863.7f), new Vector3(160.5f, 287f, 1850.2f), new Vector3(1770.9f, 1f, -417.5f), Vector3.Zero
        };
        private static readonly float[] ArrayAngle = { 0.22f, -2.85f, -2.59f, 0.5f, -3.08f, 0.5f, -1.7f, 0f };

        /// <summary>
        /// The gate comes into a map that has one, before the map's script.
        /// </summary>
        public static void Load(StoryEventScene Scene, int MapNumber)
        {
            int GateIndex = Array.IndexOf(ArrayMapNumber, MapNumber);
            if (GateIndex < 0)
            {
                return;
            }

            if (ArrayIsRed[GateIndex])
            {
                LoadPiece(Scene, GateCharacter, BrightSky2Content.RedGatePackPath, GateMotion, GateIndex);
                LoadPiece(Scene, LightCharacter, BrightSky2Content.RedGateLightPackPath, LightMotion, GateIndex);
            }
            else
            {
                LoadPiece(Scene, GateCharacter, BrightSky2Content.BlueGatePackPath, GateMotion, GateIndex);
                LoadPiece(Scene, LightCharacter, BrightSky2Content.BlueGateLightPackPath, LightMotion, GateIndex);
            }
        }

        private static void LoadPiece(StoryEventScene Scene, int CharacterNumber, string PackPath, string MotionName, int GateIndex)
        {
            Scene.LoadPack(CharacterNumber, PackPath);
            StoryEventObject Piece = Scene.GetCharacter(CharacterNumber);
            if (Piece == null)
            {
                return;
            }

            Piece.SetPosition(ArrayPosition[GateIndex]);
            Piece.SetRotation(new Vector3(0f, ArrayAngle[GateIndex], 0f));
            Piece.SetMotion(MotionName, ActionMotion.Restart, StoryEventObject.OwnStep);
            Piece.IsActive = true;
        }

        public static bool IsNear(StoryEventScene Scene, int MapNumber, Vector3 PartyPosition)
        {
            int GateIndex = Array.IndexOf(ArrayMapNumber, MapNumber);
            if (GateIndex < 0 || Vector3.Distance(ArrayPosition[GateIndex], PartyPosition) >= NearDistance)
            {
                return false;
            }

            StoryEventObject Gate = Scene.GetCharacter(GateCharacter);
            return Gate != null && Gate.IsActive && Gate.IsShown;
        }
    }
}
