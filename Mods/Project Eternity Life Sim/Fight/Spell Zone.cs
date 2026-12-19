using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The area a spell leaves on the field while it lasts: the area it was cast in, or an emanation that follows its user.
    // The skills of the spell act on the creatures that enter it, and on those that start or end a turn in it. Its ground can be difficult terrain.
    // A zone can also give what the spell gives, such as a bonus, to the creatures standing in it, and only while they stand in it.
    public class SpellZone
    {
        public readonly ActiveSpell SourceSpell;
        // The area the spell was cast in, in the frame of the chunk it was placed in. Null for an emanation around the spell user.
        private readonly SpellDamageArea PlacedArea;
        // The size of an emanation around the spell user, and the size it takes when the spell user Sustains the spell and leaves when it Sustains it again.
        // 0 for an emanation that keeps its size.
        public readonly int RadiusFeet;
        public readonly int SustainedRadiusFeet;
        // The feet an emanation grows each time the spell user Sustains the spell, up to its largest size. 0 for a largest size without limit.
        public readonly int RadiusIncreasePerSustainFeet;
        public readonly int MaxRadiusFeet;
        // True when the creatures standing in the zone that the spell can affect get what the spell gives while they stand in it.
        public readonly bool AffectsCreaturesInside;
        // True when the zone conceals the creatures standing in it, the spell user included, and the creatures outside it from those in it, as smoke.
        public readonly bool Conceals;
        // The extra feet a creature spends for each foot it moves on the ground in the zone: 1 for difficult terrain, 2 for greater difficult terrain.
        public readonly int ExtraStrideCost;
        // The creatures standing in the zone the last time it was checked. A creature enters the zone when it stands in it and was not there.
        public readonly List<PlayerCharacter> ListInside;
        // The round in which each creature last entered the zone. A creature is affected by entering the zone once per round.
        private readonly Dictionary<PlayerCharacter, int> DicEnteredRoundByCreature;

        public SpellZone(ActiveSpell SourceSpell, SpellDamageArea PlacedArea, int ExtraStrideCost, bool AffectsCreaturesInside, bool Conceals)
        {
            this.Conceals = Conceals;
            this.SourceSpell = SourceSpell;
            this.PlacedArea = PlacedArea;
            this.ExtraStrideCost = ExtraStrideCost;
            this.AffectsCreaturesInside = AffectsCreaturesInside;
            ListInside = new List<PlayerCharacter>();
            DicEnteredRoundByCreature = new Dictionary<PlayerCharacter, int>();
        }

        public SpellZone(ActiveSpell SourceSpell, int RadiusFeet, int SustainedRadiusFeet, int RadiusIncreasePerSustainFeet, int MaxRadiusFeet, int ExtraStrideCost, bool AffectsCreaturesInside,
            bool Conceals)
        {
            this.Conceals = Conceals;
            this.SourceSpell = SourceSpell;
            this.RadiusFeet = RadiusFeet;
            this.SustainedRadiusFeet = SustainedRadiusFeet;
            this.RadiusIncreasePerSustainFeet = RadiusIncreasePerSustainFeet;
            this.MaxRadiusFeet = MaxRadiusFeet;
            this.ExtraStrideCost = ExtraStrideCost;
            this.AffectsCreaturesInside = AffectsCreaturesInside;
            ListInside = new List<PlayerCharacter>();
            DicEnteredRoundByCreature = new Dictionary<PlayerCharacter, int>();
        }

        public bool FollowsSpellUser()
        {
            return PlacedArea == null;
        }

        // The size of an emanation around the spell user. It grows each time the spell user Sustains the spell, or alternates between its two sizes.
        public int GetRadiusFeet()
        {
            if (RadiusIncreasePerSustainFeet > 0)
            {
                int GrownRadiusFeet = RadiusFeet + RadiusIncreasePerSustainFeet * SourceSpell.SustainCount;
                if (MaxRadiusFeet > 0 && GrownRadiusFeet > MaxRadiusFeet)
                {
                    return MaxRadiusFeet;
                }

                return GrownRadiusFeet;
            }

            if (SustainedRadiusFeet > 0 && SourceSpell.SustainCount % 2 == 1)
            {
                return SustainedRadiusFeet;
            }

            return RadiusFeet;
        }

        // True when Sustaining the spell changes the size of the emanation: it alternates between two sizes, or it grows and has not reached its largest size.
        public bool ChangesOnSustain()
        {
            if (SustainedRadiusFeet > 0)
            {
                return true;
            }

            return RadiusIncreasePerSustainFeet > 0 && (MaxRadiusFeet == 0 || GetRadiusFeet() < MaxRadiusFeet);
        }

        // The area of the zone in the frame of the map given. An emanation stands around the spell user where it is now.
        public SpellDamageArea GetArea(MapInfo Frame)
        {
            if (PlacedArea == null)
            {
                return new SpellDamageArea(Frame, CombatFrame.PositionIn(SourceSpell.SpellUser, Frame), PracticeMath.ToUnits(GetRadiusFeet()));
            }

            return PlacedArea.InFrame(Frame);
        }

        // True when the living creature stands in the zone. An emanation leaves out the creatures the spell user has no line of effect to,
        // and the spell user unless the spell affects it.
        public bool Contains(Skirmish Fight, PlayerCharacter Creature)
        {
            if (Creature.CurrentHP <= 0 || Creature.Combat.Dead)
            {
                return false;
            }

            MapInfo CreatureFrame = Creature.SharedMapContex.CurrentMapInfo;
            if (!GetArea(CreatureFrame).Contains(Creature.Position))
            {
                return false;
            }

            if (PlacedArea != null)
            {
                return true;
            }

            if (Creature == SourceSpell.SpellUser)
            {
                return SourceSpell.CastSpell.AreaIncludesSpellUser;
            }

            return Fight.HasLineOfEffect(SourceSpell.SpellUser, Creature);
        }

        // True when the living creature stands in the area of the zone, whatever the spell can affect, as smoke that hides the spell user too.
        public bool Covers(PlayerCharacter Creature)
        {
            return Creature.CurrentHP > 0 && !Creature.Combat.Dead && GetArea(Creature.SharedMapContex.CurrentMapInfo).Contains(Creature.Position);
        }

        // The extra cost of moving on the ground at the position, a point in the frame of the map given. 0 outside the zone.
        public int GetExtraStrideCost(Vector3 Position, MapInfo Frame)
        {
            if (ExtraStrideCost == 0 || !GetArea(Frame).Contains(Position))
            {
                return 0;
            }

            return ExtraStrideCost;
        }

        // Keeps the creatures standing in the zone as it appears: they did not enter it.
        public void AddCreaturesInside(Skirmish Fight)
        {
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Contains(Fight, Combatant))
                {
                    ListInside.Add(Combatant);
                }
            }
        }

        // Updates the creatures standing in the zone, and adds those that entered it and those that left it since the last update to the lists.
        public void UpdateCreaturesInside(Skirmish Fight, List<PlayerCharacter> ListEntered, List<PlayerCharacter> ListLeft)
        {
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                bool IsInside = Contains(Fight, Combatant);
                bool WasInside = ListInside.Contains(Combatant);
                if (WasInside && !IsInside)
                {
                    ListInside.Remove(Combatant);
                    ListLeft.Add(Combatant);
                }
                else if (IsInside && !WasInside)
                {
                    ListInside.Add(Combatant);
                    ListEntered.Add(Combatant);
                }
            }
        }

        // True when the creature was affected by entering the zone during the round. A creature is affected by entering the zone once per round.
        public bool HasEnteredDuringRound(PlayerCharacter Creature, int Round)
        {
            int EnteredRound;
            return DicEnteredRoundByCreature.TryGetValue(Creature, out EnteredRound) && EnteredRound == Round;
        }

        public void RecordEntry(PlayerCharacter Creature, int Round)
        {
            DicEnteredRoundByCreature[Creature] = Round;
        }
    }
}
