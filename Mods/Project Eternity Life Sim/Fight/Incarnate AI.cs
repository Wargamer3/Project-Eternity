using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// What a being called by a spell is worth for the computer, and where it goes before it departs: where its last actions reach the most of those they are meant for, and
    /// the fewest of the others.
    /// </summary>
    public static class IncarnateAI
    {
        private const int DirectionCount = 16;
        private const int SparedWeight = 2;
        // The departure comes a turn later: its foes had the time to move.
        private const float DepartureShare = .5f;
        // A cone, a line or a burst takes in this many foes at most, for the estimate.
        private const int MostPointedFoes = 3;

        // Sends the being where its departure does the most good. False when it is as well where it stands.
        public static bool ChooseDepartureMove(OverworldEncounter Encounter, GrantedMove Move)
        {
            PlayerCharacter Being = Move.Mover;
            GrantedMoveRules.Moves Kind = GrantedMoveRules.Moves.Stride;
            if (Move.Rules.Allows(GrantedMoveRules.Moves.Fly))
            {
                Kind = GrantedMoveRules.Moves.Fly;
            }

            List<Vector3> ListPlace = GetPlaces(Encounter.Fight, Being, Move.GetDistanceUnits(Kind));
            List<CastableSpell> ListDepartureAction = GetDepartureActions(Move.SourceSpell);
            List<int> ListWorth = new List<int>();
            int OwnWorth = GetDepartureWorth(Encounter.Fight, Move.SourceSpell, ListDepartureAction, Being.Position);
            foreach (Vector3 Place in ListPlace)
            {
                ListWorth.Add(GetDepartureWorth(Encounter.Fight, Move.SourceSpell, ListDepartureAction, Place));
            }

            while (ListPlace.Count > 0)
            {
                int Best = 0;
                for (int P = 1; P < ListPlace.Count; P++)
                {
                    if (ListWorth[P] > ListWorth[Best])
                    {
                        Best = P;
                    }
                }

                if (ListWorth[Best] <= OwnWorth)
                {
                    return false;
                }

                if (Encounter.GrantedMoves.Choose(Being, Kind, ListPlace[Best]))
                {
                    return true;
                }

                ListPlace.RemoveAt(Best);
                ListWorth.RemoveAt(Best);
            }

            return false;
        }

        // On the way to each creature, as far as the being goes, then all around it.
        private static List<Vector3> GetPlaces(Skirmish Fight, PlayerCharacter Being, float DistanceUnits)
        {
            MapInfo Frame = CombatFrame.FrameOf(Being);
            List<Vector3> ListPlace = new List<Vector3>();
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                Vector3 Offset = CombatFrame.PositionIn(Combatant, Frame) - Being.Position;
                Offset.Z = 0f;
                float Distance = Offset.Length();
                if (Combatant.CurrentHP > 0 && Distance > 1f)
                {
                    ListPlace.Add(Being.Position + Offset * (Math.Min(Distance, DistanceUnits) / Distance));
                }
            }

            for (int D = 0; D < DirectionCount; D++)
            {
                float Angle = D * MathHelper.TwoPi / DirectionCount;
                Vector3 Direction = new Vector3(MathF.Cos(Angle), MathF.Sin(Angle), 0f);
                ListPlace.Add(Being.Position + Direction * DistanceUnits);
                ListPlace.Add(Being.Position + Direction * (DistanceUnits * .5f));
            }

            for (int P = 0; P < ListPlace.Count; P++)
            {
                ListPlace[P] = new Vector3(ListPlace[P].X, ListPlace[P].Y, CombatFrame.GetStandingHeight(Frame, ListPlace[P]));
            }

            return ListPlace;
        }

        private static List<CastableSpell> GetDepartureActions(ActiveSpell CallingSpell)
        {
            List<CastableSpell> ListDepartureAction = new List<CastableSpell>();
            foreach (string ActionPath in CallingSpell.Being.Rules.ListDeparturePath)
            {
                ListDepartureAction.Add(CreateAction(CallingSpell.SpellUser, ActionPath, CallingSpell.Choice, CallingSpell.CastRank));
            }

            return ListDepartureAction;
        }

        private static int GetDepartureWorth(Skirmish Fight, ActiveSpell CallingSpell, List<CastableSpell> ListDepartureAction, Vector3 Place)
        {
            int Worth = 0;
            foreach (CastableSpell BeingAction in ListDepartureAction)
            {
                Worth += GetReachedWorth(Fight, BeingAction, CombatFrame.FrameOf(CallingSpell.Being.Body), Place, CallingSpell.Being.Rules.Size);
            }

            return Worth;
        }

        private static CastableSpell CreateAction(PlayerCharacter SpellUser, string ActionPath, string Choice, int CastRank)
        {
            return new CastableSpell(SpellUser, new Spell(ActionPath), Choice, null, CastRank, false);
        }

        // How many of the creatures the action is meant for it reaches from the place, less those it would rather leave out.
        private static int GetReachedWorth(Skirmish Fight, CastableSpell BeingAction, MapInfo Frame, Vector3 Place, CharacterAncestry.CharacterSizes Size)
        {
            LifeSimSpellCasts SpellCasts = LifeSimCharacterParams.GlobalParams.SpellCasts;
            SpellCasts.BeginNestedCast();
            LifeSimSpellCastContext SpellCastContext = BeingAction.Prepare(BeingAction.GetCastRank(), 0, null);
            bool IsPointed = BeingAction.CanAimAtPoint(0);
            int MostTargets = int.MaxValue;
            if (BeingAction.NeedsTarget(0) && !IsPointed)
            {
                MostTargets = BeingAction.GetMaxTargets(0);
            }
            else if (IsPointed)
            {
                MostTargets = MostPointedFoes;
            }

            float ReachUnits = PracticeMath.ToUnits(Math.Max(SpellCastContext.RangeFeet, SpellCastContext.AreaFeet)) + CharacterSize.GetSpaceRadiusUnits(Size);
            int SuitedCount = 0;
            int SparedCount = 0;
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                bool IsReached = Combatant.CurrentHP > 0 && Vector3.Distance(CombatFrame.PositionIn(Combatant, Frame), Place) <= ReachUnits;
                if (!IsReached || !BeingAction.CanAffect(Fight, Combatant))
                {
                    continue;
                }

                if (BeingAction.Suits(Fight, Combatant, 0))
                {
                    SuitedCount++;
                }
                else if (!IsPointed)
                {
                    SparedCount++;
                }
            }

            SpellCasts.EndNestedCast();
            return Math.Min(SuitedCount, MostTargets) - SparedCount * SparedWeight;
        }

        // The damage the being would deal arriving at the place, and then departing. What only weakens counts as much as a weak blow of the rank of the spell.
        public static int GetExpectedDamage(Skirmish Fight, CastableSpell CallingSpell, IncarnateRules Rules, MapInfo Frame, Vector3 Place)
        {
            int ArrivalDamage = GetActionsDamage(Fight, CallingSpell, Rules.ListArrivalPath, Rules, Frame, Place);
            int DepartureDamage = GetActionsDamage(Fight, CallingSpell, Rules.ListDeparturePath, Rules, Frame, Place);
            return Convert.ToInt32(ArrivalDamage + DepartureDamage * DepartureShare);
        }

        private static int GetActionsDamage(Skirmish Fight, CastableSpell CallingSpell, List<string> ListActionPath, IncarnateRules Rules, MapInfo Frame, Vector3 Place)
        {
            int CastRank = CallingSpell.GetCastRank();
            int Damage = 0;
            foreach (string ActionPath in ListActionPath)
            {
                CastableSpell BeingAction = CreateAction(CallingSpell.SpellUser, ActionPath, CallingSpell.Choice, CastRank);
                LifeSimSpellCasts SpellCasts = LifeSimCharacterParams.GlobalParams.SpellCasts;
                SpellCasts.BeginNestedCast();
                int AverageDamage = CastableSpell.GetAverageDamage(BeingAction.Prepare(CastRank, 0, null));
                SpellCasts.EndNestedCast();
                Damage += Math.Max(AverageDamage, CastRank * 2) * GetReachedWorth(Fight, BeingAction, Frame, Place, Rules.Size);
            }

            return Damage;
        }
    }
}
