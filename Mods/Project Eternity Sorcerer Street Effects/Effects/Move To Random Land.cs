using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //Moves the player to any elemental land of the board picked at random, then lands there.
    public sealed class MoveToRandomLandEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Move To Random Land";

        private string _TravelAnimationPath = "Sorcerer Street/Shrine Travel";

        public MoveToRandomLandEffect()
            : this(null)
        {
        }

        public MoveToRandomLandEffect(SorcererStreetBattleParams Params)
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
            List<TerrainSorcererStreet> ListDestination = GetDestinations(Map);
            if (ListDestination.Count == 0)
            {
                return null;
            }

            TerrainSorcererStreet Destination = ListDestination[RandomHelper.Next(ListDestination.Count)];
            PlayerLandTravel.MovePlayerAndLand(Map, Map.ListPlayer.IndexOf(Traveler), Destination, _TravelAnimationPath);
            return "Moved to " + Destination.GridPosition;
        }

        public static List<TerrainSorcererStreet> GetDestinations(SorcererStreetMap Map)
        {
            List<TerrainSorcererStreet> ListDestination = new List<TerrainSorcererStreet>();
            foreach (MapLayer ActiveLayer in Map.LayerManager.ListLayer)
            {
                foreach (TerrainSorcererStreet Territory in ActiveLayer.ArrayTerrain)
                {
                    if (Territory.TerrainTypeIndex != 0 && Territory is ElementalTerrain)
                    {
                        ListDestination.Add(Territory);
                    }
                }
            }
            return ListDestination;
        }

        protected override BaseEffect DoCopy()
        {
            MoveToRandomLandEffect NewEffect = new MoveToRandomLandEffect(Params);
            NewEffect._TravelAnimationPath = _TravelAnimationPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            MoveToRandomLandEffect SourceEffect = (MoveToRandomLandEffect)Copy;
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
