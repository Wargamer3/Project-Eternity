using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature the character casts its reaction spell at, or Decline.
    public sealed class ActionPanelOverworldEncounterReactionTarget : OverworldEncounterPanel
    {
        private readonly ReactionTargetChoice Choice;

        public ActionPanelOverworldEncounterReactionTarget(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels,
            OverworldEncounter Encounter, PlayerCharacter Character)
            : base("OverworldEncounterReactionTarget", Owner, MapManager, Panels, Encounter, Character)
        {
            Choice = Encounter.GetReactionTargetChoice();
        }

        public override void OnSelect()
        {
            ActionMenuCursor = 0;
        }

        public override void DoUpdate(GameTime Time)
        {
            int LineCount = Choice.ListReactionTarget.Count + 1;
            if (Choice != Encounter.GetReactionTargetChoice())
            {
                RemoveFromPanelList(this);
            }
            else if (Owner.CancelPressed())
            {
                RemoveFromPanelList(this);
                Encounter.CompleteReactionTargetChoice(Choice, null);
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
                    ChosenTarget = Choice.ListReactionTarget[ActionMenuCursor - 1];
                }

                Encounter.CompleteReactionTargetChoice(Choice, ChosenTarget);
            }

            Owner.EndKeys();
        }

        public override void Draw(CustomSpriteBatch Batch)
        {
            TextHelper.DrawText(Batch, Choice.Prompt + " " + Choice.ReactionSpell.CastSpell.Name + " on:", new Vector2(40, 48), Color.LightGray);
            for (int L = 0; L <= Choice.ListReactionTarget.Count; L++)
            {
                Color LineColor = Color.White;
                if (L == ActionMenuCursor)
                {
                    LineColor = Color.Yellow;
                }

                string Line = "Decline";
                if (L > 0)
                {
                    Line = Choice.ListReactionTarget[L - 1].Name;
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
            return new ActionPanelOverworldEncounterReactionTarget(Owner, MapManager, ListActionMenuChoice, Encounter, Character);
        }
    }
}
