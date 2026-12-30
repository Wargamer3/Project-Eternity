using System.Collections.Generic;
using System.Collections.Specialized;
using System.Text;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Remote Control server's /inspect: what a character is doing and what furniture stands around it,
    // so a stuck order or a badly sized piece can be read without a debugger.
    public static class RemoteInspectCommands
    {
        const float FurnitureReachMeters = 6f;

        // name=<character name>; without it, the character the first player controls, or else the one the Life cursor selected.
        public static string GetInspection(NavMapGameManager Manager, NameValueCollection Query, out int StatusCode)
        {
            PlayerCharacter InspectedCharacter = RemoteQuery.GetCharacter(Manager, Query["name"]);
            if (InspectedCharacter == null)
            {
                StatusCode = 404;
                return "No character by that name, and nobody is controlled or selected.";
            }

            StatusCode = 200;
            StringBuilder Report = new StringBuilder();
            WriteCharacter(Report, InspectedCharacter);
            WriteObjectives(Report, InspectedCharacter);
            if (InspectedCharacter.SharedMapContex != null && InspectedCharacter.SharedMapContex.CurrentMapInfo != null)
            {
                WriteNearbyFurniture(Report, InspectedCharacter.SharedMapContex.CurrentMapInfo, InspectedCharacter.Position);
            }

            return Report.ToString();
        }

        static void WriteCharacter(StringBuilder Report, PlayerCharacter InspectedCharacter)
        {
            Report.AppendLine(InspectedCharacter.Name + " at " + RemoteControlServer.FormatVector(InspectedCharacter.Position));
            Report.AppendLine("  Pose " + InspectedCharacter.Movement.CurrentPose + ", seated " + InspectedCharacter.Movement.Seating.Active + ", physics driven "
                + InspectedCharacter.Movement.PhysicsDriven);
            Report.AppendLine("  HP " + InspectedCharacter.CurrentHP + "/" + InspectedCharacter.MaxHP + ", dying " + InspectedCharacter.Combat.DyingValue + ", wounded " + InspectedCharacter.Combat.Wounded
                + ", knocked out " + InspectedCharacter.Combat.KnockedOut + ", dead " + InspectedCharacter.Combat.Dead + ", in combat " + InspectedCharacter.Combat.IsInCombat);
            BodyWetness Water = InspectedCharacter.Movement.Wetness;
            Report.AppendLine("  Wet line " + Water.Line.ToString("0.00") + " units above the feet, wet amount " + Water.Amount.ToString("0.00") + ", dampness " + Water.Dampness.ToString("0.00")
                + ", in water " + InspectedCharacter.Movement.WasInWater);
            if (InspectedCharacter.Animation.BodyModel != null)
            {
                Report.AppendLine("  Body " + InspectedCharacter.Model3DPath + ", scale " + InspectedCharacter.Animation.BodyScale.ToString("0.000") + ", clip "
                    + InspectedCharacter.Animation.BodyModel.ActiveAnimationName + " at " + InspectedCharacter.Animation.BodyModel.AnimationSeconds.ToString("0.00") + " s");
            }
        }

        static void WriteObjectives(StringBuilder Report, PlayerCharacter InspectedCharacter)
        {
            List<AIObjective> ListObjective = InspectedCharacter.Orders.ListAIObjective;
            Report.AppendLine("Objectives: " + ListObjective.Count);
            foreach (AIObjective ActiveObjective in ListObjective)
            {
                StringBuilder StepLine = new StringBuilder();
                foreach (AutomatedAction RemainingStep in ActiveObjective.ListRemainingStep)
                {
                    StepLine.Append(" " + RemainingStep.ActionName + ",");
                }

                Report.AppendLine("  " + ActiveObjective.GoalName + " (player order " + ActiveObjective.IsPlayerOrder + "):" + StepLine);
                if (ActiveObjective.ListRemainingStep.Count > 0)
                {
                    ActiveObjective.ListRemainingStep[0].WriteInspection(Report);
                }
            }
        }

        static void WriteNearbyFurniture(StringBuilder Report, MapInfo Chunk, Vector3 Center)
        {
            float Reach = FurnitureReachMeters * PracticeMath.UnitsPerMeter;
            Report.AppendLine("Map tile " + MapCursor.TileOf(Chunk.MapMapContainer.ActiveMap) + " units; furniture within " + FurnitureReachMeters + " m (sizes in meters):");
            foreach (FurnitureItem LoosePiece in Chunk.LooseFurniture)
            {
                Vector3 Offset = LoosePiece.Position - Center;
                Offset.Z = 0f;
                if (Offset.Length() > Reach)
                {
                    continue;
                }

                Report.AppendLine("  " + LoosePiece.Interaction + " at " + RemoteControlServer.FormatVector(LoosePiece.Position) + ", size " + FormatMeters(LoosePiece.Width) + " x "
                    + FormatMeters(LoosePiece.Length) + " x " + FormatMeters(LoosePiece.Height) + ", kind " + LoosePiece.Kind + ", model " + LoosePiece.Model + ", model meters "
                    + LoosePiece.ModelMeters + ", beside " + RemoteControlServer.FormatVector(LoosePiece.Beside()));
            }
        }

        static string FormatMeters(float Units)
        {
            return (Units / PracticeMath.UnitsPerMeter).ToString("0.00");
        }
    }
}
