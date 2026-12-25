using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Lets a player place a creature on any vacant land, or invade any land of an opponent.
    /// </summary>
    public sealed class ActionPanelSiegeTower : ActionPanelViewMap
    {
        private const string PanelName = "Siege Tower";
        private const int AIInvasionTargetCount = 3;
        private const double AIConfirmSeconds = 0.6;

        private readonly int ActivePlayerIndex;
        private readonly Player ActivePlayer;
        private readonly List<TerrainSorcererStreet> ListTarget;
        private TerrainSorcererStreet AITarget;
        private int AIHandIndex;
        private long AITargetValue;
        private double AITimer;

        public ActionPanelSiegeTower(SorcererStreetMap Map, int ActivePlayerIndex)
            : base(PanelName, Map, false)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            _ActiveInputManager = ActivePlayer.InputManager;
            ListTarget = new List<TerrainSorcererStreet>();
        }

        public override void OnSelect()
        {
            base.OnSelect();
            ListTarget.Clear();
            foreach (TerrainSorcererStreet BoardSquare in Map.GetBoardSquares())
            {
                if (IsTarget(BoardSquare))
                {
                    ListTarget.Add(BoardSquare);
                }
            }

            Map.ListHighlightedTerrain.Clear();
            Map.ListHighlightedTerrain.AddRange(ListTarget);
            if (ActivePlayer.IsAIControlled())
            {
                ChooseTargetForAI();
            }
        }

        private bool IsTarget(TerrainSorcererStreet BoardSquare)
        {
            if (!TerrainSorcererStreet.IsCreatureLand(Map.TerrainHolder.ListTerrainType[BoardSquare.TerrainTypeIndex]))
            {
                return false;
            }

            if (BoardSquare.DefendingCreature == null)
            {
                return true;
            }

            return BoardSquare.PlayerOwner.TeamIndex != ActivePlayer.TeamIndex && BoardSquare.CanBeInvadedBy(Map, ActivePlayer);
        }

        private void ChooseTargetForAI()
        {
            AITarget = null;
            AITargetValue = 0;
            List<TerrainSorcererStreet> ListInvasionTarget = new List<TerrainSorcererStreet>();
            foreach (TerrainSorcererStreet Target in ListTarget)
            {
                if (Target.DefendingCreature != null)
                {
                    ListInvasionTarget.Add(Target);
                    continue;
                }

                int HandIndex = ActionPanelCreatureCardSelectionPhase.GetBestSummonForAI(Map, ActivePlayer, Target, out long ClaimValue);
                KeepBestTargetForAI(Target, HandIndex, ClaimValue);
            }

            //Trying the battles takes time, so only the best lands of the opponents are considered.
            ListInvasionTarget.Sort(CompareLandValue);
            for (int T = 0; T < ListInvasionTarget.Count && T < AIInvasionTargetCount; T++)
            {
                int HandIndex = ActionPanelPayTollPhase.GetBestInvasionForAI(Map, ActivePlayerIndex, ListInvasionTarget[T], 0, null, out long InvasionGain);
                KeepBestTargetForAI(ListInvasionTarget[T], HandIndex, InvasionGain);
            }
        }

        private void KeepBestTargetForAI(TerrainSorcererStreet Target, int HandIndex, long TargetValue)
        {
            if (HandIndex < ActivePlayer.ListCardInHand.Count && (AITarget == null || TargetValue > AITargetValue))
            {
                AITarget = Target;
                AIHandIndex = HandIndex;
                AITargetValue = TargetValue;
            }
        }

        private static int CompareLandValue(TerrainSorcererStreet Land, TerrainSorcererStreet OtherLand)
        {
            return OtherLand.CurrentValue.CompareTo(Land.CurrentValue);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (ActivePlayer.IsAIControlled())
            {
                AdvanceAI(gameTime);
                return;
            }

            base.DoUpdate(gameTime);
            if (ActiveInputManager.InputConfirmPressed())
            {
                if (ListTarget.Contains(ActiveTerrain))
                {
                    SorcererStreetAudio.PlayMenuConfirm(Map);
                    OpenCreatureSelection(ActiveTerrain);
                }
            }
            else if (ActiveInputManager.InputCancelPressed())
            {
                SorcererStreetAudio.PlayMenuCancel(Map);
                Leave();
            }
        }

        private void AdvanceAI(GameTime gameTime)
        {
            if (AITarget == null)
            {
                Leave();
                return;
            }

            if (Camera != null && !MoveCursorToTerrain(gameTime, AITarget))
            {
                return;
            }

            AITimer += gameTime.ElapsedGameTime.TotalSeconds;
            if (AITimer >= AIConfirmSeconds)
            {
                SorcererStreetAudio.PlayMenuConfirm(Map);
                OpenCreatureSelection(AITarget);
            }
        }

        private void OpenCreatureSelection(TerrainSorcererStreet Target)
        {
            AddToPanelListAndSelect(new ActionPanelSiegeTowerCreature(Map, ActivePlayerIndex, Target, AIHandIndex));
        }

        private void Leave()
        {
            Map.ListHighlightedTerrain.Clear();
            RemoveFromPanelList(this);
            RestoreCamera();
            AddToPanelListAndSelect(new ActionPanelTerritoryMenuPhase(Map, ActivePlayerIndex, false));
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelSiegeTower(Map, ActivePlayerIndex);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            base.Draw(g);
            ActionPanelPlayerDefault.DrawPhase(g, Map, "Siege Tower");
        }

        public override string ToString()
        {
            return "Choose a vacant land to place a creature, or a land of an opponent to invade it.";
        }
    }
}
