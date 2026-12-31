using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Environment tab's panel for what the world is made of: the pictures, the sizes and the colors of its grounds and of the layers laid over them, of its
    // waters and of its roads. Every change is one undoable edit, which world.bin saves.
    internal sealed class GroundLooksEditor
    {
        public enum Tabs { Grounds, Layers, Waters, Roads }

        // What the Waters tab shows of the chosen water.
        public enum WaterParts { Color, Current, Bed, Gravel }

        public enum Commands { Previous, Next, Add, Remove, Rename }

        public enum Settings
        {
            Picture, Width, Length, Red, Green, Blue, Glow, Blending, ShallowRed, ShallowGreen, ShallowBlue, DeepRed, DeepGreen, DeepBlue, BankFroth, FallFroth, BrokenLight, Shine,
            CurrentShare, CurrentPicture, CurrentSpeed, CurrentRed, CurrentGreen, CurrentBlue, BedShare, EarthLevel, MiddleGrass
        }

        private const float ColorStep = 0.02f;
        private const float HighestColor = 2f;
        private const float ShareStep = 0.05f;
        private const float HighestCurrentSpeed = 4f;
        private const float HighestGlow = 4f;
        // A picture repeats every quarter of a metre at the least.
        private const float SmallestRepeat = PracticeMath.UnitsPerMeter * 0.25f;
        private const float LargestRepeat = PracticeMath.UnitsPerMeter * 200f;
        private const float RepeatGrowth = 1.1f;

        private readonly WorldEditHistory History;
        private readonly EditorTextPrompt TextPrompt;
        private readonly List<Settings> ListShownSetting;
        // The name being typed for the chosen layer or water, or null.
        private Task<string> NameInput;
        public bool Open;
        public Tabs Tab;
        public WaterParts WaterPart;
        private int SelectedEntry;

        public GroundLooksEditor(WorldEditHistory History, EditorTextPrompt TextPrompt)
        {
            this.History = History;
            this.TextPrompt = TextPrompt;
            ListShownSetting = new List<Settings>();
        }

        // The panel's buttons. Returns the status line.
        public string Activate(EditorButton Button)
        {
            switch (Button.Control)
            {
                case EditorControls.GroundPanel:
                    Open = Button.Value == 1;
                    return string.Empty;

                case EditorControls.GroundTab:
                    Tab = (Tabs)Button.Value;
                    SelectedEntry = 0;
                    return string.Empty;

                case EditorControls.GroundWaterPart:
                    WaterPart = (WaterParts)Button.Value;
                    return string.Empty;

                case EditorControls.GroundCommand:
                    return RunCommand((Commands)Button.Value);

                case EditorControls.GroundSetting:
                    int Direction = -1;
                    if (Button.Value % 2 == 1)
                    {
                        Direction = 1;
                    }

                    return ChangeSetting((Settings)(Button.Value / 2), Direction);
            }

            return string.Empty;
        }

        // An undo or another world may have shortened the list.
        private int GetEntry()
        {
            return Math.Clamp(SelectedEntry, 0, GetEntryCount() - 1);
        }

        private int GetEntryCount()
        {
            WorldSlot Slot = WorldStream.Slot;
            switch (Tab)
            {
                case Tabs.Grounds:
                    return Slot.Grounds.ListRole.Count;

                case Tabs.Layers:
                    return Slot.Grounds.ListLayer.Count;

                case Tabs.Waters:
                    return Slot.Waters.ListLook.Count;

                default:
                    return Slot.Roads.ListLook.Count;
            }
        }

        public bool HasEntry()
        {
            return GetEntryCount() > 0;
        }

        public string GetEntryLabel()
        {
            if (!HasEntry())
            {
                return "None";
            }

            return GetEntryName() + " (" + (GetEntry() + 1) + "/" + GetEntryCount() + ")";
        }

        private string GetEntryName()
        {
            WorldSlot Slot = WorldStream.Slot;
            switch (Tab)
            {
                case Tabs.Grounds:
                    return GetRoleName((WorldGrounds.Roles)GetEntry());

                case Tabs.Layers:
                    return Slot.Grounds.ListLayer[GetEntry()].Name;

                case Tabs.Waters:
                    return Slot.Waters.ListLook[GetEntry()].Name;

                default:
                    return WorldRoads.GetName((WorldRoads.Kinds)GetEntry());
            }
        }

        private static string GetRoleName(WorldGrounds.Roles Role)
        {
            switch (Role)
            {
                case WorldGrounds.Roles.MountainShapes:
                    return "Mountain shapes";

                case WorldGrounds.Roles.BeachSand:
                    return "Beach sand";

                case WorldGrounds.Roles.DampSand:
                    return "Damp sand";

                default:
                    return Role.ToString();
            }
        }

        // The layers and the waters of a world can be added and named. The others are always there.
        public bool HasList()
        {
            return Tab == Tabs.Layers || Tab == Tabs.Waters;
        }

        public bool HasRoom()
        {
            if (Tab == Tabs.Layers)
            {
                return GetEntryCount() < WorldGrounds.MostLayers;
            }

            return Tab == Tabs.Waters && GetEntryCount() < WorldWater.MostLooks;
        }

        // The picture, its size and its colors the panel shows, or null for the colors and the current of a water.
        private GroundMaterial GetMaterial()
        {
            WorldSlot Slot = WorldStream.Slot;
            switch (Tab)
            {
                case Tabs.Grounds:
                    return Slot.Grounds.ListRole[GetEntry()];

                case Tabs.Layers:
                    return Slot.Grounds.ListLayer[GetEntry()].Material;

                case Tabs.Waters:
                    if (WaterPart == WaterParts.Bed)
                    {
                        return Slot.Waters.ListLook[GetEntry()].Bed;
                    }

                    if (WaterPart == WaterParts.Gravel)
                    {
                        return Slot.Waters.ListLook[GetEntry()].Gravel;
                    }

                    return null;

                default:
                    return Slot.Roads.ListLook[GetEntry()].Material;
            }
        }

        // The rows of the panel.
        public List<Settings> GetShownSettings()
        {
            ListShownSetting.Clear();
            if (!HasEntry())
            {
                return ListShownSetting;
            }

            if (GetMaterial() != null)
            {
                for (Settings Setting = Settings.Picture; Setting <= Settings.Glow; Setting++)
                {
                    ListShownSetting.Add(Setting);
                }
            }

            switch (Tab)
            {
                case Tabs.Layers:
                    ListShownSetting.Add(Settings.Blending);
                    break;

                case Tabs.Roads:
                    ListShownSetting.Add(Settings.EarthLevel);
                    ListShownSetting.Add(Settings.MiddleGrass);
                    break;

                case Tabs.Waters:
                    AddWaterSettings();
                    break;
            }

            return ListShownSetting;
        }

        private void AddWaterSettings()
        {
            switch (WaterPart)
            {
                case WaterParts.Color:
                    for (Settings Setting = Settings.ShallowRed; Setting <= Settings.Shine; Setting++)
                    {
                        ListShownSetting.Add(Setting);
                    }

                    break;

                case WaterParts.Current:
                    for (Settings Setting = Settings.CurrentShare; Setting <= Settings.CurrentBlue; Setting++)
                    {
                        ListShownSetting.Add(Setting);
                    }

                    break;

                case WaterParts.Bed:
                    ListShownSetting.Add(Settings.BedShare);
                    break;
            }
        }

        private string RunCommand(Commands Command)
        {
            switch (Command)
            {
                case Commands.Previous:
                    SelectedEntry = (GetEntry() + Math.Max(1, GetEntryCount()) - 1) % Math.Max(1, GetEntryCount());
                    return GetEntryLabel();

                case Commands.Next:
                    SelectedEntry = (GetEntry() + 1) % Math.Max(1, GetEntryCount());
                    return GetEntryLabel();

                case Commands.Add:
                    return AddEntry();

                case Commands.Remove:
                    string Removed = GetEntryName();
                    History.Add(new GroundLayerRemoval(GetEntry()));
                    return "Removed " + Removed + ".";

                default:
                    NameInput = TextPrompt.Show("Name", "The name the editor shows for it.", GetEntryName());
                    return string.Empty;
            }
        }

        // A copy of the chosen one, to change from there.
        private string AddEntry()
        {
            WorldSlot Slot = WorldStream.Slot;
            byte[] ArrayBefore = GroundLooksEdit.TakeLooks(Slot);
            if (Tab == Tabs.Layers)
            {
                GroundLayer NewLayer = new GroundLayer("Sand", GroundLayer.Blendings.Covers, new GroundMaterial("Sand", new Vector2(PracticeMath.UnitsPerMeter * 2.5f)));
                if (HasEntry())
                {
                    NewLayer = new GroundLayer(Slot.Grounds.ListLayer[GetEntry()]);
                }

                NewLayer.Name += " copy";
                Slot.Grounds.ListLayer.Add(NewLayer);
                Slot.Grounds.NoteChange();
            }
            else
            {
                WaterLook NewLook = new WaterLook(Slot.Waters.ListLook[GetEntry()]);
                NewLook.Name += " copy";
                Slot.Waters.ListLook.Add(NewLook);
                Slot.Waters.NoteChange();
            }

            History.Add(new GroundLooksEdit("Add " + Tab, ArrayBefore));
            SelectedEntry = GetEntryCount() - 1;
            return GetEntryLabel();
        }

        public bool IsNaming()
        {
            return NameInput != null;
        }

        // Takes a typed name once the prompt closes. Returns the status line, or nothing.
        public string ReadName()
        {
            if (!NameInput.IsCompleted)
            {
                return string.Empty;
            }

            string Name = NameInput.Result;
            NameInput = null;
            if (string.IsNullOrWhiteSpace(Name) || !HasList() || !HasEntry())
            {
                return string.Empty;
            }

            WorldSlot Slot = WorldStream.Slot;
            byte[] ArrayBefore = GroundLooksEdit.TakeLooks(Slot);
            if (Tab == Tabs.Layers)
            {
                Slot.Grounds.ListLayer[GetEntry()].Name = Name.Trim();
            }
            else
            {
                Slot.Waters.ListLook[GetEntry()].Name = Name.Trim();
            }

            History.Add(new GroundLooksEdit("Rename", ArrayBefore));
            return GetEntryLabel();
        }

        private string ChangeSetting(Settings Setting, int Direction)
        {
            WorldSlot Slot = WorldStream.Slot;
            byte[] ArrayBefore = GroundLooksEdit.TakeLooks(Slot);
            if (Setting <= Settings.Glow)
            {
                ChangeMaterial(GetMaterial(), Setting, Direction);
            }
            else if (Setting == Settings.Blending)
            {
                GroundLayer ChosenLayer = Slot.Grounds.ListLayer[GetEntry()];
                int BlendingCount = Enum.GetValues<GroundLayer.Blendings>().Length;
                ChosenLayer.Blending = (GroundLayer.Blendings)((Convert.ToInt32(ChosenLayer.Blending) + Direction + BlendingCount) % BlendingCount);
            }
            else if (Setting == Settings.EarthLevel)
            {
                Slot.Roads.ListLook[GetEntry()].EarthLevel = GetStepped(Slot.Roads.ListLook[GetEntry()].EarthLevel, Direction, ShareStep, 1f);
            }
            else if (Setting == Settings.MiddleGrass)
            {
                Slot.Roads.ListLook[GetEntry()].MiddleGrass = GetStepped(Slot.Roads.ListLook[GetEntry()].MiddleGrass, Direction, ShareStep, 1f);
            }
            else
            {
                ChangeWater(Slot.Waters.ListLook[GetEntry()], Setting, Direction);
            }

            NoteChange(Slot);
            History.Add(new GroundLooksEdit(GetEntryName(), ArrayBefore));
            return GetSettingLabel(Setting);
        }

        private void NoteChange(WorldSlot Slot)
        {
            switch (Tab)
            {
                case Tabs.Waters:
                    Slot.Waters.NoteChange();
                    break;

                case Tabs.Roads:
                    Slot.Roads.NoteChange();
                    break;

                default:
                    Slot.Grounds.NoteChange();
                    break;
            }
        }

        private static void ChangeMaterial(GroundMaterial Material, Settings Setting, int Direction)
        {
            switch (Setting)
            {
                case Settings.Picture:
                    Material.Picture = GetSteppedName(GroundPictures.GetPictureNames(), Material.Picture, Direction);
                    break;

                case Settings.Width:
                    Material.Repeat.X = GetSteppedRepeat(Material.Repeat.X, Direction);
                    break;

                case Settings.Length:
                    Material.Repeat.Y = GetSteppedRepeat(Material.Repeat.Y, Direction);
                    break;

                case Settings.Red:
                    Material.Tint.X = GetStepped(Material.Tint.X, Direction, ColorStep, HighestColor);
                    break;

                case Settings.Green:
                    Material.Tint.Y = GetStepped(Material.Tint.Y, Direction, ColorStep, HighestColor);
                    break;

                case Settings.Blue:
                    Material.Tint.Z = GetStepped(Material.Tint.Z, Direction, ColorStep, HighestColor);
                    break;

                case Settings.Glow:
                    Material.Glow = GetStepped(Material.Glow, Direction, ShareStep, HighestGlow);
                    break;
            }
        }

        private static void ChangeWater(WaterLook Look, Settings Setting, int Direction)
        {
            switch (Setting)
            {
                case Settings.ShallowRed:
                    Look.Shallow.X = GetStepped(Look.Shallow.X, Direction, ColorStep, 1f);
                    break;

                case Settings.ShallowGreen:
                    Look.Shallow.Y = GetStepped(Look.Shallow.Y, Direction, ColorStep, 1f);
                    break;

                case Settings.ShallowBlue:
                    Look.Shallow.Z = GetStepped(Look.Shallow.Z, Direction, ColorStep, 1f);
                    break;

                case Settings.DeepRed:
                    Look.Deep.X = GetStepped(Look.Deep.X, Direction, ColorStep, 1f);
                    break;

                case Settings.DeepGreen:
                    Look.Deep.Y = GetStepped(Look.Deep.Y, Direction, ColorStep, 1f);
                    break;

                case Settings.DeepBlue:
                    Look.Deep.Z = GetStepped(Look.Deep.Z, Direction, ColorStep, 1f);
                    break;

                case Settings.BankFroth:
                    Look.BankFroth = GetStepped(Look.BankFroth, Direction, ShareStep, 1f);
                    break;

                case Settings.FallFroth:
                    Look.FallFroth = GetStepped(Look.FallFroth, Direction, ShareStep, 1f);
                    break;

                case Settings.BrokenLight:
                    Look.BrokenLight = GetStepped(Look.BrokenLight, Direction, ColorStep, 1f);
                    break;

                case Settings.Shine:
                    Look.Shine = GetStepped(Look.Shine, Direction, ShareStep, 1f);
                    break;

                case Settings.CurrentShare:
                    Look.CurrentShare = GetStepped(Look.CurrentShare, Direction, ShareStep, 1f);
                    break;

                case Settings.CurrentPicture:
                    Look.CurrentPicture = GetSteppedName(WaterDraw.GetCurrentNames(), Look.CurrentPicture, Direction);
                    break;

                case Settings.CurrentSpeed:
                    Look.CurrentSpeed = GetStepped(Look.CurrentSpeed, Direction, ShareStep, HighestCurrentSpeed);
                    break;

                case Settings.CurrentRed:
                    Look.CurrentTint.X = GetStepped(Look.CurrentTint.X, Direction, ColorStep, HighestColor);
                    break;

                case Settings.CurrentGreen:
                    Look.CurrentTint.Y = GetStepped(Look.CurrentTint.Y, Direction, ColorStep, HighestColor);
                    break;

                case Settings.CurrentBlue:
                    Look.CurrentTint.Z = GetStepped(Look.CurrentTint.Z, Direction, ColorStep, HighestColor);
                    break;

                case Settings.BedShare:
                    Look.BedShare = GetStepped(Look.BedShare, Direction, ShareStep, 1f);
                    break;
            }
        }

        private static float GetStepped(float Value, int Direction, float Step, float Highest)
        {
            return MathHelper.Clamp(MathF.Round((Value + Direction * Step) / Step) * Step, 0f, Highest);
        }

        private static float GetSteppedRepeat(float Repeat, int Direction)
        {
            return MathHelper.Clamp(Repeat * MathF.Pow(RepeatGrowth, Direction), SmallestRepeat, LargestRepeat);
        }

        private static string GetSteppedName(List<string> ListName, string Name, int Direction)
        {
            int Place = ListName.IndexOf(Name);
            return ListName[(Place + Direction + ListName.Count) % ListName.Count];
        }

        public string GetSettingLabel(Settings Setting)
        {
            WorldSlot Slot = WorldStream.Slot;
            if (Setting <= Settings.Glow)
            {
                return GetMaterialLabel(GetMaterial(), Setting);
            }

            switch (Setting)
            {
                case Settings.Blending:
                    return GetBlendingLabel(Slot.Grounds.ListLayer[GetEntry()].Blending);

                case Settings.EarthLevel:
                    return "Earth in joints " + GetPercent(Slot.Roads.ListLook[GetEntry()].EarthLevel);

                case Settings.MiddleGrass:
                    return "Grass in middle " + GetPercent(Slot.Roads.ListLook[GetEntry()].MiddleGrass);

                default:
                    return GetWaterLabel(Slot.Waters.ListLook[GetEntry()], Setting);
            }
        }

        private static string GetBlendingLabel(GroundLayer.Blendings Blending)
        {
            switch (Blending)
            {
                case GroundLayer.Blendings.Covers:
                    return "Covers the ground";

                case GroundLayer.Blendings.Stains:
                    return "Stains the grass";

                default:
                    return "Replaces the grass";
            }
        }

        private static string GetMaterialLabel(GroundMaterial Material, Settings Setting)
        {
            switch (Setting)
            {
                case Settings.Picture:
                    return Material.Picture;

                case Settings.Width:
                    return "Width " + GetMeters(Material.Repeat.X);

                case Settings.Length:
                    return "Length " + GetMeters(Material.Repeat.Y);

                case Settings.Red:
                    return "Red " + GetPercent(Material.Tint.X);

                case Settings.Green:
                    return "Green " + GetPercent(Material.Tint.Y);

                case Settings.Blue:
                    return "Blue " + GetPercent(Material.Tint.Z);

                default:
                    return "Glow " + GetPercent(Material.Glow);
            }
        }

        private static string GetWaterLabel(WaterLook Look, Settings Setting)
        {
            switch (Setting)
            {
                case Settings.ShallowRed:
                    return "Shallow red " + GetPercent(Look.Shallow.X);

                case Settings.ShallowGreen:
                    return "Shallow green " + GetPercent(Look.Shallow.Y);

                case Settings.ShallowBlue:
                    return "Shallow blue " + GetPercent(Look.Shallow.Z);

                case Settings.DeepRed:
                    return "Deep red " + GetPercent(Look.Deep.X);

                case Settings.DeepGreen:
                    return "Deep green " + GetPercent(Look.Deep.Y);

                case Settings.DeepBlue:
                    return "Deep blue " + GetPercent(Look.Deep.Z);

                case Settings.BankFroth:
                    return "Froth at banks " + GetPercent(Look.BankFroth);

                case Settings.FallFroth:
                    return "Froth in falls " + GetPercent(Look.FallFroth);

                case Settings.BrokenLight:
                    return "Broken light " + GetPercent(Look.BrokenLight);

                case Settings.Shine:
                    return "Shine " + GetPercent(Look.Shine);

                case Settings.CurrentShare:
                    return "Clear current " + GetPercent(Look.CurrentShare);

                case Settings.CurrentPicture:
                    return Look.CurrentPicture;

                case Settings.CurrentSpeed:
                    return "Speed " + GetPercent(Look.CurrentSpeed);

                case Settings.CurrentRed:
                    return "Red " + GetPercent(Look.CurrentTint.X);

                case Settings.CurrentGreen:
                    return "Green " + GetPercent(Look.CurrentTint.Y);

                case Settings.CurrentBlue:
                    return "Blue " + GetPercent(Look.CurrentTint.Z);

                default:
                    return "Bed shown " + GetPercent(Look.BedShare);
            }
        }

        private static string GetPercent(float Value)
        {
            return Convert.ToInt32(Value * 100f) + "%";
        }

        private static string GetMeters(float Units)
        {
            return (Units / PracticeMath.UnitsPerMeter).ToString("0.0") + " m";
        }
    }
}
