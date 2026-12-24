using System;
using System.Collections.Generic;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The opacity keys of a scene that play the texture animations of its characters, such as "e120p24a.Face 2" for the group 2 of e120p24a: played
    /// at 100, stopped at 0, and at 50 only played while the text of a page is being written, for the mouth of the one who speaks. A key whose name goes
    /// on with a page and a time, "e120p24a.Face 2 page 1 after 60", comes once the first page of the dialogue on its frame has been up for 60 frames.
    /// </summary>
    public class EditedSceneFaces
    {
        public const char PartSeparator = '.';
        public const string FaceName = "Face ";
        private const int SpeakingPercent = 50;
        private const string PageName = " page ";
        private const string AfterName = " after ";

        private readonly SceneOpacity[] ArrayFaceCue;

        /// <summary>
        /// The page and the time in it of each key kept, NoPage for one that comes with its frame.
        /// </summary>
        private readonly int[] ArrayFacePage;
        private readonly int[] ArrayFacePageFrame;

        public EditedSceneFaces()
        {
            ArrayFaceCue = new SceneOpacity[MonsterTextureGroup.GroupCount];
            ArrayFacePage = new int[MonsterTextureGroup.GroupCount];
            ArrayFacePageFrame = new int[MonsterTextureGroup.GroupCount];
        }

        /// <summary>
        /// Keeps the last key of each group of a character up to a frame and, on that frame, up to the time of Clock in its dialogue.
        /// </summary>
        public void ReadCues(List<SceneOpacity> ListCue, string ModelName, int Frame, EditedScenePageClock Clock)
        {
            string FaceStart = ModelName + PartSeparator + FaceName;
            Array.Clear(ArrayFaceCue, 0, ArrayFaceCue.Length);
            foreach (SceneOpacity ActiveCue in ListCue)
            {
                int Face;
                int Page;
                int PageFrame;
                if (ActiveCue.Frame > Frame || !ActiveCue.ObjectName.StartsWith(FaceStart, StringComparison.Ordinal)
                    || !ReadName(ActiveCue.ObjectName.Substring(FaceStart.Length), out Face, out Page, out PageFrame) || Face < 0 || Face >= ArrayFaceCue.Length)
                {
                    continue;
                }

                bool IsReached = ActiveCue.Frame < Frame || Page == EditedScenePageClock.NoPage
                    || (Clock.StoryFrame == Frame && !IsLater(Page, PageFrame, Clock.PageIndex, Clock.PageFrame));
                if (IsReached && (ArrayFaceCue[Face] == null || ActiveCue.Frame > ArrayFaceCue[Face].Frame
                    || (ActiveCue.Frame == ArrayFaceCue[Face].Frame && !IsLater(ArrayFacePage[Face], ArrayFacePageFrame[Face], Page, PageFrame))))
                {
                    ArrayFaceCue[Face] = ActiveCue;
                    ArrayFacePage[Face] = Page;
                    ArrayFacePageFrame[Face] = PageFrame;
                }
            }
        }

        /// <summary>
        /// Whether a time in a dialogue comes after another one.
        /// </summary>
        private static bool IsLater(int Page, int PageFrame, int OtherPage, int OtherPageFrame)
        {
            return Page > OtherPage || (Page == OtherPage && PageFrame > OtherPageFrame);
        }

        /// <summary>
        /// Reads what follows "Face " in the name of a key: the group and, after it, the page counted from 1 and the frames it has been up.
        /// </summary>
        private static bool ReadName(string KeyName, out int Face, out int Page, out int PageFrame)
        {
            Page = EditedScenePageClock.NoPage;
            PageFrame = 0;
            int PageStart = KeyName.IndexOf(PageName, StringComparison.Ordinal);
            if (PageStart < 0)
            {
                return int.TryParse(KeyName, out Face);
            }

            int AfterStart = KeyName.IndexOf(AfterName, PageStart, StringComparison.Ordinal);
            if (AfterStart < PageStart + PageName.Length)
            {
                Face = 0;
                return false;
            }

            string PageNumber = KeyName.Substring(PageStart + PageName.Length, AfterStart - PageStart - PageName.Length);
            if (!int.TryParse(KeyName.Substring(0, PageStart), out Face) || !int.TryParse(PageNumber, out Page) || Page < 1)
            {
                return false;
            }

            --Page;
            return int.TryParse(KeyName.Substring(AfterStart + AfterName.Length), out PageFrame);
        }

        /// <summary>
        /// Whether a group plays, by the keys read. One without a key goes on as it is.
        /// </summary>
        public bool IsPlayed(int Face, bool IsPlaying, bool IsTextWriting)
        {
            if (ArrayFaceCue[Face] == null)
            {
                return IsPlaying;
            }

            return ArrayFaceCue[Face].Percent > SpeakingPercent || (ArrayFaceCue[Face].Percent == SpeakingPercent && IsTextWriting);
        }

        /// <summary>
        /// A page that waits for OK shows, and its letters have not all come yet.
        /// </summary>
        public static bool IsTextWriting(CinematicPlayback Playback)
        {
            return Playback.WaitingForConfirm && Playback.GetVisibleDialogueCharacterCount() < Playback.GetDialogueText().Length;
        }
    }
}
