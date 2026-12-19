using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One record a texture animation applies this tick, with the whole pixels its scroll stands at ((int) scroll_x, (int) scroll_y).
    /// </summary>
    public struct MonsterTextureStroke
    {
        public readonly MonsterTextureFrame Frame;
        public readonly int ScrollX;
        public readonly int ScrollY;

        public MonsterTextureStroke(MonsterTextureFrame Frame, int ScrollX, int ScrollY)
        {
            this.Frame = Frame;
            this.ScrollX = ScrollX;
            this.ScrollY = ScrollY;
        }
    }

    /// <summary>
    /// A monster's own CTextureAnime: which of its kind's TEX_ANIME groups are on, the record each stands on, the ticks spent on it and
    /// where each scroll is. CMonstorUnit draws each monster after TextureAnime(42), which applies and steps its groups once a frame.
    /// </summary>
    public class MonsterTextureAnimator
    {
        private readonly MonsterTextureGroup[] ArrayGroup;
        private readonly bool[] ArrayEnabled;
        private readonly int[] ArrayCurrent;
        private readonly int[] ArrayTick;
        private readonly Vector2[][] ArrayScroll;

        /// <summary>
        /// LoadCFGFile: every group off, then those whose TEX_ANIME line turns them on.
        /// </summary>
        public MonsterTextureAnimator(List<MonsterTextureGroup> ListGroup)
        {
            ArrayGroup = new MonsterTextureGroup[MonsterTextureGroup.GroupCount];
            ArrayEnabled = new bool[MonsterTextureGroup.GroupCount];
            ArrayCurrent = new int[MonsterTextureGroup.GroupCount];
            ArrayTick = new int[MonsterTextureGroup.GroupCount];
            ArrayScroll = new Vector2[MonsterTextureGroup.GroupCount][];
            foreach (MonsterTextureGroup ActiveGroup in ListGroup)
            {
                int Number = ActiveGroup.Number;
                if (Number < 0 || Number >= MonsterTextureGroup.GroupCount || ArrayGroup[Number] != null)
                {
                    continue;
                }

                ArrayGroup[Number] = ActiveGroup;
                ArrayEnabled[Number] = ActiveGroup.IsEnabled;
                ArrayScroll[Number] = new Vector2[ActiveGroup.ListFrame.Count];
            }
        }

        /// <summary>
        /// Whether any group could ever play (a kind with none needs no textures of its own).
        /// </summary>
        public bool HasGroups
        {
            get
            {
                for (int G = 0; G < MonsterTextureGroup.GroupCount; ++G)
                {
                    if (ArrayGroup[G] != null && ArrayGroup[G].ListFrame.Count > 0)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public bool IsEnabled(int Group)
        {
            if (Group < 0 || Group >= MonsterTextureGroup.GroupCount)
            {
                return false;
            }

            return ArrayEnabled[Group];
        }

        /// <summary>
        /// The record a group stands on, as its index in the group's frames.
        /// </summary>
        public int GetCurrentFrame(int Group)
        {
            if (Group < 0 || Group >= MonsterTextureGroup.GroupCount)
            {
                return 0;
            }

            return ArrayCurrent[Group];
        }

        /// <summary>
        /// TexAnimeOn: the group plays from where it stands.
        /// </summary>
        public void Enable(int Group)
        {
            if (Group < 0 || Group >= MonsterTextureGroup.GroupCount)
            {
                return;
            }

            ArrayEnabled[Group] = true;
        }

        /// <summary>
        /// TexAnimeOff: the group stops and goes back to its first record; its scrolls stay where they are.
        /// </summary>
        public void Disable(int Group)
        {
            if (Group < 0 || Group >= MonsterTextureGroup.GroupCount)
            {
                return;
            }

            ArrayEnabled[Group] = false;
            ArrayCurrent[Group] = 0;
            ArrayTick[Group] = 0;
        }

        /// <summary>
        /// CTextureAnime::TexAnime: first every enabled group's current record turns on its linked group; then each enabled group, in number
        /// order, applies its current record and the ones after it while they last 0 ticks, moves the scrolls it applied, and counts a
        /// tick: a held record (-1) stays, another gives way to the next record (back to the first after the last) once its ticks pass its
        /// duration. ListStroke receives what was applied, in order.
        /// </summary>
        public void Step(List<MonsterTextureStroke> ListStroke)
        {
            ListStroke.Clear();
            for (int G = 0; G < MonsterTextureGroup.GroupCount; ++G)
            {
                if (ArrayEnabled[G] && HasFrames(G))
                {
                    int LinkedGroup = ArrayGroup[G].ListFrame[ArrayCurrent[G]].LinkedGroup;
                    if (LinkedGroup >= 0)
                    {
                        Enable(LinkedGroup);
                    }
                }
            }

            for (int G = 0; G < MonsterTextureGroup.GroupCount; ++G)
            {
                if (!ArrayEnabled[G] || !HasFrames(G))
                {
                    continue;
                }

                List<MonsterTextureFrame> ListFrame = ArrayGroup[G].ListFrame;
                int F = ArrayCurrent[G];
                while (true)
                {
                    MonsterTextureFrame ActiveFrame = ListFrame[F];
                    Vector2 Scroll = ArrayScroll[G][F];
                    ListStroke.Add(new MonsterTextureStroke(ActiveFrame, (int)Scroll.X, (int)Scroll.Y));
                    if (ActiveFrame.Kind == MonsterTextureFrame.FrameKinds.Scroll)
                    {
                        ArrayScroll[G][F] = GetNextScroll(ActiveFrame, Scroll);
                    }

                    if (ActiveFrame.Duration != 0 || F + 1 >= ListFrame.Count)
                    {
                        break;
                    }

                    ++F;
                }

                ++ArrayTick[G];
                if (ListFrame[F].Duration < 0)
                {
                    ArrayTick[G] = 0;
                }
                else if (ArrayTick[G] > ListFrame[F].Duration)
                {
                    ArrayTick[G] = 0;
                    ArrayCurrent[G] = (ArrayCurrent[G] + 1) % ListFrame.Count;
                }
            }
        }

        private bool HasFrames(int Group)
        {
            return ArrayGroup[Group] != null && ArrayGroup[Group].ListFrame.Count > 0;
        }

        /// <summary>
        /// A scroll moved by its steps and wrapped within the rectangle's width and height.
        /// </summary>
        public static Vector2 GetNextScroll(MonsterTextureFrame ActiveFrame, Vector2 Scroll)
        {
            if (ActiveFrame.ScrollStepX != 0f)
            {
                Scroll.X += ActiveFrame.ScrollStepX;
                if (Scroll.X >= ActiveFrame.Width)
                {
                    Scroll.X -= ActiveFrame.Width;
                }

                if (Scroll.X < 0f)
                {
                    Scroll.X += ActiveFrame.Width;
                }
            }

            if (ActiveFrame.ScrollStepY != 0f)
            {
                Scroll.Y += ActiveFrame.ScrollStepY;
                if (Scroll.Y >= ActiveFrame.Height)
                {
                    Scroll.Y -= ActiveFrame.Height;
                }

                if (Scroll.Y < 0f)
                {
                    Scroll.Y += ActiveFrame.Height;
                }
            }

            return Scroll;
        }
    }
}
