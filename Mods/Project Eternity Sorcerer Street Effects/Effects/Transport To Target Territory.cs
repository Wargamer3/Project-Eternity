using System.IO;
using System.Collections.Generic;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The spell user goes to a nearby land of their choice and does not roll the dice this turn.
    /// </summary>
    public sealed class TransportToTargetTerritoryEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Transport To Target Territory";

        private int _MinimumDistance = 1;
        private int _MaximumDistance = 4;

        public TransportToTargetTerritoryEffect()
            : this(null)
        {
        }

        public TransportToTargetTerritoryEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MinimumDistance = BR.ReadInt32();
            _MaximumDistance = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_MinimumDistance);
            BW.Write(_MaximumDistance);
        }

        public override bool CanActivate()
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            TerrainSorcererStreet Origin = Params.Map.GetTerrain(SpellContext.SpellUser.GamePiece.Position);
            foreach (TerrainSorcererStreet NearbyTerritory in Params.Map.GetTerritoriesWithinCreatureMovementRange(Origin, _MinimumDistance, _MaximumDistance))
            {
                if (NearbyTerritory == SpellContext.Terrain)
                {
                    return true;
                }
            }

            return false;
        }

        public override bool PreviewForAI()
        {
            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            if (SpellContext == null)
            {
                return false;
            }


            AIMovementForecast SpellUserForecast = Params.AIEffectPreview.GetMovementForecastForAI(Params.Map, SpellContext.SpellUser);
            Player.PlayerAbilities SpellUserAbilities = SpellContext.SpellUser.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
            List<TerrainSorcererStreet> ListDestination = new List<TerrainSorcererStreet>() { SpellContext.Terrain };
            decimal TransportValue = SpellUserForecast.GetExpectedTransportValue(ListDestination) - SpellUserForecast.GetExpectedRollValue(SpellUserAbilities);
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(decimal.ToInt64(decimal.Truncate(TransportValue)));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            TeleportPlayerEffect.TransportPlayer(Params.Map, LocalContext.SpellContext.SpellUser, LocalContext.ActiveTerrain);
            SorcererStreetAudio.PlayRouteChanged(Params.Map);
            Params.Map.SetPendingArrival(string.Empty);
            return "Transported to " + LocalContext.ActiveTerrain.GridPosition;
        }

        protected override BaseEffect DoCopy()
        {
            TransportToTargetTerritoryEffect NewEffect = new TransportToTargetTerritoryEffect(Params);
            NewEffect.DoCopyMembers(this);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            TransportToTargetTerritoryEffect Source = (TransportToTargetTerritoryEffect)Copy;
            _MinimumDistance = Source._MinimumDistance;
            _MaximumDistance = Source._MaximumDistance;
        }

        #region Properties

        [Category("Effects")]
        [Description("The lowest number of spaces to the land.")]
        [DefaultValue(1)]
        public int MinimumDistance
        {
            get
            {
                return _MinimumDistance;
            }
            set
            {
                _MinimumDistance = value;
            }
        }

        [Category("Effects")]
        [Description("The highest number of spaces to the land.")]
        [DefaultValue(4)]
        public int MaximumDistance
        {
            get
            {
                return _MaximumDistance;
            }
            set
            {
                _MaximumDistance = value;
            }
        }

        #endregion
    }
}
