using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One Strike of the turn menu. Chosen, it asks for the hostile to strike.
    public sealed class ActionPanelOverworldEncounterStrike : OverworldEncounterPanel
    {
        private readonly EncounterStrikeVariant StrikeVariant;

        public ActionPanelOverworldEncounterStrike(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character,
            EncounterStrikeVariant StrikeVariant)
            : base("OverworldEncounterStrike", Owner, MapManager, Panels, Encounter, Character)
        {
            this.StrikeVariant = StrikeVariant;
        }

        public override void OnSelect()
        {
            if (IsCurrent())
            {
                AddToPanelListAndSelect(new ActionPanelOverworldEncounterStrikeTarget(Owner, MapManager, ListActionMenuChoice, Encounter, Character, StrikeVariant));
            }

            RemoveFromPanelList(this);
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
            return new ActionPanelOverworldEncounterStrike(Owner, MapManager, ListActionMenuChoice, Encounter, Character, StrikeVariant);
        }

        // What the Strike costs and does, for the bottom of the turn menu.
        public EncounterChoiceCard CreateCard()
        {
            return EncounterChoiceCard.CreateStrike(Encounter, Character, StrikeVariant.GetWeapon(Character), StrikeVariant.Choice, StrikeVariant.GetDescription(Character));
        }

        public override string ToString()
        {
            return StrikeVariant.GetName(Character);
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
