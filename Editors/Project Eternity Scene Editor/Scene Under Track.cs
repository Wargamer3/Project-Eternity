using System;
using System.Collections.Generic;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// What the scene plays of one kind under a box that plays while it goes on, on the frames of that box. It is only there to be seen: its entries belong to the scene.
    /// </summary>
    public sealed class SceneUnderTrack : SceneWorkbenchTrack
    {
        private readonly SceneShownPath ShownPath;
        private readonly SceneRouteTrack RouteTrack;
        // The frame of the route the box starts on, and the length of the box.
        private readonly int StartFrame;
        private readonly int BoxLength;
        public readonly List<object> ListUnderEntry;

        private SceneUnderTrack(SceneShownPath ShownPath, SceneRouteTrack RouteTrack, int StartFrame, int BoxLength)
            : base(RouteTrack)
        {
            this.ShownPath = ShownPath;
            this.RouteTrack = RouteTrack;
            this.StartFrame = StartFrame;
            this.BoxLength = BoxLength;
            ListUnderEntry = new List<object>();
            object LastCamera = null;
            foreach (object Entry in ListEntry)
            {
                int EntryFrame = GetFrame(Entry);
                if (EntryFrame >= BoxLength || !IsUnder(Entry))
                {
                    continue;
                }

                if (IsCameraChangeTrack && EntryFrame <= 0)
                {
                    // The box starts on the last camera chosen before it.
                    if (LastCamera == null || GetFrame(LastCamera) <= EntryFrame)
                    {
                        LastCamera = Entry;
                    }
                }
                else if (EntryFrame >= 0 || (HasEndFrame && EntryFrame + GetDuration(Entry) > 0))
                {
                    ListUnderEntry.Add(Entry);
                }
            }

            if (LastCamera != null)
            {
                ListUnderEntry.Add(LastCamera);
            }
        }

        public static List<SceneUnderTrack> CreateTracks(SceneShownPath ShownPath, List<SceneWorkbenchTrack> ListSceneTrack, int StartFrame, int BoxLength)
        {
            List<SceneUnderTrack> ListUnderTrack = new List<SceneUnderTrack>();
            foreach (SceneWorkbenchTrack SceneTrack in ListSceneTrack)
            {
                SceneRouteTrack RouteTrack = SceneTrack as SceneRouteTrack;
                if (RouteTrack != null && RouteTrack.ListEntry.Count > 0)
                {
                    SceneUnderTrack UnderTrack = new SceneUnderTrack(ShownPath, RouteTrack, StartFrame, BoxLength);
                    if (UnderTrack.ListUnderEntry.Count > 0)
                    {
                        ListUnderTrack.Add(UnderTrack);
                    }
                }
            }

            return ListUnderTrack;
        }

        // What answers play over the scene isn't the scene's.
        private bool IsUnder(object Entry)
        {
            SceneAnswer EntryAnswer = ShownPath.GetAnswer(RouteTrack.GetTimeline(Entry));
            return EntryAnswer == null || !EntryAnswer.PlaysWithScene();
        }

        public override int GetFrame(object Entry)
        {
            return RouteTrack.GetFrame(Entry) - StartFrame;
        }

        /// <summary>
        /// An animation without an end goes on until the next one of its track.
        /// </summary>
        public override int GetDuration(object Entry)
        {
            SceneModelClip ModelClip = Entry as SceneModelClip;
            if (ModelClip == null || ModelClip.EndFrame >= 0)
            {
                return RouteTrack.GetDuration(Entry);
            }

            int ClipFrame = GetFrame(Entry);
            int EndFrame = BoxLength;
            foreach (object NextClip in ListEntry)
            {
                int NextFrame = GetFrame(NextClip);
                if (NextFrame > ClipFrame && IsUnder(NextClip))
                {
                    EndFrame = Math.Min(EndFrame, NextFrame);
                }
            }

            return Math.Max(1, EndFrame - ClipFrame);
        }
    }
}
