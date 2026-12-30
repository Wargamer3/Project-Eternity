using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// What the town says of the asker, and who among its people feels something for them.
    /// </summary>
    public sealed class OpinionInformationEffect : InformationEffect
    {
        public const string OpinionInformationEffectName = "Opinion Information";

        public OpinionInformationEffect()
            : base(OpinionInformationEffectName)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            OpinionInformationEffect LoadedEffect = new OpinionInformationEffect();
            LoadedEffect.ReadFavor(BR);
            return LoadedEffect;
        }

        // A false answer says the opposite.
        public override List<string> GetNews(PlayerCharacter Asker, int Town, bool IsTrue)
        {
            TownRecord AskedTown = TownLife.Book.Towns[Town];
            int Points = AskedTown.Reputation.Points;
            if (!IsTrue)
            {
                Points = -Points;
            }

            List<string> ListNews = new List<string>();
            ListNews.Add("In " + AskedTown.Name + ", your household is " + ReputationTable.GetTier(Points).Tier.ToString().ToLowerInvariant() + ".");
            foreach (PlayerCharacter Resident in TownLife.GetAwakeResidents())
            {
                Attitudes Attitude = AttitudeRules.GetAttitude(Resident, Asker);
                if (TownLife.Book.Find(Resident.TownPersonId).Town == Town && Attitude != Attitudes.Indifferent && IsTrue)
                {
                    ListNews.Add(Resident.Name + " is " + AttitudeRules.GetName(Attitude) + " to " + Asker.Name + ".");
                }
            }

            return ListNews;
        }
    }
}
