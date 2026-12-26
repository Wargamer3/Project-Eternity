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

        // How much of its Speed the creature Sneaks: half, or all of it.
        public float GetSneakSpeedFeet()
        {
            float SpeedFeet = PracticeMath.LandSpeedFeet(Creature);
            if (Creature.Combat.SneaksAtFullSpeed || (SneaksAtFullSpeed && Surroundings.IsNatural()))
            {
                return SpeedFeet;
            }

            return SpeedFeet / 2f;
        }

        public bool IsConcealedFrom(Skirmish Fight, PlayerCharacter Observer)
        {
            return IsConcealed && Fight != null && Fight.Relations.IsHostile(Observer, Creature) && !Creature.ActiveSpells.HasCastAt(SparedSpellPath, Observer) && Surroundings.IsNatural();
        }
    }
}
