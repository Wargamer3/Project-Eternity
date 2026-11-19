using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelCreatureMovement : ActionPanelViewMap
    {
        private int ActivePlayerIndex;
        private Player ActivePlayer;
        private TerrainSorcererStreet SourceTerrain;
        private CreatureCard SourceCreature;
        private readonly TerrainSorcererStreet AIDestination;
        private double AITimer;
        private bool Confirmed;

        public ActionPanelCreatureMovement(SorcererStreetMap Map)
            : base("Creature Movement", Map, true)
        {
        }

        public ActionPanelCreatureMovement(SorcererStreetMap Map, int ActivePlayerIndex, TerrainSorcererStreet ActiveTerrain, TerrainSorcererStreet AIDestination = null)
            : this(Map)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            SourceTerrain = ActiveTerrain;
            SourceCreature = ActiveTerrain.DefendingCreature;
            this.AIDestination = AIDestination;
        }

        public override void OnSelect()
        {
            if (GameScreen.GraphicsDevice != null)
            {
                base.OnSelect();
            }
        }

        public bool Confirm(TerrainSorcererStreet Destination)
        {
            if (Confirmed || SourceTerrain.DefendingCreature != SourceCreature)
            {
                return false;
            }

            foreach (TerrainSorcererStreet LegalDestination in Map.GetTerritoryCreatureDestinations(ActivePlayer, SourceTerrain))
            {
                if (LegalDestination == Destination)
                {
                    bool Invading = Destination.DefendingCreature != null;
                    Map.MoveTerritoryCreature(ActivePlayer, SourceTerrain, Destination);
                    Confirmed = true;
                    RemoveFromPanelList(this);
                    Map.Camera3DOverride = null;
                    if (!Invading)
                    {
                        Map.EndPlayerPhase();
                    }
                    return true;
                }
            }
            return false;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!ActivePlayer.IsPlayerControlled)
            {
                if (AIDestination == null || Camera == null)
                {
                    if (!Confirm(AIDestination))
                    {
                        RemoveFromPanelList(this);
                    }
                    return;
                }

                UpdateCamera();
                SetTarget();
                if (!MoveCursorToTerrain(gameTime, AIDestination))
                {
                    return;
                }

                AITimer += gameTime.ElapsedGameTime.TotalSeconds;
                if (AITimer > 0.6)
                {
                    SorcererStreetAudio.PlayMenuConfirm(Map);
                    if (!Confirm(ActiveTerrain))
                    {
                        RemoveFromPanelList(this);
                    }
                }
                return;
            }

            base.DoUpdate(gameTime);
            if (ActiveInputManager.InputConfirmPressed())
            {
                SorcererStreetAudio.PlayMenuConfirm(Map);
                Confirm(ActiveTerrain);
            }
            else if (ActiveInputManager.InputCancelPressed())
            {
                SorcererStreetAudio.PlayMenuCancel(Map);
                RemoveFromPanelList(this);
                Map.Camera3DOverride = null;
            }
        }

        public static long GetSpellMoveValue(SorcererStreetMap Map, SpellActivationContext SpellContext, int SpellCost)
        {
            int OwnerIndex = Map.ListPlayer.IndexOf(SpellContext.Terrain.PlayerOwner);
            long MoveValue = Convert.ToInt64(Math.Truncate(GetMoveValue(Map, OwnerIndex, SpellContext.Terrain, SpellContext.SecondaryTerrain, SpellContext, SpellCost)));
            if (SpellContext.Terrain.PlayerOwner.TeamIndex != SpellContext.SpellUser.TeamIndex)
            {
                return -MoveValue;
            }
            return MoveValue;
        }

        internal static double GetMoveValue(SorcererStreetMap Map, int OwnerIndex, TerrainSorcererStreet Source, TerrainSorcererStreet Destination, SpellActivationContext SpellContext = null,
            int SpellCost = 0)
        {
            long LandGain = GetLandValueChange(Map, Source, Destination);
            if (Destination.DefendingCreature == null)
            {
                return LandGain;
            }

            Player Owner = Source.PlayerOwner;
            Player Defender = Destination.PlayerOwner;
            CreatureCard Invader = Source.DefendingCreature;
            BattleForecast Trial = new BattleForecast(Map, Destination, OwnerIndex, Invader, SpellContext, SpellCost);
            List<Card> ListInvaderItem = Trial.GetItemChoices(Owner, Invader);
            List<Card> ListDefenderItem = Trial.GetItemChoices(Defender, Destination.DefendingCreature);
            long CaptureGain = LandGain - GetLandValueChange(Map, Destination, null);
            long DefeatValue = GetLandValueChange(Map, Source, null) - Invader.MagicCost;
            BattleForecast.ItemForecast Equipment = Trial.ChooseItem(ListInvaderItem, ListDefenderItem, true);
            double TotalGain = Convert.ToDouble(Equipment.InvaderLeavesBoard) * DefeatValue + Convert.ToDouble(Equipment.Captures) * CaptureGain;
            return TotalGain / BattleForecast.ItemSampleCount - Equipment.Cost;
        }

        private static long GetLandValueChange(SorcererStreetMap Map, TerrainSorcererStreet Source, TerrainSorcererStreet Destination)
        {
            int TeamIndex = Source.PlayerOwner.TeamIndex;
            Area SourceArea = Map.GetTerrainArea(Source);
            Area DestinationArea = null;
            int DestinationChain = 1;
            if (Destination != null)
            {
                DestinationArea = Map.GetTerrainArea(Destination);
            }

            long LandValueChange = -Convert.ToInt64(Source.CalculateValue(Map.GetTerrainChainLevel(Source)));
            foreach (TerrainSorcererStreet Territory in Map.ListSummonedCreature)
            {
                if (Territory == Source || Territory.PlayerOwner.TeamIndex != TeamIndex)
                {
                    continue;
                }

                Area TerritoryArea = Map.GetTerrainArea(Territory);
                int ChainChange = 0;
                if (Territory.TerrainTypeIndex == Source.TerrainTypeIndex && (TerritoryArea == null || TerritoryArea == SourceArea))
                {
                    ChainChange--;
                }
                if (Destination != null && Territory.TerrainTypeIndex == Destination.TerrainTypeIndex)
                {
                    if (TerritoryArea == null || TerritoryArea == DestinationArea)
                    {
                        ChainChange++;
                    }
                    if (DestinationArea == null || DestinationArea == TerritoryArea)
                    {
                        DestinationChain++;
                    }
                }

                if (ChainChange != 0)
                {
                    int OldChain = Map.GetTerrainChainLevel(Territory);
                    LandValueChange += Territory.CalculateValue(OldChain + ChainChange) - Territory.CalculateValue(OldChain);
                }
            }

            if (Destination != null)
            {
                LandValueChange += Destination.CalculateValue(DestinationChain);
            }
            return LandValueChange;
        }

        public override void DoRead(ByteReader BR)
        {
            ActivePlayerIndex = BR.ReadInt32();
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            SourceTerrain = Map.GetTerrain(new Vector3(BR.ReadFloat(), BR.ReadFloat(), BR.ReadFloat()));
            SourceCreature = SourceTerrain.DefendingCreature;
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendInt32(ActivePlayerIndex);
            BW.AppendFloat(SourceTerrain.WorldPosition.X);
            BW.AppendFloat(SourceTerrain.WorldPosition.Y);
            BW.AppendFloat(SourceTerrain.LayerIndex);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelCreatureMovement(Map);
        }
    }
}
