using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One of the actions of a being, which starts from where it stands: where it points, for one whose area goes somewhere, and the creatures it picks, for one without an
    // area.
    public sealed class IncarnateAction
    {
        private const int DirectionCount = 24;
        // What a creature the action would do good to counts for, and one it would rather leave out.
        private const int SuitedWorth = 2;
        private const int SparedWorth = -3;

        private readonly Skirmish Fight;
        private readonly CastableSpell StartedAction;
        // Those an earlier action of the being reached, which areas that can't overlap leave alone.
        private readonly List<PlayerCharacter> ListReachedEarlier;
        private readonly List<Vector3> ListPoint;

        public IncarnateAction(Skirmish Fight, CastableSpell StartedAction, List<PlayerCharacter> ListReachedEarlier)
        {
            this.Fight = Fight;
            this.StartedAction = StartedAction;
            this.ListReachedEarlier = ListReachedEarlier;
            ListPoint = new List<Vector3>();
        }

        public string GetName()
        {
            return StartedAction.CastSpell.Name;
        }

        // True while one of its areas still has to be pointed somewhere.
        public bool NeedsPoint()
        {
            return StartedAction.CanAimAtPoint(0) && ListPoint.Count < StartedAction.GetAreaCount(0, ListPoint);
        }

        // How far the point can be from the being.
        public int GetReachFeet()
        {
            LifeSimSpellCastContext SpellCastContext = StartedAction.Prepare(StartedAction.GetCastRank(), 0, null);
            return System.Math.Max(SpellCastContext.RangeFeet, SpellCastContext.AreaFeet);
        }

        public void AddPoint(Vector3 Point)
        {
            ListPoint.Add(Point);
        }

        public bool HasPoint()
        {
            return ListPoint.Count > 0;
        }

        public Vector3 GetFirstPoint()
        {
            return ListPoint[0];
        }

        // The being ran to the end of its line: the line goes back to where it started from.
        public void PointBack(Vector3 RunStart)
        {
            ListPoint.Clear();
            ListPoint.Add(RunStart);
        }

        private CastableSpell CreateAimedAt(Vector3 Point)
        {
            List<Vector3> ListAimedPoint = new List<Vector3>(ListPoint);
            ListAimedPoint.Add(Point);
            return StartedAction.CreateAimedAt(ListAimedPoint);
        }

        // Where the area would be, with those pointed before it.
        public SpellDamageArea GetArea(Vector3 Point)
        {
            return CreateAimedAt(Point).GetAimedArea(0);
        }

        // Why the action can't point there. Empty when it can.
        public string GetError(Vector3 Point)
        {
            CastableSpell AimedAction = CreateAimedAt(Point);
            string AimError = AimedAction.GetAimError(0);
            if (AimError.Length > 0)
            {
                return AimError;
            }

            foreach (PlayerCharacter ReachedCreature in AimedAction.GetCreaturesIn(Fight, AimedAction.GetAimedArea(0)))
            {
                if (ListReachedEarlier.Contains(ReachedCreature))
                {
                    return "The areas can't overlap.";
                }
            }

            return string.Empty;
        }

        // The point the being chooses by itself: where the area does the most good, and the least harm to its friends. False when it does none anywhere.
        public bool FindAIPoint(Vector3 BeingPosition, out Vector3 BestPoint)
        {
            BestPoint = BeingPosition;
            int BestWorth = 0;
            foreach (Vector3 Point in GetAIPoints(BeingPosition))
            {
                int Worth = GetAIWorth(Point);
                if (Worth > BestWorth && GetError(Point).Length == 0)
                {
                    BestWorth = Worth;
                    BestPoint = Point;
                }
            }

            return BestWorth > 0;
        }

        private int GetAIWorth(Vector3 Point)
        {
            CastableSpell AimedAction = CreateAimedAt(Point);
            int Worth = 0;
            foreach (PlayerCharacter ReachedCreature in AimedAction.GetCreaturesIn(Fight, AimedAction.GetAimedArea(0)))
            {
                if (AimedAction.Suits(Fight, ReachedCreature, 0))
                {
                    Worth += SuitedWorth;
                }
                else
                {
                    Worth += SparedWorth;
                }
            }

            return Worth;
        }

        // On each creature, halfway between two of them, then all around the being. In the frame of the spell user's chunk.
        private List<Vector3> GetAIPoints(Vector3 BeingPosition)
        {
            List<Vector3> ListAIPoint = new List<Vector3>();
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant.CurrentHP > 0)
                {
                    ListAIPoint.Add(CombatFrame.PositionSeenBy(StartedAction.SpellUser, Combatant));
                }
            }

            int CreatureCount = ListAIPoint.Count;
            for (int F = 0; F < CreatureCount; F++)
            {
                for (int S = F + 1; S < CreatureCount; S++)
                {
                    ListAIPoint.Add((ListAIPoint[F] + ListAIPoint[S]) * .5f);
                }
            }

            float ReachUnits = PracticeMath.ToUnits(GetReachFeet());
            for (int D = 0; D < DirectionCount; D++)
            {
                float Angle = D * MathHelper.TwoPi / DirectionCount;
                ListAIPoint.Add(BeingPosition + new Vector3(System.MathF.Cos(Angle), System.MathF.Sin(Angle), 0f) * ReachUnits);
            }

            return ListAIPoint;
        }

        // The creatures the being picks for an action without an area: those it does good to, the nearest first, as many as it can take.
        private List<PlayerCharacter> GetPickedTargets(PlayerCharacter Being)
        {
            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant == Being || Combatant.CurrentHP <= 0 || !StartedAction.CanTarget(Fight, Combatant, 0) || !StartedAction.Suits(Fight, Combatant, 0))
                {
                    continue;
                }

                int Rank = ListTarget.Count;
                while (Rank > 0 && CombatFrame.Distance(Being, Combatant) < CombatFrame.Distance(Being, ListTarget[Rank - 1]))
                {
                    Rank--;
                }

                ListTarget.Insert(Rank, Combatant);
            }

            int MostTargets = StartedAction.GetMaxTargets(0);
            if (ListTarget.Count > MostTargets)
            {
                ListTarget.RemoveRange(MostTargets, ListTarget.Count - MostTargets);
            }

            return ListTarget;
        }

        // The being takes the action. Null when it has nobody to take it on, or nowhere to point it.
        public EncounterSpellCast Take(PlayerCharacter Being)
        {
            int Natural = RandomHelper.Next(20) + 1;
            if (StartedAction.CanAimAtPoint(0))
            {
                if (ListPoint.Count == 0)
                {
                    return null;
                }

                CastableSpell AimedAction = StartedAction.CreateAimedAt(ListPoint);
                ListReachedEarlier.AddRange(AimedAction.GetCreaturesIn(Fight, AimedAction.GetAimedArea(0)));
                return AimedAction.Cast(Fight, StartedAction.SpellUser, 0, Natural);
            }

            if (!StartedAction.NeedsTarget(0))
            {
                return StartedAction.Cast(Fight, StartedAction.SpellUser, 0, Natural);
            }

            List<PlayerCharacter> ListTarget = GetPickedTargets(Being);
            if (ListTarget.Count == 0)
            {
                return null;
            }

            return StartedAction.Cast(Fight, ListTarget, 0, Natural);
        }
    }
}
