using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What Palm Brinks shows from where the party stands: its shops, and only one of the four districts around them, the last one the party walked to.
    /// The walls and the zones of the shops' map leave out what the houses hide.
    /// </summary>
    public class TownDistrictView
    {
        private const string Station = "m02";
        private const string Square = "m03";
        private const string Residences = "m04";
        private const string Park = "m05";

        /// <summary>
        /// Farther in one step, the party did not walk there.
        /// </summary>
        private const float LongestStep = 100f;

        private static readonly TownDistrictGate[] ArrayGate =
        {
            new TownDistrictGate(Station, new Vector2(1340f, 79f), new Vector2(1125f, -245f), 20f),
            new TownDistrictGate(Square, new Vector2(1500f, 1600f), new Vector2(1500f, 1100f), 40f),
            new TownDistrictGate(Residences, new Vector2(-520f, 243f), new Vector2(-608f, -187f), 50f),
            new TownDistrictGate(Residences, new Vector2(-2259f, 851f), new Vector2(-2259f, 851f), 150f),
            new TownDistrictGate(Park, new Vector2(-2700f, 1207f), new Vector2(-2700f, 1207f), 150f),
        };

        public readonly List<GridMapOcclusion> ListOcclusion;
        public readonly List<GridMapHiddenZone> ListHiddenZone;

        /// <summary>
        /// The district of each model, none for one of the shops.
        /// </summary>
        private readonly Dictionary<PlacedPartModel, string> DicDistrictByModel;
        private string ShownDistrict;
        private Vector3 PartyPosition;

        public TownDistrictView()
        {
            ListOcclusion = new List<GridMapOcclusion>();
            ListHiddenZone = new List<GridMapHiddenZone>();
            DicDistrictByModel = new Dictionary<PlacedPartModel, string>();
            ShownDistrict = string.Empty;
            PartyPosition = Vector3.Zero;
        }

        public void Add(PlacedPartModel PlacedModel, string DistrictName)
        {
            DicDistrictByModel[PlacedModel] = DistrictName;
        }

        public void Remove(PlacedPartModel PlacedModel)
        {
            DicDistrictByModel.Remove(PlacedModel);
        }

        /// <summary>
        /// Follows the party: the district it walks to takes the place of the one before.
        /// </summary>
        public void Step(Vector3 Position)
        {
            if (ShownDistrict == string.Empty || Vector3.Distance(Position, PartyPosition) > LongestStep)
            {
                ShownDistrict = GetNearestDistrict(Position);
            }

            PartyPosition = Position;
            foreach (TownDistrictGate ActiveGate in ArrayGate)
            {
                if (ActiveGate.IsReached(Position))
                {
                    ShownDistrict = ActiveGate.DistrictName;
                }
            }
        }

        private string GetNearestDistrict(Vector3 Position)
        {
            string NearestDistrict = string.Empty;
            float NearestDistance = float.MaxValue;
            foreach (KeyValuePair<PlacedPartModel, string> ActiveModel in DicDistrictByModel)
            {
                float Distance = Vector3.Distance(ModelBounds.Get(ActiveModel.Key.Model).GetPlaced(ActiveModel.Key.World).Center, Position);
                if (ActiveModel.Value != string.Empty && Distance < NearestDistance)
                {
                    NearestDistrict = ActiveModel.Value;
                    NearestDistance = Distance;
                }
            }

            return NearestDistrict;
        }

        public void SetEye(Vector3 Eye)
        {
            foreach (GridMapOcclusion ActiveOcclusion in ListOcclusion)
            {
                ActiveOcclusion.SetEye(Eye);
            }
        }

        /// <summary>
        /// Whether the people of a district are there (LoadSubVillager).
        /// </summary>
        public bool HasPeople(int MapNumber)
        {
            return MapNumber == TownRoom.TownMap || PalmBrinksRoom.GetDistrictName(MapNumber) == ShownDistrict;
        }

        /// <summary>
        /// Whether the model is drawn. The walls and the zones only hide the parts of their own map (CMap::PreDraw).
        /// </summary>
        public bool IsDrawn(PlacedPartModel PlacedModel)
        {
            string DistrictName;
            if (!DicDistrictByModel.TryGetValue(PlacedModel, out DistrictName))
            {
                return true;
            }

            if (DistrictName != string.Empty)
            {
                return DistrictName == ShownDistrict;
            }

            BoundingSphere Sphere = ModelBounds.Get(PlacedModel.Model).GetPlaced(PlacedModel.World);
            foreach (GridMapHiddenZone ActiveZone in ListHiddenZone)
            {
                if (ActiveZone.IsIn(PartyPosition) && ActiveZone.IsHidden(Sphere.Center))
                {
                    return false;
                }
            }

            foreach (GridMapOcclusion ActiveOcclusion in ListOcclusion)
            {
                if (ActiveOcclusion.IsHidden(Sphere))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
