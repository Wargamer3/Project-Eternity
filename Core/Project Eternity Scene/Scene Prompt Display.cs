using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// Shows what a scene asks for: the key of the player, or the way to turn or to swipe, inside a ring that empties with the time left, then whether it was done in time.
    /// A game with another look or other keys gives the playback its own.
    /// </summary>
    public class ScenePromptDisplay : IDisposable
    {
        // Sizes on the reference canvas of the scenes.
        private const int CanvasWidth = 1280;
        private const int CanvasHeight = 720;
        private const float RingRadius = 44;
        private const float RingThickness = 9;
        private const int RingDotCount = 90;
        private const float SymbolSize = 17;
        private const float SymbolThickness = 7;
        // The height of a capital letter, on the button and for the presses left under it, then the longest name of a key.
        private const float LetterHeight = 34;
        private const float CountLetterHeight = 20;
        private const float LongestText = 60;
        private const float CountMiddle = 68;
        // Two buttons to press at the same time stand on both sides of the middle, with a plus between them.
        private const float PairedMiddle = 62;
        private const float PlusSize = 0.55f;
        // The bar of what the player already did, under the button.
        private const float ShareWidth = 76;
        private const float ShareThickness = 10;
        private const float ShareMiddle = 66;
        private const int ShareDotCount = 40;
        // The arrow that turns: how much of a circle it draws and how far from the middle, then the frames of a turn and those of a swipe.
        private const float TurnSpan = 0.78f;
        private const float TurnRadius = 1.15f;
        private const int TurnDotCount = 26;
        private const float TurnFrames = 90;
        private const float SwipeFrames = 40;
        private const float SwipeTravel = 0.9f;
        // The dot everything is made of: its size, and the share of it the disc takes.
        private const int DotTextureSize = 128;
        private const float DotShare = 0.96f;
        // How many dots make a line as thick as one of them.
        private const float DotsPerThickness = 4;
        // The share of the time left under which the ring warns the player.
        private const float ShortTime = 0.25f;
        // How long the result stays, in frames, then how long it takes to grow and to close.
        private const int ResultDuration = 32;
        private const int GrowingDuration = 8;
        private const float GrownSize = 0.15f;
        private const float PulseSize = 0.04f;
        private const float PulseFrames = 30;
        // The front of the batch, from what is behind.
        private const float DiscLayer = 0.0005f;
        private const float TrackLayer = 0.0004f;
        private const float RingLayer = 0.0003f;
        private const float ShadowLayer = 0.0002f;
        private const float SymbolLayer = 0.0001f;

        private static readonly Color DiscColor = new Color(16, 24, 38);
        private static readonly Color TrackColor = new Color(62, 72, 92);
        private static readonly Color TimeColor = new Color(255, 214, 110);
        private static readonly Color ShortTimeColor = new Color(255, 140, 80);
        private static readonly Color SuccessColor = new Color(104, 222, 130);
        private static readonly Color FailureColor = new Color(236, 92, 84);

        private readonly SpriteFont TextFont;
        // Where the capital letters of the font are between the top and the bottom of a line, and how tall they are.
        private readonly float LetterMiddle;
        private readonly float FontLetterHeight;
        private readonly Texture2D DotTexture;

        public ScenePromptDisplay(GraphicsDevice Device, ContentManager Content)
        {
            TextFont = Content.Load<SpriteFont>("Fonts/Oxanium Bold Title");
            SpriteFont.Glyph CapitalGlyph = TextFont.GetGlyphs()['X'];
            FontLetterHeight = CapitalGlyph.BoundsInTexture.Height;
            LetterMiddle = CapitalGlyph.Cropping.Y + FontLetterHeight / 2;
            DotTexture = new Texture2D(Device, DotTextureSize, DotTextureSize, true, SurfaceFormat.Color);
            for (int L = 0; L < DotTexture.LevelCount; L++)
            {
                int LevelSize = DotTextureSize >> L;
                DotTexture.SetData(L, null, CreateDot(LevelSize), 0, LevelSize * LevelSize);
            }
        }

        // A white disc with a smooth edge, drawn for each size so that a small one stays round.
        private static Color[] CreateDot(int Size)
        {
            Color[] ArrayPixel = new Color[Size * Size];
            Vector2 DotMiddle = new Vector2((Size - 1) / 2f);
            for (int P = 0; P < ArrayPixel.Length; P++)
            {
                float Distance = Vector2.Distance(new Vector2(P % Size, P / Size), DotMiddle);
                ArrayPixel[P] = Color.White * Math.Clamp(Size * DotShare / 2 - Distance + 0.5f, 0, 1);
            }

            return ArrayPixel;
        }

        /// <summary>
        /// Draws the button the playback shows, in the batch it draws its texts in. The front of that batch has the lowest layers.
        /// </summary>
        public virtual void Draw(CustomSpriteBatch g, Rectangle Canvas, CinematicPlayback Playback)
        {
            SceneButtonPrompt ShownPrompt = Playback.ShownPrompt;
            float CanvasScale = Math.Min(Canvas.Width / Convert.ToSingle(CanvasWidth), Canvas.Height / Convert.ToSingle(CanvasHeight));
            float MiddleX = Canvas.X + Canvas.Width / 2f + (ShownPrompt.CenterX - CanvasWidth / 2) * CanvasScale;
            float MiddleY = Canvas.Y + Canvas.Height / 2f + (ShownPrompt.CenterY - CanvasHeight / 2) * CanvasScale;
            Vector2 Middle = new Vector2(MiddleX, MiddleY);
            switch (Playback.PromptResult)
            {
                case SceneButtonPrompt.Results.Success:
                    DrawResult(g, Middle, CanvasScale, Playback.PromptResultFrames, true);
                    break;

                case SceneButtonPrompt.Results.Failure:
                    DrawResult(g, Middle, CanvasScale, Playback.PromptResultFrames, false);
                    break;

                default:
                    DrawAskedButton(g, Middle, CanvasScale, Playback);
                    break;
            }
        }

        private void DrawAskedButton(CustomSpriteBatch g, Vector2 Middle, float Scale, CinematicPlayback Playback)
        {
            SceneButtonPrompt ShownPrompt = Playback.ShownPrompt;
            float TimeLeft = Playback.GetPromptTimeLeft();
            Color RingColor = TimeColor;
            if (TimeLeft < ShortTime)
            {
                RingColor = ShortTimeColor;
            }

            float ElapsedFrames = Playback.Frame - ShownPrompt.Frame;
            float ButtonScale = Scale * (1 + MathF.Sin(ElapsedFrames * MathHelper.TwoPi / PulseFrames) * PulseSize);
            switch (ShownPrompt.Action)
            {
                case SceneButtonPrompt.Actions.Rotate:
                    DrawTimeRing(g, Middle, Scale, TimeLeft, RingColor);
                    DrawTurn(g, Middle, Scale, ShownPrompt.TurnDirection, ElapsedFrames);
                    DrawShare(g, Middle, Scale, Playback.PromptProgress.GetShare());
                    break;

                case SceneButtonPrompt.Actions.Swipe:
                    DrawTimeRing(g, Middle, Scale, TimeLeft, RingColor);
                    DrawSwipe(g, Middle, Scale, ShownPrompt, ElapsedFrames);
                    break;

                case SceneButtonPrompt.Actions.Hold:
                    // It doesn't beat: beating asks for presses.
                    DrawButtons(g, Middle, Scale, Scale, ShownPrompt, TimeLeft, RingColor);
                    DrawShare(g, Middle, Scale, Playback.PromptProgress.GetShare());
                    break;

                default:
                    DrawButtons(g, Middle, Scale, ButtonScale, ShownPrompt, TimeLeft, RingColor);
                    DrawPressesLeft(g, Middle, Scale, ShownPrompt.PressCount, Playback.PromptProgress.PressCount);
                    break;
            }
        }

        private void DrawTimeRing(CustomSpriteBatch g, Vector2 Middle, float Scale, float TimeLeft, Color RingColor)
        {
            DrawDisc(g, Middle, Scale);
            DrawRing(g, Middle, Scale, 1, TrackColor, TrackLayer);
            DrawRing(g, Middle, Scale, TimeLeft, RingColor, RingLayer);
        }

        private void DrawButtons(CustomSpriteBatch g, Vector2 Middle, float Scale, float ButtonScale, SceneButtonPrompt ShownPrompt, float TimeLeft, Color RingColor)
        {
            if (!ShownPrompt.UsesSecondButton)
            {
                DrawTimeRing(g, Middle, Scale, TimeLeft, RingColor);
                DrawButton(g, Middle, ButtonScale, ShownPrompt.Button);
                return;
            }

            Vector2 Side = new Vector2(PairedMiddle * Scale, 0);
            DrawTimeRing(g, Middle - Side, Scale, TimeLeft, RingColor);
            DrawButton(g, Middle - Side, ButtonScale, ShownPrompt.Button);
            DrawTimeRing(g, Middle + Side, Scale, TimeLeft, RingColor);
            DrawButton(g, Middle + Side, ButtonScale, ShownPrompt.SecondButton);
            DrawSymbolLine(g, Middle, Scale * PlusSize, -Vector2.UnitX, Vector2.UnitX, Color.White);
            DrawSymbolLine(g, Middle, Scale * PlusSize, -Vector2.UnitY, Vector2.UnitY, Color.White);
        }

        private void DrawPressesLeft(CustomSpriteBatch g, Vector2 Middle, float Scale, int AskedCount, int PressCount)
        {
            if (AskedCount > 1)
            {
                string CountText = "x" + (AskedCount - PressCount);
                Vector2 CountPlace = Middle + new Vector2(0, CountMiddle * Scale);
                float CountScale = CountLetterHeight / FontLetterHeight * Scale;
                DrawText(g, CountText, CountPlace + new Vector2(2 * Scale), CountScale, DiscColor, ShadowLayer);
                DrawText(g, CountText, CountPlace, CountScale, Color.White, SymbolLayer);
            }
        }

        /// <summary>
        /// A bar that fills with what the player already did.
        /// </summary>
        private void DrawShare(CustomSpriteBatch g, Vector2 Middle, float Scale, float Share)
        {
            Vector2 BarMiddle = Middle + new Vector2(0, ShareMiddle * Scale);
            for (int D = 0; D <= ShareDotCount; D++)
            {
                float DotShare = D / Convert.ToSingle(ShareDotCount);
                Vector2 DotPlace = BarMiddle + new Vector2((DotShare - 0.5f) * ShareWidth * Scale, 0);
                DrawDot(g, DotPlace, (ShareThickness + 4) * Scale, DiscColor, DiscLayer);
                DrawDot(g, DotPlace, ShareThickness * Scale, TrackColor, TrackLayer);
                if (Share > 0 && DotShare <= Share)
                {
                    DrawDot(g, DotPlace, ShareThickness * Scale, SuccessColor, RingLayer);
                }
            }
        }

        /// <summary>
        /// An arrow around the middle that turns the way asked for.
        /// </summary>
        private void DrawTurn(CustomSpriteBatch g, Vector2 Middle, float Scale, SceneButtonPrompt.TurnDirections TurnDirection, float ElapsedFrames)
        {
            float Way = 1;
            if (TurnDirection == SceneButtonPrompt.TurnDirections.CounterClockwise)
            {
                Way = -1;
            }

            float HeadAngle = ElapsedFrames / TurnFrames * MathHelper.TwoPi * Way;
            Vector2 LastPoint = GetTurnPoint(HeadAngle - TurnSpan * MathHelper.TwoPi * Way);
            for (int D = 1; D <= TurnDotCount; D++)
            {
                float Angle = HeadAngle - TurnSpan * MathHelper.TwoPi * Way * (1 - D / Convert.ToSingle(TurnDotCount));
                Vector2 NextPoint = GetTurnPoint(Angle);
                DrawSymbolLine(g, Middle, Scale, LastPoint, NextPoint, Color.White);
                LastPoint = NextPoint;
            }

            Vector2 HeadDirection = new Vector2(-MathF.Sin(HeadAngle), MathF.Cos(HeadAngle)) * Way;
            Vector2 HeadSide = new Vector2(-HeadDirection.Y, HeadDirection.X);
            Vector2 HeadEnd = LastPoint + HeadDirection * 0.35f;
            DrawSymbolLine(g, Middle, Scale, HeadEnd, HeadEnd - HeadDirection * 0.7f + HeadSide * 0.65f, Color.White);
            DrawSymbolLine(g, Middle, Scale, HeadEnd, HeadEnd - HeadDirection * 0.7f - HeadSide * 0.65f, Color.White);
        }

        private static Vector2 GetTurnPoint(float Angle)
        {
            return new Vector2(MathF.Cos(Angle), MathF.Sin(Angle)) * TurnRadius;
        }

        /// <summary>
        /// An arrow that goes across the button again and again. When any way is right, it takes each of them in turn.
        /// </summary>
        private void DrawSwipe(CustomSpriteBatch g, Vector2 Middle, float Scale, SceneButtonPrompt ShownPrompt, float ElapsedFrames)
        {
            Vector2 Direction = ShownPrompt.GetSwipeVector();
            if (Direction == Vector2.Zero)
            {
                float Angle = MathF.Floor(ElapsedFrames / SwipeFrames) * MathHelper.PiOver2;
                Direction = new Vector2(MathF.Round(MathF.Cos(Angle)), MathF.Round(MathF.Sin(Angle)));
            }

            float Share = ElapsedFrames % SwipeFrames / SwipeFrames;
            float Travel = SceneKeyEasing.GetProgress(SceneKeyEasing.Easings.EaseInOut, Share) * 2 - 1;
            DrawArrow(g, Middle + Direction * Travel * SwipeTravel * SymbolSize * Scale, Scale * (1 - Math.Abs(Travel) * 0.35f), Direction);
        }

        private void DrawResult(CustomSpriteBatch g, Vector2 Middle, float Scale, int ElapsedFrames, bool IsSuccess)
        {
            if (ElapsedFrames >= ResultDuration)
            {
                return;
            }

            // It jumps when it appears and shrinks before it leaves.
            float GrowingShare = Math.Min(ElapsedFrames / Convert.ToSingle(GrowingDuration), 1);
            float ClosingShare = Math.Min((ResultDuration - ElapsedFrames) / Convert.ToSingle(GrowingDuration), 1);
            float ResultScale = Scale * (1 + MathF.Sin(GrowingShare * MathHelper.Pi) * GrownSize) * ClosingShare;
            Color ResultColor = FailureColor;
            if (IsSuccess)
            {
                ResultColor = SuccessColor;
            }

            DrawDisc(g, Middle, ResultScale);
            DrawRing(g, Middle, ResultScale, 1, ResultColor, RingLayer);
            if (IsSuccess)
            {
                DrawSymbolLine(g, Middle, ResultScale, new Vector2(-1, 0.05f), new Vector2(-0.3f, 0.75f), ResultColor);
                DrawSymbolLine(g, Middle, ResultScale, new Vector2(-0.3f, 0.75f), new Vector2(1.05f, -0.75f), ResultColor);
            }
            else
            {
                DrawSymbolLine(g, Middle, ResultScale, new Vector2(-0.8f, -0.8f), new Vector2(0.8f, 0.8f), ResultColor);
                DrawSymbolLine(g, Middle, ResultScale, new Vector2(0.8f, -0.8f), new Vector2(-0.8f, 0.8f), ResultColor);
            }
        }

        private void DrawButton(CustomSpriteBatch g, Vector2 Middle, float Scale, SceneButtonPrompt.Buttons Button)
        {
            string ButtonText = GetButtonText(Button);
            switch (ButtonText)
            {
                case nameof(Keys.Up):
                    DrawArrow(g, Middle, Scale, -Vector2.UnitY);
                    break;

                case nameof(Keys.Down):
                    DrawArrow(g, Middle, Scale, Vector2.UnitY);
                    break;

                case nameof(Keys.Left):
                    DrawArrow(g, Middle, Scale, -Vector2.UnitX);
                    break;

                case nameof(Keys.Right):
                    DrawArrow(g, Middle, Scale, Vector2.UnitX);
                    break;

                default:
                    float TextScale = Math.Min(LetterHeight / FontLetterHeight, LongestText / TextFont.MeasureString(ButtonText).X);
                    DrawText(g, ButtonText, Middle, TextScale * Scale, Color.White, SymbolLayer);
                    break;
            }
        }

        /// <summary>
        /// The name of what the player presses for a button of the game: a key, unless the game has other controls. The four directions are drawn as arrows.
        /// </summary>
        protected virtual string GetButtonText(SceneButtonPrompt.Buttons Button)
        {
            Keys ButtonKey = GetButtonKey(Button);
            if (ButtonKey >= Keys.D0 && ButtonKey <= Keys.D9)
            {
                // The name of a digit starts with a letter.
                return ButtonKey.ToString().Substring(1);
            }

            return ButtonKey.ToString();
        }

        private static Keys GetButtonKey(SceneButtonPrompt.Buttons Button)
        {
            switch (Button)
            {
                case SceneButtonPrompt.Buttons.Up:
                    return KeyboardHelper.MoveUp[0];

                case SceneButtonPrompt.Buttons.Down:
                    return KeyboardHelper.MoveDown[0];

                case SceneButtonPrompt.Buttons.Left:
                    return KeyboardHelper.MoveLeft[0];

                case SceneButtonPrompt.Buttons.Right:
                    return KeyboardHelper.MoveRight[0];

                case SceneButtonPrompt.Buttons.Cancel:
                    return KeyboardHelper.CancelChoice[0];

                case SceneButtonPrompt.Buttons.LButton:
                    return KeyboardHelper.LButton[0];

                case SceneButtonPrompt.Buttons.RButton:
                    return KeyboardHelper.RButton[0];

                default:
                    return KeyboardHelper.ConfirmChoice[0];
            }
        }

        private void DrawArrow(CustomSpriteBatch g, Vector2 Middle, float Scale, Vector2 Direction)
        {
            Vector2 Side = new Vector2(-Direction.Y, Direction.X);
            DrawSymbolLine(g, Middle, Scale, -Direction, Direction, Color.White);
            DrawSymbolLine(g, Middle, Scale, Direction, Direction * 0.1f + Side * 0.9f, Color.White);
            DrawSymbolLine(g, Middle, Scale, Direction, Direction * 0.1f - Side * 0.9f, Color.White);
        }

        private void DrawText(CustomSpriteBatch g, string Text, Vector2 Middle, float TextScale, Color TextColor, float Layer)
        {
            Vector2 TextMiddle = new Vector2(TextFont.MeasureString(Text).X / 2, LetterMiddle);
            g.DrawString(TextFont, Text, Middle, TextColor, 0, TextMiddle, TextScale, SpriteEffects.None, Layer);
        }

        private void DrawDisc(CustomSpriteBatch g, Vector2 Middle, float Scale)
        {
            DrawDot(g, Middle, RingRadius * 2 * Scale, DiscColor, DiscLayer);
        }

        // It empties clockwise, from the top.
        private void DrawRing(CustomSpriteBatch g, Vector2 Middle, float Scale, float ShownShare, Color RingColor, float Layer)
        {
            float FirstShare = 1 - ShownShare;
            int FirstDot = Convert.ToInt32(Math.Ceiling(FirstShare * RingDotCount));
            for (int D = FirstDot; D < RingDotCount; D++)
            {
                DrawRingDot(g, Middle, Scale, D / Convert.ToSingle(RingDotCount), RingColor, Layer);
            }

            if (ShownShare > 0)
            {
                DrawRingDot(g, Middle, Scale, FirstShare, RingColor, Layer);
            }
        }

        private void DrawRingDot(CustomSpriteBatch g, Vector2 Middle, float Scale, float Share, Color RingColor, float Layer)
        {
            float Angle = Share * MathHelper.TwoPi;
            Vector2 Place = new Vector2(MathF.Sin(Angle), -MathF.Cos(Angle)) * RingRadius * Scale;
            DrawDot(g, Middle + Place, RingThickness * Scale, RingColor, Layer);
        }

        // The points count from the middle of the button, one being the size of a symbol.
        private void DrawSymbolLine(CustomSpriteBatch g, Vector2 Middle, float Scale, Vector2 StartPoint, Vector2 EndPoint, Color LineColor)
        {
            Vector2 Start = Middle + StartPoint * SymbolSize * Scale;
            Vector2 End = Middle + EndPoint * SymbolSize * Scale;
            float Thickness = SymbolThickness * Scale;
            int DotCount = Math.Max(1, Convert.ToInt32((EndPoint - StartPoint).Length() * SymbolSize * DotsPerThickness / SymbolThickness));
            for (int D = 0; D <= DotCount; D++)
            {
                DrawDot(g, Vector2.Lerp(Start, End, D / Convert.ToSingle(DotCount)), Thickness, LineColor, SymbolLayer);
            }
        }

        private void DrawDot(CustomSpriteBatch g, Vector2 Middle, float Size, Color DotColor, float Layer)
        {
            Vector2 TextureMiddle = new Vector2(DotTextureSize / 2f);
            g.Draw(DotTexture, Middle, null, DotColor, 0, TextureMiddle, Size / (DotTextureSize * DotShare), SpriteEffects.None, Layer);
        }

        public void Dispose()
        {
            DotTexture.Dispose();
        }
    }
}
