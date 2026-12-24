using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelSpellLanding : ActionPanelSorcererStreet
    {
        private const string PanelName = "Spell Landing";

        private int PlayerIndex;
        private bool Landed;

        public ActionPanelSpellLanding(SorcererStreetMap Map, int PlayerIndex)
            : base(PanelName, Map, false)
        {
            this.PlayerIndex = PlayerIndex;
        }

        public static ActionPanelSorcererStreet CreateArrival(SorcererStreetMap Map)
        {
            Map.HasPendingArrival = false;
            ActionPanelSpellLanding Landing = new ActionPanelSpellLanding(Map, Map.ActivePlayerIndex);
            if (Map.PendingArrivalAnimationPath.Length > 0 && Map.Content != null && !Map.IsServer)
            {
                return new ActionPanelShrineEventAnimation(Map, Map.ActivePlayerIndex, Map.PendingArrivalAnimationPath, Landing);
            }

            return Landing;
        }

        public override void OnSelect()
        {
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (Landed)
            {
                return;
            }

            TerrainSorcererStreet DestinationTerrain = Map.GetTerrain(Map.ListPlayer[PlayerIndex].GamePiece.Position);
            if (EnchantHelper.WaitsForVisitor(DestinationTerrain.Enchant))
            {
                EnchantHelper.ActivateLandEnchant(Map, DestinationTerrain, PlayerIndex);
                return;
            }

            Landed = true;
            RemoveFromPanelList(this);
            DestinationTerrain.OnReached(Map, PlayerIndex, 0);

            if (!Map.ListActionMenuChoice.HasMainPanel)
            {
                AddToPanelListAndSelect(new ActionPanelTerritoryMenuPhase(Map, PlayerIndex, false));
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }

        public override void DoRead(ByteReader BR)
        {
            PlayerIndex = BR.ReadInt32();
            Landed = BR.ReadBoolean();
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendInt32(PlayerIndex);
            BW.AppendBoolean(Landed);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelSpellLanding(Map, PlayerIndex);
        }
    }
}
