using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Units;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Attacks;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.GameScreens.BattleMapScreen;
using static ProjectEternity.GameScreens.BattleMapScreen.BattleMap;

namespace ProjectEternity.GameScreens.DeathmatchMapScreen
{
    public class ActionPanelAttackMAPDirection : ActionPanelDeathmatch
    {
        private const string PanelName = "AttackMAPDirection";

        private Squad ActiveSquad;
        private int ActivePlayerIndex;
        private int ActiveSquadIndex;
        private List<Vector3> ListMVHoverPoints;
        private Attack CurrentAttack;
        public List<MovementAlgorithmTile> ListAttackTerrain;

        public ActionPanelAttackMAPDirection(DeathmatchMap Map)
            : base(PanelName, Map)
        {
        }

        public ActionPanelAttackMAPDirection(DeathmatchMap Map, int ActivePlayerIndex, int ActiveSquadIndex, List<Vector3> ListMVHoverPoints)
            : base(PanelName, Map)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            this.ActiveSquadIndex = ActiveSquadIndex;
            this.ListMVHoverPoints = ListMVHoverPoints;
            ListAttackTerrain = new List<MovementAlgorithmTile>();

            ActiveSquad = Map.ListPlayer[ActivePlayerIndex].ListSquad[ActiveSquadIndex];
            CurrentAttack = ActiveSquad.CurrentLeader.CurrentAttack;
        }

        public override void OnSelect()
        {
            Map.BattleMenuOffenseFormationChoice = FormationChoices.ALL;
            AimDown();
        }

        public override void DoUpdate(GameTime gameTime)
        {
            #region Directions

            if (InputHelper.InputUpPressed())
            {
                AimUp();
            }
            else if (InputHelper.InputDownPressed())
            {
                AimDown();
            }
            else if (InputHelper.InputLeftPressed())
            {
                AimLeft();
            }
            else if (InputHelper.InputRightPressed())
            {
                AimRight();
            }

            #endregion

            else if (InputHelper.InputConfirmPressed() || MouseHelper.InputLeftButtonReleased())
            {
                Map.SelectMAPEnemies(ActivePlayerIndex, ActiveSquadIndex, ListMVHoverPoints, ListAttackTerrain);
                Map.sndConfirm.Play();

            }

            Map.LayerManager.AddDrawablePoints(ListAttackTerrain, Color.FromNonPremultiplied(255, 0, 0, 190));
        }

        private void AddAttackTerrain(List<Vector3> ListTargetGridPosition)
        {
            foreach (Vector3 TargetGridPosition in ListTargetGridPosition)
            {
                Terrain TargetTerrain = Map.GetTerrainAtGridPosition((int)TargetGridPosition.X, (int)TargetGridPosition.Y, (int)TargetGridPosition.Z);
                if (TargetTerrain != null)
                {
                    ListAttackTerrain.Add(TargetTerrain);
                }
            }
        }

        private void AimUp()
        {
            Map.CursorPosition.X = ActiveSquad.X;
            Map.CursorPosition.Y = ActiveSquad.Y - Map.TileSize.Y;

            ListAttackTerrain.Clear();
            AddAttackTerrain(CurrentAttack.MAPAttributes.GetTargetsDirectionalUp(Map.ConvertToGridPosition(ActiveSquad.Position)));
        }

        private void AimDown()
        {
            Map.CursorPosition.X = ActiveSquad.X;
            Map.CursorPosition.Y = ActiveSquad.Y + Map.TileSize.Y;

            ListAttackTerrain.Clear();
            AddAttackTerrain(CurrentAttack.MAPAttributes.GetTargetsDirectionalDown(Map.ConvertToGridPosition(ActiveSquad.Position)));
        }

        private void AimLeft()
        {
            Map.CursorPosition.X = ActiveSquad.X - Map.TileSize.X;
            Map.CursorPosition.Y = ActiveSquad.Y;

            ListAttackTerrain.Clear();
            AddAttackTerrain(CurrentAttack.MAPAttributes.GetTargetsDirectionalLeft(Map.ConvertToGridPosition(ActiveSquad.Position)));
        }

        private void AimRight()
        {
            Map.CursorPosition.X = ActiveSquad.X + Map.TileSize.X;
            Map.CursorPosition.Y = ActiveSquad.Y;

            ListAttackTerrain.Clear();
            AddAttackTerrain(CurrentAttack.MAPAttributes.GetTargetsDirectionalRight(Map.ConvertToGridPosition(ActiveSquad.Position)));
        }

        public override void DoRead(ByteReader BR)
        {
            ActivePlayerIndex = BR.ReadInt32();
            ActiveSquadIndex = BR.ReadInt32();
            ActiveSquad = Map.ListPlayer[ActivePlayerIndex].ListSquad[ActiveSquadIndex];
            string ActiveSquadAttackName = BR.ReadString();
            if (!string.IsNullOrEmpty(ActiveSquadAttackName))
            {
                foreach (Attack ActiveAttack in ActiveSquad.CurrentLeader.ListAttack)
                {
                    if (ActiveAttack.ItemName == ActiveSquadAttackName)
                    {
                        ActiveSquad.CurrentLeader.CurrentAttack = ActiveAttack;
                        break;
                    }
                }
            }
            int AttackChoiceCount = BR.ReadInt32();
            ListAttackTerrain = new List<MovementAlgorithmTile>(AttackChoiceCount);
            for (int A = 0; A < AttackChoiceCount; ++A)
            {
                ListAttackTerrain.Add(Map.GetTerrainAtGridPosition(BR.ReadInt32(), BR.ReadInt32(), BR.ReadInt32()));
            }

            CurrentAttack = ActiveSquad.CurrentLeader.CurrentAttack;
            Map.BattleMenuOffenseFormationChoice = FormationChoices.ALL;
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendInt32(ActivePlayerIndex);
            BW.AppendInt32(ActiveSquadIndex);
            BW.AppendString(ActiveSquad.CurrentLeader.ItemName);
            BW.AppendInt32(ListAttackTerrain.Count);

            for (int A = 0; A < ListAttackTerrain.Count; ++A)
            {
                Vector3 AttackGridPosition = Map.GetGridPosition(ListAttackTerrain[A]);
                BW.AppendInt32((int)AttackGridPosition.X);
                BW.AppendInt32((int)AttackGridPosition.Y);
                BW.AppendInt32((int)AttackGridPosition.Z);
            }
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelAttackMAPDirection(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
