using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a creature learned of the wild: the terrain it favors, and how it blends in natural terrain.
    public sealed class WildSkills
    {
        // What the creature gains while it is in one kind of terrain.
        private sealed class TerrainBenefit
        {
            public readonly NaturalSurroundings.Terrains Terrain;
            public readonly int IgnoredMoveCost;
            public readonly int SpeedBonusFeet;
            public readonly int FlySpeedBonusFeet;

            public TerrainBenefit(NaturalSurroundings.Terrains Terrain, int IgnoredMoveCost, int SpeedBonusFeet, int FlySpeedBonusFeet)
            {
                this.Terrain = Terrain;
                this.IgnoredMoveCost = IgnoredMoveCost;
                this.SpeedBonusFeet = SpeedBonusFeet;
                this.FlySpeedBonusFeet = FlySpeedBonusFeet;
            }
        }

        public readonly NaturalSurroundings Surroundings;
        private readonly PlayerCharacter Creature;
        private readonly List<TerrainBenefit> ListTerrainBenefit;
        private readonly List<TerrainStealth> ListTerrainStealth;
        // In natural terrain it can Hide and Sneak without cover nor concealment, and Sneaks at its full Speed.
        public bool HidesAnywhere;
        public bool SneaksAtFullSpeed;
        // In natural terrain it is concealed from its foes, but not from those a spell or an action it cast at them lasts on, as its prey. Empty path for none.
        public bool IsConcealed;
        public string SparedSpellPath;
        // How many of its nearest allies Sneak as it does in the terrain it knows, and how near they must be.
        private int SharingAllyCount;
        private int SharingDistanceFeet;

        public WildSkills(PlayerCharacter Creature)
        {
            this.Creature = Creature;
            Surroundings = new NaturalSurroundings(Creature);
            ListTerrainBenefit = new List<TerrainBenefit>();
            ListTerrainStealth = new List<TerrainStealth>();
            SparedSpellPath = string.Empty;
        }

        public void Clear()
        {
            ListTerrainBenefit.Clear();
            ListTerrainStealth.Clear();
            HidesAnywhere = false;
            SneaksAtFullSpeed = false;
            IsConcealed = false;
            SparedSpellPath = string.Empty;
            SharingAllyCount = 0;
            SharingDistanceFeet = 0;
        }

        public void AddTerrainBenefit(NaturalSurroundings.Terrains Terrain, int IgnoredMoveCost, int SpeedBonusFeet, int FlySpeedBonusFeet)
        {
            ListTerrainBenefit.Add(new TerrainBenefit(Terrain, IgnoredMoveCost, SpeedBonusFeet, FlySpeedBonusFeet));
        }

        public void AddTerrainStealth(TerrainStealth KnownTerrain)
        {
            ListTerrainStealth.Add(KnownTerrain);
        }

        public bool IsInFavoredTerrain()
        {
            foreach (TerrainBenefit KnownBenefit in ListTerrainBenefit)
            {
                if (Surroundings.IsIn(KnownBenefit.Terrain))
                {
                    return true;
                }
            }

            return false;
        }

        // The extra feet per foot moved that the difficult ground of the world, not that of spells, doesn't cost the creature where it is.
        public int GetIgnoredMoveCost()
        {
            int MoveCost = 0;
            foreach (TerrainBenefit KnownBenefit in ListTerrainBenefit)
            {
                if (KnownBenefit.IgnoredMoveCost > MoveCost && Surroundings.IsIn(KnownBenefit.Terrain))
                {
                    MoveCost = KnownBenefit.IgnoredMoveCost;
                }
            }

            return MoveCost;
        }

        // The status bonus to the land Speed of the creature where it is.
        public int GetSpeedBonusFeet()
        {
            int BonusFeet = 0;
            foreach (TerrainBenefit KnownBenefit in ListTerrainBenefit)
            {
                if (KnownBenefit.SpeedBonusFeet > BonusFeet && Surroundings.IsIn(KnownBenefit.Terrain))
                {
                    BonusFeet = KnownBenefit.SpeedBonusFeet;
                }
            }

            return BonusFeet;
        }

        // The status bonus to the fly Speed of the creature, wherever it takes off outdoors.
        public int GetFlySpeedBonusFeet()
        {
            int BonusFeet = 0;
            foreach (TerrainBenefit KnownBenefit in ListTerrainBenefit)
            {
                if (KnownBenefit.FlySpeedBonusFeet > BonusFeet && Surroundings.IsNatural())
                {
                    BonusFeet = KnownBenefit.FlySpeedBonusFeet;
                }
            }

            return BonusFeet;
        }

        public bool CanHideAnywhere()
        {
            if (HidesAnywhere && Surroundings.IsNatural())
            {
                return true;
            }

            foreach (TerrainStealth KnownTerrain in ListTerrainStealth)
            {
                if (KnownTerrain.HidesWithoutCover && Surroundings.IsIn(KnownTerrain.Terrain))
                {
                    return true;
                }
            }

            return false;
        }

        // What lets the creature Sneak a short way without a check where it is. Null for nothing.
        public TerrainStealth GetUncheckedSneak()
        {
            foreach (TerrainStealth KnownTerrain in ListTerrainStealth)
            {
                if (KnownTerrain.UncheckedSneakFeet > 0 && Surroundings.IsIn(KnownTerrain.Terrain))
                {
                    return KnownTerrain;
                }
            }

            return null;
        }

        // The most allies count when several feats share it.
        public void ShareStealth(int AllyCount, int DistanceFeet)
        {
            SharingAllyCount = Math.Max(SharingAllyCount, AllyCount);
            SharingDistanceFeet = Math.Max(SharingDistanceFeet, DistanceFeet);
        }

        // What an ally near the creature that knows the terrain lets it do there. Null for nothing.
        public static TerrainStealth GetSharedStealth(Skirmish Fight, PlayerCharacter Creature)
        {
            foreach (PlayerCharacter Guide in Fight.Bodies)
            {
                if (Guide.CurrentHP <= 0 || !Guide.Combat.WildSkills.LeadsAlly(Fight, Creature))
                {
                    continue;
                }

                TerrainStealth SharedTerrain = Guide.Combat.WildSkills.GetUncheckedSneak();
                if (SharedTerrain != null)
                {
                    return SharedTerrain;
                }
            }

            return null;
        }

        // True for one of its nearest allies, as many as it leads.
        private bool LeadsAlly(Skirmish Fight, PlayerCharacter LedAlly)
        {
            if (SharingAllyCount == 0 || !IsNearAlly(Fight, LedAlly))
            {
                return false;
            }

            int NearerAllyCount = 0;
            float LedDistance = CombatFrame.Distance(Creature, LedAlly);
            foreach (PlayerCharacter OtherAlly in Fight.Bodies)
            {
                if (OtherAlly != LedAlly && IsNearAlly(Fight, OtherAlly) && CombatFrame.Distance(Creature, OtherAlly) < LedDistance)
                {
                    NearerAllyCount++;
                }
            }

            return NearerAllyCount < SharingAllyCount;
        }

        private bool IsNearAlly(Skirmish Fight, PlayerCharacter NearbyCreature)
        {
            return NearbyCreature != Creature && NearbyCreature.CurrentHP > 0 && Fight.Relations.IsAllied(Creature, NearbyCreature)
                && OverworldEncounter.IsWithinRange(Creature, NearbyCreature, SharingDistanceFeet);
        }

        // How much of its Speed the creature Sneaks: half, or all of it.
        public float GetSneakSpeedFeet()
        {
            float SpeedFeet = PracticeMath.LandSpeedFeet(Creature);
            if (Creature.Combat.SneaksAtFullSpeed || (SneaksAtFullSpeed && Surroundings.IsNatural()))
            {
                return SpeedFeet;
            }

            return Math.Min(SpeedFeet, SpeedFeet / 2f + Creature.Combat.SneakBonusFeet);
        }

        public bool IsConcealedFrom(Skirmish Fight, PlayerCharacter Observer)
        {
            return IsConcealed && Fight != null && Fight.Relations.IsHostile(Observer, Creature) && !Creature.ActiveSpells.HasCastAt(SparedSpellPath, Observer) && Surroundings.IsNatural();
        }
    }
}
