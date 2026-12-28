using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spells of the spell user start from its image from now on, or from itself again when they started from there already (CastableSpell.GetPerformer).
    public sealed class SpellCastingImageFollowUp : SpellFollowUp
    {
        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            PlayerCharacter SpellUser = SpellCastContext.LastingSpell.SpellUser;
            PlayerCharacter EarlierImage = SpellUser.Combat.CastingImage;
            SpellUser.Combat.CastingImage = null;
            if (EarlierImage == null)
            {
                SpellUser.Combat.CastingImage = GetImage(SpellUser);
            }

            string PlaceText = " casts from its own place.";
            if (SpellUser.Combat.CastingImage != null)
            {
                PlaceText = " casts from its image.";
            }

            Fight.Report(new CombatLogLine().AddCombatant(SpellUser).AddText(PlaceText));
            return new EncounterOrderedSequences(new List<EncounterSequence>());
        }

        // Null when none of its spells keeps one in the fight.
        private static PlayerCharacter GetImage(PlayerCharacter SpellUser)
        {
            List<PlayerCharacter> ListImage = SpellImages.GetImagesOf(SpellUser);
            if (ListImage.Count == 0)
            {
                return null;
            }

            return ListImage[0];
        }
    }
}
