using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Shows each area on the board while the player chooses one of them for a spell.
    /// </summary>
    public abstract class ActionPanelSpellAreaChoice : ActionPanelSpellChoice
    {
        private readonly SpellActivationContext SpellContext;
        private readonly List<Area> ListTargetArea;
        private Camera3D AreaCamera;
        private Camera3D PreviousCamera;
        private Vector3 CameraOffset;
        private Matrix BoardProjection;

        protected ActionPanelSpellAreaChoice(SorcererStreetMap Map, SpellActivationContext SpellContext, List<Area> ListTargetArea)
            : base(Map, SpellContext.SpellUser, "Select an area", ListTargetArea.Count)
        {
            this.SpellContext = SpellContext;
            this.ListTargetArea = ListTargetArea;
        }

        public override void OnSelect()
        {
            if (AreaCamera == null && Map.Camera3D != null)
            {
                PreviousCamera = Map.Camera3DOverride;
                Camera3D BoardCamera = Map.Camera3D;
                if (PreviousCamera != null)
                {
                    BoardCamera = PreviousCamera;
                }

                CameraOffset = BoardCamera.CameraPosition3D - BoardCamera.LookAtTarget;
                AreaCamera = new DefaultCamera(GameScreen.GraphicsDevice);
                BoardProjection = BoardCamera.Projection;
                AreaCamera.CameraRotation = BoardCamera.CameraRotation;
                Map.Camera3DOverride = AreaCamera;
            }

            ShowArea();
        }

        public override void DoUpdate(GameTime GameTime)
        {
            int PreviousArea = ActionMenuCursor;
            base.DoUpdate(GameTime);
            if (ActionMenuCursor != PreviousArea)
            {
                ShowArea();
            }
        }

        private void ShowArea()
        {
            Area HighlightedArea = ListTargetArea[ActionMenuCursor];
            Map.ListHighlightedTerrain.Clear();
            Map.ListHighlightedTerrain.AddRange(HighlightedArea.ListTerrainInArea);
            if (AreaCamera != null)
            {
                Vector3 Minimum = HighlightedArea.ListTerrainInArea[0].WorldPosition;
                Vector3 Maximum = Minimum;
                foreach (TerrainSorcererStreet Territory in HighlightedArea.ListTerrainInArea)
                {
                    Minimum = Vector3.Min(Minimum, Territory.WorldPosition);
                    Maximum = Vector3.Max(Maximum, Territory.WorldPosition);
                }

                Vector3 Center = (Minimum + Maximum) / 2;
                AreaCamera.LookAtTarget = new Vector3(Center.X, Center.Z, Center.Y);
                float CameraDistance = MathHelper.Max(CameraOffset.Length(), Vector3.Distance(Minimum, Maximum) * 1.5f);
                AreaCamera.CameraPosition3D = AreaCamera.LookAtTarget + Vector3.Normalize(CameraOffset) * CameraDistance;
                AreaCamera.View = Matrix.CreateLookAt(AreaCamera.CameraPosition3D, AreaCamera.LookAtTarget, Vector3.Up);
                AreaCamera.Projection = Map.GetProjectionAtDistance(BoardProjection, CameraDistance / CameraOffset.Length());
            }
        }

        protected override int GetPreferredChoiceIndex()
        {
            SpellActivationContext PlannedSpell = Map.PendingAISpellContext;
            if (PlannedSpell != null)
            {
                return ListTargetArea.IndexOf(PlannedSpell.TargetArea);
            }

            return 0;
        }

        protected override string GetChoiceLabel(int ChoiceIndex)
        {
            return ListTargetArea[ChoiceIndex].Name;
        }

        protected SpellActivationContext CreateAreaSpellContext(int ChoiceIndex)
        {
            SpellActivationContext AreaSpellContext = new SpellActivationContext(SpellContext);
            AreaSpellContext.TargetArea = ListTargetArea[ChoiceIndex];
            return AreaSpellContext;
        }

        protected override void OnCancelPanel()
        {
            RestoreBoardView();
            base.OnCancelPanel();
        }

        protected void RestoreBoardView()
        {
            Map.ListHighlightedTerrain.Clear();
            if (AreaCamera != null && Map.Camera3DOverride == AreaCamera)
            {
                Map.Camera3DOverride = PreviousCamera;
            }
        }
    }
}
