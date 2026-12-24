using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The light of a Dark Cloud 2 map on its own parts: its light set of the hour, the lamps of the map and those of its parts, as CMap::DrawSub and
    /// CMapParts::Draw set them. A character takes the nearest of them (CMap::GetCharaLight).
    /// </summary>
    public class GridFloorLights
    {
        public const int PointLightCount = 4;

        /// <summary>
        /// The most lamps of the map itself one of its parts takes.
        /// </summary>
        private const int MapLampCount = 3;

        /// <summary>
        /// The most lamps a character takes, and the light the first of them takes the place of.
        /// </summary>
        private const int CharacterLampCount = 2;
        private const int PartLampNumber = 3;
        private const float CharacterHeight = 20f;

        /// <summary>
        /// A part's lamp lights a character from that far at most.
        /// </summary>
        private const float FarthestPartLamp = 250000f;

        public readonly GridMapScript Map;
        public readonly List<GridPartLight> ListPart;

        /// <summary>
        /// The light of what the map draws with no part of its own, such as what the party holds over its village.
        /// </summary>
        public readonly GridPartLight BareLight;

        /// <summary>
        /// The ambient light a scene gives in the place of the map's own.
        /// </summary>
        private bool HasSceneAmbient;
        private Vector3 SceneAmbient;
        private readonly List<GridMapPointLight> ListNearLamp;
        private readonly List<float> ListNearDistance;
        private readonly Random Dice;
        private int Tick;

        /// <summary>
        /// The number of the picture being drawn: a part works out its light once for all its pieces.
        /// </summary>
        public int Picture { get; private set; }

        /// <summary>
        /// DNG_BATTLE_AREA.bright_rate: what a scene leaves of the light set's light.
        /// </summary>
        public float BrightRate { get; set; }

        public GridFloorLights(GridMapScript Map)
        {
            this.Map = Map;
            ListPart = new List<GridPartLight>();
            ListNearLamp = new List<GridMapPointLight>();
            ListNearDistance = new List<float>();
            Dice = new Random();
            BareLight = new GridPartLight(this, null, string.Empty, null, Matrix.Identity);
            BrightRate = 1f;
            HasSceneAmbient = false;
            SceneAmbient = Vector3.Zero;
            Tick = 0;
            Picture = 0;
        }

        /// <summary>
        /// The light of a part of the map; only those with a lamp or a fire of their own count for what is around them.
        /// </summary>
        public GridPartLight AddPart(GridMapTemplate Template, string PartName, GridRoomPart RoomPart, Matrix PartWorld)
        {
            GridPartLight PartLight = new GridPartLight(this, Template, PartName, RoomPart, PartWorld);
            if (PartLight.ListLamp.Count > 0 || PartLight.ListFire.Count > 0)
            {
                ListPart.Add(PartLight);
            }

            return PartLight;
        }

        public void SetSceneAmbient(Vector3 NewAmbient)
        {
            HasSceneAmbient = true;
            SceneAmbient = NewAmbient;
        }

        public void ResetSceneAmbient()
        {
            HasSceneAmbient = false;
        }

        public Vector3 GetAmbient()
        {
            if (HasSceneAmbient)
            {
                return SceneAmbient;
            }

            return Map.Light.Ambient;
        }

        public void StartPicture()
        {
            ++Picture;
        }

        /// <summary>
        /// _FUNC_POINT_SHOW: the lamps and the fires of that name of a part, or of the map itself without a part's name.
        /// </summary>
        public void ShowPoint(string PartName, string PointName, bool IsShown)
        {
            if (PartName != string.Empty)
            {
                foreach (GridPartLight ActivePart in ListPart)
                {
                    if (ActivePart.PartName == PartName)
                    {
                        ActivePart.ShowPoint(PointName, IsShown);
                    }
                }

                return;
            }

            foreach (GridMapPointLight ActiveLamp in Map.ListPointLight)
            {
                if (ActiveLamp.Name == PointName)
                {
                    ActiveLamp.IsShown = IsShown;
                }
            }

            foreach (GridMapFire ActiveFire in Map.ListFire)
            {
                if (ActiveFire.Name == PointName)
                {
                    ActiveFire.IsShown = IsShown;
                }
            }
        }

        /// <summary>
        /// The map's own light on a treasure box of the map (CMap::DrawTreasureBox), not the characters'.
        /// </summary>
        public void SetBoxLighting(DungeonLighting BoxLighting)
        {
            BoxLighting.Ambient = GetAmbient();
            BoxLighting.BrightRate = BrightRate;
            for (int L = 0; L < DungeonLighting.LightCount; ++L)
            {
                Vector3 Direction = Vector3.Zero;
                Vector3 LightColor = Vector3.Zero;
                if (L < Map.Light.ListLightDirection.Count)
                {
                    Direction = Map.Light.ListLightDirection[L];
                    LightColor = Map.Light.ListLightColor[L];
                }

                BoxLighting.SetLight(L + 1, Direction, LightColor);
            }
        }

        public void Step()
        {
            ++Tick;
        }

        public float GetFlicker(GridMapPointLight Lamp)
        {
            return Lamp.GetFlicker(Tick, Dice);
        }

        /// <summary>
        /// CMap::SetFuncPLight: the nearest lamps of the map itself that reach the sphere take the last places of ArrayPointLight.
        /// </summary>
        public void AddMapLamps(BoundingSphere Sphere, float Hour, PointLight[] ArrayPointLight, bool[] ArrayPointLightOn)
        {
            FindNearLamps(Map.ListPointLight, Sphere, Hour, false, MapLampCount);
            for (int L = 0; L < ListNearLamp.Count; ++L)
            {
                GridMapPointLight Lamp = ListNearLamp[L];
                int Place = PointLightCount - 1 - L;
                ArrayPointLight[Place] = new PointLight(Lamp.Position, Lamp.LightColor / CharacterModel.FullIntensity * GetFlicker(Lamp), Lamp.Range, Lamp.Power);
                ArrayPointLightOn[Place] = true;
            }
        }

        /// <summary>
        /// CFuncPointMngr::GetLight: the nearest lamps that reach the sphere, nearest first, among those for the characters or those for the map.
        /// </summary>
        private void FindNearLamps(List<GridMapPointLight> ListLamp, BoundingSphere Sphere, float Hour, bool IsForCharacter, int LampCount)
        {
            ListNearLamp.Clear();
            ListNearDistance.Clear();
            foreach (GridMapPointLight ActiveLamp in ListLamp)
            {
                bool IsTaken = ActiveLamp.IsLightingMap;
                if (IsForCharacter)
                {
                    IsTaken = ActiveLamp.IsLightingCharacters;
                }

                float Distance = Vector3.Distance(ActiveLamp.Position, Sphere.Center);
                if (!IsTaken || ActiveLamp.LightMode != GridMapPointLight.LightModes.Point || !ActiveLamp.IsOn(Hour) || Distance >= ActiveLamp.Range + Sphere.Radius)
                {
                    continue;
                }

                int Place = ListNearDistance.Count;
                while (Place > 0 && ListNearDistance[Place - 1] > Distance)
                {
                    --Place;
                }

                ListNearLamp.Insert(Place, ActiveLamp);
                ListNearDistance.Insert(Place, Distance);
                if (ListNearLamp.Count > LampCount)
                {
                    ListNearLamp.RemoveAt(LampCount);
                    ListNearDistance.RemoveAt(LampCount);
                }
            }
        }

        /// <summary>
        /// CMap::GetCharaLight: the lamps a character takes, the nearest two of the map in the place of its last lights, and with IsNearParts the nearest
        /// lamp or fire of the parts in the place of the third.
        /// </summary>
        public void LightCharacter(DungeonLighting Lighting, Vector3 Position, bool IsNearParts)
        {
            float Hour = Map.ShownHour;
            Map.Light.SetLastCharacterLights(Lighting);
            Map.Light.SetPointLighting(Lighting, Position);
            Vector3 Center = Position + new Vector3(0f, CharacterHeight, 0f);
            FindNearLamps(Map.ListPointLight, new BoundingSphere(Center, 0f), Hour, true, CharacterLampCount);
            for (int L = 0; L < ListNearLamp.Count; ++L)
            {
                Lighting.SetLight(DungeonLighting.LightCount - L, ListNearLamp[L].Position - Center,
                    ListNearLamp[L].GetCharacterColor(ListNearDistance[L]) * GetFlicker(ListNearLamp[L]));
            }

            if (!IsNearParts)
            {
                return;
            }

            GridMapPointLight NearestLamp = null;
            Vector3 NearestPosition = Vector3.Zero;
            float NearestDistance = FarthestPartLamp;
            foreach (GridPartLight ActivePart in ListPart)
            {
                if (ActivePart.ListCharacterLamp.Count == 0 || !ActivePart.IsShown)
                {
                    continue;
                }

                Matrix World = ActivePart.GetWorld();
                Vector3 LocalPosition = Vector3.Transform(Position, Matrix.Invert(World));
                FindNearLamps(ActivePart.ListCharacterLamp, new BoundingSphere(LocalPosition, 0f), Hour, true, 1);
                if (ListNearLamp.Count > 0 && ListNearDistance[0] < NearestDistance)
                {
                    NearestLamp = ListNearLamp[0];
                    NearestDistance = ListNearDistance[0];
                    NearestPosition = Vector3.Transform(NearestLamp.Position, World);
                }
            }

            if (NearestLamp != null)
            {
                Vector3 Direction = NearestPosition - Position;
                Lighting.SetLight(PartLampNumber, Direction, NearestLamp.GetCharacterColor(Direction.Length()) * GetFlicker(NearestLamp));
            }
        }
    }
}
