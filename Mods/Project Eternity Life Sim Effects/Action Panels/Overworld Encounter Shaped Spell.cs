using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// One spell an action that shapes it can cast, as a blow that delivers it. Selecting the line goes on to the second spell of an action that delivers two, then to the target.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterShapedSpell : OverworldEncounterPanel
    {
        private readonly CharacterCapability Capability;
        private readonly ShapedSpellChoice Choice;
        // Where the second spell comes from. Null once it is chosen, and for an action that delivers one.
        private readonly ShapedSpellChoices SecondSpells;
        private readonly int ActionCost;

        public ActionPanelOverworldEncounterShapedSpell(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character,
            CharacterCapability Capability, ShapedSpellChoice Choice, ShapedSpellChoices SecondSpells, int ActionCost)
            : base("OverworldEncounterShapedSpell", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Capability = Capability;
            this.Choice = Choice;
            this.SecondSpells = SecondSpells;
            this.ActionCost = ActionCost;
        }

        public override void OnSelect()
        {
            RemoveFromPanelList(this);
            if (SecondSpells != null)
            {
                OpenSecondSpells();
                return;
            }

            AddToPanelListAndSelect(ActionPanelOverworldEncounterSpellTargets.CreateTargetPanel(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability, Choice.ShapedSpell,
                Choice.ActionsSpent, ActionCost));
        }

        private void OpenSecondSpells()
        {
            List<ActionPanel> ListSpellPanel = new List<ActionPanel>();
            foreach (ShapedSpellChoice JoinedChoice in SecondSpells.GetJoinedChoices(Choice))
            {
                ListSpellPanel.Add(new ActionPanelOverworldEncounterShapedSpell(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability, JoinedChoice, null, ActionCost));
            }

            AddToPanelListAndSelect(new ActionPanelOverworldEncounterChoice(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Choice.GetText() + "    Choose the second spell",
                ListSpellPanel));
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
            return new ActionPanelOverworldEncounterShapedSpell(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability, Choice, SecondSpells, ActionCost);
        }

        public override string ToString()
        {
            CastableSpell JoinedSpell = Choice.ShapedSpell.Opening.JoinedSpell;
            if (JoinedSpell != null)
            {
                return new ShapedSpellChoice(JoinedSpell, Choice.ShapedSpell.Opening.JoinedActions).GetText();
            }

            return Choice.GetText();
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
