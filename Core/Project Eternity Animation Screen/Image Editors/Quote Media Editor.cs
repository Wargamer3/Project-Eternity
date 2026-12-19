using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;
using FMOD;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Editor;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.AnimationScreen
{
    public sealed class QuoteMediaEditor : TableLayoutPanel
    {
        private readonly TextBox txtVoicePath;
        private readonly TextBox txtAnimationPath;
        private CharacterQuote SelectedQuote;

        public QuoteMediaEditor()
        {
            Height = 84;
            ColumnCount = 3;
            ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 95));
            ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 48));
            RowCount = 3;
            RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            RowStyles.Add(new RowStyle(SizeType.Absolute, 28));

            txtVoicePath = AddPicker("Voice...", SelectVoice, ClearVoice, 0);
            txtAnimationPath = AddPicker("Animation...", SelectAnimation, ClearAnimation, 1);

            Button btnPlayQuote = new Button();
            btnPlayQuote.Text = "Play Quote";
            btnPlayQuote.AutoSize = true;
            btnPlayQuote.Click += PlayQuote;
            Controls.Add(btnPlayQuote, 0, 2);
            SetColumnSpan(btnPlayQuote, 3);
            SetQuote(null);
        }

        public void SetQuote(CharacterQuote SelectedQuote)
        {
            this.SelectedQuote = SelectedQuote;
            Enabled = SelectedQuote != null;
            if (SelectedQuote == null)
            {
                txtVoicePath.Clear();
                txtAnimationPath.Clear();
            }
            else
            {
                txtVoicePath.Text = SelectedQuote.VoicePath;
                txtAnimationPath.Text = SelectedQuote.AnimationPath;
            }
        }

        private TextBox AddPicker(string Caption, EventHandler SelectAsset, EventHandler ClearAsset, int RowIndex)
        {
            Button btnSelect = new Button();
            btnSelect.Text = Caption;
            btnSelect.Dock = DockStyle.Fill;
            btnSelect.Click += SelectAsset;

            TextBox txtAssetPath = new TextBox();
            txtAssetPath.ReadOnly = true;
            txtAssetPath.Dock = DockStyle.Fill;

            Button btnClear = new Button();
            btnClear.Text = "Clear";
            btnClear.Dock = DockStyle.Fill;
            btnClear.Click += ClearAsset;

            Controls.Add(btnSelect, 0, RowIndex);
            Controls.Add(txtAssetPath, 1, RowIndex);
            Controls.Add(btnClear, 2, RowIndex);
            return txtAssetPath;
        }

        private void SelectVoice(object sender, EventArgs e)
        {
            List<string> ListSelectedVoice = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathSFX, "Select a voice clip", false);
            if (ListSelectedVoice != null && ListSelectedVoice.Count > 0)
            {
                SelectedQuote.VoicePath = GetContentRelativePath(ListSelectedVoice[0]);
                txtVoicePath.Text = SelectedQuote.VoicePath;
            }
        }

        private void SelectAnimation(object sender, EventArgs e)
        {
            List<string> ListSelectedAnimation = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathAnimations, "Select a quote animation", false);
            if (ListSelectedAnimation != null && ListSelectedAnimation.Count > 0)
            {
                SelectedQuote.AnimationPath = GetContentRelativePath(ListSelectedAnimation[0]);
                txtAnimationPath.Text = SelectedQuote.AnimationPath;
            }
        }

        private static string GetContentRelativePath(string AssetPath)
        {
            return Path.GetRelativePath("Content", AssetPath).Replace('\\', '/');
        }

        private void ClearVoice(object sender, EventArgs e)
        {
            SelectedQuote.VoicePath = string.Empty;
            txtVoicePath.Clear();
        }

        private void ClearAnimation(object sender, EventArgs e)
        {
            SelectedQuote.AnimationPath = string.Empty;
            txtAnimationPath.Clear();
        }

        private void PlayQuote(object sender, EventArgs e)
        {
            using Form PreviewForm = new Form();
            PreviewForm.Text = "Quote Preview";
            PreviewForm.ClientSize = new System.Drawing.Size(640, 360);
            PreviewForm.StartPosition = FormStartPosition.CenterParent;

            Label PreviewText = new Label();
            PreviewText.Dock = DockStyle.Bottom;
            PreviewText.Height = 72;
            PreviewText.Text = SelectedQuote.Text;
            PreviewText.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;

            QuotePreview Preview = new QuotePreview(SelectedQuote);
            Preview.Dock = DockStyle.Fill;
            PreviewForm.Controls.Add(Preview);
            PreviewForm.Controls.Add(PreviewText);
            Preview.Preload();
            PreviewForm.ShowDialog(FindForm());
        }
    }

    public sealed class QuotePreview : GraphicsDeviceControl
    {
        private readonly CharacterQuote SelectedQuote;
        private readonly Stopwatch PlaybackClock;
        private readonly Timer PlaybackTimer;
        private ContentManager PreviewContent;
        private SpriteBatch PreviewSpriteBatch;
        private CustomSpriteBatch g;
        private QuotePlayback PlayingQuote;
        private TimeSpan PreviousDrawTime;

        public QuotePreview(CharacterQuote SelectedQuote)
        {
            this.SelectedQuote = SelectedQuote;
            PlaybackClock = new Stopwatch();
            PlaybackTimer = new Timer();
            PlaybackTimer.Interval = 16;
            PlaybackTimer.Tick += UpdatePreview;
        }

        public void Preload()
        {
            OnCreateControl();
        }

        protected override void Initialize()
        {
            PreviewContent = new ContentManager(Services, Path.GetFullPath("Content"));
            PreviewSpriteBatch = new SpriteBatch(GraphicsDevice);
            g = new CustomSpriteBatch(PreviewSpriteBatch);
            if (GameScreen.FMODSystem == null && (!string.IsNullOrEmpty(SelectedQuote.VoicePath) || !string.IsNullOrEmpty(SelectedQuote.AnimationPath)))
            {
                GameScreen.FMODSystem = new SoundSystem();
            }

            GraphicsDevice PreviousDevice = GameScreen.GraphicsDevice;
            GameScreen.GraphicsDevice = GraphicsDevice;
            try
            {
                PlayingQuote = new QuotePlayback(PreviewContent, SelectedQuote.PortraitPath, SelectedQuote.AnimationPath, AnimationClass.LoadAllTimelines());
                PlayingQuote.PlayVoice(SelectedQuote.VoicePath);
            }
            finally
            {
                GameScreen.GraphicsDevice = PreviousDevice;
            }
            PlaybackClock.Start();
            PlaybackTimer.Start();
        }

        private void UpdatePreview(object sender, EventArgs e)
        {
            if (GameScreen.FMODSystem != null && SoundSystem.AudioFound)
            {
                GameScreen.FMODSystem.System.update();
            }

            Invalidate();
        }

        protected override void Draw()
        {
            TimeSpan CurrentDrawTime = PlaybackClock.Elapsed;
            GraphicsDevice PreviousDevice = GameScreen.GraphicsDevice;
            GameScreen.GraphicsDevice = GraphicsDevice;
            try
            {
                PlayingQuote.Update(new GameTime(CurrentDrawTime, CurrentDrawTime - PreviousDrawTime));
                PreviousDrawTime = CurrentDrawTime;
                GraphicsDevice.Clear(new Color(31, 34, 40));
                g.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend);
                PlayingQuote.DrawPortrait(g, new Rectangle(0, 0, ClientSize.Width, ClientSize.Height), SpriteEffects.None);
                g.End();
            }
            finally
            {
                GameScreen.GraphicsDevice = PreviousDevice;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                PlaybackTimer.Dispose();
                if (PlayingQuote != null)
                {
                    PlayingQuote.Unload();
                }

                if (PreviewSpriteBatch != null)
                {
                    PreviewSpriteBatch.Dispose();
                    PreviewContent.Dispose();
                }
            }

            base.Dispose(disposing);
        }
    }
}
