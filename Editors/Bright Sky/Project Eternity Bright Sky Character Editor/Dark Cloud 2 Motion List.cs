using System.Collections.Generic;
using System.Collections.ObjectModel;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyCharacterEditor
{
    /// <summary>
    /// The motions of a model with their names. The game's data holds the names in a list of their own, in the order of the motions: every change
    /// here is made in both.
    /// </summary>
    public class DarkCloud2MotionList : Collection<DarkCloud2Motion>
    {
        private readonly List<MonsterMotion> ListMotion;
        private readonly List<string> ListMotionName;

        public DarkCloud2MotionList(List<MonsterMotion> ListMotion, List<string> ListMotionName)
        {
            this.ListMotion = ListMotion;
            this.ListMotionName = ListMotionName;
            for (int M = 0; M < ListMotion.Count; ++M)
            {
                DarkCloud2Motion ListedMotion = new DarkCloud2Motion(ListMotionName[M], ListMotion[M]);
                ListedMotion.SetOwner(this);
                Items.Add(ListedMotion);
            }
        }

        public void WriteName(DarkCloud2Motion RenamedMotion)
        {
            ListMotionName[IndexOf(RenamedMotion)] = RenamedMotion.Name;
        }

        protected override void InsertItem(int MotionIndex, DarkCloud2Motion AddedMotion)
        {
            ListMotion.Insert(MotionIndex, AddedMotion.Keys);
            ListMotionName.Insert(MotionIndex, AddedMotion.Name);
            AddedMotion.SetOwner(this);
            base.InsertItem(MotionIndex, AddedMotion);
        }

        protected override void RemoveItem(int MotionIndex)
        {
            ListMotion.RemoveAt(MotionIndex);
            ListMotionName.RemoveAt(MotionIndex);
            this[MotionIndex].SetOwner(null);
            base.RemoveItem(MotionIndex);
        }
    }
}
