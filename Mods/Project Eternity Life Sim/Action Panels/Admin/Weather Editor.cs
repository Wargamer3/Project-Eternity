using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class WeatherEditor
    {
        internal enum Modes { Select, Rectangle, Circle, Reshape, Move, Name }
        // The values the period panel changes, in the order of its rows.
        internal enum PeriodFields { Start, Weather, SkyTint, Fog, CloudCover, CloudDarkness, CloudHeight, WindSpeed, WindDirection, Rain, Snow, Lightning, Fade }

        // Commands past the zone tools: the schedule's period buttons, then the period panel's < and > buttons. A field's buttons send
        // FieldCommand + field * 2, plus 1 for >.
        internal const int PreviousPeriodCommand = 14;
        internal const int NextPeriodCommand = 15;
        internal const int AddPeriodCommand = 16;
        internal const int DeletePeriodCommand = 17;
        internal const int PeriodPanelCommand = 18;
        internal const int FieldCommand = 100;
        // The weather types the panel cycles through: the ones Life Sim draws.
        const int WeatherTypeCount = 10;
        readonly WorldWeather Weather;
        readonly WorldEditHistory History;
        internal readonly List<MapZone> ListRows;
        internal int ListedRevision;
        internal MapZone Selected;
        internal Modes Mode;
        internal string Text;
        internal string Hint;
        // The period of the selected zone's schedule, or of the world forecast, that the schedule row shows and the panel edits.
        internal int PeriodIndex;
        // The inspector shows the period panel instead of the presets and zone tools.
        internal bool ShowsPeriodPanel;
        bool ReplaceName;
        bool Drawing;
        Vector2 Start;
        Vector2 Pointer;
        float GroundHeight;

        internal WeatherEditor(WorldWeather Weather, WorldEditHistory History)
        {
            this.Weather = Weather;
            this.History = History;
            ListRows = new List<MapZone>();
            Cancel();
        }

        internal void Cancel()
        {
            Drawing = false;
            Mode = Modes.Select;
            Hint = "Select a zone on the ground or in the list. Drag out a new rectangle or circle.";
        }

        internal void Rows(List<string> Labels, string Search)
        {
            ListedRevision = Weather.ZoneRevision;
            ListRows.Clear();
            AddRow(Labels, "Global weather", null, Search);
            foreach (MapZone Zone in Weather.ListZones)
            {
                AddRow(Labels, Zone.Name, Zone, Search);
            }
        }

        void AddRow(List<string> Labels, string Label, MapZone Zone, string Search)
        {
            if (Label.IndexOf(Search, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                Labels.Add(Label);
                ListRows.Add(Zone);
            }
        }

        internal void Select(MapZone Zone)
        {
            if (Zone != Selected)
            {
                PeriodIndex = 0;
            }
            Selected = Zone;
            Cancel();
        }

        internal int Preset()
        {
            if (Selected != null)
            {
                return WorldWeather.IndexOf(Selected.ListTimePeriod[GetPeriodIndex()]);
            }
            return WorldWeather.IndexOf(Weather.Override);
        }

        // The periods the schedule row steps through: the selected zone's, or the world forecast's.
        internal List<TimePeriod> GetSchedule()
        {
            if (Selected != null)
            {
                return Selected.ListTimePeriod;
            }

            return Weather.ListForecast;
        }

        // The global weather is fixed to one period instead of following the forecast.
        internal bool IsFixed()
        {
            return Selected == null && Weather.Override != null;
        }

        internal int GetPeriodIndex()
        {
            return Math.Clamp(PeriodIndex, 0, Math.Max(GetSchedule().Count - 1, 0));
        }

        // The period the panel edits: the fixed global weather, or the schedule's period.
        internal TimePeriod GetEditedPeriod()
        {
            if (IsFixed())
            {
                return Weather.Override;
            }

            List<TimePeriod> ListSchedule = GetSchedule();
            if (ListSchedule.Count == 0)
            {
                return null;
            }

            return ListSchedule[GetPeriodIndex()];
        }

        internal string GetScheduleLabel()
        {
            if (IsFixed())
            {
                return "Fixed: " + WorldWeather.Describe(Weather.Override);
            }

            TimePeriod ShownPeriod = GetEditedPeriod();
            if (ShownPeriod == null)
            {
                return "No periods";
            }

            return GetHourLabel(ShownPeriod.TimeStart) + " " + WorldWeather.Describe(ShownPeriod) + " (" + (GetPeriodIndex() + 1) + "/" + GetSchedule().Count + ")";
        }

        static string GetHourLabel(double Hour)
        {
            int Minutes = Convert.ToInt32(Hour * 60d);
            return (Minutes / 60).ToString("00") + ":" + (Minutes % 60).ToString("00");
        }

        // The label of a period panel row, with the edited period's value.
        internal string GetFieldLabel(PeriodFields Field)
        {
            TimePeriod EditedPeriod = GetEditedPeriod();
            if (EditedPeriod == null)
            {
                return Field.ToString();
            }

            switch (Field)
            {
                case PeriodFields.Start:
                    if (IsFixed())
                    {
                        return "Starts: all day";
                    }
                    return "Starts " + GetHourLabel(EditedPeriod.TimeStart);

                case PeriodFields.Weather:
                    return "Weather: " + EditedPeriod.WeatherType.ToString();

                case PeriodFields.SkyTint:
                    return "Sky tint: " + GetSkyTintLabel(EditedPeriod.SkyType);

                case PeriodFields.Fog:
                    return "Fog " + GetPercentLabel(EditedPeriod.FogDensity);

                case PeriodFields.CloudCover:
                    return "Cloud cover " + GetPercentLabel(EditedPeriod.CloudCover);

                case PeriodFields.CloudDarkness:
                    return "Cloud darkness " + GetPercentLabel(EditedPeriod.CloudDarkness);

                case PeriodFields.CloudHeight:
                    return "Cloud height " + Convert.ToInt32(EditedPeriod.CloudHeight) + " m";

                case PeriodFields.WindSpeed:
                    return "Wind " + EditedPeriod.WindSpeed.ToString("0.0");

                case PeriodFields.WindDirection:
                    return "Wind from " + Convert.ToInt32(EditedPeriod.WindDirection) + " deg";

                case PeriodFields.Rain:
                    return "Rain " + GetPercentLabel(EditedPeriod.Rain);

                case PeriodFields.Snow:
                    return "Snow " + GetPercentLabel(EditedPeriod.Snow);

                case PeriodFields.Lightning:
                    return "Lightning " + EditedPeriod.LightningRate.ToString("0") + " / min";

                default:
                    return "Fade " + Convert.ToInt32(EditedPeriod.CrossfadeLength) + " s";
            }
        }

        static string GetPercentLabel(float Value)
        {
            return Convert.ToInt32(Value * 100f) + "%";
        }

        static string GetSkyTintLabel(TimePeriod.SkyTypes Sky)
        {
            switch (Sky)
            {
                case TimePeriod.SkyTypes.Warm:
                    return "Warm";

                case TimePeriod.SkyTypes.Arctic:
                    return "Cold";

                default:
                    return "Neutral";
            }
        }

        internal void Command(int Choice)
        {
            Cancel();
            if (Choice <= 7)
            {
                if (Choice == Preset() || (Choice == 7 && (Selected != null || Weather.Override == null)))
                {
                    return;
                }
                TimePeriod Next = null;
                if (Choice < 7)
                {
                    Next = WorldWeather.PeriodFor(Choice);
                }
                if (Selected == null)
                {
                    GlobalWeatherEdit Edit = new GlobalWeatherEdit(Weather, Weather.Override, Next);
                    if (Edit.Switch())
                    {
                        History.Add(Edit);
                    }
                }
                else
                {
                    MapZone Zone = Selected.Copy();
                    int Index = GetPeriodIndex();
                    Next.TimeStart = Zone.ListTimePeriod[Index].TimeStart;
                    Next.CrossfadeLength = Zone.ListTimePeriod[Index].CrossfadeLength;
                    Zone.ListTimePeriod[Index] = Next;
                    Change(Selected, Zone);
                }
                return;
            }
            if (Choice >= FieldCommand)
            {
                int Step = -1;
                if ((Choice - FieldCommand) % 2 == 1)
                {
                    Step = 1;
                }
                ChangeField((PeriodFields)((Choice - FieldCommand) / 2), Step);
                return;
            }
            if (Choice >= PreviousPeriodCommand)
            {
                ChangeSchedule(Choice);
                return;
            }
            if (Choice == 8 || Choice == 9)
            {
                Mode = Modes.Rectangle;
                Hint = "Drag from one corner to the opposite corner. Esc cancels.";
                if (Choice == 9)
                {
                    Mode = Modes.Circle;
                    Hint = "Drag from the center to the edge. Esc cancels.";
                }
                return;
            }
            if (Selected == null)
            {
                return;
            }
            switch (Choice)
            {
                case 10:
                    Mode = Modes.Move;
                    Hint = "Click the new center of the zone. Esc cancels.";
                    break;

                case 11:
                    Mode = Modes.Reshape;
                    Hint = "Redraw the boundary. Drag opposite corners, or from the circle center to its edge.";
                    break;

                case 12:
                    Mode = Modes.Name;
                    Text = Selected.Name;
                    ReplaceName = true;
                    Hint = "Type the zone name. Enter saves. Esc cancels.";
                    break;

                case 13:
                    Change(Selected, null);
                    break;
            }
        }

        internal void Rename(KeyboardState KeysDown, KeyboardState Previous)
        {
            foreach (Keys Key in KeysDown.GetPressedKeys())
            {
                if (Previous.IsKeyDown(Key))
                {
                    continue;
                }
                if (Key == Keys.Enter)
                {
                    if (Text.Trim().Length > 0 && Selected.Name != Text.Trim())
                    {
                        MapZone Zone = Selected.Copy();
                        Zone.Name = Text.Trim();
                        Change(Selected, Zone);
                    }
                    Cancel();
                    return;
                }
                string Letter = "";
                if (Key >= Keys.A && Key <= Keys.Z)
                {
                    Letter = Key.ToString();
                    if (KeysDown.IsKeyUp(Keys.LeftShift) && KeysDown.IsKeyUp(Keys.RightShift))
                    {
                        Letter = Letter.ToLowerInvariant();
                    }
                }
                else if (Key >= Keys.D0 && Key <= Keys.D9)
                {
                    Letter = (Key - Keys.D0).ToString();
                }
                else if (Key == Keys.Space)
                {
                    Letter = " ";
                }
                else if (Key == Keys.OemMinus)
                {
                    Letter = "-";
                }
                if (Key == Keys.Back || Letter.Length > 0)
                {
                    if (ReplaceName)
                    {
                        Text = "";
                        ReplaceName = false;
                    }
                    if (Key == Keys.Back && Text.Length > 0)
                    {
                        Text = Text.Substring(0, Text.Length - 1);
                    }
                    else if (Text.Length < 64)
                    {
                        Text += Letter;
                    }
                }
            }
        }

        internal void Aim(Vector3 Ground)
        {
            Pointer = new Vector2(Ground.X, Ground.Z);
            GroundHeight = Ground.Y;
        }

        internal void Press()
        {
            if (Mode == Modes.Select)
            {
                Select(Forecast.Smallest(Weather.ListZones, Pointer.X, Pointer.Y, 0f, 0f));
            }
            else if (Mode == Modes.Move)
            {
                MapZone Zone = Selected.Copy();
                Zone.Shape.Position = Pointer;
                if (Zone.Shape.ZoneShapeType == ZoneShape.ZoneShapeTypes.Rectangle)
                {
                    Zone.Shape.Position -= Zone.Shape.Size * .5f;
                }
                if (Zone.Shape.Position != Selected.Shape.Position)
                {
                    Change(Selected, Zone);
                }
                Cancel();
            }
            else if (Mode != Modes.Name)
            {
                Start = Pointer;
                Drawing = true;
            }
        }

        ZoneShape Outline()
        {
            if (Mode == Modes.Circle || (Mode == Modes.Reshape && Selected.Shape.ZoneShapeType == ZoneShape.ZoneShapeTypes.Oval))
            {
                return new ZoneShape(ZoneShape.ZoneShapeTypes.Oval, Start, Vector2.Zero, Vector2.Distance(Start, Pointer));
            }
            return new ZoneShape(ZoneShape.ZoneShapeTypes.Rectangle, Vector2.Min(Start, Pointer), Vector2.Max(Start, Pointer) - Vector2.Min(Start, Pointer), 0f);
        }

        internal void Release(bool OnGround)
        {
            if (!Drawing)
            {
                return;
            }
            Drawing = false;
            if (!OnGround)
            {
                return;
            }
            ZoneShape Shape = Outline();
            if (Forecast.AreaOf(Shape, 0f, 0f) < 1f)
            {
                return;
            }
            MapZone Before = null;
            MapZone Zone;
            if (Mode == Modes.Reshape)
            {
                Before = Selected;
                Zone = Before.Copy();
            }
            else
            {
                Zone = new MapZoneLifeSim(null, Shape.ZoneShapeType);
                int Number = Weather.ListZones.Count + 1;
                do
                {
                    Zone.Name = "Weather zone " + Number++;
                }
                while (Weather.ListZones.Exists(Other => Other.Name == Zone.Name));
                Zone.ListTimePeriod[0] = WorldWeather.PeriodFor(Convert.ToInt32(WorldWeather.Presets.HeavyRain));
            }
            Zone.Shape = Shape;
            Change(Before, Zone);
        }

        void Change(MapZone Before, MapZone After)
        {
            WeatherZoneEdit Edit = new WeatherZoneEdit(Weather, Before, After);
            if (Edit.Switch())
            {
                History.Add(Edit);
                int KeptPeriodIndex = PeriodIndex;
                Select(After);
                PeriodIndex = KeptPeriodIndex;
            }
        }

        // Steps through the schedule, adds a period an hour after the shown one, deletes the shown one or opens the period panel.
        void ChangeSchedule(int Choice)
        {
            if (Choice == PeriodPanelCommand)
            {
                ShowsPeriodPanel = !ShowsPeriodPanel;
                return;
            }

            if (IsFixed())
            {
                return;
            }

            List<TimePeriod> ListSchedule = GetSchedule();
            int Index = GetPeriodIndex();
            switch (Choice)
            {
                case PreviousPeriodCommand:
                    PeriodIndex = (Index + ListSchedule.Count - 1) % Math.Max(ListSchedule.Count, 1);
                    return;

                case NextPeriodCommand:
                    PeriodIndex = (Index + 1) % Math.Max(ListSchedule.Count, 1);
                    return;

                case AddPeriodCommand:
                    TimePeriod AddedPeriod = WorldWeather.PeriodFor(Convert.ToInt32(WorldWeather.Presets.Sunny));
                    if (ListSchedule.Count > 0)
                    {
                        AddedPeriod = new TimePeriod(ListSchedule[Index]);
                        AddedPeriod.TimeStart = (ListSchedule[Index].TimeStart + 1d) % 24d;
                    }
                    List<TimePeriod> ListWithAdded = new List<TimePeriod>(ListSchedule);
                    ListWithAdded.Add(AddedPeriod);
                    ReplaceSchedule(ListWithAdded, AddedPeriod);
                    return;

                case DeletePeriodCommand:
                    if (ListSchedule.Count <= 1)
                    {
                        Hint = "A schedule keeps at least one period.";
                        return;
                    }
                    List<TimePeriod> ListWithoutDeleted = new List<TimePeriod>(ListSchedule);
                    ListWithoutDeleted.RemoveAt(Index);
                    ReplaceSchedule(ListWithoutDeleted, ListWithoutDeleted[Math.Min(Index, ListWithoutDeleted.Count - 1)]);
                    return;
            }
        }

        // Changes one value of the edited period by one step, through a copy so the change can be undone.
        void ChangeField(PeriodFields Field, int Step)
        {
            TimePeriod EditedPeriod = GetEditedPeriod();
            if (EditedPeriod == null || (Field == PeriodFields.Start && IsFixed()))
            {
                return;
            }

            TimePeriod ChangedPeriod = new TimePeriod(EditedPeriod);
            switch (Field)
            {
                case PeriodFields.Start:
                    ChangedPeriod.TimeStart = ((ChangedPeriod.TimeStart + Step * 0.5d) % 24d + 24d) % 24d;
                    break;

                case PeriodFields.Weather:
                    int NextWeather = (Convert.ToInt32(ChangedPeriod.WeatherType) + Step + WeatherTypeCount) % WeatherTypeCount;
                    ChangedPeriod.SetWeather((TimePeriod.WeatherTypes)NextWeather, ChangedPeriod.VisibilityType);
                    break;

                case PeriodFields.SkyTint:
                    ChangedPeriod.SkyType = GetNextSkyTint(ChangedPeriod.SkyType, Step);
                    break;

                case PeriodFields.Fog:
                    ChangedPeriod.FogDensity = Math.Clamp(ChangedPeriod.FogDensity + Step * 0.1f, 0f, 1f);
                    break;

                case PeriodFields.CloudCover:
                    ChangedPeriod.CloudCover = Math.Clamp(ChangedPeriod.CloudCover + Step * 0.05f, 0f, 1f);
                    break;

                case PeriodFields.CloudDarkness:
                    ChangedPeriod.CloudDarkness = Math.Clamp(ChangedPeriod.CloudDarkness + Step * 0.1f, 0f, 1f);
                    break;

                case PeriodFields.CloudHeight:
                    ChangedPeriod.CloudHeight = Math.Clamp(ChangedPeriod.CloudHeight + Step * 100f, 200f, 4000f);
                    break;

                case PeriodFields.WindSpeed:
                    ChangedPeriod.WindSpeed = Math.Clamp(ChangedPeriod.WindSpeed + Step * 0.5f, 0f, 20f);
                    break;

                case PeriodFields.WindDirection:
                    ChangedPeriod.WindDirection = ((ChangedPeriod.WindDirection + Step * 15f) % 360f + 360f) % 360f;
                    break;

                case PeriodFields.Rain:
                    ChangedPeriod.Rain = Math.Clamp(ChangedPeriod.Rain + Step * 0.1f, 0f, 1f);
                    break;

                case PeriodFields.Snow:
                    ChangedPeriod.Snow = Math.Clamp(ChangedPeriod.Snow + Step * 0.1f, 0f, 1f);
                    break;

                case PeriodFields.Lightning:
                    ChangedPeriod.LightningRate = Math.Clamp(ChangedPeriod.LightningRate + Step, 0f, 30f);
                    break;

                case PeriodFields.Fade:
                    ChangedPeriod.CrossfadeLength = Math.Clamp(ChangedPeriod.CrossfadeLength + Step * 5f, 0f, 300f);
                    break;
            }

            if (IsFixed())
            {
                GlobalWeatherEdit Edit = new GlobalWeatherEdit(Weather, Weather.Override, ChangedPeriod);
                if (Edit.Switch())
                {
                    History.Add(Edit);
                }
                return;
            }

            ReplaceSchedulePeriod(ChangedPeriod);
        }

        static TimePeriod.SkyTypes GetNextSkyTint(TimePeriod.SkyTypes Sky, int Step)
        {
            List<TimePeriod.SkyTypes> ListTint = new List<TimePeriod.SkyTypes>();
            ListTint.Add(TimePeriod.SkyTypes.Regular);
            ListTint.Add(TimePeriod.SkyTypes.Warm);
            ListTint.Add(TimePeriod.SkyTypes.Arctic);
            int Index = Math.Max(ListTint.IndexOf(Sky), 0);
            return ListTint[(Index + Step + ListTint.Count) % ListTint.Count];
        }

        void ReplaceSchedulePeriod(TimePeriod ChangedPeriod)
        {
            if (Selected == null)
            {
                ReplaceForecastPeriod(ChangedPeriod);
                return;
            }

            List<TimePeriod> ListChanged = new List<TimePeriod>(Selected.ListTimePeriod);
            ListChanged[GetPeriodIndex()] = ChangedPeriod;
            ReplaceSchedule(ListChanged, ChangedPeriod);
        }

        void ReplaceForecastPeriod(TimePeriod ChangedPeriod)
        {
            List<TimePeriod> ListChanged = new List<TimePeriod>(Weather.ListForecast);
            ListChanged[GetPeriodIndex()] = ChangedPeriod;
            ReplaceSchedule(ListChanged, ChangedPeriod);
        }

        // Puts the periods in order of their start hour, then gives them to the selected zone or the world forecast, and keeps
        // ShownPeriod shown in the schedule row.
        void ReplaceSchedule(List<TimePeriod> ListPeriods, TimePeriod ShownPeriod)
        {
            List<TimePeriod> ListOrdered = new List<TimePeriod>(ListPeriods.Count);
            foreach (TimePeriod PlacedPeriod in ListPeriods)
            {
                int Place = 0;
                while (Place < ListOrdered.Count && ListOrdered[Place].TimeStart <= PlacedPeriod.TimeStart)
                {
                    Place++;
                }
                ListOrdered.Insert(Place, PlacedPeriod);
            }

            if (Selected == null)
            {
                WeatherForecastEdit Edit = new WeatherForecastEdit(Weather, ListOrdered);
                if (Edit.Switch())
                {
                    History.Add(Edit);
                }
                PeriodIndex = Weather.ListForecast.IndexOf(ShownPeriod);
                return;
            }

            MapZone Zone = Selected.Copy();
            Zone.ListTimePeriod.Clear();
            Zone.ListTimePeriod.AddRange(ListOrdered);
            Change(Selected, Zone);
            PeriodIndex = ListOrdered.IndexOf(ShownPeriod);
        }

        internal void Reconcile()
        {
            if (Selected != null && !Weather.ListZones.Contains(Selected))
            {
                Select(null);
            }
        }

        internal void Draw(CustomSpriteBatch Batch, Viewport Pane, Matrix View, Matrix Lens)
        {
            foreach (MapZone Zone in Weather.ListZones)
            {
                Color Tint = Color.SteelBlue;
                if (Zone == Selected)
                {
                    Tint = Color.LimeGreen;
                }
                GroundOutline.Draw(Batch, Pane, View, Lens, Zone.Shape, GroundHeight, Tint);
            }
            if (Drawing)
            {
                GroundOutline.Draw(Batch, Pane, View, Lens, Outline(), GroundHeight, Color.Gold);
            }
        }
    }

    internal sealed class GlobalWeatherEdit : WorldEdit
    {
        readonly WorldWeather Weather;
        TimePeriod Before;
        TimePeriod After;

        internal GlobalWeatherEdit(WorldWeather Weather, TimePeriod Before, TimePeriod After)
            : base("global weather")
        {
            this.Weather = Weather;
            this.Before = Before;
            this.After = After;
        }

        internal override bool Switch()
        {
            if (Weather.Override != Before)
            {
                return false;
            }
            Weather.Override = After;
            Weather.ZoneRevision++;
            After = Before;
            Before = Weather.Override;
            return true;
        }
    }

    // Replaces the world forecast's periods, keeping the previous ones for undo.
    internal sealed class WeatherForecastEdit : WorldEdit
    {
        readonly WorldWeather Weather;
        List<TimePeriod> ListBefore;
        List<TimePeriod> ListAfter;

        internal WeatherForecastEdit(WorldWeather Weather, List<TimePeriod> ListAfter)
            : base("weather forecast")
        {
            this.Weather = Weather;
            ListBefore = new List<TimePeriod>(Weather.ListForecast);
            this.ListAfter = ListAfter;
        }

        internal override bool Switch()
        {
            if (Weather.ListForecast.Count != ListBefore.Count)
            {
                return false;
            }
            for (int P = 0; P < ListBefore.Count; P++)
            {
                if (Weather.ListForecast[P] != ListBefore[P])
                {
                    return false;
                }
            }

            Weather.ListForecast.Clear();
            Weather.ListForecast.AddRange(ListAfter);
            Weather.ZoneRevision++;
            List<TimePeriod> ListPrevious = ListBefore;
            ListBefore = ListAfter;
            ListAfter = ListPrevious;
            return true;
        }
    }

    internal sealed class WeatherZoneEdit : WorldEdit
    {
        readonly WorldWeather Weather;
        MapZone Before;
        MapZone After;
        int Index;

        internal WeatherZoneEdit(WorldWeather Weather, MapZone Before, MapZone After)
            : base("weather zone")
        {
            this.Weather = Weather;
            this.Before = Before;
            this.After = After;
            Index = Weather.ListZones.Count;
        }

        internal override bool Switch()
        {
            List<MapZone> ListZones = Weather.ListZones;
            if (Before != null)
            {
                Index = ListZones.IndexOf(Before);
                if (Index < 0)
                {
                    return false;
                }
                ListZones.RemoveAt(Index);
            }
            if (After != null)
            {
                ListZones.Insert(Math.Min(Index, ListZones.Count), After);
            }
            Weather.ZoneRevision++;
            MapZone Previous = Before;
            Before = After;
            After = Previous;
            return true;
        }
    }
}

