using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Units;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.DeathmatchMapScreen
{
    public class ActionPanelAIMoveBehavior : ActionPanelDeathmatch
    {
        private const string PanelName = "AI Move Behavior";

        private Squad ActiveSquad;
        private int ActivePlayerIndex;
        private int ActiveSquadIndex;

        private int AITimer;
        private const int AITimerBase = 20;
        private const int AITimerBaseHalf = 10;
        private Vector3 AICursorNextPosition;
        private List<MovementAlgorithmTile> ListMovement;
        private List<MovementAlgorithmTile> ListMVChoice;
        private List<Vector3> ListMVHoverPoints;
        private ActionPanel NextPanel;

        public ActionPanelAIMoveBehavior(DeathmatchMap Map)
            : base(PanelName, Map)
        {
            ListMovement = new List<MovementAlgorithmTile>();
            ListMVChoice = new List<MovementAlgorithmTile>();
            ListMVHoverPoints = new List<Vector3>();
        }

        public ActionPanelAIMoveBehavior(DeathmatchMap Map,  int ActivePlayerIndex, int ActiveSquadIndex,
            List<MovementAlgorithmTile> ListMovement, List<MovementAlgorithmTile> ListMVChoice, ActionPanel NextPanel = null)
            : base(PanelName, Map)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            this.ActiveSquadIndex = ActiveSquadIndex;
            this.ListMovement = ListMovement;
            this.ListMVChoice = ListMVChoice;
            this.NextPanel = NextPanel;

            AICursorNextPosition = Map.GetCenterWorldPosition(ListMovement[ListMovement.Count - 1]);

            ActiveSquad = Map.ListPlayer[ActivePlayerIndex].ListSquad[ActiveSquadIndex];
            Map.CursorPosition = Map.GetCenterWorldPosition(Map.GetTerrain(ActiveSquad.Position));
            Map.CursorPositionVisible = Map.CursorPosition;

            ListMVHoverPoints = new List<Vector3>();
            foreach (MovementAlgorithmTile ActiveTile in ListMovement)
            {
                ListMVHoverPoints.Add(ActiveTile.WorldPosition);
            }
        }

        public override void OnSelect()
        {
            AITimer = AITimerBase;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            Map.LayerManager.AddDrawablePoints(ListMVChoice, Color.FromNonPremultiplied(0, 128, 0, 190));
            Map.LayerManager.AddDrawablePath(ListMovement);

            if (AITimer >= 0)
            {
                AITimer--;
            }
            if (Map.GetMapAtPosition(Map.CursorPosition) != Map.GetMapAtPosition(AICursorNextPosition))
            {
                //There is nothing to cross between two platforms.
                if (AITimer == AITimerBaseHalf)
                {
                    Map.CursorPosition = AICursorNextPosition;
                    Map.CursorPositionVisible = Map.CursorPosition;
                }
            }
            else if (Map.CursorPosition.X != AICursorNextPosition.X || Map.CursorPosition.Y != AICursorNextPosition.Y)
            {
                if (AITimer == AITimerBaseHalf)
                {
                    if (Map.CursorPosition.Y < AICursorNextPosition.Y)
                        Map.CursorPosition.Y += Map.TileSize.Y;
                    else if (Map.CursorPosition.Y > AICursorNextPosition.Y)
                        Map.CursorPosition.Y -= Map.TileSize.Y;
                    else if (Map.CursorPosition.X < AICursorNextPosition.X)
                        Map.CursorPosition.X += Map.TileSize.X;
                    else if (Map.CursorPosition.X > AICursorNextPosition.X)
                        Map.CursorPosition.X -= Map.TileSize.X;
                    else
                        AITimer = -1;
                }
                else if (AITimer == 0)
                {
                    AITimer = AITimerBase;
                    if (Map.CursorPosition.X < AICursorNextPosition.X)
                        Map.CursorPosition.X += Map.TileSize.X;
                    else if (Map.CursorPosition.X > AICursorNextPosition.X)
                        Map.CursorPosition.X -= Map.TileSize.X;
                }
            }
            else
            {
                //Movement initialisation.
                Map.MovementAnimation.Add(ActiveSquad, ActiveSquad.Position, ListMVHoverPoints, true);

                //Move the Unit to the cursor position
                Map.CursorPosition = AICursorNextPosition;
                ActiveSquad.SetPosition(Map.CursorPosition);

                Map.CursorPositionVisible = Map.CursorPosition;

                Map.FinalizeMovement(ActiveSquad, (int)Map.GetTerrain(ActiveSquad.Position).MovementCost, ListMVHoverPoints);

                ActiveSquad.EndTurn();

                RemoveFromPanelList(this);
                if (NextPanel != null)
                {
                    AddToPanelListAndSelect(NextPanel);
                }

                AITimer = AITimerBase;
            }
        }

        public override void DoRead(ByteReader BR)
        {
            ActivePlayerIndex = BR.ReadInt32();
            ActiveSquadIndex = BR.ReadInt32();
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendInt32(ActivePlayerIndex);
            BW.AppendInt32(ActiveSquadIndex);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelAIMoveBehavior(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
