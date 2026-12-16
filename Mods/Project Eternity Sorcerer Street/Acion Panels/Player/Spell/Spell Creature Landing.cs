using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Holds the turn after a spell moved a creature until it has landed.</summary>
    public sealed class ActionPanelSpellCreatureLanding : ActionPanelSorcererStreet
    {
        private TerrainSorcererStreet LandingTerritory;
        private CreatureCard LandingCreature;

        public ActionPanelSpellCreatureLanding(SorcererStreetMap Map)
            : base("Spell Creature Landing", Map, false)
        {
        }

        public ActionPanelSpellCreatureLanding(SorcererStreetMap Map, TerrainSorcererStreet LandingTerritory)
            : this(Map)
        {
            this.LandingTerritory = LandingTerritory;
            LandingCreature = LandingTerritory.DefendingCreature;
        }

        public override void OnSelect()
        {
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (Map.CreatureActions.IsPlayingAction(LandingCreature) || Map.LandEffects.HasEffect(LandingTerritory))
            {
                return;
            }

            RemoveFromPanelList(this);
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }

        public override void DoRead(ByteReader BR)
        {
            LandingTerritory = Map.ReadTerritory(BR);
            LandingCreature = LandingTerritory.DefendingCreature;
        }

        public override void DoWrite(ByteWriter BW)
        {
            Map.WriteTerritory(BW, LandingTerritory);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelSpellCreatureLanding(Map);
        }
    }
}
