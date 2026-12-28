using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The cover a creature takes by pressing itself against a wall or ducking behind an obstacle: standard cover becomes greater cover, and less becomes standard
    /// cover. Prone, it has greater cover against ranged attacks even without anything to get behind. It keeps it until it moves, attacks or falls unconscious.
    /// </summary>
    public static class TakenCover
    {
        // Set by the condition of a creature that took cover.
        public const string Flag = "TakesCover";
        private const string ReflexSave = "Reflex";
        private const int StandardCoverBonus = 2;
        private const int GreaterCoverBonus = 4;
        public const float WallFeet = 5f;

        public static bool IsTaken(PlayerCharacter Creature)
        {
            return Creature.Combat.HasFlag(Flag);
        }

        // True for a cast that has its user take cover.
        public static bool IsGivenBy(LifeSimSpellCastContext SpellCastContext)
        {
            foreach (RollCondition GivenCondition in SpellCastContext.ListCondition)
            {
                BattleCondition.Ensure(GivenCondition);
                if (BattleCondition.Listed(GivenCondition.Flag, Flag))
                {
                    return true;
                }
            }

            return false;
        }

        // True for a creature that is prone, stands beside a wall, already has cover from a foe, or is where it finds cover anywhere.
        public static bool CanTake(Skirmish Fight, PlayerCharacter Creature)
        {
            bool IsInDifficultCover = Creature.Combat.CoversInDifficultTerrain && Fight.IsInDifficultTerrain(Creature);
            return Creature.Combat.Prone || IsInCoverTerrain(Creature) || IsInDifficultCover || HasCover(Fight, Creature);
        }

        private static bool IsInCoverTerrain(PlayerCharacter Creature)
        {
            foreach (NaturalSurroundings.Terrains CoverTerrain in Creature.Combat.ListCoverTerrain)
            {
                if (Creature.Combat.WildSkills.Surroundings.IsIn(CoverTerrain))
                {
                    return true;
                }
            }

            return false;
        }

        // True for a creature that stands beside a wall or behind something that covers it from a foe.
        public static bool HasCover(Skirmish Fight, PlayerCharacter Creature)
        {
            if (Fight.AISurroundings.IsBesideWall(Creature))
            {
                return true;
            }

            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant.CurrentHP > 0 && Fight.Relations.IsHostile(Creature, Combatant) && Fight.GetRangedCover(Combatant, Creature).ArmorBonus > 0)
                {
                    return true;
                }
            }

            return false;
        }

        // The cover of a creature against an attacker, higher once it took cover.
        // What is left of the bonus of its cover to a creature whose guard is spoiled: only greater cover, or taking cover, gives it that of standard cover.
        public static int GetExposedBonus(PlayerCharacter Creature, int CoverBonus)
        {
            if (!Creature.Combat.HasFlag(ConditionRules.ExposedDefenseFlag))
            {
                return CoverBonus;
            }

            if (CoverBonus >= GreaterCoverBonus || IsTaken(Creature))
            {
                return StandardCoverBonus;
            }

            return 0;
        }

        public static int GetRaisedBonus(Skirmish Fight, PlayerCharacter Creature, int CoverBonus)
        {
            if (!IsTaken(Creature))
            {
                return CoverBonus;
            }

            return Raise(Fight, Creature, CoverBonus);
        }

        private static int Raise(Skirmish Fight, PlayerCharacter Creature, int CoverBonus)
        {
            if (CoverBonus >= StandardCoverBonus)
            {
                return GreaterCoverBonus;
            }

            if (CoverBonus > 0 || Fight.AISurroundings.IsBesideWall(Creature))
            {
                return StandardCoverBonus;
            }

            return 0;
        }

        // What taking cover adds to the Armor Class of the creature against the weapon each of its foes uses, on average. 0 once it took it.
        public static int GetAIAddedBonus(Skirmish Fight, PlayerCharacter Creature)
        {
            int AddedBonus = 0;
            int FoeCount = 0;
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                Weapon FoeWeapon = OverworldEncounter.GetEncounterStrikeWeapon(Combatant);
                if (Combatant.CurrentHP <= 0 || FoeWeapon == null || !Fight.Relations.IsHostile(Creature, Combatant))
                {
                    continue;
                }

                FoeCount++;
                if (FoeWeapon.WeaponType != Weapon.WeaponTypes.Range)
                {
                    AddedBonus += Raise(Fight, Creature, 0);
                    continue;
                }

                int CoverBonus = Fight.GetRangedCover(Combatant, Creature).ArmorBonus;
                int RaisedBonus = Raise(Fight, Creature, CoverBonus);
                if (Creature.Combat.Prone)
                {
                    RaisedBonus = GreaterCoverBonus;
                }

                AddedBonus += RaisedBonus - CoverBonus;
            }

            if (FoeCount == 0 || IsTaken(Creature))
            {
                return 0;
            }

            return AddedBonus / FoeCount;
        }

        // The cover against an attack at the Armor Class of the creature, beside the one measured on the way of a ranged attack.
        public static int GetArmorBonus(Skirmish Fight, PlayerCharacter Creature, bool IsRanged)
        {
            if (IsRanged && IsTaken(Creature) && Creature.Combat.Prone)
            {
                return GreaterCoverBonus;
            }

            return GetRaisedBonus(Fight, Creature, 0);
        }

        // What the cover the creature took adds to a save against an area, beyond the circumstance bonus the creature already has.
        public static int GetSaveBonus(PlayerCharacter SpellUser, PlayerCharacter Creature, string Save, SpellDamageArea Area)
        {
            if (Area == null || Save != ReflexSave || !IsTaken(Creature))
            {
                return 0;
            }

            int CoverBonus = RangedCover.Measure(SpellUser, Creature, Area.Origin, Area.Frame, null, null).ArmorBonus;
            if (CoverBonus < StandardCoverBonus)
            {
                return 0;
            }

            int OwnBonus = Math.Max(Creature.ActiveSpells.GetBonus("Circumstance", ReflexSave), Creature.ActiveSpells.GetBonus("Circumstance", RollNames.Save));
            return Math.Max(0, CoverBonus - OwnBonus);
        }

        // The creature is already behind its cover, as when a fight starts. It lasts until it moves, like that of the action.
        public static void Take(PlayerCharacter Creature)
        {
            ActiveCondition Cover = new ActiveCondition();
            Cover.Name = "Taking Cover";
            Cover.Flag = Flag;
            Cover.Clock = ConditionRules.MoveClock;
            Cover.StartPosition = Creature.Position;
            Cover.StartFrame = Creature.SharedMapContex.CurrentMapInfo;
            Creature.Combat.Conditions.Add(Cover);
        }

        public static void End(PlayerCharacter Creature)
        {
            for (int C = Creature.Combat.Conditions.Count - 1; C >= 0; C--)
            {
                if (BattleCondition.Listed(Creature.Combat.Conditions[C].Flag, Flag))
                {
                    Creature.Combat.EndCondition(Creature.Combat.Conditions[C]);
                }
            }
        }
    }
}
