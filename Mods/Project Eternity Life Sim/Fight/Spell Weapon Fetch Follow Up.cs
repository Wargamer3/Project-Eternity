using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature the spell was cast at appears beside a weapon on the ground, the nearest its master can hold, brings it to its master's hand and goes back where it was.
    public sealed class SpellWeaponFetchFollowUp : SpellFollowUp
    {
        private readonly int RangeFeet;

        public SpellWeaponFetchFollowUp(int RangeFeet)
        {
            this.RangeFeet = RangeFeet;
        }

        public override EncounterSequence Create(Skirmish Fight, LifeSimSpellCastContext SpellCastContext, List<PlayerCharacter> ListReachedCreature)
        {
            PlayerCharacter SpellUser = SpellCastContext.LastingSpell.SpellUser;
            OverworldEncounter Encounter = SpellUser.Combat.CombatEncounter;
            EncounterWeaponTarget NearestWeapon = GetNearestWeapon(SpellUser);
            foreach (PlayerCharacter Fetcher in ListReachedCreature)
            {
                if (NearestWeapon == null)
                {
                    Fight.ReportOutcome(new CombatLogLine().AddCombatant(Fetcher).AddText(" finds nothing to bring back."));
                }
                else if (Encounter.PickUpDroppedWeapon(SpellUser, NearestWeapon))
                {
                    Fight.ReportOutcome(new CombatLogLine().AddCombatant(Fetcher).AddText(" brings ").AddAction(NearestWeapon.Weapon.Name).AddText(" back to ").AddCombatant(SpellUser).AddText("."));
                    NearestWeapon = null;
                }
            }

            return new EncounterOrderedSequences(new List<EncounterSequence>());
        }

        // Null when none is within the range.
        private EncounterWeaponTarget GetNearestWeapon(PlayerCharacter SpellUser)
        {
            float NearestDistance = PracticeMath.ToUnits(RangeFeet);
            EncounterWeaponTarget NearestWeapon = null;
            foreach (MapInfo DropChunk in ChunkCross.ChunksNear(CombatFrame.FrameOf(SpellUser), SpellUser.Position, NearestDistance))
            {
                foreach (DroppedWeapon Drop in DropChunk.ListDroppedWeapon)
                {
                    float Distance = Vector3.Distance(SpellUser.Position, CombatFrame.PointForCreature(SpellUser, Drop.Position, DropChunk));
                    if (Distance <= NearestDistance && DropChunk.CanPickUpDroppedWeapon(SpellUser, Drop))
                    {
                        NearestDistance = Distance;
                        NearestWeapon = new EncounterWeaponTarget(null, Drop.Weapon, Drop, DropChunk);
                    }
                }
            }

            return NearestWeapon;
        }
    }
}
