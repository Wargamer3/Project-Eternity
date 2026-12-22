using System;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.Core.Editor
{
    public class Scene3DViewerControl : GraphicsDeviceControl
    {
        public enum SelectionTypes { None, Selected, MoveX, MoveY, MoveZ, RotateX, RotateY, RotateZ, ScaleX, ScaleY, ScaleZ };
        public enum SelectionModes { Move, Rotate, Scale };

        public delegate Object3D GetObjectUnderMouseDelegate(MouseEventArgs e);
        public delegate void OnObjectSelectedDelegate(Object3D SelectedObject);
        protected delegate void UpdateDelegate(GameTime gameTime);
        protected delegate void DrawDelegate(CustomSpriteBatch g);

        /// <summary>
        /// Scale of the arrows and rings per world unit between the camera and the selected object.
        /// </summary>
        private const float HelperScalePerDistance = 0.015f;

        public GetObjectUnderMouseDelegate GetObjectUnderMouse;
        public OnObjectSelectedDelegate OnObjectSelected;
        protected UpdateDelegate DoUpdate;
        protected DrawDelegate DoDraw;

        public Camera3D ActiveCamera;
        public ContentManager content;
        private CustomSpriteBatch g;
        private Texture2D sprPixel;

        /// <summary>
        /// The whole control, which mouse positions are in. Between two draws, the device's own viewport is not this control's.
        /// </summary>
        public Viewport ControlViewport
        {
            get
            {
                return new Viewport(0, 0, ClientSize.Width, ClientSize.Height);
            }
        }

        protected Object3D SelectedObject;
        private SelectionTypes SelectionType;
        public Lines3D BackgroundGrid;
        public CrossArrow3D MoveHelper;
        public CrossRing3D RotationHelper;
        public SelectionModes SelectionMode;
        private System.Diagnostics.Stopwatch Timer;

        private SpriteFont fntScriptName;
        private System.Drawing.Point MousePosOld;
        private System.Drawing.Point MousePosOriginal;

        protected override void Initialize()
        {
            // Hook the idle event to constantly redraw our animation.
            Application.Idle += delegate { Invalidate(); };

            Mouse.WindowHandle = this.Handle;
            Timer = new System.Diagnostics.Stopwatch();
            content = new ContentManager(Services, "Content");
            g = new CustomSpriteBatch(new SpriteBatch(GraphicsDevice));
            sprPixel = content.Load<Texture2D>("Pixel");
            fntScriptName = content.Load<SpriteFont>("Fonts/Calibri8");
        }

        public void Preload()
        {
            OnCreateControl();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);

            if (ActiveCamera != null && ClientSize.Width > 0 && ClientSize.Height > 0)
            {
                UpdateProjection();
            }
        }

        /// <summary>
        /// Gives the camera the control's proportions, and what is drawn over the scene the camera's projection.
        /// </summary>
        public virtual void UpdateProjection()
        {
            ActiveCamera.SetAspectRatio(ClientSize.Width / (float)ClientSize.Height);
            BackgroundGrid.SetProjection(ActiveCamera.Projection);
            MoveHelper.SetProjection(ActiveCamera.Projection);
            RotationHelper.SetProjection(ActiveCamera.Projection);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            switch (SelectionType)
            {
                case SelectionTypes.MoveX:
                    MoveSelectedObject(e, Vector3.Forward);
                    break;

                case SelectionTypes.MoveY:
                    MoveSelectedObject(e, Vector3.Up);
                    break;

                case SelectionTypes.MoveZ:
                    MoveSelectedObject(e, Vector3.Right);
                    break;

                case SelectionTypes.RotateX:
                case SelectionTypes.RotateY:
                case SelectionTypes.RotateZ:
                    float TurnedAngle = RotationHelper.TurnSelectedRing(e.X, e.Y, MousePosOld.X, MousePosOld.Y, ControlViewport, ActiveCamera.View, ActiveCamera.Projection);
                    SelectedObject.RotateAroundAxis(RotationHelper.GetSelectedAxis(), TurnedAngle);
                    break;
            }

            MousePosOld = e.Location;
        }

        private void MoveSelectedObject(MouseEventArgs e, Vector3 Axis)
        {
            SelectedObject.MoveAlongAxisWithMouse(Axis, e.X, e.Y, MousePosOld.X, MousePosOld.Y, ControlViewport, ActiveCamera.View, ActiveCamera.Projection);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);

            if (SelectionType != SelectionTypes.None)
            {
                SelectionType = SelectionTypes.Selected;
                MoveHelper.UnSelectArrow();
                RotationHelper.UnSelectRing();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            MousePosOriginal = e.Location;

            base.OnMouseDown(e);

            Focus();

            if (e.Button == MouseButtons.Left)
            {
                //Select AI Tunnel.
                if (SelectionType == SelectionTypes.None)
                {
                    Object3D ActiveObject3D = GetObjectUnderMouse(e);
                    OnObjectSelected(ActiveObject3D);
                    SelectObject(ActiveObject3D);
                }
                else if (SelectionType == SelectionTypes.Selected)
                {
                    if (SelectionMode == SelectionModes.Move)
                    {
                        HandleMouseMove(e);
                    }
                    else if (SelectionMode == SelectionModes.Rotate)
                    {
                        HandleMouseRotation(e);
                    }

                    //User didn't click on a helper.
                    if (SelectionType == SelectionTypes.Selected)
                    {
                        Object3D ActiveObject3D = GetObjectUnderMouse(e);
                        OnObjectSelected(ActiveObject3D);
                        SelectObject(ActiveObject3D);
                    }
                }
            }
        }

        public void SelectObject(Object3D ActiveObject3D)
        {
            if (ActiveObject3D != null)
            {
                SelectedObject = ActiveObject3D;
                SelectionType = SelectionTypes.Selected;
                PlaceHelpers();
            }
            else
            {
                SelectedObject = null;
                SelectionType = SelectionTypes.None;
                MoveHelper.UnSelectArrow();
                RotationHelper.UnSelectRing();
            }
        }

        /// <summary>
        /// The arrows and rings stay on the selected object, as large on the screen however far it is.
        /// </summary>
        private void PlaceHelpers()
        {
            float HelperScale = Vector3.Distance(ActiveCamera.CameraPosition3D, SelectedObject.Position) * HelperScalePerDistance;
            MoveHelper.Place(SelectedObject.Position, HelperScale);
            RotationHelper.Place(SelectedObject.Position, HelperScale);
        }

        private void HandleMouseMove(MouseEventArgs e)
        {
            if (MoveHelper.ArrowXCollideWithMouse(e.X, e.Y, ControlViewport,
                ActiveCamera.View,
                ActiveCamera.Projection))
            {
                SelectionType = SelectionTypes.MoveX;
                MoveHelper.SelectArrowX();
            }
            else if (MoveHelper.ArrowYCollideWithMouse(e.X, e.Y, ControlViewport,
                ActiveCamera.View,
                ActiveCamera.Projection))
            {
                SelectionType = SelectionTypes.MoveY;
                MoveHelper.SelectArrowY();
            }
            else if (MoveHelper.ArrowZCollideWithMouse(e.X, e.Y, ControlViewport,
                ActiveCamera.View,
                ActiveCamera.Projection))
            {
                SelectionType = SelectionTypes.MoveZ;
                MoveHelper.SelectArrowZ();
            }
        }

        private void HandleMouseRotation(MouseEventArgs e)
        {
            if (RotationHelper.RingXCollideWithMouse(e.X, e.Y, ControlViewport,
                ActiveCamera.View,
                ActiveCamera.Projection))
            {
                SelectionType = SelectionTypes.RotateX;
                RotationHelper.SelectRingX();
            }
            else if (RotationHelper.RingYCollideWithMouse(e.X, e.Y, ControlViewport,
                ActiveCamera.View,
                ActiveCamera.Projection))
            {
                SelectionType = SelectionTypes.RotateY;
                RotationHelper.SelectRingY();
            }
            else if (RotationHelper.RingZCollideWithMouse(e.X, e.Y, ControlViewport,
                ActiveCamera.View,
                ActiveCamera.Projection))
            {
                SelectionType = SelectionTypes.RotateZ;
                RotationHelper.SelectRingZ();
            }
        }

        protected override void Draw()
        {
            // Clear to the default control background color.
            Color backColor = new Color(BackColor.R, BackColor.G, BackColor.B);

            GraphicsDevice.Clear(backColor);
            
            double elapsed = Timer.Elapsed.TotalSeconds;
            Timer.Restart();
            DoUpdate(new GameTime(TimeSpan.FromSeconds(elapsed), TimeSpan.FromSeconds(elapsed)));
            DoDraw(g);

            BackgroundGrid.Draw(g, ActiveCamera.View);

            GraphicsDevice.Clear(ClearOptions.DepthBuffer, Color.White, 1, 0);
            g.GraphicsDevice.RasterizerState = RasterizerState.CullNone;
            if (SelectedObject != null)
            {
                PlaceHelpers();
                if (SelectionType != SelectionTypes.None)
                {
                    if (SelectionMode == SelectionModes.Move)
                    {
                        MoveHelper.Draw(g, ActiveCamera.View);
                    }
                    else if (SelectionMode == SelectionModes.Rotate)
                    {
                        RotationHelper.Draw(g, ActiveCamera.View);
                    }
                }
            }

            Thread.Sleep(1);
        }
    }
}
