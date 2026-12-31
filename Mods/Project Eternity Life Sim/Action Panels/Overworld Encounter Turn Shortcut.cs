using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A line of the choice of what the wheel of a character holds in its turn: what it is, after the slice it already has.
    public sealed class ActionPanelOverworldEncounterTurnShortcut : OverworldEncounterPanel
    {
        // From the top, clockwise.
        private static readonly string[] ArraySliceName = new string[] { "Up", "Up right", "Right", "Down right", "Down", "Down left", "Left", "Up left" };

        private readonly TurnShortcut OfferedShortcut;

        public ActionPanelOverworldEncounterTurnShortcut(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter,
            PlayerCharacter Character, TurnShortcut OfferedShortcut)
            : base("OverworldEncounterTurnShortcut", Owner, MapManager, Panels, Encounter, Character)
        {
            this.OfferedShortcut = OfferedShortcut;
        }

        public override void OnSelect()
        {
            RemoveFromPanelList(this);
        }

        public override void DoUpdate(GameTime gameTime)
        {
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }

        public override string ToString()
        {
            int Slot = Character.TurnShortcuts.GetSlot(OfferedShortcut.Key);
            if (Slot < 0)
            {
                return OfferedShortcut.Name;
            }

            return "[" + ArraySliceName[Slot] + "] " + OfferedShortcut.Name;
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterTurnShortcut(Owner, MapManager, ListActionMenuChoice, Encounter, Character, OfferedShortcut);
        }
    }
}
