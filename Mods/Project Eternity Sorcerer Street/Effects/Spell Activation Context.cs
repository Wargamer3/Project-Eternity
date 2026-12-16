using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>The spell being cast and the targets chosen for it so far. Each step copies the context of the previous step and writes the target it chooses.</summary>
    public sealed class SpellActivationContext
    {
        public enum CardLocations { Hand, Book }

        public Player SpellUser;
        public Card CastingCard;
        public SpellCard HandSpell;
        public TerritoryAbilitySource TerritoryAbility;
        public SpellSource Source;
        public SpellCastFollowUp FollowUp;
        public SpellCard.SpellTypes SpellType = SpellCard.SpellTypes.SingleFlash;

        public Player Target;
        public TerrainSorcererStreet Terrain;
        public TerrainSorcererStreet SecondaryTerrain;
        public Area TargetArea;
        public string TerrainType;
        public Card SelectedCard;
        public string SelectedCardType;
        public CardLocations Location;

        public SpellActivationContext(Player SpellUser, SpellCard HandSpell)
        {
            this.SpellUser = SpellUser;
            this.HandSpell = HandSpell;
            CastingCard = HandSpell;
            Source = new HandSpellSource(SpellUser, HandSpell);
            SpellType = HandSpell.SpellType;
            Target = SpellUser;
            Location = CardLocations.Hand;
        }

        public SpellActivationContext(TerritoryAbilitySource TerritoryAbility)
        {
            this.TerritoryAbility = TerritoryAbility;
            SpellUser = TerritoryAbility.CreatureOwner;
            CastingCard = TerritoryAbility.AbilityCreature;
            Source = TerritoryAbility;
            Target = TerritoryAbility.CreatureOwner;
            Location = CardLocations.Hand;
        }

        public SpellActivationContext(SpellActivationContext SourceSpellContext)
        {
            SpellUser = SourceSpellContext.SpellUser;
            CastingCard = SourceSpellContext.CastingCard;
            HandSpell = SourceSpellContext.HandSpell;
            TerritoryAbility = SourceSpellContext.TerritoryAbility;
            Source = SourceSpellContext.Source;
            FollowUp = SourceSpellContext.FollowUp;
            SpellType = SourceSpellContext.SpellType;

            Target = SourceSpellContext.Target;
            Terrain = SourceSpellContext.Terrain;
            SecondaryTerrain = SourceSpellContext.SecondaryTerrain;
            TargetArea = SourceSpellContext.TargetArea;
            TerrainType = SourceSpellContext.TerrainType;
            SelectedCard = SourceSpellContext.SelectedCard;
            SelectedCardType = SourceSpellContext.SelectedCardType;
            Location = SourceSpellContext.Location;
        }

        /// <summary>The same spell aimed at a territory: its owner becomes the target, or the spell user when nobody owns it.</summary>
        public SpellActivationContext(SpellActivationContext SourceSpellContext, TerrainSorcererStreet TargetTerritory)
            : this(SourceSpellContext)
        {
            Terrain = TargetTerritory;
            Target = TargetTerritory.PlayerOwner;
            if (Target == null)
            {
                Target = SpellUser;
            }
        }
    }
}
