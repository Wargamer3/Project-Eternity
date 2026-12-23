using System;
using System.Collections.Generic;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// The entries selected on a timeline, each with its track. The settings, the marked object and the dialogue shown are those of the main one.
    /// </summary>
    public sealed class SceneTimelineSelection
    {
        private readonly Dictionary<object, SceneWorkbenchTrack> DicTrackByEntry;
        private SceneWorkbenchTrack _MainTrack;
        private object _MainEntry;

        // A track can be selected without any of its entries.
        public SceneWorkbenchTrack MainTrack
        {
            get
            {
                return _MainTrack;
            }
        }

        public object MainEntry
        {
            get
            {
                return _MainEntry;
            }
        }

        public int Count
        {
            get
            {
                return DicTrackByEntry.Count;
            }
        }

        public SceneTimelineSelection()
        {
            DicTrackByEntry = new Dictionary<object, SceneWorkbenchTrack>();
        }

        public bool Contains(object Entry)
        {
            return DicTrackByEntry.ContainsKey(Entry);
        }

        /// <summary>
        /// Selects one entry only, or a track without any entry.
        /// </summary>
        public void Select(SceneWorkbenchTrack EntryTrack, object Entry)
        {
            DicTrackByEntry.Clear();
            _MainTrack = EntryTrack;
            _MainEntry = Entry;
            if (Entry != null)
            {
                DicTrackByEntry.Add(Entry, EntryTrack);
            }
        }

        /// <summary>
        /// Selects every entry of a set that these tracks hold. The main one is the entry asked for, or the first found.
        /// </summary>
        public void SelectAll(List<SceneWorkbenchTrack> ListTrack, HashSet<object> SetEntry, object NextMainEntry)
        {
            Select(null, null);
            foreach (SceneWorkbenchTrack SceneTrack in ListTrack)
            {
                if (DicTrackByEntry.Count == SetEntry.Count)
                {
                    return;
                }

                foreach (object Entry in SceneTrack.ListEntry)
                {
                    if (SetEntry.Contains(Entry) && !DicTrackByEntry.ContainsKey(Entry))
                    {
                        DicTrackByEntry.Add(Entry, SceneTrack);
                        if (_MainEntry == null || Entry == NextMainEntry)
                        {
                            _MainTrack = SceneTrack;
                            _MainEntry = Entry;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Adds an entry, or takes one already selected, as the main one.
        /// </summary>
        public void Add(SceneWorkbenchTrack EntryTrack, object Entry)
        {
            DicTrackByEntry[Entry] = EntryTrack;
            _MainTrack = EntryTrack;
            _MainEntry = Entry;
        }

        public void Remove(object Entry)
        {
            DicTrackByEntry.Remove(Entry);
            if (Entry != _MainEntry)
            {
                return;
            }

            _MainEntry = null;
            foreach (KeyValuePair<object, SceneWorkbenchTrack> SelectedEntry in DicTrackByEntry)
            {
                _MainTrack = SelectedEntry.Value;
                _MainEntry = SelectedEntry.Key;
                return;
            }
        }

        /// <summary>
        /// Follows the entries to the tracks that hold them now. Those that are gone leave the selection.
        /// </summary>
        public void ChangeTracks(List<SceneWorkbenchTrack> ListTrack)
        {
            // They are nearly always on the same tracks as before: those are read first, captured scenes have hundreds of thousands of entries.
            HashSet<SceneWorkbenchTrack> SetPreviousTrack = GetTracks();
            List<SceneWorkbenchTrack> ListOrderedTrack = new List<SceneWorkbenchTrack>();
            List<SceneWorkbenchTrack> ListOtherTrack = new List<SceneWorkbenchTrack>();
            foreach (SceneWorkbenchTrack SceneTrack in ListTrack)
            {
                List<SceneWorkbenchTrack> ListFoundTrack = ListOtherTrack;
                foreach (SceneWorkbenchTrack PreviousTrack in SetPreviousTrack)
                {
                    if (SceneTrack.IsSameTrack(PreviousTrack))
                    {
                        ListFoundTrack = ListOrderedTrack;
                    }
                }

                ListFoundTrack.Add(SceneTrack);
            }

            ListOrderedTrack.AddRange(ListOtherTrack);
            SelectAll(ListOrderedTrack, GetEntries(), _MainEntry);
        }

        public HashSet<object> GetEntries()
        {
            return new HashSet<object>(DicTrackByEntry.Keys);
        }

        /// <summary>
        /// The entries from the main one on, as the settings are shown.
        /// </summary>
        public object[] GetShownEntries()
        {
            List<object> ListShownEntry = new List<object>();
            ListShownEntry.Add(_MainEntry);
            foreach (object Entry in DicTrackByEntry.Keys)
            {
                if (Entry != _MainEntry)
                {
                    ListShownEntry.Add(Entry);
                }
            }

            return ListShownEntry.ToArray();
        }

        public HashSet<SceneWorkbenchTrack> GetTracks()
        {
            return new HashSet<SceneWorkbenchTrack>(DicTrackByEntry.Values);
        }

        public int GetFirstFrame()
        {
            int FirstFrame = int.MaxValue;
            foreach (KeyValuePair<object, SceneWorkbenchTrack> SelectedEntry in DicTrackByEntry)
            {
                FirstFrame = Math.Min(FirstFrame, SelectedEntry.Value.GetFrame(SelectedEntry.Key));
            }

            return FirstFrame;
        }

        public int GetLastFrame()
        {
            int LastFrame = 0;
            foreach (KeyValuePair<object, SceneWorkbenchTrack> SelectedEntry in DicTrackByEntry)
            {
                LastFrame = Math.Max(LastFrame, SelectedEntry.Value.GetFrame(SelectedEntry.Key));
            }

            return LastFrame;
        }

        /// <summary>
        /// How many frames later the entries can go together and still start in the scene, or also end in it.
        /// </summary>
        public int GetLargestMove(int SceneLength, bool KeepsClipEnds)
        {
            int LargestMove = int.MaxValue;
            foreach (KeyValuePair<object, SceneWorkbenchTrack> SelectedEntry in DicTrackByEntry)
            {
                SceneWorkbenchTrack EntryTrack = SelectedEntry.Value;
                LargestMove = Math.Min(LargestMove, EntryTrack.GetLastStart(SelectedEntry.Key, SceneLength, KeepsClipEnds) - EntryTrack.GetFrame(SelectedEntry.Key));
            }

            return LargestMove;
        }

        /// <summary>
        /// Brings the entries back to the nearest frame of their own box, or of a timeline that has that many frames.
        /// </summary>
        public void KeepInTimelines(int TimelineLength)
        {
            foreach (KeyValuePair<object, SceneWorkbenchTrack> SelectedEntry in DicTrackByEntry)
            {
                SceneEvent KeptEvent = (SceneEvent)SelectedEntry.Key;
                KeptEvent.Frame = Math.Clamp(KeptEvent.Frame, 0, SelectedEntry.Value.GetTimelineLength(KeptEvent, TimelineLength) - 1);
            }
        }

        public void Move(int FrameCount)
        {
            foreach (KeyValuePair<object, SceneWorkbenchTrack> SelectedEntry in DicTrackByEntry)
            {
                SelectedEntry.Value.MoveTo(SelectedEntry.Key, SelectedEntry.Value.GetFrame(SelectedEntry.Key) + FrameCount);
            }
        }

        public void Delete()
        {
            HashSet<object> SetDeletedEntry = GetEntries();
            foreach (SceneWorkbenchTrack EntryTrack in GetTracks())
            {
                EntryTrack.DeleteEntries(SetDeletedEntry);
            }

            Select(_MainTrack, null);
        }

        /// <summary>
        /// Gives the entries of one object or camera to that of another track. They stay where they are when they come from several, or when the other can't hold them all.
        /// </summary>
        public void GiveToObject(SceneWorkbenchTrack TargetTrack, List<SceneWorkbenchTrack> ListTrack)
        {
            string PreviousName = null;
            Dictionary<object, SceneWorkbenchTrack> DicTargetTrackByEntry = new Dictionary<object, SceneWorkbenchTrack>();
            foreach (KeyValuePair<object, SceneWorkbenchTrack> SelectedEntry in DicTrackByEntry)
            {
                SceneWorkbenchTrack EntryTrack = SelectedEntry.Value;
                if (EntryTrack.GroupName == null || EntryTrack.Group != TargetTrack.Group)
                {
                    continue;
                }

                if (PreviousName != null && PreviousName != EntryTrack.GroupName)
                {
                    return;
                }

                PreviousName = EntryTrack.GroupName;
                foreach (SceneWorkbenchTrack SceneTrack in ListTrack)
                {
                    if (SceneTrack.Group == TargetTrack.Group && SceneTrack.HoldsKeysOf(SelectedEntry.Key.GetType(), TargetTrack.GroupName))
                    {
                        DicTargetTrackByEntry[SelectedEntry.Key] = SceneTrack;
                    }
                }

                if (!DicTargetTrackByEntry.ContainsKey(SelectedEntry.Key))
                {
                    return;
                }
            }

            foreach (KeyValuePair<object, SceneWorkbenchTrack> GivenEntry in DicTargetTrackByEntry)
            {
                GivenEntry.Value.TakeEntry(GivenEntry.Key);
            }
        }

        /// <summary>
        /// Where the entries stand on each track, to find them again in another state of the scene.
        /// </summary>
        public List<SceneTrackPlaces> GetPlaces()
        {
            List<SceneTrackPlaces> ListTrackPlaces = new List<SceneTrackPlaces>();
            foreach (SceneWorkbenchTrack EntryTrack in GetTracks())
            {
                ListTrackPlaces.Add(new SceneTrackPlaces(EntryTrack, this));
            }

            return ListTrackPlaces;
        }
    }
}
