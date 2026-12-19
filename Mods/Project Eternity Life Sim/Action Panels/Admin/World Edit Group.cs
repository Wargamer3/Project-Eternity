using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Several edits as one undo step, such as a regenerated region, or a river's bed and its water. The parts were applied in order,
    // so undo switches them back from last to first.
    sealed class WorldEditGroup : WorldEdit
    {
        readonly List<WorldEdit> ListParts;
        bool Applied;

        public WorldEditGroup(string Label, List<WorldEdit> ListParts)
            : base(Label)
        {
            this.ListParts = ListParts;
            Applied = true;
        }

        internal override bool Switch()
        {
            if (Applied)
            {
                ListParts.Reverse();
            }
            int Completed = 0;
            bool Switched = true;
            foreach (WorldEdit Part in ListParts)
            {
                if (!Part.Switch())
                {
                    Switched = false;
                    break;
                }
                Completed++;
            }
            if (!Switched)
            {
                for (int P = Completed - 1; P >= 0; P--)
                {
                    ListParts[P].Switch();
                }
            }
            if (Applied)
            {
                ListParts.Reverse();
            }
            if (Switched)
            {
                Applied = !Applied;
            }
            return Switched;
        }
    }
}
