using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The groups that have members in the town, who these are, and what the group thinks of the asker.
    /// </summary>
    public sealed class GroupsInformationEffect : InformationEffect
    {
        public const string GroupsInformationEffectName = "Groups Information";

        public GroupsInformationEffect()
            : base(GroupsInformationEffectName)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            GroupsInformationEffect LoadedEffect = new GroupsInformationEffect();
            LoadedEffect.ReadFavor(BR);
            return LoadedEffect;
        }

        // A false answer names people who have nothing to do with it.
        public override List<string> GetNews(PlayerCharacter Asker, int Town, bool IsTrue)
        {
            List<string> ListNews = new List<string>();
            foreach (ReputationGroup ActiveGroup in TownLife.Book.Reputations.ListGroup)
            {
                List<string> ListMemberName = new List<string>();
                List<string> ListOtherName = new List<string>();
                foreach (TownPerson Resident in TownLife.Book.Group(Town))
                {
                    if (ActiveGroup.ListMemberId.Contains(Resident.Id))
                    {
                        ListMemberName.Add(Resident.Name);
                    }
                    else
                    {
                        ListOtherName.Add(Resident.Name);
                    }
                }

                if (ListMemberName.Count == 0)
                {
                    continue;
                }

                if (IsTrue)
                {
                    ListNews.Add(ActiveGroup.Name + ": " + string.Join(", ", ListMemberName) + ". Your household is " + ActiveGroup.Score.GetTier().ToString().ToLowerInvariant() + " there.");
                }
                else
                {
                    ListNews.Add(ActiveGroup.Name + ": " + string.Join(", ", ListOtherName.GetRange(0, System.Math.Min(ListMemberName.Count, ListOtherName.Count))) + ".");
                }
            }

            return ListNews;
        }
    }
}
