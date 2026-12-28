using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Where a spell that lasts stands: its image, its zone or its wall.
    public static class SpellPlaces
    {
        // In the frame of the chunk of the observer. False for a spell that is nowhere, as one that only lasts on a creature.
        public static bool GetPlace(ActiveSpell PlacedSpell, PlayerCharacter Observer, out Vector3 Place)
        {
            foreach (PlayerCharacter Image in PlacedSpell.ListSummoned)
            {
                if (Image.CurrentHP > 0)
                {
                    Place = CombatFrame.PositionSeenBy(Observer, Image);
                    return true;
                }
            }

            foreach (SpellZone OwnZone in PlacedSpell.ListZone)
            {
                if (OwnZone.IsPlaced())
                {
                    SpellDamageArea PlacedArea = OwnZone.GetPlacedArea();
                    Place = ChunkOrigin.Rebase(PlacedArea.Origin, PlacedArea.Frame, CombatFrame.FrameOf(Observer));
                    return true;
                }
            }

            Place = Observer.Position;
            float NearestDistance = float.MaxValue;
            foreach (SpellBarrier OwnBarrier in PlacedSpell.ListBarrier)
            {
                foreach (BarrierSection Section in OwnBarrier.ListSection)
                {
                    Vector3 SectionPlace = ChunkOrigin.Rebase(Section.GetFoot(), OwnBarrier.Frame, CombatFrame.FrameOf(Observer));
                    float SectionDistance = Vector3.Distance(SectionPlace, Observer.Position);
                    if (!Section.IsDestroyed && SectionDistance < NearestDistance)
                    {
                        NearestDistance = SectionDistance;
                        Place = SectionPlace;
                    }
                }
            }

            return NearestDistance < float.MaxValue;
        }
    }
}
