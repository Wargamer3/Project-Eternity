using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The ideas going round in Max's thought balloon (SetNetaCircle, CancelNetaCircle, CalcTex), up to the three an invention takes, and those on their way
    /// back to the board.
    /// </summary>
    public class InventionCircle
    {
        private const float FullRadius = 40f;
        private const float RadiusStep = 0.44444445f;
        private const float TurnStep = MathHelper.Pi / 60f;
        private const float PickTurn = 0.05235988f;
        private const float MoveRate = 6f;
        private const float HomeDistance = 2f;

        public readonly List<InventionPick> ListPick;
        private readonly List<InventionPick> ListReturning;
        private float Angle;
        private float Radius;

        public InventionCircle()
        {
            ListPick = new List<InventionPick>();
            ListReturning = new List<InventionPick>();
            Angle = 0f;
            Radius = FullRadius;
        }

        public bool IsFull
        {
            get
            {
                return ListPick.Count >= InventionRecipe.IdeaCount;
            }
        }

        public void Add(InventionPick NewPick)
        {
            ListPick.Add(NewPick);
            Angle += PickTurn;
        }

        /// <summary>
        /// The last idea goes back. False when there was none.
        /// </summary>
        public bool TakeBack()
        {
            if (ListPick.Count == 0)
            {
                return false;
            }

            ListReturning.Add(ListPick[ListPick.Count - 1]);
            ListPick.RemoveAt(ListPick.Count - 1);
            return true;
        }

        public void Clear()
        {
            ListPick.Clear();
            ListReturning.Clear();
        }

        /// <summary>
        /// The photo is in the balloon or not back at its place yet.
        /// </summary>
        public bool HasPhoto(Photo AskedPhoto)
        {
            return HasPhoto(ListPick, AskedPhoto) || HasPhoto(ListReturning, AskedPhoto);
        }

        private static bool HasPhoto(List<InventionPick> ListSearched, Photo AskedPhoto)
        {
            foreach (InventionPick ActivePick in ListSearched)
            {
                if (ActivePick.PickedPhoto == AskedPhoto)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The idea was taken from the book.
        /// </summary>
        public bool HasBookIdea(int IdeaNumber)
        {
            foreach (InventionPick ActivePick in ListPick)
            {
                if (ActivePick.PickedPhoto == null && ActivePick.IdeaNumber == IdeaNumber)
                {
                    return true;
                }
            }

            return false;
        }

        public List<int> GetIdeas()
        {
            List<int> ListIdea = new List<int>();
            foreach (InventionPick ActivePick in ListPick)
            {
                ListIdea.Add(ActivePick.IdeaNumber);
            }

            return ListIdea;
        }

        /// <summary>
        /// The ideas put at once where they go round, wide apart again.
        /// </summary>
        public void Snap(Vector2 Center)
        {
            Radius = FullRadius;
            for (int P = 0; P < ListPick.Count; ++P)
            {
                ListPick[P].Position = GetGoal(P, Center);
            }
        }

        private Vector2 GetGoal(int Pick, Vector2 Center)
        {
            float PickAngle = Angle + MathHelper.TwoPi / ListPick.Count * Pick;
            return Center + new Vector2((float)Math.Cos(PickAngle), (float)Math.Sin(PickAngle)) * Radius;
        }

        /// <summary>
        /// One frame round the balloon's middle; the ideas come together while Max thinks.
        /// </summary>
        public void Step(Vector2 Center, bool IsThinking)
        {
            if (IsThinking)
            {
                Radius = Math.Max(0f, Radius - RadiusStep);
            }
            else
            {
                Radius = FullRadius;
            }

            Angle += TurnStep;
            if (Angle >= MathHelper.Pi)
            {
                Angle -= MathHelper.TwoPi;
            }

            for (int P = 0; P < ListPick.Count; ++P)
            {
                InventionPick ActivePick = ListPick[P];
                ActivePick.Position += (GetGoal(P, Center) - ActivePick.Position) / MoveRate;
            }

            for (int P = ListReturning.Count - 1; P >= 0; --P)
            {
                InventionPick ActivePick = ListReturning[P];
                ActivePick.Position += (ActivePick.Home - ActivePick.Position) / MoveRate;
                if (ActivePick.PickedPhoto == null || Vector2.Distance(ActivePick.Home, ActivePick.Position) < HomeDistance)
                {
                    ListReturning.RemoveAt(P);
                }
            }
        }

        public void Draw(CustomSpriteBatch g, PhotoPainter Photos, float Opacity)
        {
            DrawPicks(g, Photos, ListPick, Opacity);
            DrawPicks(g, Photos, ListReturning, Opacity);
        }

        private static void DrawPicks(CustomSpriteBatch g, PhotoPainter Photos, List<InventionPick> ListDrawn, float Opacity)
        {
            foreach (InventionPick ActivePick in ListDrawn)
            {
                if (ActivePick.PickedPhoto == null)
                {
                    Photos.DrawIdeaIcon(g, ActivePick.Position, Opacity);
                }
                else
                {
                    Photos.DrawPhoto(g, ActivePick.PickedPhoto, ActivePick.Position, PhotoPainter.BoardScale, Opacity);
                }
            }
        }
    }
}
