using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Marks linked pieces as local overrides of their placement, or clears the marks. Source updates and publishing leave overridden
    // pieces as they are. The members listed are the ones whose mark changes.
    internal sealed class CatalogOverrideEdit : WorldEdit
    {
        readonly CatalogPlacement Placement;
        readonly List<Guid> ListMember;
        readonly bool Overriding;
        bool Applied;

        internal CatalogOverrideEdit(CatalogPlacement Placement, List<Guid> ListMember, bool Overriding)
            : base(GetLabel(ListMember.Count, Overriding))
        {
            this.Placement = Placement;
            this.ListMember = ListMember;
            this.Overriding = Overriding;
        }

        static string GetLabel(int Count, bool Overriding)
        {
            if (Overriding)
            {
                return "Override " + Count + " linked pieces";
            }
            return "Clear " + Count + " overrides";
        }

        internal override bool Switch()
        {
            bool Marking = Overriding != Applied;
            foreach (Guid Member in ListMember)
            {
                if (Marking)
                {
                    Placement.ListOverriddenMember.Add(Member);
                }
                else
                {
                    Placement.ListOverriddenMember.Remove(Member);
                }
            }
            Applied = !Applied;
            WorldStream.Slot.CatalogLinksNeedSave = true;
            return true;
        }
    }
}
