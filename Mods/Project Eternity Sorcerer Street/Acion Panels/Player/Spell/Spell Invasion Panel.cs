using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>The panel that starts that invasion and hands off to the battle.</summary>
    public sealed class ActionPanelSpellInvasion : ActionPanelSorcererStreet
    {
        private readonly SpellInvasion Invasion;

        public ActionPanelSpellInvasion(SorcererStreetMap Map, SpellInvasion Invasion)
            : base("Spell Invasion", Map, false)
        {
            this.Invasion = Invasion;
        }
        public override void OnSelect()
        {
        }
        public override void DoUpdate(GameTime gameTime)
        {
            Map.BeginSpellInvasion(Invasion);
            RemoveFromPanelList(this);
            AddToPanelListAndSelect(new ActionPanelBattleIntroPhase(Map, Map.ListPlayer.IndexOf(Invasion.Owner), Invasion.Invader));
        }
        public override void Draw(CustomSpriteBatch g)
        {
        }
        public override void DoRead(ByteReader BR)
        {
            throw new NotSupportedException("Spell invasions are local-only.");
        }
        public override void DoWrite(ByteWriter BW)
        {
            throw new NotSupportedException("Spell invasions are local-only.");
        }
        protected override ActionPanel Copy()
        {
            return new ActionPanelSpellInvasion(Map, Invasion);
        }
    }
}
