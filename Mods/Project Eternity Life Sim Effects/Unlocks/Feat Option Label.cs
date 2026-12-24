using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The text of a feat in a list to choose from: its name, marked when the feat does nothing yet.
    public static class FeatOptionLabel
    {
        // The start of the description of a feat whose sheet was never filled. A filled one can have no effect of its own and still count, for another feat reads it.
        private const string UnfilledDescription = "Catalog placeholder";

        public static string GetLabel(Feat OfferedFeat)
        {
            bool HasOwnEffect = OfferedFeat.ListActiveSkill.Count > 0 || OfferedFeat.ListUnlockable.Count > 0;
            if (!HasOwnEffect && OfferedFeat.Description.StartsWith(UnfilledDescription, StringComparison.Ordinal))
            {
                return OfferedFeat.Name + " (placeholder)";
            }

            return OfferedFeat.Name;
        }
    }
}
