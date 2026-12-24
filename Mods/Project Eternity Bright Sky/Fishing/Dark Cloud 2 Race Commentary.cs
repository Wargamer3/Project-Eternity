using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The speaker of the fish races (Jikkyou), a line every two seconds: the start, the fish from the first to the last, a battle now and then, the last lap
    /// and the winner.
    /// </summary>
    public class DarkCloud2RaceCommentary
    {
        private const int LineIntroduction = 0;
        private const int LineStart = 5;
        private const int LineShakyStart = 6;
        private const int LineGoodStart = 7;
        private const int LineLeader = 9;
        private const int LineCloseSecond = 13;
        private const int LineThird = 17;
        private const int LineLast = 21;
        private const int LineBattle = 29;
        private const int LineFinalLap = 30;
        private const int LineFinished = 31;

        private const int LineTicks = 60;
        private const int LastLineTicks = 6000;
        private const float DrawSpeed = 3.8f;
        private const float StartTime = 0.5f;
        private const float ShakyLead = 0.01f;
        private const int SoundCheer = 0x16;
        private const int SoundApplause = 0x17;

        /// <summary>
        /// The parts of the course the speaker talks about in, and how many fish are named in the last lap.
        /// </summary>
        private const float StartEnd = 1f;
        private const float StartJudged = 2f;
        private const float FinalLap = 8f;
        private const float FinalLapSaid = 9f;
        private const int FinalLapFish = 2;

        private readonly DarkCloud2RaceSimulation Simulation;
        private readonly StoryEventMessage Message;
        private readonly MenuMessageBank Lines;
        private readonly ActionSounds Sounds;
        private readonly int[] ArraySaidFish;
        private int TicksLeft;
        private int NextPlace;
        private bool IsBattleChecked;

        public DarkCloud2RaceCommentary(DarkCloud2RaceSimulation Simulation, StoryEventMessage Message, MenuMessageBank Lines, ActionSounds Sounds)
        {
            this.Simulation = Simulation;
            this.Message = Message;
            this.Lines = Lines;
            this.Sounds = Sounds;
            ArraySaidFish = new int[Simulation.ListEntrant.Count];
            TicksLeft = 0;
            NextPlace = 0;
            IsBattleChecked = false;
            Say(LineIntroduction);
        }

        private void Say(int LineNumber)
        {
            Message.Clear();
            Message.SetWindowMode(StoryEventMessage.ModeSubtitle);
            Message.HasButton = false;
            Message.DrawSpeed = DrawSpeed;
            Message.SetText(Lines.GetText(LineNumber));
            TicksLeft = LineTicks;
        }

        private void SayFish(int Entrant, int LineNumber)
        {
            Message.SetNumber(1, Simulation.ListEntrant[Entrant].Lane + 1);
            Message.SetName(1, Simulation.ListEntrant[Entrant].Name);
            Say(LineNumber);
        }

        private int GetNatureLine(int FirstLine, int Entrant)
        {
            return FirstLine + Simulation.ListEntrant[Entrant].Slot.Fish.Variety;
        }

        /// <summary>
        /// ListFishByPlace holds the fish's numbers, the first one's first.
        /// </summary>
        public void Step(float RaceTime, List<int> ListFishByPlace)
        {
            if (RaceTime <= 0f)
            {
                return;
            }

            --TicksLeft;
            if (TicksLeft > 0)
            {
                return;
            }

            float LeaderPosition = Simulation.GetStep(ListFishByPlace[0], RaceTime).Position;
            if (LeaderPosition <= StartEnd)
            {
                Say(LineStart);
            }
            else if (LeaderPosition <= StartJudged)
            {
                float StartLead = Simulation.GetStep(ListFishByPlace[0], StartTime).Position
                    - Simulation.GetStep(ListFishByPlace[ListFishByPlace.Count - 1], StartTime).Position;
                if (StartLead > ShakyLead)
                {
                    Say(LineShakyStart);
                }
                else
                {
                    Say(LineGoodStart);
                }
            }
            else if (LeaderPosition >= DarkCloud2RaceSimulation.GoalPosition)
            {
                Message.SetNumber(1, 1);
                Message.SetName(1, Simulation.ListEntrant[ListFishByPlace[0]].Name);
                Say(LineFinished);
                TicksLeft = LastLineTicks;
                Sounds.Play(DarkCloud2FishRaceContent.SoundBank, SoundCheer);
                Sounds.Play(DarkCloud2FishRaceContent.SoundBank, SoundApplause);
            }
            else if (LeaderPosition > FinalLap && LeaderPosition <= FinalLapSaid)
            {
                IsBattleChecked = false;
                NextPlace = 0;
                Say(LineFinalLap);
                Sounds.Play(DarkCloud2FishRaceContent.SoundBank, SoundCheer);
            }
            else if (!IsBattleChecked)
            {
                IsBattleChecked = true;
                SayBattle(RaceTime);
            }
            else
            {
                SayPlace(ListFishByPlace, LeaderPosition);
            }
        }

        private void SayBattle(float RaceTime)
        {
            for (int E = 0; E < Simulation.ListEntrant.Count; ++E)
            {
                if (Simulation.GetStep(E, RaceTime).State == DarkCloud2RaceStep.States.Battle)
                {
                    SayFish(E, LineBattle);
                    IsBattleChecked = false;
                    Sounds.Play(DarkCloud2FishRaceContent.SoundBank, SoundCheer);
                    return;
                }
            }
        }

        /// <summary>
        /// The next fish by its place. When the one named before it has been overtaken since, that one is called again as a close second.
        /// </summary>
        private void SayPlace(List<int> ListFishByPlace, float LeaderPosition)
        {
            int Entrant = ListFishByPlace[NextPlace];
            if (NextPlace == 0)
            {
                SayFish(Entrant, GetNatureLine(LineLeader, Entrant));
            }
            else if (NextPlace == ListFishByPlace.Count - 1)
            {
                SayFish(Entrant, GetNatureLine(LineLast, Entrant));
            }
            else if (Entrant == ArraySaidFish[NextPlace - 1])
            {
                int Overtaker = ListFishByPlace[NextPlace - 1];
                SayFish(Overtaker, GetNatureLine(LineCloseSecond, Overtaker));
            }
            else
            {
                SayFish(Entrant, GetNatureLine(LineThird, Entrant));
            }

            ArraySaidFish[NextPlace] = Entrant;
            ++NextPlace;
            if (NextPlace >= ListFishByPlace.Count || (LeaderPosition > FinalLapSaid && NextPlace >= FinalLapFish))
            {
                NextPlace = 0;
            }
        }
    }
}
