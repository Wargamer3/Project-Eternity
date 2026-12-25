using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelChooseTerritory : ActionPanelViewMap
    {
        private const string PanelName = "ChooseTerritory";

        private int ActivePlayerIndex;
        private Player ActivePlayer;
        private bool AllTerritory;
        private TerrainSorcererStreet AISource;
        private TerrainSorcererStreet AIDestination;
        private int AIMenuIndex = -1;
        private int AIUpgradeLevel;
        private string AIElement = "";
        private CreatureCard AIReplacement;
        private SpellActivationContext AISelectedSpellContext;
        private double AITimer;
        private bool AIConfirmed;

        public ActionPanelChooseTerritory(SorcererStreetMap Map)
            : base(PanelName, Map, false)
        {
        }

        public ActionPanelChooseTerritory(SorcererStreetMap Map, int ActivePlayerIndex, bool AllTerritory)
            : base(PanelName, Map, false)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            this.AllTerritory = AllTerritory;
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
        }

        public override void OnSelect()
        {
            base.OnSelect();
            HighlightAccessibleTerritories(Map, ActivePlayer, AllTerritory);
        }

        public static void HighlightAccessibleTerritories(SorcererStreetMap Map, Player ActivePlayer, bool AllTerritory)
        {
            Map.ListHighlightedTerrain.Clear();
            foreach (TerrainSorcererStreet Territory in GetAllAccessibleTerritories(Map, ActivePlayer, AllTerritory))
            {
                if (Territory.DefendingCreature != null && Territory.TerrainTypeIndex != 0 && Territory.PlayerOwner == ActivePlayer)
                {
                    Map.ListHighlightedTerrain.Add(Territory);
                }
            }
        }

        public void SetAITerritoryLevelUp(TerrainSorcererStreet Source, int UpgradeLevel)
        {
            AISource = Source;
            AIMenuIndex = 0;
            AIUpgradeLevel = UpgradeLevel;
        }

        public void SetAITerrainChange(TerrainSorcererStreet Source, string Element)
        {
            AISource = Source;
            AIMenuIndex = 1;
            AIElement = Element;
        }

        public void SetAICreatureMovement(TerrainSorcererStreet Source, TerrainSorcererStreet Destination)
        {
            AISource = Source;
            AIMenuIndex = 2;
            AIDestination = Destination;
        }

        public void SetAICreatureExchange(TerrainSorcererStreet Source, CreatureCard Replacement)
        {
            AISource = Source;
            AIMenuIndex = 3;
            AIReplacement = Replacement;
        }

        public void SetAITerritoryAbility(TerrainSorcererStreet Source, SpellActivationContext AISelectedSpellContext)
        {
            AISource = Source;
            AIMenuIndex = 4;
            this.AISelectedSpellContext = AISelectedSpellContext;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (AISource != null && ActivePlayer.IsAIControlled())
            {
                if (AIConfirmed)
                {
                    RemoveFromPanelList(this);
                    RestoreCamera();
                    return;
                }

                if (Camera == null)
                {
                    ActiveTerrain = AISource;
                }
                else
                {
                    if (!MoveCursorToTerrain(gameTime, AISource))
                    {
                        return;
                    }
                }

                AITimer += gameTime.ElapsedGameTime.TotalSeconds;
                if (AITimer > 0.6)
                {
                    SorcererStreetAudio.PlayMenuConfirm(Map);
                    ConfirmActiveTerrain();
                    AIConfirmed = true;
                }
                return;
            }

            base.DoUpdate(gameTime);

            if (ActiveInputManager.InputConfirmPressed())
            {
                SorcererStreetAudio.PlayMenuConfirm(Map);
                ConfirmActiveTerrain();
            }
            else if (ActiveInputManager.InputCancelPressed())
            {
                SorcererStreetAudio.PlayMenuCancel(Map);
                RemoveFromPanelList(this);
                RestoreCamera();
            }
        }

        public static List<TerrainSorcererStreet> GetAllAccessibleTerritories(SorcererStreetMap Map, Player ActivePlayer, bool AllTerritory)
        {
            List<TerrainSorcererStreet> ListReachedTerritory = Map.ListPassedTerrain;
            if (AllTerritory)
            {
                ListReachedTerritory = ActivePlayer.ListSummonedCreature;
            }

            List<TerrainSorcererStreet> ListAccessibleTerritory = new List<TerrainSorcererStreet>();
            foreach (TerrainSorcererStreet ReachedTerritory in ListReachedTerritory)
            {
                if (ReachedTerritory.DefendingCreature != null && !ReachedTerritory.DefendingCreature.IsFatigued)
                {
                    ListAccessibleTerritory.Add(ReachedTerritory);
                }
            }

            return ListAccessibleTerritory;
        }

        private void ConfirmActiveTerrain()
        {
            if (ActiveTerrain != null && ActiveTerrain.DefendingCreature != null && ActiveTerrain.TerrainTypeIndex != 0 && ((AllTerritory && ActivePlayer.ListSummonedCreature.Contains(ActiveTerrain))
                || Map.ListPassedTerrain.Contains(ActiveTerrain)))
            {
                ActionPanelTerritoryActions Actions = new ActionPanelTerritoryActions(Map, ActivePlayerIndex, ActiveTerrain);
                if (AIMenuIndex >= 0)
                {
                    Actions.SetAITerritoryAction(AIMenuIndex, AIDestination, AIUpgradeLevel, AIElement, AIReplacement, AISelectedSpellContext);
                }
                AddToPanelListAndSelect(Actions);
            }
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelChooseTerritory(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            base.Draw(g);
        }

        public override string ToString()
        {
            if (Map.HasFatigueRule)
            {
                return "You can level up any of your lands and change terrain, unless their creature is fatigued. When you use this command, your turn will end.";
            }

            return "You can level up your land you've passed through and change terrain. When you use this command, your turn will end.";
        }
    }
}
