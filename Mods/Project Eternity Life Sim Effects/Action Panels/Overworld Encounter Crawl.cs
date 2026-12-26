using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Chooses the destination of a Crawl, within the few feet the prone character can go, shown as a ring on the ground.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterCrawl : OverworldEncounterPanel
    {
        private readonly CharacterCapability Capability;
        private readonly int ActionCost;
        private bool HasDestination;

        public ActionPanelOverworldEncounterCrawl(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character,
            CharacterCapability Capability, int ActionCost)
            : base("OverworldEncounterCrawl", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Capability = Capability;
            this.ActionCost = ActionCost;
        }

        public override void OnSelect()
        {
            Encounter.Fight.LastResult = "Choose a destination within " + Character.Combat.GetCrawlFeet().ToString(CultureInfo.InvariantCulture) + " feet.";
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!IsCurrent())
            {
                RemoveFromPanelList(this);
                Owner.EndKeys();
                return;
            }

            Owner.Session.WatchFight(Character);
            MapManager.AddGroundRing(ActionPanelOverworldEncounter.GetRingCenter(Character), PracticeMath.ToUnits(Character.Combat.GetCrawlFeet()), 2f,
                new Color(120, 190, 255, 150));
            if (PointCursor())
            {
                HasDestination = true;
            }

            if (Owner.KeyPressed(Keys.Escape) || ActiveInputManager.InputCancelPressed())
            {
                RemoveFromPanelList(this);
            }
            else if (HasDestination && (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed()))
            {
                if (Encounter.UseCrawl(Character, Capability, GetCursorGroundForCharacter(), ActionCost))
                {
                    RemoveFromPanelList(this);
                }
            }

            Owner.EndKeys();
        }

        public override void Draw(CustomSpriteBatch g)
        {
            TextHelper.DrawText(g, Encounter.Fight.LastResult, new Vector2(40, 48), Color.LightGray);
            TextHelper.DrawText(g, "Point at a destination. Enter confirms; Escape returns.", new Vector2(40, 76), Color.LightGray);
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterCrawl(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability, ActionCost);
        }
    }
}
