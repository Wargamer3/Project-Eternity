using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>The territory command that moves a creature. The departure
    /// plays ES_001 on the land, the departure sound and the vanish action together. Once it is over the creature moves and falls from the sky onto its destination,
    /// with ES_002 under it, then the turn ends. A creature that invades arrives on the defender's land instead of landing, then its battle starts.</summary>
    public sealed class ActionPanelCreatureMoveAnimation : ActionPanelSorcererStreet
    {
        private int ActivePlayerIndex;
        private Player ActivePlayer;
        private TerrainSorcererStreet SourceTerritory;
        private TerrainSorcererStreet DestinationTerritory;
        private CreatureCard MovingCreature;
        private bool CreatureMoved;

        public ActionPanelCreatureMoveAnimation(SorcererStreetMap Map)
            : base("Creature Move Animation", Map, false)
        {
        }

        public ActionPanelCreatureMoveAnimation(SorcererStreetMap Map, int ActivePlayerIndex, TerrainSorcererStreet SourceTerritory, TerrainSorcererStreet DestinationTerritory)
            : this(Map)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            this.SourceTerritory = SourceTerritory;
            this.DestinationTerritory = DestinationTerritory;
            MovingCreature = SourceTerritory.DefendingCreature;
        }

        public override void OnSelect()
        {
            Map.LandEffects.StartEffect(SourceTerritory, LandEffectHelper.CardMovementAsset);
            Map.CreatureActions.StartAction(MovingCreature, new CreatureAction(CreatureAction.Animations.VanishFromLand));
            SorcererStreetAudio.PlayCreatureDeparture(Map);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            // The turn waits until every track of the departure is over. The departed creature stays hidden meanwhile.
            if (Map.CreatureActions.IsPlayingAction(MovingCreature) || Map.LandEffects.HasEffect(SourceTerritory) || Map.LandEffects.HasEffect(DestinationTerritory))
            {
                return;
            }

            if (!CreatureMoved)
            {
                CreatureMoved = true;
                if (DestinationTerritory.DefendingCreature != null)
                {
                    RemoveFromPanelList(this);
                }

                ActionPanelCreatureMovement.MoveTerritoryCreature(Map, ActivePlayer, SourceTerritory, DestinationTerritory);
                return;
            }

            RemoveFromPanelList(this);
            Map.EndPlayerPhase();
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }

        public override void DoRead(ByteReader BR)
        {
            ActivePlayerIndex = BR.ReadInt32();
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            SourceTerritory = Map.ReadTerritory(BR);
            DestinationTerritory = Map.ReadTerritory(BR);
            CreatureMoved = BR.ReadBoolean();
            MovingCreature = SourceTerritory.DefendingCreature;
            if (CreatureMoved)
            {
                MovingCreature = DestinationTerritory.DefendingCreature;
            }
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendInt32(ActivePlayerIndex);
            Map.WriteTerritory(BW, SourceTerritory);
            Map.WriteTerritory(BW, DestinationTerritory);
            BW.AppendBoolean(CreatureMoved);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelCreatureMoveAnimation(Map);
        }
    }
}
