using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// One option of a spell cast outside an encounter, such as the gemstone it lights: selecting the line casts the spell with it.
    /// </summary>
    public sealed class ActionPanelSpellCastOutsideEncounter : ActionPanelLifeSimPlayer
    {
        private readonly CastableSpell SpellToCast;

        public ActionPanelSpellCastOutsideEncounter(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, CastableSpell SpellToCast)
            : base("SpellCastOutsideEncounter", Owner, MapManager, Panels, true)
        {
            this.SpellToCast = SpellToCast;
        }

        public override void OnSelect()
        {
            if (SpellToCast.CanCast())
            {
                SpellToCast.CastOutsideEncounter();
            }

            RemoveAllSubActionPanels();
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
            return new ActionPanelSpellCastOutsideEncounter(Owner, MapManager, ListActionMenuChoice, SpellToCast);
        }

        public override string ToString()
        {
            return System.IO.Path.GetFileName(SpellToCast.Choice);
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
