using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a spell detects around its user, gathered from the effects of its Spell Cast moment: the spells that affect the creatures in its area
    // and the items with the traits they carry, such as magic. The spell user is left out: it is fully aware of its own magic.
    public sealed class SpellDetection
    {
        public bool DetectsActiveSpells;
        public readonly List<string> ListItemTraitPath;
        // The spell tells the rank of the strongest spell or spell-holding item it detects, and the creatures it comes from.
        public bool ReportsHighestRank;
        public bool ReportsSources;

        public SpellDetection()
        {
            ListItemTraitPath = new List<string>();
        }

        public bool IsRequested()
        {
            return DetectsActiveSpells || ListItemTraitPath.Count > 0;
        }

        public void Clear()
        {
            DetectsActiveSpells = false;
            ListItemTraitPath.Clear();
            ReportsHighestRank = false;
            ReportsSources = false;
        }

        // What the spell user learns from the creatures within the radius around it, as the text that follows the spell's name.
        public string Detect(PlayerCharacter SpellUser, IList<PlayerCharacter> ListNearbyCreature, int RadiusFeet)
        {
            List<string> ListSourceName = new List<string>();
            int HighestRank = 0;
            float RadiusUnits = PracticeMath.ToUnits(RadiusFeet);
            foreach (PlayerCharacter NearbyCreature in ListNearbyCreature)
            {
                if (NearbyCreature == SpellUser)
                {
                    continue;
                }

                Vector3 NearbyPosition = ChunkOrigin.Rebase(NearbyCreature.Position, NearbyCreature.SharedMapContex.CurrentMapInfo, SpellUser.SharedMapContex.CurrentMapInfo);
                if (Vector3.Distance(NearbyPosition, SpellUser.Position) > RadiusUnits)
                {
                    continue;
                }

                bool HasDetectedMagic = false;
                if (DetectsActiveSpells)
                {
                    foreach (ActiveSpell AffectingSpell in NearbyCreature.ActiveSpells.GetAffectingSpells())
                    {
                        if (AffectingSpell.SpellUser != SpellUser)
                        {
                            HasDetectedMagic = true;
                            HighestRank = Math.Max(HighestRank, AffectingSpell.CastRank);
                        }
                    }
                }

                foreach (string ItemTraitPath in ListItemTraitPath)
                {
                    foreach (Item CarriedItem in NearbyCreature.Inventory.GetCarriedItemsWithTrait(ItemTraitPath))
                    {
                        HasDetectedMagic = true;
                        HighestRank = Math.Max(HighestRank, CarriedItem.HeldSpellRank);
                    }
                }

                if (HasDetectedMagic)
                {
                    ListSourceName.Add(NearbyCreature.Name);
                }
            }

            if (ListSourceName.Count == 0)
            {
                return "detects nothing.";
            }

            string Result = "detects something.";
            if (ReportsHighestRank && HighestRank > 0)
            {
                Result += " The strongest is of rank " + HighestRank + ".";
            }

            if (ReportsSources)
            {
                Result += " It comes from " + string.Join(", ", ListSourceName) + ".";
            }

            return Result;
        }
    }
}
