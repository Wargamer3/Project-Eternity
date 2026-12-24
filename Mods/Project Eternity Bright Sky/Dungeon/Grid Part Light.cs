using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The light a placed part of a map gives its pieces (CMapParts::Draw): the map's, with the lamps of the part itself, which light nothing else.
    /// </summary>
    public class GridPartLight
    {
        private static readonly BoundingSphere NoBounds = new BoundingSphere(Vector3.Zero, 0f);

        private readonly GridFloorLights Lights;

        /// <summary>
        /// The part's name, empty for one no script holds, whose place is World for good.
        /// </summary>
        public readonly string PartName;
        private readonly GridRoomPart RoomPart;
        private readonly Matrix PartWorld;

        /// <summary>
        /// LIGHT_FLAG.
        /// </summary>
        private readonly bool IsLit;
        private readonly bool IsLitByLamps;
        public readonly List<GridMapPointLight> ListLamp;
        public readonly List<GridMapFire> ListFire;

        /// <summary>
        /// The part's lamps and its fires that light the characters.
        /// </summary>
        public readonly List<GridMapPointLight> ListCharacterLamp;
        private readonly PointLight[] ArrayPointLight;
        private readonly bool[] ArrayPointLightOn;
        private BoundingSphere Bounds;
        private bool HasBounds;
        private int UpdatedPicture;

        /// <summary>
        /// The light now, directions and lamps in the map's space, 1 keeping the pictures' colours; Version changes with it.
        /// </summary>
        public Vector3 Ambient { get; private set; }
        public Vector3[] ArrayLightDirection { get; private set; }
        public Vector3[] ArrayLightColor { get; private set; }
        public readonly List<PointLight> ListPointLight;
        public int Version { get; private set; }

        private Vector3[] ArrayNextDirection;
        private Vector3[] ArrayNextColor;
        private readonly List<PointLight> ListNextPointLight;

        public GridPartLight(GridFloorLights Lights, GridMapTemplate Template, string PartName, GridRoomPart RoomPart, Matrix PartWorld)
        {
            this.Lights = Lights;
            this.PartName = PartName;
            this.RoomPart = RoomPart;
            this.PartWorld = PartWorld;
            ListLamp = new List<GridMapPointLight>();
            ListFire = new List<GridMapFire>();
            ListCharacterLamp = new List<GridMapPointLight>();
            ArrayPointLight = new PointLight[GridFloorLights.PointLightCount];
            ArrayPointLightOn = new bool[GridFloorLights.PointLightCount];
            ArrayLightDirection = new Vector3[DungeonLighting.LightCount];
            ArrayLightColor = new Vector3[DungeonLighting.LightCount];
            ArrayNextDirection = new Vector3[DungeonLighting.LightCount];
            ArrayNextColor = new Vector3[DungeonLighting.LightCount];
            ListPointLight = new List<PointLight>();
            ListNextPointLight = new List<PointLight>();
            Bounds = NoBounds;
            HasBounds = false;
            UpdatedPicture = -1;
            Version = 0;
            IsLit = true;
            IsLitByLamps = true;
            if (Template == null)
            {
                return;
            }

            IsLit = Template.IsLit;
            IsLitByLamps = Template.IsLitByLamps;
            foreach (GridMapPointLight ActiveLamp in Template.ListPointLight)
            {
                GridMapPointLight NewLamp = new GridMapPointLight(ActiveLamp);
                ListLamp.Add(NewLamp);
                if (NewLamp.IsLightingCharacters)
                {
                    ListCharacterLamp.Add(NewLamp);
                }
            }

            foreach (GridMapFire ActiveFire in Template.ListFire)
            {
                ListFire.Add(new GridMapFire(ActiveFire));
                if (ActiveFire.IsLightingCharacters)
                {
                    ListCharacterLamp.Add(new GridMapPointLight(ActiveFire));
                }
            }
        }

        public bool IsShown
        {
            get
            {
                return RoomPart == null || RoomPart.IsShown;
            }
        }

        public Matrix GetWorld()
        {
            if (RoomPart == null)
            {
                return PartWorld;
            }

            return RoomPart.GetWorld();
        }

        /// <summary>
        /// A piece of the part, whose sphere in the part's space the map's lamps have to reach.
        /// </summary>
        public void AddBounds(BoundingSphere PieceBounds)
        {
            if (HasBounds)
            {
                Bounds = BoundingSphere.CreateMerged(Bounds, PieceBounds);
                return;
            }

            Bounds = PieceBounds;
            HasBounds = true;
        }

        /// <summary>
        /// _FUNC_POINT_SHOW: a lamp or a fire of the part.
        /// </summary>
        public void ShowPoint(string PointName, bool IsPointShown)
        {
            foreach (GridMapPointLight ActiveLamp in ListLamp)
            {
                if (ActiveLamp.Name == PointName)
                {
                    ActiveLamp.IsShown = IsPointShown;
                }
            }

            foreach (GridMapFire ActiveFire in ListFire)
            {
                if (ActiveFire.Name == PointName)
                {
                    ActiveFire.IsShown = IsPointShown;
                }
            }

            foreach (GridMapPointLight ActiveLamp in ListCharacterLamp)
            {
                if (ActiveLamp.Name == PointName)
                {
                    ActiveLamp.IsShown = IsPointShown;
                }
            }
        }

        /// <summary>
        /// The light of the picture being drawn.
        /// </summary>
        public void Update()
        {
            if (UpdatedPicture == Lights.Picture)
            {
                return;
            }

            UpdatedPicture = Lights.Picture;
            GridMapLight MapLight = Lights.Map.Light;
            float Hour = Lights.Map.ShownHour;
            float Rate = Lights.BrightRate / CharacterModel.FullIntensity;
            Matrix World = GetWorld();
            Vector3 NextAmbient = Lights.GetAmbient() * Rate;
            for (int L = 0; L < DungeonLighting.LightCount; ++L)
            {
                ArrayNextDirection[L] = Vector3.Zero;
                ArrayNextColor[L] = Vector3.Zero;
                if (IsLit && L < MapLight.ListLightDirection.Count)
                {
                    ArrayNextDirection[L] = MapLight.ListLightDirection[L];
                    ArrayNextColor[L] = MapLight.ListLightColor[L] * Rate;
                }
            }

            for (int P = 0; P < GridFloorLights.PointLightCount; ++P)
            {
                ArrayPointLightOn[P] = IsLit && IsLitByLamps && P < MapLight.ListPointLight.Count;
                if (ArrayPointLightOn[P])
                {
                    ArrayPointLight[P] = MapLight.ListPointLight[P];
                }
            }

            if (IsLit && IsLitByLamps && HasBounds && Lights.Map.ListPointLight.Count > 0)
            {
                Lights.AddMapLamps(Bounds.Transform(World), Hour, ArrayPointLight, ArrayPointLightOn);
            }

            NextAmbient = AddOwnLamps(World, Hour, NextAmbient);
            ListNextPointLight.Clear();
            for (int P = 0; P < GridFloorLights.PointLightCount; ++P)
            {
                if (ArrayPointLightOn[P])
                {
                    ListNextPointLight.Add(ArrayPointLight[P]);
                }
            }

            if (Version == 0 || IsChanged(NextAmbient))
            {
                ++Version;
                Ambient = NextAmbient;
                Vector3[] ArrayOldDirection = ArrayLightDirection;
                Vector3[] ArrayOldColor = ArrayLightColor;
                ArrayLightDirection = ArrayNextDirection;
                ArrayLightColor = ArrayNextColor;
                ArrayNextDirection = ArrayOldDirection;
                ArrayNextColor = ArrayOldColor;
                ListPointLight.Clear();
                ListPointLight.AddRange(ListNextPointLight);
            }
        }

        /// <summary>
        /// The part's lamps take the last places of the lights. Returns the ambient with what they change of it.
        /// </summary>
        private Vector3 AddOwnLamps(Matrix World, float Hour, Vector3 NextAmbient)
        {
            int LightPlace = DungeonLighting.LightCount - 1;
            int PointPlace = GridFloorLights.PointLightCount - 1;
            foreach (GridMapPointLight ActiveLamp in ListLamp)
            {
                if (!ActiveLamp.IsOn(Hour))
                {
                    continue;
                }

                float Flicker = Lights.GetFlicker(ActiveLamp);
                Vector3 LampColor = ActiveLamp.LightColor * Flicker / CharacterModel.FullIntensity;
                switch (ActiveLamp.LightMode)
                {
                    case GridMapPointLight.LightModes.Directional:
                        if (LightPlace >= 0)
                        {
                            ArrayNextDirection[LightPlace] = Vector3.Normalize(Vector3.TransformNormal(ActiveLamp.Position, World));
                            ArrayNextColor[LightPlace] = LampColor;
                            --LightPlace;
                        }

                        break;

                    case GridMapPointLight.LightModes.Ambient:
                        NextAmbient = LampColor;
                        break;

                    case GridMapPointLight.LightModes.Point:
                        if (PointPlace >= 0 && ActiveLamp.IsLightingMap)
                        {
                            // The game counts the flicker of these twice.
                            ArrayPointLight[PointPlace] = new PointLight(Vector3.Transform(ActiveLamp.Position, World), LampColor * Flicker, ActiveLamp.GetReach(),
                                ActiveLamp.Power);
                            ArrayPointLightOn[PointPlace] = true;
                            --PointPlace;
                        }

                        break;

                    case GridMapPointLight.LightModes.AddedAmbient:
                        NextAmbient += LampColor;
                        break;
                }
            }

            return NextAmbient;
        }

        private bool IsChanged(Vector3 NextAmbient)
        {
            if (NextAmbient != Ambient || ListNextPointLight.Count != ListPointLight.Count)
            {
                return true;
            }

            for (int L = 0; L < DungeonLighting.LightCount; ++L)
            {
                if (ArrayNextDirection[L] != ArrayLightDirection[L] || ArrayNextColor[L] != ArrayLightColor[L])
                {
                    return true;
                }
            }

            for (int P = 0; P < ListPointLight.Count; ++P)
            {
                if (ListNextPointLight[P].Position != ListPointLight[P].Position || ListNextPointLight[P].Color != ListPointLight[P].Color
                    || ListNextPointLight[P].FullDistance != ListPointLight[P].FullDistance)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
