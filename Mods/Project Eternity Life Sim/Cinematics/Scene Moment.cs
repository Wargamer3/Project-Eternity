using System.Collections.Generic;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A frame of a scene, counted from the start of the part an outline gives an address to. The answers that lead to that part are given on the way.
    /// </summary>
    public sealed class SceneMoment
    {
        private readonly string Address;
        private readonly int Frame;

        // Address: a box, a dialogue, a page, a cue or the whole scene, as SceneOutline writes it.
        public SceneMoment(string Address, int Frame)
        {
            this.Address = Address;
            this.Frame = Frame;
        }

        // False when the scene never reaches that frame.
        public bool Show(CinematicPlayback Playback)
        {
            SceneOutlineEntry ShownEntry = new SceneOutline(Playback.PlayingScene).GetEntry(Address);
            Playback.ShowAnswers(GetAnswersBefore(ShownEntry), null);
            int ShownFrame = Frame;
            if (ShownEntry.Cue != null)
            {
                // A cue or a dialogue: the frame counts from its first one, in the timeline that holds it.
                ShownFrame += ShownEntry.Cue.Frame;
            }

            SceneOutlineEntry TimelineEntry = ShownEntry;
            while (TimelineEntry.Timeline == null && TimelineEntry.Page == null)
            {
                TimelineEntry = TimelineEntry.Holder;
            }

            if (TimelineEntry.Page != null)
            {
                Playback.ScrubToPage(TimelineEntry.Dialogue, TimelineEntry.Dialogue.ListPage.IndexOf(TimelineEntry.Page), ShownFrame);
                return true;
            }

            if (ShownFrame >= TimelineEntry.Timeline.GetLength())
            {
                return false;
            }

            if (TimelineEntry.Holder != null)
            {
                // The path through the answers is made by the first scrub.
                Playback.ScrubTo(0);
                ShownFrame = Playback.PlayingRoute.GetRouteFrame(TimelineEntry.Timeline, ShownFrame);
                if (ShownFrame < 0)
                {
                    return false;
                }
            }

            Playback.ScrubTo(ShownFrame);
            return true;
        }

        // Before a playback reads the scene. A dialogue that waits for the player closes on its own frame in the game: its length only keeps it in view on the
        // timeline of the Scene Workbench.
        public static void CloseWaitingDialogues(CinematicScene ShownScene)
        {
            foreach (CinematicScene SceneTimeline in ShownScene.GetAllTimelines())
            {
                foreach (SceneDialogue SpokenDialogue in SceneTimeline.ListDialogue)
                {
                    if (SpokenDialogue.WaitForConfirm)
                    {
                        SpokenDialogue.Duration = 1;
                    }
                }
            }
        }

        private static HashSet<SceneAnswer> GetAnswersBefore(SceneOutlineEntry ShownEntry)
        {
            HashSet<SceneAnswer> SetAnswer = new HashSet<SceneAnswer>();
            SceneOutlineEntry HoldingEntry = ShownEntry;
            while (HoldingEntry != null)
            {
                if (HoldingEntry.Answer != null)
                {
                    SetAnswer.Add(HoldingEntry.Answer);
                }

                HoldingEntry = HoldingEntry.Holder;
            }

            return SetAnswer;
        }
    }
}
