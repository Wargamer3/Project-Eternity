using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the controlled combatant sees in a fight: everyone around, whatever the way it faces, unless a wall stands between them or it can't detect them.
    public static class BattleSight
    {
        // A hostile creature the viewer can't detect at all, such as an invisible one it lost, isn't shown, wherever it stands in the encounter.
        // The others of the encounter outside the viewer's chunk are shown again once it detects them: walls only hide those around it.
        public static void HideUndetected(PlayerCharacter Viewer, IList<PlayerCharacter> ListAroundViewer)
        {
            OverworldEncounter Encounter = Viewer.Combat.CombatEncounter;
            if (Encounter == null)
            {
                return;
            }

            foreach (PlayerCharacter Combatant in Encounter.Fight.Bodies)
            {
                if (Combatant == Viewer)
                {
                    continue;
                }

                bool Undetected = Encounter.Fight.Relations.IsHostile(Viewer, Combatant) && !EncounterAwareness.CanTarget(Encounter.Fight, Viewer, Combatant);
                if (Undetected)
                {
                    Combatant.Combat.HiddenFromBattle = true;
                }
                else if (ListAroundViewer == null || !ListAroundViewer.Contains(Combatant))
                {
                    Combatant.Combat.HiddenFromBattle = false;
                }
            }
        }

        // How much of a combatant's body the viewer is shown: a hostile one hidden from it only shimmers at its space, one it sees through its invisibility is blurred,
        // and an invisible ally is see-through. 1 shows all of it, outside a fight too.
        public static float GetBodyOpacity(PlayerCharacter Viewer, PlayerCharacter Creature)
        {
            if (Viewer == null || Viewer.Combat.CombatEncounter == null || Creature.Combat.CombatEncounter != Viewer.Combat.CombatEncounter)
            {
                return 1f;
            }

            Skirmish Fight = Viewer.Combat.CombatEncounter.Fight;
            bool IsInvisible = ConditionRules.IsInvisible(Creature);
            if (!Fight.Relations.IsHostile(Viewer, Creature))
            {
                if (IsInvisible)
                {
                    return .5f;
                }

                return 1f;
            }

            if (EncounterAwareness.GetDetectionState(Fight, Viewer, Creature) == EncounterAwareness.DetectionStates.Hidden)
            {
                return .25f;
            }

            if (IsInvisible)
            {
                return .6f;
            }

            return 1f;
        }

        public static bool CanSee(Vector3 From, Vector3 Target, IList<Point> Walls, float Tile)
        {
            if (Tile <= 0f)
            {
                Tile = 32f;
            }

            if (Walls == null)
            {
                return true;
            }

            int X0 = (int)(From.X / Tile);
            int Y0 = (int)(From.Y / Tile);
            int X1 = (int)(Target.X / Tile);
            int Y1 = (int)(Target.Y / Tile);
            int Steps = System.Math.Max(System.Math.Abs(X1 - X0), System.Math.Abs(Y1 - Y0));
            for (int I = 1; I <= Steps; I++)
            {
                int X = X0 + (X1 - X0) * I / Steps;
                int Y = Y0 + (Y1 - Y0) * I / Steps;
                for (int W = 0; W < Walls.Count; W++)
                {
                    if (Walls[W].X == X && Walls[W].Y == Y)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        // True when the viewer sees the creature from a place its spell lets it look from.
        private static bool SeesFromAfar(PlayerCharacter Viewer, PlayerCharacter Other, IList<Point> Walls, float Tile)
        {
            foreach (SpellViewpoint ActiveViewpoint in Viewer.ActiveSpells.GetSeeingViewpoints())
            {
                if (ActiveViewpoint.GetFrame() == CombatFrame.FrameOf(Other) && CanSee(ActiveViewpoint.GetPosition(), Other.Position, Walls, Tile))
                {
                    return true;
                }
            }

            return false;
        }

        public static void Apply(PlayerCharacter Viewer, IList<PlayerCharacter> Others, IList<Point> Walls, float Tile)
        {
            if (Viewer != null)
            {
                Viewer.Combat.HiddenFromBattle = false;
            }

            if (Others == null)
            {
                return;
            }

            for (int O = 0; O < Others.Count; O++)
            {
                PlayerCharacter Other = Others[O];
                if (Other == null || Other == Viewer)
                {
                    continue;
                }

                Other.Combat.HiddenFromBattle = Viewer == null || (!CanSee(Viewer.Position, Other.Position, Walls, Tile) && !SeesFromAfar(Viewer, Other, Walls, Tile));
            }
        }
    }
}
