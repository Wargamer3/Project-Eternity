using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A line of the master's encounter menu that lets its minion act on its own with its uncommanded actions, such as a mature animal companion.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterMinionAct : OverworldEncounterPanel
    {
        private readonly ActionPanelOverworldEncounter EncounterMenu;
        private readonly PlayerCharacter Minion;

        public ActionPanelOverworldEncounterMinionAct(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character,
            ActionPanelOverworldEncounter EncounterMenu, PlayerCharacter Minion)
            : base("OverworldEncounterMinionAct", Owner, MapManager, Panels, Encounter, Character)
        {
            this.EncounterMenu = EncounterMenu;
            this.Minion = Minion;
        }

        public override void OnSelect()
        {
            RemoveFromPanelList(this);
            if (!IsCurrent())
            {
                return;
            }

            Encounter.LetMinionAct(Character);
            if (ListActionMenuChoice.HasMainPanel && ListActionMenuChoice.Last() == EncounterMenu)
            {
                EncounterMenu.OnSelect();
            }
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
            return new ActionPanelOverworldEncounterMinionAct(Owner, MapManager, ListActionMenuChoice, Encounter, Character, EncounterMenu, Minion);
        }

        public override string ToString()
        {
            return "Let " + Minion.Name + " Act";
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
