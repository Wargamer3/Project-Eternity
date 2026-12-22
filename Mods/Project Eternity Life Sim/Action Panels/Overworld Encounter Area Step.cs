using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class ActionPanelOverworldEncounterAreaStep : OverworldEncounterPanel
    {
        private bool HasDestination;
        private string StepError = "";

        internal ActionPanelOverworldEncounterAreaStep(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels,
            OverworldEncounter Encounter, PlayerCharacter Character)
            : base("OverworldEncounterAreaStep", Owner, MapManager, Panels, Encounter, Character)
        {
        }

        public override void OnSelect()
        {
            HasDestination = false;
            StepError = string.Empty;
        }

        public override void DoUpdate(GameTime Time)
        {
            AreaDamageStepChoice Choice = Encounter.GetAreaDamageStep();
            if (Choice == null || Choice.Impact.Target != Character)
            {
                RemoveFromPanelList(this);
            }
            else if (!Choice.Stepping)
            {
                if (Owner.CancelPressed())
                {
                    Encounter.DeclineAreaDamageStep(Character);
                    RemoveFromPanelList(this);
                }
                else
                {
                    if (PointCursor())
                    {
                        HasDestination = true;
                        StepError = string.Empty;
                    }
                    if (HasDestination && !PointerMiss && (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed()))
                    {
                        if (!Encounter.ChooseAreaDamageStep(Character, GetCursorGroundForCharacter()))
                        {
                            StepError = Encounter.Fight.LastResult;
                        }
                    }
                }
            }
            Owner.EndKeys();
        }

        public override void Draw(CustomSpriteBatch g)
        {
            AreaDamageStepChoice Choice = Encounter.GetAreaDamageStep();
            if (Choice == null || Choice.Impact.Target != Character)
            {
                return;
            }
            TextHelper.DrawText(g, Choice.ReactionName + "    " + Choice.Impact.Damage + " incoming damage", new Vector2(40, 48), Color.LightGray);
            if (Choice.Stepping)
            {
                TextHelper.DrawText(g, "Stepping...", new Vector2(40, 76), Color.LightGray);
                return;
            }
            TextHelper.DrawText(g, "Choose a Step destination. Enter confirms. Escape declines.", new Vector2(40, 76), Color.LightGray);
            if (!string.IsNullOrEmpty(StepError))
            {
                TextHelper.DrawText(g, StepError, new Vector2(40, 104), Color.LightGray);
                return;
            }
            if (HasDestination && !PointerMiss)
            {
                bool LeftArea = !Choice.DamageArea.InFrame(CombatFrame.FrameOf(Character)).Contains(GetCursorGroundForCharacter());
                string Reach = "Inside the area";
                if (LeftArea)
                {
                    Reach = "Outside the area";
                }
                TextHelper.DrawText(g, Reach + "    Resistance " + Choice.GetResistance(LeftArea), new Vector2(40, 104), Color.LightGray);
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
            return new ActionPanelOverworldEncounterAreaStep(Owner, MapManager, ListActionMenuChoice, Encounter, Character);
        }
    }
}
