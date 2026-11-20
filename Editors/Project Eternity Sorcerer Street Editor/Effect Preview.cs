using System;
using System.Windows.Forms;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Content;
using ProjectEternity.Core.Editor;
using ProjectEternity.GameScreens.SorcererStreetScreen.Rendering;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.Editors.SorcererStreetEffectEditor
{
    internal class EffectPreviewControl : GraphicsDeviceControl
    {
        private EventHandler Idle;
        private ContentManager Content;
        private EffectPlayer Model;
        private AlphaTestEffect ModelEffect;
        private double Seconds;
        private bool Playing;
        private readonly System.Diagnostics.Stopwatch Clock;
        private double LastTime;

        public EffectPreviewControl()
        {
            Clock = System.Diagnostics.Stopwatch.StartNew();
        }

        public void TogglePlayback()
        {
            Playing = !Playing;
            LastTime = Clock.Elapsed.TotalSeconds;
        }

        protected override void Initialize()
        {
            Idle = (Sender, Args) => Invalidate();
            Application.Idle += Idle;
            Content = new ContentManager(Services, Path.GetFullPath("Content"));
            ModelEffect = new AlphaTestEffect(GraphicsDevice);
        }

        public void ShowModel(string ModelPath)
        {
            OnCreateControl();
            if (Model != null)
            {
                Model.Dispose();
            }

            Model = new EffectPlayer(GraphicsDevice, Content, ModelPath, null, SagaSceneLighting.Default);
            Model.IsPaused = true;
            Seconds = 0;
            Model.SetAnimationSeconds(0, true);
            Invalidate();
        }

        public void ShowDocument(VisualEffectAnimation Document)
        {
            OnCreateControl();
            EffectPlayer Replacement = null;
            if (Document.Model != null)
            {
                Replacement = new EffectPlayer(GraphicsDevice, Content, Document, SagaSceneLighting.Default);
            }

            Model?.Dispose();
            Model = Replacement;
            Seconds = 0;
            if (Model != null)
            {
                Model.IsPaused = true;
                Model.SetAnimationSeconds(0, true);
            }

            Invalidate();
        }

        public void ClearModel()
        {
            Model?.Dispose();
            Model = null;
            Seconds = 0;
            Invalidate();
        }

        public void SetSeconds(double Time)
        {
            Playing = false;
            Seconds = double.IsFinite(Time) && Time > 0 ? Time : 0;
            if (Model != null)
            {
                Model.SetAnimationSeconds(Seconds, true);
            }

            Invalidate();
        }

        protected override void Draw()
        {
            GraphicsDevice.Clear(Color.Black);
            if (Model == null || ModelEffect == null)
            {
                return;
            }

            double Now = Clock.Elapsed.TotalSeconds;
            if (Playing)
            {
                double Duration = Model.AnimationDuration(Model.ActiveAnimationName);
                Seconds = Duration > 0 ? (Seconds + Now - LastTime) % Duration : 0;
                Model.SetAnimationSeconds(Seconds, true);
            }

            LastTime = Now;
            int Width = Math.Max(ClientSize.Width, 1);
            int Height = Math.Max(ClientSize.Height, 1);
            // The canvas projection points Y down the screen. Effect models are Y-up, so flip them the way the scene timeline does.
            Matrix Projection = Matrix.CreateOrthographicOffCenter(0, Width, Height, 0, -10000, 10000);
            Matrix World = Matrix.CreateScale(1, -1, 1) * Matrix.CreateTranslation(Width * 0.5f, Height * 0.5f, 0);
            Model.Draw(GraphicsDevice, new GameTime(), ModelEffect, Matrix.Identity, Projection, World);
        }

        protected override void Dispose(bool Disposing)
        {
            if (Disposing)
            {
                if (Idle != null)
                {
                    Application.Idle -= Idle;
                    Idle = null;
                }
                Model?.Dispose();
                Model = null;
                if (Content != null)
                {
                    Content.Dispose();
                    Content = null;
                }
                ModelEffect?.Dispose();
                ModelEffect = null;
            }
            base.Dispose(Disposing);
        }
    }
}
