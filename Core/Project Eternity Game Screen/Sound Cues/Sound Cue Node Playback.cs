using System.Collections.Generic;

namespace ProjectEternity.Core.Sounds
{
    /// <summary>
    /// A node of a cue as one playing sound plays it, with the playbacks of the node's children, null for a missing child.
    /// Each update, the sound's first node is parsed: each node passes the volume and pitch it gives to its children down to the sound files.
    /// What a node draws as it starts stays until a loop above it starts its children over, which resets the node.
    /// </summary>
    public abstract class SoundCueNodePlayback
    {
        protected readonly SoundCuePlayback ActiveSound;
        protected readonly List<SoundCueNodePlayback> ListChildPlayback;

        protected SoundCueNodePlayback(SoundCuePlayback ActiveSound, SoundCueNode PlayedNode)
        {
            this.ActiveSound = ActiveSound;
            ListChildPlayback = new List<SoundCueNodePlayback>();
            foreach (int ChildIndex in PlayedNode.ListChildIndex)
            {
                if (ChildIndex < 0)
                {
                    ListChildPlayback.Add(null);
                }
                else
                {
                    ListChildPlayback.Add(ActiveSound.Cue.ListNode[ChildIndex].CreatePlayback(ActiveSound));
                }
            }
        }

        /// <summary>
        /// Plays the node with what its parents give it and returns whether a sound file under it plays or it waits to play one.
        /// </summary>
        public abstract bool Parse(SoundCueParseState ParentState);

        /// <summary>
        /// Stops the sound files under the node and forgets what it and the nodes under it drew, so they draw again the next time they are parsed.
        /// </summary>
        public virtual void Reset()
        {
            ResetChildren();
        }

        /// <summary>
        /// The count of sound files under the node that a loop above waits for before it starts its children over;
        /// a Random node counts only the child it picked.
        /// </summary>
        public virtual int GetWaveCount()
        {
            int WaveCount = 0;
            foreach (SoundCueNodePlayback ChildPlayback in ListChildPlayback)
            {
                if (ChildPlayback != null)
                {
                    WaveCount += ChildPlayback.GetWaveCount();
                }
            }

            return WaveCount;
        }

        protected void ResetChildren()
        {
            foreach (SoundCueNodePlayback ChildPlayback in ListChildPlayback)
            {
                if (ChildPlayback != null)
                {
                    ChildPlayback.Reset();
                }
            }
        }

        protected int GetChildWaveCount(int ChildIndex)
        {
            if (ChildIndex < 0 || ChildIndex >= ListChildPlayback.Count || ListChildPlayback[ChildIndex] == null)
            {
                return 0;
            }

            return ListChildPlayback[ChildIndex].GetWaveCount();
        }

        protected bool ParseChild(int ChildIndex, SoundCueParseState ChildState)
        {
            if (ChildIndex < 0 || ChildIndex >= ListChildPlayback.Count)
            {
                return false;
            }

            SoundCueNodePlayback ChildPlayback = ListChildPlayback[ChildIndex];
            if (ChildPlayback == null)
            {
                return false;
            }

            return ChildPlayback.Parse(ChildState);
        }

        protected bool ParseChildren(SoundCueParseState ParentState)
        {
            bool IsActive = false;
            for (int C = 0; C < ListChildPlayback.Count; ++C)
            {
                if (ParseChild(C, new SoundCueParseState(ParentState)))
                {
                    IsActive = true;
                }
            }

            return IsActive;
        }
    }
}
