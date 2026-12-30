using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// One town a spell can take its user to outside an encounter: selecting the line casts the spell and travels there.
    /// </summary>
    public sealed class ActionPanelSpellTravelTown : ActionPanelLifeSimPlayer
    {
        private readonly CastableSpell SpellToCast;
        private readonly TownRecord DestinationTown;

        public ActionPanelSpellTravelTown(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, CastableSpell SpellToCast, TownRecord DestinationTown)
            : base("SpellTravelTown", Owner, MapManager, Panels, true)
        {
            this.SpellToCast = SpellToCast;
            this.DestinationTown = DestinationTown;
        }

        public override void OnSelect()
        {
            if (SpellToCast.CanCast() && SpellToCast.CanBeginCasting())
            {
                if (SpellToCast.GetTravelHours(DestinationTown) > 0d)
                {
                    SpellToCast.SpellUser.TimedActivity.Begin(new SpellTravelActivity(MapManager, SpellToCast, DestinationTown));
                }
                else
                {
                    SpellToCast.CastTravel(MapManager, DestinationTown);
                }
            }

            CloseMenus();
        }

        public override void DoUpdate(GameTime gameTime)
        {
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelSpellTravelTown(Owner, MapManager, ListActionMenuChoice, SpellToCast, DestinationTown);
        }

        public override string ToString()
        {
            double Hours = SpellToCast.GetTravelHours(DestinationTown);
            if (Hours <= 0d)
            {
                return DestinationTown.Name;
            }

            return DestinationTown.Name + "    " + WorldTimeText.GetText(Hours);
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
