using System;
using System.IO;
using FMOD;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.SorcererStreetScreen.Rendering;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class GoblinAttackPreviewScreen : GameScreen
    {
        private GoblinAttackPreview Preview;
        private Texture2D GoblinCard;
        private Texture2D FighterCard;
        private SpriteFont Font;
        private FMODSound AttackSound;
        private FMODSound ImpactSound;
        private bool Paused;
        private bool ImpactSoundPlayed;

        public override void Load()
        {
            RequireDrawFocus = true;
            try
            {
                Font = Content.Load<SpriteFont>("Fonts/Arial12");
                GoblinCard = Content.Load<Texture2D>("Sorcerer Street/Creature Cards/Saga/Neutral/Goblin");
                FighterCard = Content.Load<Texture2D>("Sorcerer Street/Creature Cards/Saga/Neutral/Fighter");
                Preview = new GoblinAttackPreview(GraphicsDevice, Content);
                string AttackPath = Path.Combine("Content", "SFX/Sorcerer Street/Battle/Blunt Weapon Swing.wav");
                string ImpactPath = Path.Combine("Content", "SFX/Sorcerer Street/Battle/Blunt Impact.wav");
                foreach (string Path in new[]
                {
                    AttackPath,
                    ImpactPath
                }

                )
                {
                    if (!File.Exists(Path))
                    {
                        throw new FileNotFoundException("The native Goblin preview sound is missing.", Path);
                    }
                }

                AttackSound = new FMODSound(FMODSystem, AttackPath);
                ImpactSound = new FMODSound(FMODSystem, ImpactPath);
                AttackSound.SetLoop(false);
                ImpactSound.SetLoop(false);
                Restart();
            }
            catch
            {
                Unload();
                throw;
            }
        }

        private void Restart()
        {
            AttackSound.Stop();
            ImpactSound.Stop();
            Preview.Seek(0);
            Paused = false;
            ImpactSoundPlayed = false;
            AttackSound.Play();
        }

        public override void Update(GameTime gameTime)
        {
            if (KeyboardHelper.KeyPressed(Keys.Escape))
            {
                Unload();
                RemoveScreen(this);
                return;
            }
            if (KeyboardHelper.KeyPressed(Keys.R) || KeyboardHelper.KeyPressed(Keys.Enter))
            {
                Restart();
                return;
            }
            if (KeyboardHelper.KeyPressed(Keys.Tab))
            {
                Preview.Mirrored = !Preview.Mirrored;
                Restart();
                return;
            }
            if (KeyboardHelper.KeyPressed(Keys.Space))
            {
                Paused = !Paused;
                AttackSound.SetPaused(Paused);
                ImpactSound.SetPaused(Paused);
            }
            int Step = KeyboardHelper.KeyPressed(Keys.Right) ? 1 : KeyboardHelper.KeyPressed(Keys.Left) ? -1 : 0;
            if (Step != 0)
            {
                Paused = true;
                AttackSound.Stop();
                ImpactSound.Stop();
                Preview.Seek(Math.Max(0, Preview.Seconds + Step / GoblinAttackPreview.FramesPerSecond));
                ImpactSoundPlayed = Preview.ImpactStarted;
            }
            if (!Paused)
            {
                Preview.Advance(gameTime.ElapsedGameTime.TotalSeconds);
                // Sound IDs are native; alignment to these two node starts is provisional.
                if (Preview.ImpactStarted && !ImpactSoundPlayed)
                {
                    ImpactSound.Play();
                    ImpactSoundPlayed = true;
                }
            }
        }

        public override void BeginDraw(CustomSpriteBatch g)
        {
            Preview.Prepare(Constants.Width, Constants.Height, GoblinCard, FighterCard);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.Draw(Preview.Frame, new Rectangle(0, 0, Constants.Width, Constants.Height), Color.White);
            g.DrawString(Font, "Original Goblin attack - rendering preview (no battle stats changed)", new Vector2(16, 16), Color.White);
            g.DrawString(Font, "R/Enter: replay   Space: pause   Left/Right: frame step   Tab: switch side   Esc: back", new Vector2(16, 40), Color.White);
            g.DrawString(Font, $"Frame {Preview.Seconds * GoblinAttackPreview.FramesPerSecond:0.0} / "
                + $"{Preview.Duration * GoblinAttackPreview.FramesPerSecond:0.0}"
                + (Paused ? "  PAUSED" : Preview.IsComplete ? "  COMPLETE" : ""),
                new Vector2(16, Constants.Height - 54), Color.White);
            g.DrawString(Font, "Preview camera, 60 Hz clock and sound alignment are not native-certified.", new Vector2(16, Constants.Height - 30), Color.LightGray);
        }

        public override void Unload()
        {
            Preview?.Dispose();
            Preview = null;
            AttackSound?.Stop();
            ImpactSound?.Stop();
            SoundSystem.ReleaseSound(AttackSound);
            SoundSystem.ReleaseSound(ImpactSound);
            AttackSound = null;
            ImpactSound = null;
            base.Unload();
        }
    }
}
