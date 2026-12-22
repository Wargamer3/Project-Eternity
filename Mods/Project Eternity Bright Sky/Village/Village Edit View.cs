using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the party's building shows over the village (DrawEditCursorParts, DrawEditCursor): the part on the cursor in blue where it can stand and in
    /// red where it cannot, the tools, the river's square, a part that leaves and the stars around one that comes.
    /// </summary>
    public class VillageEditView
    {
        private const string DigMotion = "掘り";
        private const string CleanMotion = "かたづけ";
        private const string PaintMotion = "塗り";
        private const string BrushNode = "hake_1";
        private const float ToolScale = 6f;
        private const float ToolMotionRate = -1f;
        private const int RestartMotion = 6;

        /// <summary>
        /// The light on the held part swings by PulseLight around HeldLight, more of it blue, or red where the part cannot stand; the part pointed at by
        /// FocusLight. The game's light is full at 128.
        /// </summary>
        private const float FullLight = 128f;
        private const float HeldLight = 32f;
        private const float PulseLight = 32f;
        private const int PulseTicks = 60;
        private const float FocusLight = 48f;
        private const int FocusTicks = 30;

        /// <summary>
        /// A held part this high is not drawn (the game gives it no height to stand at).
        /// </summary>
        private const float HiddenHeight = 300f;

        /// <summary>
        /// CPlaceAnime: a part taken away goes up and gets thinner.
        /// </summary>
        private const int LeaveTicks = 10;
        private const float LeaveRise = 20f;
        private const float LeaveShrink = 0.1f;

        private const float SquareHeight = 10f;
        private static readonly Color AllowedSquareColor = BrightSkyInterface.GetColor(64, 78, 128, 48);
        private static readonly Color RefusedSquareColor = BrightSkyInterface.GetColor(128, 64, 64, 48);

        private readonly VillageEditor Editor;
        private readonly VillageMap Map;
        private readonly StoryEventCharacter Shovel;
        private readonly StoryEventCharacter Arm;
        private readonly StoryEventCharacter Brush;
        private readonly CharacterModel Cone;
        private readonly Texture2D StarSheet;
        private readonly BillboardSprite StarSprite;
        private readonly VillageStarBurst Stars;
        private readonly BasicEffect SquareEffect;
        private readonly VertexPositionColor[] ArraySquareVertex;

        private GridFloor Floor;
        private VillagePlacedPart LitPart;
        private int Tick;

        /// <summary>
        /// The models of the part that leaves, with their places before it does, and the ticks it still has.
        /// </summary>
        private readonly List<PlacedPartModel> ListLeavingModel;
        private readonly List<Matrix> ListLeavingLocal;
        private Matrix LeavingWorld;
        private int LeaveTicksLeft;

        public VillageEditView(GraphicsDevice g, VillageEditor Editor, VillageMap Map, StoryEventCharacter Shovel, StoryEventCharacter Arm, StoryEventCharacter Brush,
            CharacterModel Cone, Texture2D StarSheet)
        {
            this.Editor = Editor;
            this.Map = Map;
            this.Shovel = Shovel;
            this.Arm = Arm;
            this.Brush = Brush;
            this.Cone = Cone;
            this.StarSheet = StarSheet;
            StarSprite = new BillboardSprite(g);
            Stars = new VillageStarBurst();
            SquareEffect = new BasicEffect(g);
            SquareEffect.VertexColorEnabled = true;
            SquareEffect.LightingEnabled = false;
            SquareEffect.TextureEnabled = false;
            ArraySquareVertex = new VertexPositionColor[6];
            ListLeavingModel = new List<PlacedPartModel>();
            ListLeavingLocal = new List<Matrix>();
            StoryEventCharacter[] ArrayTool = { Shovel, Arm, Brush };
            foreach (StoryEventCharacter ActiveTool in ArrayTool)
            {
                ActiveTool.Scale = new Vector3(ToolScale);
                ActiveTool.SetLight(false, new Vector3(CharacterModel.FullIntensity));
                ActiveTool.IsShown = true;
            }
        }

        public void SetFloor(GridFloor NewFloor)
        {
            Floor = NewFloor;
            LitPart = null;
            LeaveTicksLeft = 0;
        }

        /// <summary>
        /// Once the editor's tick is over.
        /// </summary>
        public void Step(ActionSounds Sounds)
        {
            ++Tick;
            switch (Editor.ToolMotion)
            {
                case VillageEditor.ToolMotions.Dig:
                    Shovel.SetMotion(DigMotion, RestartMotion, ToolMotionRate);
                    break;

                case VillageEditor.ToolMotions.Clean:
                    Arm.SetMotion(CleanMotion, RestartMotion, ToolMotionRate);
                    break;

                case VillageEditor.ToolMotions.Paint:
                    Brush.SetMotion(PaintMotion, RestartMotion, ToolMotionRate);
                    break;
            }

            StepTool(Shovel, Sounds);
            StepTool(Arm, Sounds);
            StepTool(Brush, Sounds);
            Stars.Step();
            if (Editor.NewPart != null)
            {
                Stars.Start(Editor.NewPart);
            }

            if (LeaveTicksLeft > 0)
            {
                --LeaveTicksLeft;
            }

            if (Editor.ListRemovedPart.Count > 0)
            {
                StartLeaving(Editor.ListRemovedPart[0]);
            }

            LightFocusedPart();
        }

        private void StepTool(StoryEventCharacter Tool, ActionSounds Sounds)
        {
            Tool.SetPosition(Editor.ShownCursorPosition);
            Tool.Step(Sounds);
            if (Tool.CheckMotionEnd())
            {
                Tool.ResetMotion();
            }
        }

        private void StartLeaving(VillagePlacedPart RemovedPart)
        {
            ListLeavingModel.Clear();
            ListLeavingLocal.Clear();
            LeaveTicksLeft = LeaveTicks;
            LeavingWorld = RemovedPart.GetWorld();
            foreach (PlacedPartModel ActiveModel in Floor.GetTemplateModels(RemovedPart.Part.TemplateName, Vector3.One))
            {
                ListLeavingModel.Add(ActiveModel);
                ListLeavingLocal.Add(ActiveModel.World);
            }
        }

        private void LightFocusedPart()
        {
            if (LitPart != null && LitPart != Editor.FocusedPart && Map.ListPlacedPart.Contains(LitPart))
            {
                Map.LightPart(LitPart, Vector3.One);
            }

            LitPart = Editor.FocusedPart;
            if (LitPart != null)
            {
                float Light = FocusLight * (1f + (float)Math.Sin(MathHelper.TwoPi * (Tick % FocusTicks) / FocusTicks));
                Map.LightPart(LitPart, new Vector3(1f + Light / FullLight));
            }
        }

        /// <summary>
        /// The party walks again, or the menu opens: nothing stays lit.
        /// </summary>
        public void Leave()
        {
            if (LitPart != null && Map.ListPlacedPart.Contains(LitPart))
            {
                Map.LightPart(LitPart, Vector3.One);
            }

            LitPart = null;
            LeaveTicksLeft = 0;
        }

        public void Draw(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, DungeonLighting Lighting)
        {
            DrawLeavingPart(g, gameTime, ModelEffect, View, Projection);
            DrawHeldPart(g, gameTime, ModelEffect, View, Projection);
            DrawTool(g, gameTime, ModelEffect, View, Projection, Lighting);
            Stars.Draw(g, StarSprite, StarSheet, View, Projection);
        }

        private void DrawLeavingPart(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection)
        {
            if (LeaveTicksLeft <= 0)
            {
                return;
            }

            int LeaveTick = LeaveTicks - LeaveTicksLeft;
            float Width = Math.Max(0f, 1f - LeaveTick * LeaveShrink);
            Matrix World = Matrix.CreateScale(Width, 1f, Width) * LeavingWorld * Matrix.CreateTranslation(0f, LeaveTick * LeaveRise, 0f);
            for (int M = 0; M < ListLeavingModel.Count; ++M)
            {
                ListLeavingModel[M].World = ListLeavingLocal[M] * World;
                ListLeavingModel[M].Draw(g, gameTime, ModelEffect, View, Projection);
            }
        }

        private void DrawHeldPart(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection)
        {
            if (Editor.EditMode != VillageEditor.EditModes.Place || Editor.HeldPart == null || Editor.HeldPart.IsRiver || Editor.WallMode == VillageEditor.WallModes.Select
                || LeaveTicksLeft > 0 || Editor.HeldPosition.Y >= HiddenHeight)
            {
                return;
            }

            float Pulse = PulseLight * (float)Math.Sin(MathHelper.TwoPi * Tick / PulseTicks);
            Vector3 Light = new Vector3(FullLight + Pulse, HeldLight + Pulse, HeldLight + Pulse) / FullLight;
            if (Editor.IsPlaceAllowed)
            {
                Light = Vector3.One + new Vector3(HeldLight + Pulse, HeldLight + Pulse, FullLight + Pulse) / FullLight;
            }

            Matrix World = Matrix.CreateRotationY(Editor.ShownHeldAngle) * Matrix.CreateTranslation(Editor.ShownHeldPosition);
            foreach (PlacedPartModel ActiveModel in Floor.GetTemplateModels(Editor.HeldPart.TemplateName, Light))
            {
                ActiveModel.World *= World;
                ActiveModel.Draw(g, gameTime, ModelEffect, View, Projection);
            }
        }

        private void DrawTool(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, DungeonLighting Lighting)
        {
            if (Editor.EditMode == VillageEditor.EditModes.Remove)
            {
                Arm.Draw(g, gameTime, ModelEffect, View, Projection, Lighting);
                DrawSquare(g, View, Projection, true);
            }
            else if (Editor.EditMode == VillageEditor.EditModes.Paint)
            {
                Vector3 BrushColor = Vector3.One;
                if (!Editor.IsRestoring)
                {
                    BrushColor = VillagePaint.ArrayPaint[Editor.PaintNumber].Color;
                }

                Brush.Model.SetNodeColor(BrushNode, BrushColor * CharacterModel.FullIntensity);
                Brush.Draw(g, gameTime, ModelEffect, View, Projection, Lighting);
            }
            else if (Editor.IsDigging || (Editor.HeldPart != null && Editor.HeldPart.IsRiver))
            {
                Shovel.Draw(g, gameTime, ModelEffect, View, Projection, Lighting);
                if (!Editor.IsDigging)
                {
                    DrawSquare(g, View, Projection, false);
                }
            }
            else if (Editor.HeldPart == null || Editor.WallMode == VillageEditor.WallModes.Select)
            {
                Cone.SetUnlit();
                Cone.Draw(g, gameTime, ModelEffect, View, Projection, Matrix.CreateScale(ToolScale) * Matrix.CreateTranslation(Editor.ShownCursorPosition), 1f);
            }
        }

        /// <summary>
        /// The river's cell under the cursor; the arm only shows the ones that hold a river.
        /// </summary>
        private void DrawSquare(GraphicsDevice g, Matrix View, Matrix Projection, bool IsRiverOnly)
        {
            int Column;
            int Row;
            if (!Map.River.GetCell(Editor.CursorPosition, out Column, out Row) || (IsRiverOnly && !Map.River.IsRiver(Column, Row)))
            {
                return;
            }

            Color SquareColor = RefusedSquareColor;
            if (Editor.IsPlaceAllowed)
            {
                SquareColor = AllowedSquareColor;
            }

            Vector3 Center = Map.River.GetCellCenter(Column, Row) + new Vector3(0f, SquareHeight, 0f);
            float Half = VillageRiver.CellSize / 2f;
            ArraySquareVertex[0] = new VertexPositionColor(Center + new Vector3(-Half, 0f, -Half), SquareColor);
            ArraySquareVertex[1] = new VertexPositionColor(Center + new Vector3(Half, 0f, -Half), SquareColor);
            ArraySquareVertex[2] = new VertexPositionColor(Center + new Vector3(-Half, 0f, Half), SquareColor);
            ArraySquareVertex[3] = ArraySquareVertex[2];
            ArraySquareVertex[4] = ArraySquareVertex[1];
            ArraySquareVertex[5] = new VertexPositionColor(Center + new Vector3(Half, 0f, Half), SquareColor);

            BlendState OldBlend = g.BlendState;
            DepthStencilState OldDepth = g.DepthStencilState;
            RasterizerState OldRasterizer = g.RasterizerState;
            g.BlendState = BlendState.AlphaBlend;
            g.DepthStencilState = DepthStencilState.DepthRead;
            g.RasterizerState = RasterizerState.CullNone;
            SquareEffect.World = Matrix.Identity;
            SquareEffect.View = View;
            SquareEffect.Projection = Projection;
            foreach (EffectPass ActivePass in SquareEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                g.DrawUserPrimitives(PrimitiveType.TriangleList, ArraySquareVertex, 0, 2);
            }

            g.BlendState = OldBlend;
            g.DepthStencilState = OldDepth;
            g.RasterizerState = OldRasterizer;
        }

        public void Dispose()
        {
            SquareEffect.Dispose();
            Shovel.Dispose();
            Arm.Dispose();
            Brush.Dispose();
        }
    }
}
