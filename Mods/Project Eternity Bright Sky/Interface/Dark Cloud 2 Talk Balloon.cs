using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The white balloon a person talks in (ClsMes with MES_WIN_FUKIDASHI): it finds its place among nine of the screen, the farthest from the two who
    /// talk, points its tail at the head of the one who speaks, and grows from its middle.
    /// </summary>
    public class DarkCloud2TalkBalloon
    {
        /// <summary>
        /// The rim of the balloon around its middle, in parts of its size (p).
        /// </summary>
        private static readonly Vector2[] ArrayRim = { new Vector2(0.02f, 0.29f), new Vector2(0.1f, 0.14f), new Vector2(0.22f, 0.03f), new Vector2(0.51f, 0.06f),
            new Vector2(0.73f, 0f), new Vector2(0.92f, 0.1f), new Vector2(0.98f, 0.36f), new Vector2(0.98f, 0.74f), new Vector2(0.9f, 0.91f),
            new Vector2(0.7f, 0.99f), new Vector2(0.43f, 0.91f), new Vector2(0.2f, 0.97f), new Vector2(0.03f, 0.8f), new Vector2(0f, 0.52f), new Vector2(0.02f, 0.29f) };

        private static readonly Vector2 MiddlePart = new Vector2(0.5f, 0.5f);

        public const int TextLeft = 30;
        public const int TextTop = 24;

        private const int NarrowTextWidth = 45;
        private const int NarrowWidth = 105;
        private const int WidthMargin = 60;
        private const int HeightMargin = 48;
        private const int ButtonWidth = 20;

        /// <summary>
        /// The places are laid out for a balloon of at least this size on this screen (CalcFukidashiXY, CalcAutoPosSetData).
        /// </summary>
        private const int PlaceCount = 3;
        private const int SmallestPlaceWidth = 160;
        private const int SmallestPlaceHeight = 149;
        private const int PlaceScreenWidth = 480;
        private const int PlaceScreenHeight = 448;
        private const int ScreenMargin = 16;

        private const float HeadHeight = 0.85f;
        private const int UsualTailLength = 48;
        private const int UsualTailHalfWidth = 8;
        private const int ShadowDrop = 7;
        private const int EdgePasses = 2;

        private static readonly Color EdgeColor = BrightSkyInterface.GetPlainColor(0x40, 0x40, 0x40, 0x40);
        private static readonly Color TailEdgeColor = BrightSkyInterface.GetPlainColor(0x40, 0x40, 0x40, 0x80);
        private static readonly Color ShadowColor = BrightSkyInterface.GetPlainColor(0, 0, 0, 0x40);
        private static readonly Color MiddleColor = BrightSkyInterface.GetPlainColor(0xFA, 0xFA, 0xFA, 0x80);
        private static readonly Color RimColor = BrightSkyInterface.GetPlainColor(0xC8, 0xC8, 0xC8, 0x80);

        private readonly GraphicsDevice Device;
        private readonly BasicEffect ShapeEffect;
        private readonly List<VertexPositionColor> ListVertex;

        /// <summary>
        /// _SET_MES_SHIPPO.
        /// </summary>
        public bool HasTail;
        public int TailLength;
        public int TailHalfWidth;

        /// <summary>
        /// The two who talk: their heads in the world until the balloon is placed, then on the screen.
        /// </summary>
        private Vector3 SpeakerHead;
        private Vector3 ListenerHead;
        private bool IsWaitingPlace;
        private bool _HasSpeaker;
        private bool HasSpots;
        private Point SpeakerSpot;
        private Point ListenerSpot;

        private Rectangle Area;
        private int TextShift;
        private Point TailRoot;

        /// <summary>
        /// Whether somebody talks in it: a balloon nobody was given does not open.
        /// </summary>
        public bool HasSpeaker
        {
            get
            {
                return _HasSpeaker;
            }
        }

        public DarkCloud2TalkBalloon(GraphicsDevice Device)
        {
            this.Device = Device;
            ShapeEffect = new BasicEffect(Device);
            ShapeEffect.VertexColorEnabled = true;
            ShapeEffect.Projection = Matrix.CreateOrthographicOffCenter(0f, BrightSky2Interface.ScreenWidth, BrightSky2Interface.ScreenHeight, 0f, 0f, 1f);
            ListVertex = new List<VertexPositionColor>();
            HasTail = true;
            TailLength = UsualTailLength;
            TailHalfWidth = UsualTailHalfWidth;
            Clear();
        }

        public void Clear()
        {
            _HasSpeaker = false;
            IsWaitingPlace = false;
        }

        public static Vector3 GetHead(StoryEventObject Person)
        {
            return Person.GetPosition() + new Vector3(0f, Person.GetBodyHeight() * HeadHeight, 0f);
        }

        public void SetHeads(Vector3 SpeakerHead, Vector3 ListenerHead)
        {
            this.SpeakerHead = SpeakerHead;
            this.ListenerHead = ListenerHead;
            HasSpots = false;
            _HasSpeaker = true;
            IsWaitingPlace = true;
        }

        public void SetSpots(Point SpeakerSpot, Point ListenerSpot)
        {
            SetHeads(Vector3.Zero, Vector3.Zero);
            this.SpeakerSpot = SpeakerSpot;
            this.ListenerSpot = ListenerSpot;
            HasSpots = true;
        }

        /// <summary>
        /// AutoSet, with the camera of the first picture it is in: Place is its place from 1, or 0 for the best one.
        /// </summary>
        public void SetArea(Matrix View, Matrix Projection, int Place, int TextWidth, int TextHeight, bool IsButtonBesideText)
        {
            if (!IsWaitingPlace)
            {
                return;
            }

            IsWaitingPlace = false;
            if (!HasSpots)
            {
                SpeakerSpot = GetSpot(SpeakerHead, View, Projection);
                ListenerSpot = GetSpot(ListenerHead, View, Projection);
            }

            TextShift = 0;
            int Width = TextWidth + WidthMargin;
            if (TextWidth < NarrowTextWidth)
            {
                Width = NarrowWidth;
                TextShift = (NarrowTextWidth - TextWidth) / 2;
            }
            else if (IsButtonBesideText)
            {
                Width += ButtonWidth;
            }

            PlaceArea(Width, TextHeight + HeightMargin, Place);
            TailRoot = new Point(Math.Min(Math.Max(SpeakerSpot.X, Area.X + Area.Width / 4), Area.X + Area.Width * 3 / 4),
                Math.Min(Math.Max(SpeakerSpot.Y, Area.Y + Area.Height / 4), Area.Y + Area.Height * 3 / 4));
        }

        private static Point GetSpot(Vector3 World, Matrix View, Matrix Projection)
        {
            Vector3 Screen = BrightSky2Interface.ProjectToScreen(World, View, Projection);
            return new Point((int)Screen.X, (int)Screen.Y);
        }

        private void PlaceArea(int Width, int Height, int Place)
        {
            int PlaceWidth = Math.Max(SmallestPlaceWidth, Width);
            int PlaceHeight = Math.Max(SmallestPlaceHeight, Height);
            int BestColumn = 0;
            int BestRow = 0;
            if (Place > 0)
            {
                BestColumn = (Place - 1) % PlaceCount;
                BestRow = (Place - 1) / PlaceCount;
            }
            else
            {
                float FarthestDistance = 0f;
                for (int R = 0; R < PlaceCount; ++R)
                {
                    for (int C = 0; C < PlaceCount; ++C)
                    {
                        Rectangle ActivePlace = GetPlace(C, R, PlaceWidth, PlaceHeight);
                        float Distance = Math.Min(GetDistance(ActivePlace, SpeakerSpot), GetDistance(ActivePlace, ListenerSpot));
                        if (Distance > FarthestDistance)
                        {
                            FarthestDistance = Distance;
                            BestColumn = C;
                            BestRow = R;
                        }
                    }
                }
            }

            Rectangle BestPlace = GetPlace(BestColumn, BestRow, PlaceWidth, PlaceHeight);
            Area = new Rectangle(BestPlace.X + (PlaceWidth - Width) / 2, BestPlace.Y + (PlaceHeight - Height) / 2, Width, Height);
            if (BestColumn == 0)
            {
                Area.X += ScreenMargin;
            }

            if (BestRow == 0)
            {
                Area.Y += ScreenMargin;
            }
        }

        private static Rectangle GetPlace(int Column, int Row, int Width, int Height)
        {
            Rectangle ActivePlace = new Rectangle(0, 0, Width, Height);
            if (Column > 0)
            {
                ActivePlace.X = Column * (PlaceScreenWidth - Width) / 2 + ScreenMargin;
            }

            if (Row > 0)
            {
                ActivePlace.Y = Row * (PlaceScreenHeight - Height) / 2 + ScreenMargin;
            }

            if (Column != 1)
            {
                ActivePlace.Width += ScreenMargin;
            }

            if (Row != 1)
            {
                ActivePlace.Height += ScreenMargin;
            }

            return ActivePlace;
        }

        private static float GetDistance(Rectangle ActivePlace, Point Spot)
        {
            return Vector2.Distance(new Vector2(ActivePlace.X + ActivePlace.Width / 2, ActivePlace.Y + ActivePlace.Height / 2), new Vector2(Spot.X, Spot.Y));
        }

        public Point GetTextPlace()
        {
            return new Point(Area.X + TextLeft + TextShift, Area.Y + TextTop);
        }

        /// <summary>
        /// DrawMesWin's MES_WIN_FUKIDASHI: a dark edge around it, its shadow, then the balloon, all grown by Fade.
        /// </summary>
        public void Draw(float Fade)
        {
            ListVertex.Clear();
            for (int P = 0; P < EdgePasses; ++P)
            {
                AddBalloon(-1, -1, Fade, EdgeColor, EdgeColor, TailEdgeColor);
                AddBalloon(1, -1, Fade, EdgeColor, EdgeColor, TailEdgeColor);
                AddBalloon(-1, 1, Fade, EdgeColor, EdgeColor, TailEdgeColor);
                AddBalloon(1, 1, Fade, EdgeColor, EdgeColor, TailEdgeColor);
            }

            AddRim(GetRim(ShadowDrop, ShadowDrop, Fade), GetSpotAt(MiddlePart, ShadowDrop, ShadowDrop, Fade), ShadowColor, ShadowColor);
            AddBalloon(0, 0, Fade, MiddleColor, RimColor, RimColor);

            BlendState OldBlend = Device.BlendState;
            DepthStencilState OldDepth = Device.DepthStencilState;
            RasterizerState OldRasterizer = Device.RasterizerState;
            Device.BlendState = BlendState.AlphaBlend;
            Device.DepthStencilState = DepthStencilState.None;
            Device.RasterizerState = RasterizerState.CullNone;
            foreach (EffectPass ActivePass in ShapeEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                Device.DrawUserPrimitives(PrimitiveType.TriangleList, ListVertex.ToArray(), 0, ListVertex.Count / 3);
            }

            Device.BlendState = OldBlend;
            Device.DepthStencilState = OldDepth;
            Device.RasterizerState = OldRasterizer;
        }

        /// <summary>
        /// A point of the balloon while it grows: the shape is turned half around, as the game draws it.
        /// </summary>
        private Vector2 GetSpotAt(Vector2 Part, int ShiftX, int ShiftY, float Fade)
        {
            Vector2 Origin = GetGrownSpot(new Vector2(Area.X, Area.Y), Fade);
            return new Vector2((int)Origin.X + (int)(Area.Width * Fade * (1f - Part.X)) + ShiftX, (int)Origin.Y + (int)(Area.Height * Fade * (1f - Part.Y)) + ShiftY);
        }

        private Vector2 GetGrownSpot(Vector2 Spot, float Fade)
        {
            return Vector2.Lerp(new Vector2(Area.X + Area.Width / 2, Area.Y + Area.Height / 2), Spot, Fade);
        }

        private Vector2[] GetRim(int ShiftX, int ShiftY, float Fade)
        {
            Vector2[] ArraySpot = new Vector2[ArrayRim.Length];
            for (int R = 0; R < ArrayRim.Length; ++R)
            {
                ArraySpot[R] = GetSpotAt(ArrayRim[R], ShiftX, ShiftY, Fade);
            }

            return ArraySpot;
        }

        private void AddBalloon(int ShiftX, int ShiftY, float Fade, Color InsideColor, Color OutsideColor, Color TailColor)
        {
            Vector2[] ArraySpot = GetRim(ShiftX, ShiftY + 1, Fade);
            AddRim(ArraySpot, GetSpotAt(MiddlePart, ShiftX, ShiftY + 1, Fade), InsideColor, OutsideColor);
            if (HasTail)
            {
                AddTail(ArraySpot, new Vector2(ShiftX, ShiftY), Fade, TailColor);
            }
        }

        private void AddRim(Vector2[] ArraySpot, Vector2 Middle, Color InsideColor, Color OutsideColor)
        {
            for (int R = 0; R < ArraySpot.Length - 1; ++R)
            {
                AddVertex(Middle, InsideColor);
                AddVertex(ArraySpot[R], OutsideColor);
                AddVertex(ArraySpot[R + 1], OutsideColor);
            }
        }

        /// <summary>
        /// The tail from the balloon toward the speaker's head, whose sides start where they leave the rim.
        /// </summary>
        private void AddTail(Vector2[] ArraySpot, Vector2 Shift, float Fade, Color TailColor)
        {
            Vector2 Root = new Vector2(TailRoot.X, TailRoot.Y);
            Vector2 Way = new Vector2(SpeakerSpot.X, SpeakerSpot.Y) - Root;
            if (Way.Length() <= 0f)
            {
                return;
            }

            Way.Normalize();
            Vector2 Side = new Vector2(Way.Y, -Way.X) * TailHalfWidth;
            Vector2 Tip = GetGrownSpot(Root + Way * TailLength, Fade) + Shift;
            AddVertex(Tip, TailColor);
            AddVertex(GetRimCrossing(ArraySpot, Tip, GetGrownSpot(Root - Side, Fade) + Shift), TailColor);
            AddVertex(GetRimCrossing(ArraySpot, Tip, GetGrownSpot(Root + Side, Fade) + Shift), TailColor);
        }

        private static Vector2 GetRimCrossing(Vector2[] ArraySpot, Vector2 Tip, Vector2 Base)
        {
            Vector2 Line = Base - Tip;
            for (int R = 0; R < ArraySpot.Length - 1; ++R)
            {
                Vector2 Edge = ArraySpot[R + 1] - ArraySpot[R];
                Vector2 Gap = ArraySpot[R] - Tip;
                float Divider = Line.X * Edge.Y - Line.Y * Edge.X;
                if (Divider == 0f)
                {
                    continue;
                }

                float AlongLine = (Gap.X * Edge.Y - Gap.Y * Edge.X) / Divider;
                float AlongEdge = (Gap.X * Line.Y - Gap.Y * Line.X) / Divider;
                if (AlongLine >= 0f && AlongLine <= 1f && AlongEdge >= 0f && AlongEdge <= 1f)
                {
                    return Tip + Line * AlongLine;
                }
            }

            return Base;
        }

        private void AddVertex(Vector2 Spot, Color SpotColor)
        {
            ListVertex.Add(new VertexPositionColor(new Vector3(Spot, 0f), SpotColor));
        }
    }
}
