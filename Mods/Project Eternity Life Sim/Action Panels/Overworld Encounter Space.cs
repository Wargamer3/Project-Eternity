using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The space the character goes to, as where its reaction teleports it or where it re-forms after dispersing, where the zone of its spell goes, or which way its spell
    // moves a creature, shown on the ground. Escape declines.
    public sealed class ActionPanelOverworldEncounterSpace : OverworldEncounterPanel
    {
        private bool HasSpace;
        private string SpaceError = "";

        public ActionPanelOverworldEncounterSpace(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character)
            : base("OverworldEncounterSpace", Owner, MapManager, Panels, Encounter, Character)
        {
        }

        public override void OnSelect()
        {
            HasSpace = false;
            SpaceError = string.Empty;
        }

        public override void DoUpdate(GameTime Time)
        {
            SpaceChoice Choice = Encounter.GetSpaceChoice();
            if (Choice == null || Choice.Chooser != Character)
            {
                RemoveFromPanelList(this);
            }
            else if (Owner.CancelPressed())
            {
                Encounter.DeclineSpace(Character);
                RemoveFromPanelList(this);
            }
            else
            {
                if (PointCursor())
                {
                    HasSpace = true;
                    SpaceError = string.Empty;
                }

                if (HasSpace && Choice.MovedSpell != null)
                {
                    EncounterSpellZoneOutlines.AddMoved(Choice.MovedSpell, GetCursorGroundForCharacter(), MapManager);
                }

                if (HasSpace && Choice.PointedAction != null)
                {
                    EncounterSpellZoneOutlines.AddAimed(Choice.PointedAction.GetArea(GetCursorGroundForCharacter()), MapManager);
                }

                if (HasSpace && Choice.MovedCreature != null)
                {
                    EncounterSpellZoneOutlines.AddMovement(Choice, GetCursorGroundForCharacter(), MapManager);
                }

                if (HasSpace && !PointerMiss && (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed()))
                {
                    if (!Encounter.ChooseSpace(Character, GetCursorGroundForCharacter()))
                    {
                        SpaceError = Encounter.Fight.LastResult;
                    }
                }
            }

            Owner.EndKeys();
        }

        public override void Draw(CustomSpriteBatch g)
        {
            SpaceChoice Choice = Encounter.GetSpaceChoice();
            if (Choice == null || Choice.Chooser != Character)
            {
                return;
            }

            TextHelper.DrawText(g, Choice.Prompt + " Enter confirms. Escape declines.", new Vector2(40, 48), Color.LightGray);
            if (!string.IsNullOrEmpty(SpaceError))
            {
                TextHelper.DrawText(g, SpaceError, new Vector2(40, 76), Color.LightGray);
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
            return new ActionPanelOverworldEncounterSpace(Owner, MapManager, ListActionMenuChoice, Encounter, Character);
        }
    }
}
