using System;
using System.Windows.Forms;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using ProjectEternity.Core.Editor;
using ProjectEternity.GameScreens.RacingScreen;

namespace ProjectEternity.Editors.RacingMapEditor
{
    /// <summary>
    /// Shows a craft through the race's ship preview: its model, paint, decal and flames on the preview's stage.
    /// Dragging with the left button turns the view around the hull's center and the wheel moves it closer or farther.
    /// </summary>
    public class RacingVehicleViewerControl : GraphicsDeviceControl
    {
        private const float TurnPerPixel = 0.01f;
        private const float MaxPitch = 1.5f;
        private const float ZoomPerWheelStep = 0.9f;

        private ContentManager Content;
        private ShipPreview Preview;
        private float CameraYaw;
        private float CameraPitch;
        private float CameraDistance;
        private System.Drawing.Point LastMousePosition;

        public RacingVehicleViewerControl()
        {
            CameraYaw = 2.4f;
            CameraPitch = 0.4f;
        }

        protected override void Initialize()
        {
            Content = new ContentManager(Services, "Content");
            Preview = new ShipPreview(GraphicsDevice, Content);
        }

        public void Preload()
        {
            OnCreateControl();
        }

        /// <summary>
        /// Rebuilds the model from the vehicle and the craft. Keeps the view, unless it is the first craft shown.
        /// </summary>
        public void ShowCraft(RacingVehicle Vehicle, RacingCraft Craft)
        {
            Preview.ShowCraft(Vehicle, Craft);
            if (CameraDistance <= 0f)
            {
                CameraDistance = Preview.GetStartCameraDistance();
            }

            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);

            Focus();
            LastMousePosition = e.Location;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            CameraYaw -= (e.X - LastMousePosition.X) * TurnPerPixel;
            CameraPitch = MathHelper.Clamp(CameraPitch + (e.Y - LastMousePosition.Y) * TurnPerPixel, -MaxPitch, MaxPitch);
            LastMousePosition = e.Location;
            Invalidate();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);

            CameraDistance *= (float)Math.Pow(ZoomPerWheelStep, e.Delta / 120f);
            Invalidate();
        }

        protected override void Draw()
        {
            Color ViewerBackColor = new Color(BackColor.R, BackColor.G, BackColor.B);
            if (!Preview.HasCraft())
            {
                GraphicsDevice.Clear(ViewerBackColor);
                return;
            }

            Preview.DrawToTarget(GraphicsDevice.Viewport.Width, GraphicsDevice.Viewport.Height, ViewerBackColor, CameraYaw, CameraPitch, CameraDistance);
            Preview.DrawOnViewport();
        }
    }
}
