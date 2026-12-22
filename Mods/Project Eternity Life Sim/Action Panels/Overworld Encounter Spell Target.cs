using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature the character has its spell act on now, as the one it casts its reaction spell at, or Decline (SpellTargetChoice).
    public sealed class ActionPanelOverworldEncounterSpellTarget : OverworldEncounterPanel
    {
        private readonly SpellTargetChoice Choice;

        public ActionPanelOverworldEncounterSpellTarget(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels,
            OverworldEncounter Encounter, PlayerCharacter Character)
            : base("OverworldEncounterSpellTarget", Owner, MapManager, Panels, Encounter, Character)
        {
            Choice = Encounter.GetSpellTargetChoice();
        }

        public override void OnSelect()
        {
            ActionMenuCursor = 0;
        }

        public override void DoUpdate(GameTime Time)
        {
            int LineCount = Choice.ListTarget.Count + 1;
            if (Choice != Encounter.GetSpellTargetChoice())
            {
                RemoveFromPanelList(this);
            }
            else if (Owner.CancelPressed())
            {
                RemoveFromPanelList(this);
                Encounter.CompleteSpellTargetChoice(Choice, null);
            }
            else if (ActiveInputManager.InputUpPressed())
            {
                ActionMenuCursor = (ActionMenuCursor + LineCount - 1) % LineCount;
                MapManager.sndSelection.Play();
            }
            else if (ActiveInputManager.InputDownPressed())
            {
                ActionMenuCursor = (ActionMenuCursor + 1) % LineCount;
                MapManager.sndSelection.Play();
            }
            else if (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed())
            {
                RemoveFromPanelList(this);
                PlayerCharacter ChosenTarget = null;
                if (ActionMenuCursor > 0)
                {
                    ChosenTarget = Choice.ListTarget[ActionMenuCursor - 1];
                }

                Encounter.CompleteSpellTargetChoice(Choice, ChosenTarget);
            }

            Owner.EndKeys();
        }

        public override void Draw(CustomSpriteBatch Batch)
        {
            TextHelper.DrawText(Batch, Choice.Prompt + " " + Choice.TargetingSpell.CastSpell.Name + " on:", new Vector2(40, 48), Color.LightGray);
            for (int L = 0; L <= Choice.ListTarget.Count; L++)
            {
                Color LineColor = Color.White;
                if (L == ActionMenuCursor)
                {
                    LineColor = Color.Yellow;
                }

                string Line = "Decline";
                if (L > 0)
                {
                    Line = Choice.ListTarget[L - 1].Name;
                }

                TextHelper.DrawText(Batch, Line, new Vector2(40, 76 + L * 24), LineColor);
            }
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterSpellTarget(Owner, MapManager, ListActionMenuChoice, Encounter, Character);
        }
    }
}
