using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One of the spells another one can duplicate: selecting the line goes on to its own options and targets.
    public sealed class ActionPanelOverworldEncounterDuplicateSpell : OverworldEncounterPanel
    {
        private readonly SpellCastMenu CastMenu;
        private readonly CastableSpell DuplicatingSpell;
        private readonly Spell OfferedSpell;

        public ActionPanelOverworldEncounterDuplicateSpell(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character,
            SpellCastMenu CastMenu, CastableSpell DuplicatingSpell, Spell OfferedSpell)
            : base("OverworldEncounterDuplicateSpell", Owner, MapManager, Panels, Encounter, Character)
        {
            this.CastMenu = CastMenu;
            this.DuplicatingSpell = DuplicatingSpell;
            this.OfferedSpell = OfferedSpell;
        }

        public override void OnSelect()
        {
            RemoveFromPanelList(this);
            CastMenu.Open(DuplicatingSpell.GetDuplication().CreateDuplicate(DuplicatingSpell, OfferedSpell));
        }

        public override void DoUpdate(GameTime gameTime)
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
            return new ActionPanelOverworldEncounterDuplicateSpell(Owner, MapManager, ListActionMenuChoice, Encounter, Character, CastMenu, DuplicatingSpell, OfferedSpell);
        }

        public override string ToString()
        {
            return OfferedSpell.Name;
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
