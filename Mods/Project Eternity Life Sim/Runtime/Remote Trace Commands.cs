using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Text;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Remote Control server's /trace: writes one line per update about a character for a few seconds, so a glitch that is over before
    // anyone can ask /inspect still shows in the journal: where the feet were, the pose, the seat motion, the clip and the order step.
    public sealed class RemoteTraceCommands
    {
        const float LongestTraceSeconds = 60f;
        // About a minute at 60 updates a second.
        const int JournalLength = 4000;

        PlayerCharacter TracedCharacter;
        float SecondsLeft;
        float ElapsedSeconds;
        readonly List<string> ListJournalLine;

        public RemoteTraceCommands()
        {
            ListJournalLine = new List<string>();
        }

        // name=<character> (else the controlled or selected one), seconds to record, 10 by default and at most 60. Starting again clears the journal.
        public string StartTrace(NavMapGameManager Manager, NameValueCollection Query, out int StatusCode)
        {
            StatusCode = 400;
            PlayerCharacter NamedCharacter = RemoteQuery.GetCharacter(Manager, Query["name"]);
            if (NamedCharacter == null)
            {
                return "No character by that name, and nobody is controlled or selected.";
            }

            float Seconds;
            if (!RemoteQuery.ParseFloat(Query["seconds"], 10f, out Seconds) || Seconds <= 0f)
            {
                return "seconds must be a positive number.";
            }

            TracedCharacter = NamedCharacter;
            SecondsLeft = Math.Min(Seconds, LongestTraceSeconds);
            ElapsedSeconds = 0f;
            ListJournalLine.Clear();
            StatusCode = 200;
            return "Tracing " + NamedCharacter.Name + " for " + SecondsLeft.ToString("0.0") + " s. GET /trace reads the journal.";
        }

        // Called every update while the server runs. It writes the state the previous update left.
        public void RecordTrace(GameTime gameTime)
        {
            if (TracedCharacter == null || SecondsLeft <= 0f || ListJournalLine.Count >= JournalLength)
            {
                return;
            }

            float Seconds = Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds);
            ListJournalLine.Add(GetJournalLine(TracedCharacter, ElapsedSeconds));
            ElapsedSeconds += Seconds;
            SecondsLeft -= Seconds;
        }

        public string GetJournal()
        {
            if (TracedCharacter == null)
            {
                return "No trace. POST /trace?name=<character>&seconds=<n> starts one.";
            }

            StringBuilder Journal = new StringBuilder();
            if (SecondsLeft > 0f && ListJournalLine.Count < JournalLength)
            {
                Journal.AppendLine(TracedCharacter.Name + ": recording, " + SecondsLeft.ToString("0.0") + " s left");
            }
            else
            {
                Journal.AppendLine(TracedCharacter.Name + ": finished");
            }

            Journal.AppendLine("time  feet  yaw  speed  wet line  pose  stairs (blend, pace, tread run)  pace multiplier  feet  seat  clip  order");
            foreach (string JournalLine in ListJournalLine)
            {
                Journal.AppendLine(JournalLine);
            }

            return Journal.ToString();
        }

        static string GetJournalLine(PlayerCharacter Character, float ElapsedSeconds)
        {
            StringBuilder Line = new StringBuilder();
            Line.Append(ElapsedSeconds.ToString("0.000") + "  " + RemoteControlServer.FormatVector(Character.Position));
            Line.Append("  yaw " + MathHelper.ToDegrees(ThirdPersonRig.YawOf(Character.RotationMatrix)).ToString("0"));
            Line.Append("  speed " + Character.Animation.GroundSpeed.ToString("0.0"));
            Line.Append("  wet " + Character.Movement.Wetness.Line.ToString("0.0"));
            if (Character.Movement.WasInWater)
            {
                Line.Append(" in water");
            }

            Line.Append("  " + Character.Movement.CurrentPose);
            // The feet read stairs ahead and slow the body to their tread, so a false flight on rough ground stalls the walk.
            GroundLocomotion Locomotion = Character.Movement.Locomotion;
            Line.Append("  stairs " + Locomotion.StairBlend.ToString("0.00") + " " + Locomotion.StairPace.ToString("0.00") + " " + Locomotion.StairTreadRun.ToString("0.0"));
            Line.Append("  pace " + Character.Movement.GroundMovementMultiplier.ToString("0.00"));
            Line.Append("  " + FootPlant.GetFeetTraceText(Character));

            SeatMotion Seating = Character.Movement.Seating;
            if (Seating.Active)
            {
                Line.Append("  seat " + Seating.Progress.ToString("0.00"));
                if (Seating.Transition)
                {
                    Line.Append(" moving");
                }

                if (Seating.Chair != null)
                {
                    Line.Append(" to " + RemoteControlServer.FormatVector(Seating.Chair.Point));
                }
            }
            else
            {
                Line.Append("  -");
            }

            if (Character.Animation.BodyModel != null)
            {
                Line.Append("  " + Character.Animation.BodyModel.ActiveAnimationName + " " + Character.Animation.BodyModel.AnimationSeconds.ToString("0.00"));
            }
            else
            {
                Line.Append("  -");
            }

            AIObjective TopObjective = Character.Orders.TopObjective();
            if (TopObjective != null && TopObjective.ListRemainingStep.Count > 0)
            {
                Line.Append("  " + TopObjective.GoalName + ": " + TopObjective.ListRemainingStep[0].ActionName);
            }
            else
            {
                Line.Append("  -");
            }

            return Line.ToString();
        }
    }
}
