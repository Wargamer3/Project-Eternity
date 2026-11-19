using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SpellActivationContext
    {
        public enum CardLocations { Hand, Book }

        public Player SpellUser { get; }
        public Player Target { get; }
        public Card CastingCard { get; }
        public SpellCard HandSpell { get; init; }
        public TerritoryAbilityCast TerritoryAbility { get; init; }
        public SpellCard.SpellTypes SpellType { get; init; } = SpellCard.SpellTypes.SingleFlash;
        public Card SelectedCard { get; }
        public string SelectedCardType { get; }
        public CardLocations Location { get; }
        public TerrainSorcererStreet Terrain { get; }
        public TerrainSorcererStreet SecondaryTerrain { get; }
        public string TerrainType { get; }

        public SpellActivationContext(Player SpellUser, SpellCard HandSpell)
            : this(SpellUser, SpellUser, HandSpell, null, CardLocations.Hand)
        {
            this.HandSpell = HandSpell;
            SpellType = HandSpell.SpellType;
        }

        public SpellActivationContext(TerritoryAbilityCast TerritoryAbility)
            : this(TerritoryAbility.Owner, TerritoryAbility.Owner, TerritoryAbility.Source, null, CardLocations.Hand)
        {
            this.TerritoryAbility = TerritoryAbility;
        }

        public SpellActivationContext(SpellActivationContext SourceSpellContext, Player Target, Card SelectedCard, CardLocations Location, TerrainSorcererStreet Terrain = null,
            TerrainSorcererStreet SecondaryTerrain = null, string TerrainType = null)
            : this(SourceSpellContext.SpellUser, Target, SourceSpellContext.CastingCard, SelectedCard, Location, Terrain, SecondaryTerrain, TerrainType)
        {
            HandSpell = SourceSpellContext.HandSpell;
            TerritoryAbility = SourceSpellContext.TerritoryAbility;
            SpellType = SourceSpellContext.SpellType;
        }

        public SpellActivationContext(SpellActivationContext SourceSpellContext, Player TargetPlayer)
            : this(SourceSpellContext, TargetPlayer, SourceSpellContext.SelectedCard, SourceSpellContext.Location, SourceSpellContext.Terrain, SourceSpellContext.SecondaryTerrain, SourceSpellContext.TerrainType)
        {
            SelectedCardType = SourceSpellContext.SelectedCardType;
        }

        public SpellActivationContext(SpellActivationContext SourceSpellContext, TerrainSorcererStreet TargetTerritory)
            : this(SourceSpellContext, TargetTerritory.PlayerOwner, null, SourceSpellContext.Location, TargetTerritory)
        {
            if (Target == null)
            {
                Target = SpellUser;
            }
        }

        public SpellActivationContext(SpellActivationContext SourceSpellContext, CardLocations Location, string SelectedCardType)
            : this(SourceSpellContext, SourceSpellContext.Target, null, Location)
        {
            this.SelectedCardType = SelectedCardType;
        }

        public SpellActivationContext(Player SpellUser, Player Target, Card CastingCard, CardLocations Location, string SelectedCardType)
            : this(SpellUser, Target, CastingCard, null, Location)
        {
            this.SelectedCardType = SelectedCardType;
        }

        public SpellActivationContext(Player SpellUser, Player Target, Card CastingCard, Card SelectedCard, CardLocations Location, TerrainSorcererStreet Terrain = null,
            TerrainSorcererStreet SecondaryTerrain = null, string TerrainType = null)
        {
            this.SpellUser = SpellUser;
            this.Target = Target;
            this.CastingCard = CastingCard;
            this.SelectedCard = SelectedCard;
            this.Location = Location;
            this.Terrain = Terrain;
            this.SecondaryTerrain = SecondaryTerrain;
            this.TerrainType = TerrainType;
        }
    }
}
