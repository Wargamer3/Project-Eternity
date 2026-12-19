using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class PlaytestStep
    {
        internal enum Kinds : byte { Walk, Order, Sit, Drink }
        internal enum Seats : byte { Any, Floor, Chair }
        internal Kinds Kind;
        internal Seats Seat;
        internal int Floor;
        internal PlaytestStop Target;
        internal FurnitureItem Picked;
        internal MapInfo PickedMap;

        internal PlaytestStep Copy()
        {
            return new PlaytestStep { Kind = Kind, Seat = Seat, Floor = Floor, Target = Target };
        }

        internal string Label()
        {
            switch (Kind)
            {
                case Kinds.Walk:
                    if (Target == null)
                    {
                        return "Walk - pick a point";
                    }
                    return "Walk to " + Target.First.X.ToString("0") + ", " + Target.First.Y.ToString("0") + " / floor " + Floor;

                case Kinds.Order:
                    if (Target == null)
                    {
                        return "Order ale - pick a bar";
                    }
                    return "Order ale at " + Target.Label;

                case Kinds.Sit:
                    if (Seat == Seats.Floor)
                    {
                        return "Sit on floor " + Floor;
                    }
                    if (Seat == Seats.Chair)
                    {
                        if (Target == null)
                        {
                            return "Sit - pick a chair";
                        }
                        return "Sit on " + Target.Label;
                    }
                    return "Sit on any free seat";

                default:
                    return "Drink ale";
            }
        }

        internal static string Validate(List<PlaytestStep> Steps)
        {
            if (Steps.Count == 0)
            {
                return "Add at least one step.";
            }
            bool Carrying = false;
            bool Sitting = false;
            for (int S = 0; S < Steps.Count; S++)
            {
                PlaytestStep Step = Steps[S];
                string Prefix = "Step " + (S + 1) + " - ";
                switch (Step.Kind)
                {
                    case Kinds.Walk:
                        if (Step.Target == null)
                        {
                            return Prefix + "pick a walk destination.";
                        }
                        Sitting = false;
                        break;

                    case Kinds.Order:
                        if (Step.Target == null)
                        {
                            return Prefix + "pick a serving counter.";
                        }
                        if (Carrying)
                        {
                            return Prefix + "the NPC already has an ale.";
                        }
                        Carrying = true;
                        Sitting = false;
                        break;

                    case Kinds.Sit:
                        if (Step.Seat == Seats.Chair && Step.Target == null)
                        {
                            return Prefix + "pick a specific chair or bench.";
                        }
                        Sitting = true;
                        break;

                    case Kinds.Drink:
                        if (!Carrying)
                        {
                            return Prefix + "order an ale before drinking.";
                        }
                        if (!Sitting)
                        {
                            return Prefix + "sit down before drinking.";
                        }
                        Carrying = false;
                        break;

                    default:
                        return Prefix + "unknown action.";
                }
            }
            return "";
        }

        internal static List<PlaytestStep> ForGoal(PlaytestStop Goal)
        {
            List<PlaytestStep> Steps = new List<PlaytestStep>();
            if (Goal.Role == SceneRoute.AleGoal)
            {
                Steps.Add(new PlaytestStep { Kind = Kinds.Order, Target = Goal });
                Steps.Add(new PlaytestStep { Kind = Kinds.Sit });
                Steps.Add(new PlaytestStep { Kind = Kinds.Drink });
            }
            else
            {
                Steps.Add(new PlaytestStep { Kind = Kinds.Sit, Seat = Seats.Chair, Target = Goal });
            }
            return Steps;
        }

        internal void Write(BinaryWriter Writer)
        {
            Writer.Write((byte)Kind);
            Writer.Write((byte)Seat);
            Writer.Write(Floor);
            Writer.Write(Target != null);
            if (Target != null)
            {
                Target.Write(Writer);
            }
        }

        internal static PlaytestStep Read(BinaryReader Reader)
        {
            PlaytestStep Step = new PlaytestStep { Kind = (Kinds)Reader.ReadByte(), Seat = (Seats)Reader.ReadByte(), Floor = Reader.ReadInt32() };
            if (Reader.ReadBoolean())
            {
                Step.Target = PlaytestStop.Read(Reader);
            }
            if (!Enum.IsDefined(typeof(Kinds), Step.Kind) || !Enum.IsDefined(typeof(Seats), Step.Seat))
            {
                throw new InvalidDataException("Unknown playtest step or seat selection.");
            }
            return Step;
        }
    }
}
