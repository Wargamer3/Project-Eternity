namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public static class RaisingRefusalText
    {
        public static string GetText(RaisedCreature ChangedCreature, RaisedCreature.PartRefusals Refusal)
        {
            switch (Refusal)
            {
                case RaisedCreature.PartRefusals.NoEffect:
                    return "No effect.";

                case RaisedCreature.PartRefusals.NeedsElement:
                    return "The creature needs an element.";

                case RaisedCreature.PartRefusals.ElementInUse:
                    return "Another part needs this element.";

                case RaisedCreature.PartRefusals.TooManyDiscards:
                    return "The creature already needs a card.";

                case RaisedCreature.PartRefusals.SameCategory:
                    return "Same category is already set.";

                case RaisedCreature.PartRefusals.NegativeCost:
                    return "The cost would be negative.";

                case RaisedCreature.PartRefusals.NegativeST:
                    return "ST would be negative.";

                case RaisedCreature.PartRefusals.NoHP:
                    return "HP would be 0.";

                case RaisedCreature.PartRefusals.MaximumST:
                    return "ST would be over " + ChangedCreature.Species.MaximumST + ".";

                case RaisedCreature.PartRefusals.MaximumHP:
                    return "HP would be over " + ChangedCreature.Species.MaximumHP + ".";

                case RaisedCreature.PartRefusals.NotEnoughSkillPoints:
                    return "Not enough skill points.";

                default:
                    return string.Empty;
            }
        }
    }
}
