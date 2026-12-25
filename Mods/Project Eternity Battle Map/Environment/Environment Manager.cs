using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BattleMapScreen
{
    public abstract class EnvironmentManager
    {
        public enum TimePeriods { Turns, RealTime }
        public enum TimeLoopTypes { FirstDay, LastDay, Stop }

        // How many hours pass on the map during a real one, before the multiplier.
        private const double MapHoursInRealHour = 5d;
        // The hours of a turn pass one after the other in the sky, in this share of what is left for each second.
        private const double ShownHoursPerSecond = 0.5d;
        private const double SmallestShownHoursPerSecond = 0.25d;

        public float TimeStart;
        public float HoursInDay;
        public int CurrentDay { get; private set; }
        public double CurrentHour { get; private set; }
        // Hours that have passed at once and that the light has not shown yet.
        private double HoursToShow;
        public TimeLoopTypes TimeLoopType;

        public float TimeMultiplier;
        public TimePeriods TimePeriodType;

        public List<VolatileSubstance> ListVolatileSubstance;

        public MapZone GlobalZone;
        public List<MapZone> ListMapZone;

        public EnvironmentManager()
        {
            TimeLoopType = TimeLoopTypes.FirstDay;
            TimeStart = 12;
            HoursInDay = 24;

            TimePeriodType = TimePeriods.RealTime;
            TimeMultiplier = 1;

            ListMapZone = new List<MapZone>();
            ListVolatileSubstance = new List<VolatileSubstance>();
        }

        public EnvironmentManager(BinaryReader BR)
        {
            ListVolatileSubstance = new List<VolatileSubstance>();

            CurrentHour = TimeStart = BR.ReadSingle();
            HoursInDay = BR.ReadSingle();
            TimeLoopType = (TimeLoopTypes)BR.ReadByte();
            TimeMultiplier = BR.ReadSingle();
            TimePeriodType = (TimePeriods)BR.ReadByte();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(TimeStart);
            BW.Write(HoursInDay);
            BW.Write((byte)TimeLoopType);
            BW.Write(TimeMultiplier);
            BW.Write((byte)TimePeriodType);

            GlobalZone.Save(BW);

            BW.Write(ListMapZone.Count);
            for (int Z = 0; Z < ListMapZone.Count; ++Z)
            {
                ListMapZone[Z].Save(BW);
            }
        }

        public void SaveClock(BinaryWriter BW)
        {
            BW.Write(CurrentDay);
            BW.Write(CurrentHour);
        }

        public void LoadClock(BinaryReader BR)
        {
            SetClock(BR.ReadInt32(), BR.ReadDouble());
        }

        public void SetClock(int Day, double Hour)
        {
            CurrentDay = Day;
            CurrentHour = Hour;
            HoursToShow = 0;
            UpdateTimePeriods();
        }

        /// <summary>
        /// The hour the light shows, a little late when several hours have just passed at once.
        /// </summary>
        public double GetShownHour()
        {
            double ShownHour = CurrentHour - HoursToShow;
            if (ShownHour < 0)
            {
                return ShownHour + HoursInDay;
            }

            return ShownHour;
        }

        public void Reset()
        {
            SetClock(0, TimeStart);

            GlobalZone.Reset();

            foreach (MapZone ActiveZone in ListMapZone)
            {
                ActiveZone.Reset();
            }
        }

        public void Update(GameTime gameTime)
        {
            AdvanceClock(gameTime);
            ShowPassedHours(gameTime.ElapsedGameTime.TotalSeconds);

            GlobalZone.Update(gameTime, CurrentDay, CurrentHour);

            foreach (MapZone ActiveZone in ListMapZone)
            {
                ActiveZone.Update(gameTime, CurrentDay, CurrentHour);
            }
        }

        protected virtual void AdvanceClock(GameTime gameTime)
        {
            if (TimePeriodType == TimePeriods.RealTime)
            {
                AdvanceHours(gameTime.ElapsedGameTime.TotalHours * MapHoursInRealHour * TimeMultiplier);
            }
        }

        private void ShowPassedHours(double ElapsedSeconds)
        {
            double ShownHours = Math.Max(SmallestShownHoursPerSecond, HoursToShow * ShownHoursPerSecond) * ElapsedSeconds;
            HoursToShow = Math.Max(0, HoursToShow - ShownHours);
        }

        private void UpdateTimePeriods()
        {
            GlobalZone.UpdateTimePeriod(CurrentDay, CurrentHour);

            foreach (MapZone ActiveZone in ListMapZone)
            {
                ActiveZone.UpdateTimePeriod(CurrentDay, CurrentHour);
            }
        }

        /// <summary>
        /// On a map that counts its time in turns, each one lasts as many hours as the multiplier.
        /// </summary>
        public void OnNewTurn()
        {
            if (TimePeriodType == TimePeriods.Turns)
            {
                HoursToShow = (HoursToShow + TimeMultiplier) % HoursInDay;
                AdvanceHours(TimeMultiplier);
                UpdateTimePeriods();
            }
        }

        private void AdvanceHours(double PassedHours)
        {
            int LastDay = GetLastDay();
            CurrentHour += PassedHours;
            while (CurrentHour >= HoursInDay)
            {
                if (CurrentDay == LastDay && TimeLoopType == TimeLoopTypes.Stop)
                {
                    CurrentHour = HoursInDay;
                    HoursToShow = 0;
                    return;
                }

                CurrentHour -= HoursInDay;
                if (CurrentDay < LastDay)
                {
                    CurrentDay++;
                }
                else if (TimeLoopType == TimeLoopTypes.FirstDay)
                {
                    CurrentDay = 0;
                }
            }
        }

        private int GetLastDay()
        {
            int LastDay = GlobalZone.GetLastDay();
            foreach (MapZone ActiveZone in ListMapZone)
            {
                LastDay = Math.Max(LastDay, ActiveZone.GetLastDay());
            }

            return LastDay;
        }

        /// <summary>
        /// The zone that covers the whole map: the first one if it is full, which replaces the global one.
        /// </summary>
        public MapZone GetFullZone()
        {
            if (ListMapZone.Count > 0 && ListMapZone[0].Shape.ZoneShapeType == ZoneShape.ZoneShapeTypes.Full)
            {
                return ListMapZone[0];
            }

            return GlobalZone;
        }

        public void OnNewPlayerPhase()
        {
            GlobalZone.OnNewPlayerPhase();

            foreach (MapZone ActiveZone in ListMapZone)
            {
                ActiveZone.OnNewPlayerPhase();
            }
        }

        public void BeginDraw(CustomSpriteBatch g)
        {
            if (ListMapZone.Count == 0 || ListMapZone[0].Shape.ZoneShapeType != ZoneShape.ZoneShapeTypes.Full)
            {
                GlobalZone.BeginDraw(g);
            }

            foreach (MapZone ActiveZone in ListMapZone)
            {
                ActiveZone.BeginDraw(g);
            }
        }

        public void Draw(CustomSpriteBatch g)
        {
            if (ListMapZone.Count == 0 || ListMapZone[0].Shape.ZoneShapeType != ZoneShape.ZoneShapeTypes.Full)
            {
                GlobalZone.Draw(g);
            }

            foreach (MapZone ActiveZone in ListMapZone)
            {
                ActiveZone.Draw(g);
            }
        }

        public void EndDraw(CustomSpriteBatch g)
        {
            GlobalZone.EndDraw(g);

            foreach (MapZone ActiveZone in ListMapZone)
            {
                ActiveZone.EndDraw(g);
            }
        }
    }
}
