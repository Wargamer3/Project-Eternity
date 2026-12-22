using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One record of a map's TEX_ANIME group (mgCTexAnimeData): a rectangle of a picture drawn on a picture the map wears, still, scrolled through it
    /// with wrapping or swayed along a sine. The script counts rows from the bottom of each picture and the game stores them from the top.
    /// </summary>
    public class GridTextureRecord
    {
        public enum RecordKinds { Copy, Scroll, Wave }

        /// <summary>
        /// ALPHA_BLEND's modes (MG_ALPHA_MACRO): blended by the source's alpha, added, taken away, or in the picture's place.
        /// </summary>
        public const int BlendMixed = 1;
        public const int BlendAdded = 2;
        public const int BlendSubtracted = 3;
        public const int BlendOff = 4;

        public const int WaitForever = -1;

        /// <summary>
        /// The game's units in a texel, those of an amplitude, and the colour that leaves a picture as it is.
        /// </summary>
        public const int UnitsPerTexel = 16;
        private const int FullAmplitude = 10000;
        private const float SmallestAmplitude = 0.001f;
        private const int NeutralColor = 128;

        public readonly RecordKinds RecordKind;
        public string SourceName;
        public string DestinationName;
        public Rectangle SourceArea;
        public Rectangle DestinationArea;
        public int BlendMode;
        public bool IsSmooth;
        public Color DrawColor;
        public int Wait;

        private int PeriodX;
        private int PeriodY;
        private int PhaseX;
        private int PhaseY;
        private int AmplitudeX;
        private int AmplitudeY;

        public GridTextureRecord(int Kind)
        {
            RecordKind = (RecordKinds)Kind;
            SourceName = string.Empty;
            DestinationName = string.Empty;
            SourceArea = Rectangle.Empty;
            DestinationArea = Rectangle.Empty;
            BlendMode = BlendOff;
            IsSmooth = true;
            DrawColor = Color.White;
            Wait = 0;
        }

        /// <summary>
        /// A line of the record's text. The rectangles are kept as the script gives them until TurnOver.
        /// </summary>
        public void Read(GridMapStatement Statement)
        {
            switch (Statement.Tag)
            {
                case "SRC_TEX":
                    SourceName = Statement.GetText(0);
                    SourceArea = new Rectangle(Statement.GetInteger(1), Statement.GetInteger(2), Statement.GetInteger(3), Statement.GetInteger(4));
                    break;

                case "DEST_TEX":
                    DestinationName = Statement.GetText(0);
                    DestinationArea = new Rectangle(Statement.GetInteger(1), Statement.GetInteger(2), SourceArea.Width, SourceArea.Height);
                    if (Statement.ListArgument.Count > 3)
                    {
                        DestinationArea.Width = Statement.GetInteger(3);
                        DestinationArea.Height = Statement.GetInteger(4);
                    }

                    if (Statement.ListArgument.Count > 5)
                    {
                        IsSmooth = Statement.GetInteger(5) != 0;
                    }

                    break;

                case "SCROLL":
                    ReadScroll(Statement.GetNumber(0), Statement.GetNumber(1));
                    break;

                case "ALPHA_BLEND":
                    BlendMode = Statement.GetInteger(0);
                    break;

                case "COLOR":
                    DrawColor = new Color(GetColorPart(Statement, 0), GetColorPart(Statement, 1), GetColorPart(Statement, 2), GetColorPart(Statement, 3));
                    break;

                case "WAIT":
                    Wait = Statement.GetInteger(0);
                    if (Statement.GetInteger(1) != 0)
                    {
                        Wait = WaitForever;
                    }

                    break;
            }
        }

        private static float GetColorPart(GridMapStatement Statement, int Part)
        {
            if (Part >= Statement.ListArgument.Count)
            {
                return 1f;
            }

            return Math.Min(1f, Statement.GetInteger(Part) / (float)NeutralColor);
        }

        /// <summary>
        /// SCROLL: a scroll's texels a tick, or the ticks of a sway's period, their decimals being how far it goes (none for all the way).
        /// </summary>
        private void ReadScroll(float ValueX, float ValueY)
        {
            if (RecordKind == RecordKinds.Scroll)
            {
                PeriodX = GetScrollPeriod(DestinationArea.Width, ValueX);
                PeriodY = GetScrollPeriod(DestinationArea.Height, ValueY);
                return;
            }

            PeriodX = (int)ValueX;
            PeriodY = (int)ValueY;
            AmplitudeX = GetAmplitude(ValueX - PeriodX);
            AmplitudeY = GetAmplitude(ValueY - PeriodY);
        }

        private static int GetScrollPeriod(int Length, float Speed)
        {
            if (Speed == 0f)
            {
                return 0;
            }

            return (int)((Length - 1) / Speed);
        }

        private static int GetAmplitude(float Decimals)
        {
            if (Math.Abs(Decimals) < SmallestAmplitude)
            {
                return FullAmplitude;
            }

            return (int)(FullAmplitude * Decimals);
        }

        /// <summary>
        /// EnterTexAnime: the rows of both rectangles, counted from the bottom, become rows counted from the top.
        /// </summary>
        public void TurnOver(int SourceHeight, int DestinationHeight)
        {
            SourceArea.Y = SourceHeight - SourceArea.Y - SourceArea.Height;
            DestinationArea.Y = DestinationHeight - DestinationArea.Y - DestinationArea.Height;
        }

        /// <summary>
        /// How far the picture stands moved this tick, in texels of the destination.
        /// </summary>
        public Vector2 GetOffset()
        {
            switch (RecordKind)
            {
                case RecordKinds.Scroll:
                    return new Vector2(GetScrollOffset(DestinationArea.Width, PhaseX, PeriodX), GetScrollOffset(DestinationArea.Height, PhaseY, PeriodY));

                case RecordKinds.Wave:
                    return new Vector2(GetWaveOffset(DestinationArea.Width, AmplitudeX, PhaseX, PeriodX),
                        GetWaveOffset(DestinationArea.Height, AmplitudeY, PhaseY, PeriodY));

                default:
                    return Vector2.Zero;
            }
        }

        private static float GetScrollOffset(int Length, int Phase, int Period)
        {
            if (Period == 0)
            {
                return 0f;
            }

            return (int)(Length * UnitsPerTexel * (float)Phase / Math.Abs(Period)) / (float)UnitsPerTexel;
        }

        private static float GetWaveOffset(int Length, int Amplitude, int Phase, int Period)
        {
            float Sine = 0f;
            if (Period != 0)
            {
                Sine = (float)Math.Sin(MathHelper.TwoPi * Phase / Period);
            }

            return (int)(Length * UnitsPerTexel * (Amplitude * ((1f + Sine) / 2f) / FullAmplitude)) / (float)UnitsPerTexel;
        }

        /// <summary>
        /// The phases go on a tick; a negative period runs its phase down from the period to 1.
        /// </summary>
        public void Advance()
        {
            PhaseX = GetNextPhase(PhaseX, PeriodX);
            PhaseY = GetNextPhase(PhaseY, PeriodY);
        }

        private static int GetNextPhase(int Phase, int Period)
        {
            if (Period > 0)
            {
                ++Phase;
                if (Phase >= Period)
                {
                    return 0;
                }
            }
            else if (Period < 0)
            {
                --Phase;
                if (Phase <= 0)
                {
                    return -Period;
                }
            }

            return Phase;
        }
    }
}
