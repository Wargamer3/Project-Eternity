using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using static ProjectEternity.Core.Units.UnitMapComponent;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //Moves the player along the board to the nearest vacant land, picked at random among the nearest, then lands there.
    public sealed class MoveToNearestVacantLandEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Move To Nearest Vacant Land";

        private const int MaximumDistance = 83;

        private string _TravelAnimationPath = "Sorcerer Street/Shrine Travel";

        private sealed class SearchStep
        {
            public readonly TerrainSorcererStreet Territory;
            public readonly float Direction;

            public SearchStep(TerrainSorcererStreet Territory, float Direction)
            {
                this.Territory = Territory;
                this.Direction = Direction;
            }
        }

        public MoveToNearestVacantLandEffect()
            : this(null)
        {
        }

        public MoveToNearestVacantLandEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _TravelAnimationPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_TravelAnimationPath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SorcererStreetMap Map = Params.Map;
            Player Traveler = LocalContext.SelfCreature.Owner;
            List<TerrainSorcererStreet> ListDestination = GetDestinations(Map, Map.GetTerrain(Traveler.GamePiece.Position));
            if (ListDestination.Count == 0)
            {
                return null;
            }

            TerrainSorcererStreet Destination = ListDestination[RandomHelper.Next(ListDestination.Count)];
            PlayerLandTravel.MovePlayerAndLand(Map, Map.ListPlayer.IndexOf(Traveler), Destination, _TravelAnimationPath);
            return "Moved to " + Destination.GridPosition;
        }

        public static List<TerrainSorcererStreet> GetDestinations(SorcererStreetMap Map, TerrainSorcererStreet Origin)
        {
            List<TerrainSorcererStreet> ListDestination = new List<TerrainSorcererStreet>();
            List<SearchStep> ListCurrentStep = new List<SearchStep>();
            ListCurrentStep.Add(new SearchStep(Origin, DirectionNone));
            Dictionary<float, HashSet<TerrainSorcererStreet>> DicVisitedByDirection = new Dictionary<float, HashSet<TerrainSorcererStreet>>();
            for (int D = 1; D <= MaximumDistance && ListCurrentStep.Count != 0; D++)
            {
                List<SearchStep> ListNextStep = new List<SearchStep>();
                foreach (SearchStep CurrentStep in ListCurrentStep)
                {
                    foreach (KeyValuePair<float, TerrainSorcererStreet> NextTerrainEntry in ActionPanelMovementPhase.GetNextTerrains(Map, CurrentStep.Territory.WorldPosition, CurrentStep.Direction, false))
                    {
                        TerrainSorcererStreet Destination = NextTerrainEntry.Value;
                        float Direction = NextTerrainEntry.Key;
                        TerrainSorcererStreet LinkedTerrain = Destination.GetTransportDestination(Map, 1, out float LinkedDirection);
                        if (LinkedTerrain != null)
                        {
                            Destination = LinkedTerrain;
                            Direction = LinkedDirection;
                        }

                        if (!DicVisitedByDirection.TryGetValue(Direction, out HashSet<TerrainSorcererStreet> VisitedTerritory))
                        {
                            VisitedTerritory = new HashSet<TerrainSorcererStreet>();
                            DicVisitedByDirection.Add(Direction, VisitedTerritory);
                        }
                        if (!VisitedTerritory.Add(Destination))
                        {
                            continue;
                        }

                        ListNextStep.Add(new SearchStep(Destination, Direction));
                        if (Destination != Origin && Destination is ElementalTerrain && Destination.PlayerOwner == null && Destination.DefendingCreature == null
                            && !ListDestination.Contains(Destination))
                        {
                            ListDestination.Add(Destination);
                        }
                    }
                }
                if (ListDestination.Count > 0)
                {
                    break;
                }
                ListCurrentStep = ListNextStep;
            }
            return ListDestination;
        }

        protected override BaseEffect DoCopy()
        {
            MoveToNearestVacantLandEffect NewEffect = new MoveToNearestVacantLandEffect(Params);
            NewEffect._TravelAnimationPath = _TravelAnimationPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            MoveToNearestVacantLandEffect SourceEffect = (MoveToNearestVacantLandEffect)Copy;
            _TravelAnimationPath = SourceEffect._TravelAnimationPath;
        }

        #region Properties

        [Category("Effects")]
        [Description("The animation played at the player before landing. Leave empty to land without one.")]
        [DefaultValue("Sorcerer Street/Shrine Travel")]
        public string TravelAnimationPath
        {
            get
            {
                return _TravelAnimationPath;
            }
            set
            {
                _TravelAnimationPath = value;
            }
        }

        #endregion
    }
}
