using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Microsoft.VisualBasic.FileIO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class LifeSimLaunchScreen : GameScreen
    {
        enum Pages { Worlds, World, Characters, SavedCharacter, DeleteCharacter, Generate, Progress, Delete, Checkpoints, Checkpoint, RestoreCheckpoint, DeleteCheckpoint, Rules }

        readonly List<string> ListRows;
        readonly List<string> ListWorlds;
        readonly List<string> ListTemplates;
        // The rules a map can play with, and the ones the next generated map gets.
        readonly List<WorldRulesChoice> ListRulesChoice;
        int GeneratedRulesIndex;
        string GeneratedRulesPath = "";
        List<CharacterSave> ListSaved;
        List<WorldCheckpoint> ListCheckpoints;
        WorldCheckpoint SelectedCheckpoint;
        WorldCheckpointPreview Preview;
        Task<string> RenameInput;
        // Names typed with the system prompt, or with the on-screen keyboard when the row was chosen with the gamepad.
        readonly EditorTextPrompt TextPrompt;
        readonly LaunchKeyboard ScreenKeys;
        CharacterSave SelectedSave;
        Pages Page;
        int Row;
        int First;
        int WorldRow;
        int SizeIndex = 1;
        string SeedText;
        bool ReplaceSeed;
        // The character chosen next starts an Outpost match instead of free play.
        bool PlaysArena;
        // How many fighters each team of an Outpost match has, players and bots together.
        int ArenaTeamSizeIndex = 2;
        static readonly int[] ArrayArenaTeamSize = new int[] { 1, 2, 4, 8, 16 };
        // The arena classes the player can wear in an Outpost match, and the one chosen.
        readonly List<string> ListArenaClassName;
        int ArenaClassIndex;
        WorldSlot World;
        WorldGenerator Job;
        Texture2D Minimap;
        SpriteFont Font;
        MouseState LastMouse;
        KeyboardState LastKeys;
        GamePadState LastPad;
        string Message = "";

        public LifeSimLaunchScreen()
        {
            RequireDrawFocus = true;
            ListRows = new List<string>();
            ListWorlds = new List<string>();
            ListTemplates = new List<string>();
            ListRulesChoice = new List<WorldRulesChoice>();
            ListArenaClassName = new List<string>();
            ListCheckpoints = new List<WorldCheckpoint>();
            TextPrompt = new EditorTextPrompt();
            ScreenKeys = new LaunchKeyboard(TextPrompt.Keyboard);
        }

        public override void Load()
        {
            Font = Content.Load<SpriteFont>("Fonts/Arial15");
            LastMouse = Mouse.GetState();
            LastKeys = Keyboard.GetState();
            LastPad = GamePad.GetState(PlayerIndex.One);
            OpenWorlds();
        }

        internal void LoadFailed(string Reason)
        {
            Message = "Could not load: " + Reason;
        }

        void OpenPage(Pages Next)
        {
            Page = Next;
            Row = 0;
            First = 0;
            ListRows.Clear();
            Message = "";
        }

        internal static List<string> GetWorlds(string Root)
        {
            List<string> ListFolders = new List<string>();
            if (Directory.Exists(Root))
            {
                foreach (string WorldPath in Directory.EnumerateDirectories(Root))
                {
                    if (File.Exists(Path.Combine(WorldPath, "Overworld", "world.bin")))
                    {
                        ListFolders.Add(Path.GetFileName(WorldPath));
                    }
                }
            }
            ListFolders.Sort(CompareWorlds);
            return ListFolders;
        }

        static int CompareWorlds(string FirstName, string SecondName)
        {
            int FirstIndex = 0;
            int SecondIndex = 0;
            bool FirstNumbered = FirstName.StartsWith("Save ", StringComparison.OrdinalIgnoreCase) && int.TryParse(FirstName.Substring(5), out FirstIndex);
            bool SecondNumbered = SecondName.StartsWith("Save ", StringComparison.OrdinalIgnoreCase) && int.TryParse(SecondName.Substring(5), out SecondIndex);
            if (FirstNumbered != SecondNumbered)
            {
                return SecondNumbered.CompareTo(FirstNumbered);
            }
            if (FirstNumbered && FirstIndex != SecondIndex)
            {
                return FirstIndex.CompareTo(SecondIndex);
            }
            return StringComparer.OrdinalIgnoreCase.Compare(FirstName, SecondName);
        }

        void OpenWorlds()
        {
            OpenPage(Pages.Worlds);
            ReleaseMinimap();
            ListRows.Add("Generate new map");
            ListRows.Add("Back to game list");
            ListWorlds.Clear();
            try
            {
                ListWorlds.AddRange(GetWorlds(WorldSlot.WorldsRoot()));
            }
            catch (Exception Error) when (Error is IOException || Error is UnauthorizedAccessException)
            {
                Message = "Could not list worlds: " + Error.Message;
            }
            foreach (string FolderName in ListWorlds)
            {
                string Label = ReadMapName(FolderName);
                if (Label != FolderName)
                {
                    Label += "   (" + FolderName + ")";
                }
                ListRows.Add(Label);
            }
            if (ListWorlds.Count > 0)
            {
                Row = Math.Clamp(WorldRow, 2, ListRows.Count - 1);
            }
        }

        static string ReadMapName(string FolderName)
        {
            string Overworld = Path.Combine(WorldSlot.WorldsRoot(), FolderName, "Overworld");
            try
            {
                return WorldSlot.ReadFolder(Overworld, false, true).DisplayName;
            }
            catch (Exception Error) when (Error is IOException || Error is UnauthorizedAccessException || Error is InvalidDataException || Error is FormatException)
            {
                return FolderName;
            }
        }

        void FinishRename(string Name)
        {
            if (Name == null)
            {
                return;
            }
            Name = Name.Trim();
            if (Name.Length == 0 || Name.Length > 40)
            {
                Message = "Enter a name between 1 and 40 characters.";
                return;
            }
            foreach (char Letter in Name)
            {
                if (char.IsControl(Letter) || !Font.Characters.Contains(Letter))
                {
                    Message = "The menu font cannot display that character.";
                    return;
                }
            }
            if (Page == Pages.Checkpoints)
            {
                string Problem = WorldCheckpoint.GetNameProblem(World, Name);
                if (Problem.Length > 0)
                {
                    Message = Problem;
                    return;
                }
                WorldCheckpoint Saved = WorldCheckpoint.CaptureSaved(World, Name);
                OpenCheckpoints();
                Message = "Saved checkpoint " + Saved.Name + ".";
                return;
            }
            if (Page == Pages.SavedCharacter)
            {
                CharacterSave Renamed = SelectedSave.Rename(Name);
                if (Renamed == null)
                {
                    OpenCharacters();
                    Message = "That save changed. Select it again.";
                    return;
                }
                OpenSavedCharacter(Renamed);
                Message = "Character renamed.";
                return;
            }
            foreach (string OtherWorld in GetWorlds(WorldSlot.WorldsRoot()))
            {
                if (OtherWorld != World.StorageName && string.Equals(ReadMapName(OtherWorld), Name, StringComparison.OrdinalIgnoreCase))
                {
                    Message = "Another map already has that name.";
                    return;
                }
            }
            WorldSlot Updated = WorldSlot.ReadFolder(World.Folder, false);
            Updated.Title = Name;
            Updated.Write();
            OpenWorld(Updated);
            Message = "Map renamed.";
        }

        void ConfirmDelete()
        {
            OpenPage(Pages.Delete);
            ListRows.Add("Cancel");
            ListRows.Add("Delete map");
        }

        void DeleteWorld()
        {
            string Root = Path.GetFullPath(WorldSlot.WorldsRoot());
            string MapFolder = Path.GetDirectoryName(Path.GetFullPath(World.Folder));
            if (!string.Equals(Path.GetDirectoryName(MapFolder), Root, StringComparison.OrdinalIgnoreCase) || Path.GetFileName(World.Folder) != "Overworld")
            {
                Message = "This map is outside the worlds folder.";
                return;
            }
            string Name = World.DisplayName;
            FileSystem.DeleteDirectory(MapFolder, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin, UICancelOption.ThrowException);
            World = null;
            OpenWorlds();
            Message = "Deleted " + Name + ".";
        }

        void OpenWorld(WorldSlot Selected)
        {
            World = Selected;
            OpenPage(Pages.World);
            ListRows.Add("Choose character and play");
            ListRows.Add("Checkpoints");
            ListRows.Add("Regenerate as a new save");
            ListRows.Add("Rename map");
            ListRows.Add("Rules: " + GetRulesName(World.RulesPath));
            ListRows.Add("Delete map");
            if (ArenaMatch.CanHost(World.Logic.ListArea))
            {
                ListRows.Add("Play an Outpost match");
                ListRows.Add("Outpost team size: " + ArrayArenaTeamSize[ArenaTeamSizeIndex]);
                ListArenaClassName.Clear();
                ListArenaClassName.AddRange(ArenaSession.GetClassNames());
                ArenaClassIndex = 0;
                ListRows.Add(GetArenaClassRow());
            }
            ListRows.Add("Back to worlds");
            ReleaseMinimap();
            if (File.Exists(World.MinimapPath))
            {
                try
                {
                    using FileStream Stream = File.OpenRead(World.MinimapPath);
                    Minimap = Texture2D.FromStream(GraphicsDevice, Stream);
                }
                catch (Exception Error) when (Error is IOException || Error is InvalidOperationException || Error is UnauthorizedAccessException)
                {
                    Message = "Map preview unavailable.";
                }
            }
        }

        void ReadRulesChoices()
        {
            ListRulesChoice.Clear();
            ListRulesChoice.AddRange(WorldRulesChoice.GetChoices());
        }

        // The path itself when its file is gone.
        string GetRulesName(string RulesPath)
        {
            ReadRulesChoices();
            foreach (WorldRulesChoice RulesChoice in ListRulesChoice)
            {
                if (RulesChoice.RulesPath == RulesPath)
                {
                    return RulesChoice.Name;
                }
            }

            return RulesPath + " (missing)";
        }

        void OpenRules()
        {
            OpenPage(Pages.Rules);
            ReadRulesChoices();
            foreach (WorldRulesChoice RulesChoice in ListRulesChoice)
            {
                string Label = RulesChoice.Name;
                if (RulesChoice.RulesPath == World.RulesPath)
                {
                    Label += "   (current)";
                    Row = ListRows.Count;
                }

                ListRows.Add(Label);
            }

            ListRows.Add("Back to map");
        }

        static WorldSlot SetRules(WorldSlot ChangedWorld, string RulesPath)
        {
            WorldSlot Updated = WorldSlot.ReadFolder(ChangedWorld.Folder, false);
            Updated.RulesPath = RulesPath;
            Updated.Write();
            return Updated;
        }

        // The map's named copies, newest first, after the row that saves a new one.
        void OpenCheckpoints()
        {
            OpenPage(Pages.Checkpoints);
            ListCheckpoints = WorldCheckpoint.GetCheckpoints(World);
            ListRows.Add("Save a checkpoint now");
            foreach (WorldCheckpoint Checkpoint in ListCheckpoints)
            {
                ListRows.Add(Checkpoint.Name + "   (" + Checkpoint.SavedTime.ToString("yyyy-MM-dd HH:mm") + ")");
            }
            ListRows.Add("Back to map");
        }

        // One checkpoint with what restoring it would change, compared in the background.
        void OpenCheckpoint(WorldCheckpoint Checkpoint)
        {
            SelectedCheckpoint = Checkpoint;
            OpenPage(Pages.Checkpoint);
            ListRows.Add("Restore this checkpoint");
            ListRows.Add("Delete checkpoint");
            ListRows.Add("Back to checkpoints");
            Preview = new WorldCheckpointPreview(World, Checkpoint);
        }

        void OpenSavedCharacter(CharacterSave Saved)
        {
            SelectedSave = Saved;
            OpenPage(Pages.SavedCharacter);
            ListRows.Add("Load character");
            ListRows.Add("Rename character");
            ListRows.Add("Delete character");
            ListRows.Add("Back to characters");
        }

        // The arena class the player wears, or an empty name when there is none to wear.
        string GetArenaClassName()
        {
            if (ListArenaClassName.Count == 0)
            {
                return string.Empty;
            }

            return ListArenaClassName[ArenaClassIndex];
        }

        string GetArenaClassRow()
        {
            if (ListArenaClassName.Count == 0)
            {
                return "Outpost class: none";
            }

            return "Outpost class: " + ListArenaClassName[ArenaClassIndex];
        }

        void OpenCharacters()
        {
            ListSaved = CharacterSave.GetCharacters(CharacterSave.GetWorldName(World));
            ListTemplates.Clear();
            string Folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Content", "Life Sim", "Characters");
            if (Directory.Exists(Folder))
            {
                foreach (string TemplatePath in Directory.GetFiles(Folder, "*.pec"))
                {
                    ListTemplates.Add(Path.GetFileNameWithoutExtension(TemplatePath));
                }
            }
            ListTemplates.Sort(StringComparer.OrdinalIgnoreCase);
            if (ListTemplates.Count == 0)
            {
                ListTemplates.Add("Wanderer");
            }
            OpenPage(Pages.Characters);
            foreach (CharacterSave Saved in ListSaved)
            {
                ListRows.Add("Saved  " + Saved.Name + "   (" + Saved.ChunkX + ", " + Saved.ChunkZ + ")");
            }
            foreach (string Template in ListTemplates)
            {
                ListRows.Add("New  " + Template);
            }
            ListRows.Add("Back to map");
        }

        void OpenGeneration()
        {
            OpenPage(Pages.Generate);
            SeedText = Random.Shared.Next().ToString();
            ReplaceSeed = true;
            ReadRulesChoices();
            GeneratedRulesIndex = 0;
            ListRows.Add("");
            ListRows.Add("");
            ListRows.Add("");
            ListRows.Add("Roll a new seed");
            ListRows.Add("Generate map");
            ListRows.Add("Back to worlds");
            UpdateSettings();
        }

        void UpdateSettings()
        {
            WorldGenerator.WorldSize Size = WorldGenerator.Sizes[SizeIndex];
            ListRows[0] = "Size    " + Size.Name + "   " + Size.Label;
            ListRows[1] = "Seed    " + SeedText;
            ListRows[2] = "Rules    " + ListRulesChoice[GeneratedRulesIndex].Name;
        }

        void StartGeneration(int Seed, WorldGenerator.WorldSize Size, string RulesPath)
        {
            GeneratedRulesPath = RulesPath;
            Job = WorldGenerator.Begin(Seed, Size, new GenerationSettings());
            OpenPage(Pages.Progress);
            ListRows.Add("Cancel generation");
        }

        void ShowNamePrompt(string Title, string Description, string DefaultText)
        {
            RenameInput = TextPrompt.Show(Title, Description, DefaultText);
            ScreenKeys.FocusFirstKey();
        }

        void Activate()
        {
            switch (Page)
            {
                case Pages.Worlds:
                    if (Row == 0)
                    {
                        OpenGeneration();
                    }
                    else if (Row == 1)
                    {
                        RemoveScreen(this);
                    }
                    else
                    {
                        WorldRow = Row;
                        string Folder = Path.Combine(WorldSlot.WorldsRoot(), ListWorlds[Row - 2], "Overworld");
                        OpenWorld(WorldSlot.ReadFolder(Folder, false));
                    }
                    break;

                case Pages.World:
                    if (Row == 0)
                    {
                        PlaysArena = false;
                        OpenCharacters();
                    }
                    else if (Row == 1)
                    {
                        OpenCheckpoints();
                    }
                    else if (Row == 2)
                    {
                        if (World.ChunkMaxX - World.ChunkMinX != World.ChunkMaxZ - World.ChunkMinZ)
                        {
                            Message = "This map is rectangular. The terrain generator creates square maps.";
                            return;
                        }
                        StartGeneration(World.Seed, WorldGenerator.FromSlot(World), World.RulesPath);
                    }
                    else if (Row == 3)
                    {
                        ShowNamePrompt("Rename map", "Enter a name for this map.", World.DisplayName);
                    }
                    else if (Row == 4)
                    {
                        OpenRules();
                    }
                    else if (Row == 5)
                    {
                        ConfirmDelete();
                    }
                    else if (Row == 6 && Row < ListRows.Count - 1)
                    {
                        PlaysArena = true;
                        OpenCharacters();
                    }
                    else if (Row == 7 && Row < ListRows.Count - 1)
                    {
                        ArenaTeamSizeIndex = (ArenaTeamSizeIndex + 1) % ArrayArenaTeamSize.Length;
                        ListRows[7] = "Outpost team size: " + ArrayArenaTeamSize[ArenaTeamSizeIndex];
                    }
                    else if (Row == 8 && Row < ListRows.Count - 1)
                    {
                        if (ListArenaClassName.Count > 0)
                        {
                            ArenaClassIndex = (ArenaClassIndex + 1) % ListArenaClassName.Count;
                        }

                        ListRows[8] = GetArenaClassRow();
                    }
                    else
                    {
                        OpenWorlds();
                    }
                    break;

                case Pages.Delete:
                    if (Row == 0)
                    {
                        OpenWorld(World);
                    }
                    else
                    {
                        DeleteWorld();
                    }
                    break;

                case Pages.Rules:
                    if (Row < ListRulesChoice.Count)
                    {
                        string RulesName = ListRulesChoice[Row].Name;
                        OpenWorld(SetRules(World, ListRulesChoice[Row].RulesPath));
                        Message = "This map now plays with: " + RulesName + ".";
                    }
                    else
                    {
                        OpenWorld(World);
                    }
                    break;

                case Pages.Checkpoints:
                    if (Row == 0)
                    {
                        ShowNamePrompt("Save checkpoint", "Name this checkpoint of the map.", WorldCheckpoint.GetTimedName(World, "Checkpoint"));
                    }
                    else if (Row <= ListCheckpoints.Count)
                    {
                        OpenCheckpoint(ListCheckpoints[Row - 1]);
                    }
                    else
                    {
                        OpenWorld(World);
                    }
                    break;

                case Pages.Checkpoint:
                    if (Row == 0)
                    {
                        OpenPage(Pages.RestoreCheckpoint);
                        ListRows.Add("Cancel");
                        ListRows.Add("Restore checkpoint");
                    }
                    else if (Row == 1)
                    {
                        OpenPage(Pages.DeleteCheckpoint);
                        ListRows.Add("Cancel");
                        ListRows.Add("Delete checkpoint");
                    }
                    else
                    {
                        OpenCheckpoints();
                    }
                    break;

                case Pages.RestoreCheckpoint:
                    if (Row == 0)
                    {
                        OpenCheckpoint(SelectedCheckpoint);
                    }
                    else
                    {
                        string KeptName = SelectedCheckpoint.Restore(World);
                        string RestoredName = SelectedCheckpoint.Name;
                        OpenWorld(WorldSlot.ReadFolder(World.Folder, false));
                        Message = "Restored " + RestoredName + ". The map as it was is kept as checkpoint " + KeptName + ".";
                    }
                    break;

                case Pages.DeleteCheckpoint:
                    if (Row == 0)
                    {
                        OpenCheckpoint(SelectedCheckpoint);
                    }
                    else
                    {
                        string DeletedName = SelectedCheckpoint.Name;
                        SelectedCheckpoint.Recycle();
                        OpenCheckpoints();
                        Message = "Moved checkpoint " + DeletedName + " to the Recycle Bin.";
                    }
                    break;

                case Pages.Characters:
                    if (Row < ListSaved.Count)
                    {
                        OpenSavedCharacter(ListSaved[Row]);
                    }
                    else if (Row < ListRows.Count - 1)
                    {
                        PushScreen(new LifeSimLoadScreen(this, World.Folder, null, ListTemplates[Row - ListSaved.Count], PlaysArena, ArrayArenaTeamSize[ArenaTeamSizeIndex], GetArenaClassName()));
                    }
                    else
                    {
                        OpenWorld(World);
                    }
                    break;

                case Pages.SavedCharacter:
                    if (Row == 0)
                    {
                        PushScreen(new LifeSimLoadScreen(this, World.Folder, SelectedSave, null, PlaysArena, ArrayArenaTeamSize[ArenaTeamSizeIndex], GetArenaClassName()));
                    }
                    else if (Row == 1)
                    {
                        ShowNamePrompt("Rename character", "Enter a name for this saved character.", SelectedSave.Name);
                    }
                    else if (Row == 2)
                    {
                        OpenPage(Pages.DeleteCharacter);
                        ListRows.Add("Cancel");
                        ListRows.Add("Delete character");
                    }
                    else
                    {
                        OpenCharacters();
                    }
                    break;

                case Pages.DeleteCharacter:
                    if (Row == 0)
                    {
                        OpenSavedCharacter(SelectedSave);
                    }
                    else
                    {
                        bool Removed = SelectedSave.Recycle();
                        OpenCharacters();
                        if (Removed)
                        {
                            Message = "Moved " + SelectedSave.Name + " to the Recycle Bin.";
                        }
                        else
                        {
                            Message = "That save changed. Select it again.";
                        }
                    }
                    break;

                case Pages.Generate:
                    if (Row == 0)
                    {
                        ChangeSetting(1);
                    }
                    else if (Row == 1)
                    {
                        ReplaceSeed = true;
                    }
                    else if (Row == 2)
                    {
                        ChangeSetting(1);
                    }
                    else if (Row == 3)
                    {
                        SeedText = Random.Shared.Next().ToString();
                        ReplaceSeed = true;
                        UpdateSettings();
                    }
                    else if (Row == 4)
                    {
                        if (int.TryParse(SeedText, out int Seed))
                        {
                            StartGeneration(Seed, WorldGenerator.Sizes[SizeIndex], ListRulesChoice[GeneratedRulesIndex].RulesPath);
                        }
                        else
                        {
                            Message = "Enter a whole number from -2147483648 to 2147483647.";
                        }
                    }
                    else
                    {
                        OpenWorlds();
                    }
                    break;

                case Pages.Progress:
                    Back();
                    break;
            }
        }

        void Back()
        {
            if (Page == Pages.Worlds)
            {
                RemoveScreen(this);
            }
            else if (Page == Pages.DeleteCharacter)
            {
                OpenSavedCharacter(SelectedSave);
            }
            else if (Page == Pages.SavedCharacter)
            {
                OpenCharacters();
            }
            else if (Page == Pages.Characters || Page == Pages.Delete || Page == Pages.Checkpoints || Page == Pages.Rules)
            {
                OpenWorld(World);
            }
            else if (Page == Pages.Checkpoint)
            {
                OpenCheckpoints();
            }
            else if (Page == Pages.RestoreCheckpoint || Page == Pages.DeleteCheckpoint)
            {
                OpenCheckpoint(SelectedCheckpoint);
            }
            else
            {
                if (Job != null)
                {
                    Job.Cancel();
                    Job = null;
                }
                OpenWorlds();
            }
        }

        void ChangeSetting(int Direction)
        {
            if (Page != Pages.Generate)
            {
                return;
            }
            if (Row == 0)
            {
                SizeIndex = (SizeIndex + WorldGenerator.Sizes.Length + Direction) % WorldGenerator.Sizes.Length;
            }
            else if (Row == 1 && int.TryParse(SeedText, out int Seed))
            {
                SeedText = Math.Clamp(Convert.ToInt64(Seed) + Direction, int.MinValue, int.MaxValue).ToString();
                ReplaceSeed = true;
            }
            else if (Row == 2)
            {
                GeneratedRulesIndex = (GeneratedRulesIndex + ListRulesChoice.Count + Direction) % ListRulesChoice.Count;
            }
            UpdateSettings();
        }

        void ReadSeed(KeyboardState Input)
        {
            foreach (Keys Key in Input.GetPressedKeys())
            {
                if (LastKeys.IsKeyDown(Key))
                {
                    continue;
                }
                string Digit;
                if (Key >= Keys.D0 && Key <= Keys.D9)
                {
                    Digit = (Key - Keys.D0).ToString();
                }
                else if (Key >= Keys.NumPad0 && Key <= Keys.NumPad9)
                {
                    Digit = (Key - Keys.NumPad0).ToString();
                }
                else if (Key == Keys.OemMinus || Key == Keys.Subtract)
                {
                    Digit = "-";
                }
                else if (Key == Keys.Back)
                {
                    if (SeedText.Length > 0)
                    {
                        SeedText = SeedText.Substring(0, SeedText.Length - 1);
                    }
                    ReplaceSeed = false;
                    UpdateSettings();
                    continue;
                }
                else
                {
                    continue;
                }
                if (ReplaceSeed)
                {
                    SeedText = "";
                    ReplaceSeed = false;
                }
                if (SeedText.Length < 11)
                {
                    SeedText += Digit;
                    UpdateSettings();
                }
            }
        }

        int VisibleRows()
        {
            return Math.Max(1, (GraphicsDevice.Viewport.Height - 160) / 32);
        }

        Rectangle RowBounds(int Index)
        {
            int Width = Math.Min(560, GraphicsDevice.Viewport.Width - 48);
            if (Page == Pages.World && GraphicsDevice.Viewport.Width >= 750)
            {
                Width = Math.Min(Width, GraphicsDevice.Viewport.Width / 2 - 36);
            }
            return new Rectangle(24, 94 + (Index - First) * 32, Width, 30);
        }

        int PointerRow(MouseState Pointer)
        {
            for (int R = First; R < Math.Min(ListRows.Count, First + VisibleRows()); R++)
            {
                if (RowBounds(R).Contains(Pointer.X - GraphicsDevice.Viewport.X, Pointer.Y - GraphicsDevice.Viewport.Y))
                {
                    return R;
                }
            }
            return -1;
        }

        public override void Update(GameTime gameTime)
        {
            MouseState Pointer = Mouse.GetState();
            KeyboardState Input = Keyboard.GetState();
            GamePadState Pad = GamePad.GetState(PlayerIndex.One);
            ReadMenuInput(Pointer, Input, Pad);
        }

        internal void ReadMenuInput(MouseState Pointer, KeyboardState Input, GamePadState Pad)
        {
            try
            {
                if (RenameInput != null)
                {
                    if (TextPrompt.Keyboard.IsOpen())
                    {
                        int Width = GraphicsDevice.Viewport.Width;
                        int Height = GraphicsDevice.Viewport.Height;
                        ScreenKeys.ReadInput(Pointer, LastMouse, Input, LastKeys, Pad, LastPad, Width, Height);
                    }
                    if (RenameInput.IsCompleted)
                    {
                        Task<string> Completed = RenameInput;
                        RenameInput = null;
                        FinishRename(Completed.GetAwaiter().GetResult());
                    }
                    return;
                }
                bool Up = Input.IsKeyDown(Keys.Up) && LastKeys.IsKeyUp(Keys.Up) || Pad.IsButtonDown(Buttons.DPadUp) && LastPad.IsButtonUp(Buttons.DPadUp);
                bool Down = Input.IsKeyDown(Keys.Down) && LastKeys.IsKeyUp(Keys.Down) || Pad.IsButtonDown(Buttons.DPadDown) && LastPad.IsButtonUp(Buttons.DPadDown);
                bool Click = Pointer.LeftButton == ButtonState.Pressed && LastMouse.LeftButton == ButtonState.Released;
                if (Input.IsKeyDown(Keys.Escape) && LastKeys.IsKeyUp(Keys.Escape) || Pad.IsButtonDown(Buttons.B) && LastPad.IsButtonUp(Buttons.B))
                {
                    Back();
                    return;
                }
                First = Math.Clamp(First, Math.Max(0, Row - VisibleRows() + 1), Row);
                int Wheel = Math.Sign(LastMouse.ScrollWheelValue - Pointer.ScrollWheelValue);
                int Hover = PointerRow(Pointer);
                if (Up || Down)
                {
                    if (Up)
                    {
                        Row = Math.Max(0, Row - 1);
                    }
                    if (Down)
                    {
                        Row = Math.Min(ListRows.Count - 1, Row + 1);
                    }
                    First = Math.Clamp(First, Math.Max(0, Row - VisibleRows() + 1), Row);
                }
                else if (Wheel != 0 && Hover >= 0)
                {
                    First = Math.Clamp(First + Wheel, 0, Math.Max(0, ListRows.Count - VisibleRows()));
                    Row = PointerRow(Pointer);
                }
                else if (Wheel != 0)
                {
                    Row = Math.Clamp(Row + Wheel, 0, ListRows.Count - 1);
                    First = Math.Clamp(First, Math.Max(0, Row - VisibleRows() + 1), Row);
                }
                else if (Hover >= 0 && Pointer.Position != LastMouse.Position)
                {
                    Row = Hover;
                }
                if (Click && Hover >= 0)
                {
                    Row = PointerRow(Pointer);
                    TextPrompt.PadActive = false;
                    Activate();
                    return;
                }
                if (Input.IsKeyDown(Keys.Enter) && LastKeys.IsKeyUp(Keys.Enter))
                {
                    TextPrompt.PadActive = false;
                    Activate();
                    return;
                }
                if (Pad.IsButtonDown(Buttons.A) && LastPad.IsButtonUp(Buttons.A))
                {
                    TextPrompt.PadActive = true;
                    Activate();
                    return;
                }
                if (Page == Pages.Generate)
                {
                    if (Input.IsKeyDown(Keys.Left) && LastKeys.IsKeyUp(Keys.Left) || Pad.IsButtonDown(Buttons.DPadLeft) && LastPad.IsButtonUp(Buttons.DPadLeft))
                    {
                        ChangeSetting(-1);
                    }
                    if (Input.IsKeyDown(Keys.Right) && LastKeys.IsKeyUp(Keys.Right) || Pad.IsButtonDown(Buttons.DPadRight) && LastPad.IsButtonUp(Buttons.DPadRight))
                    {
                        ChangeSetting(1);
                    }
                    if (Row == 1)
                    {
                        ReadSeed(Input);
                    }
                }
                if (Job != null)
                {
                    Stopwatch Budget = Stopwatch.StartNew();
                    do
                    {
                        if (Job.Step())
                        {
                            WorldSlot Generated = Job.Slot;
                            Job.ReleasePreview();
                            Job = null;
                            if (GeneratedRulesPath.Length > 0)
                            {
                                Generated = SetRules(Generated, GeneratedRulesPath);
                            }

                            OpenWorld(Generated);
                            Message = "Generated " + Generated.DisplayName + ".";
                            break;
                        }
                    } while (Budget.ElapsedMilliseconds < 12);
                }
            }
            catch (OperationCanceledException)
            {
                Message = "Canceled.";
            }
            catch (Exception Error) when (Error is IOException || Error is InvalidDataException || Error is UnauthorizedAccessException || Error is FormatException)
            {
                if (Job != null)
                {
                    Back();
                }
                Message = Error.Message;
            }
            finally
            {
                LastMouse = Pointer;
                LastKeys = Input;
                LastPad = Pad;
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            int Width = GraphicsDevice.Viewport.Width;
            int Height = GraphicsDevice.Viewport.Height;
            g.End();
            g.BeginUnscaled(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            g.Draw(sprPixel, new Rectangle(0, 0, Width, Height), new Color(20, 29, 31));
            string Title = "Life Sim   /   Worlds";
            string Detail = "Select a saved map or generate a new one.";
            Texture2D Picture = null;
            if (Page == Pages.World || Page == Pages.Characters)
            {
                Title = "Life Sim   /   " + World.DisplayName;
                Detail = "Seed " + World.Seed + "     " + (World.ChunkMaxX - World.ChunkMinX + 1) + " x " + (World.ChunkMaxZ - World.ChunkMinZ + 1) + " chunks";
                if (Page == Pages.World)
                {
                    Picture = Minimap;
                }
                else
                {
                    Detail = "Choose a saved character or start a new one.";
                }
            }
            else if (Page == Pages.SavedCharacter)
            {
                Title = SelectedSave.Name;
                Detail = World.DisplayName + "    Chunk (" + SelectedSave.ChunkX + ", " + SelectedSave.ChunkZ + ")";
            }
            else if (Page == Pages.DeleteCharacter)
            {
                Title = "Delete " + SelectedSave.Name + " from " + World.DisplayName + "?";
                Detail = "Move this saved character to the Recycle Bin?";
            }
            else if (Page == Pages.Delete)
            {
                Title = "Delete " + World.DisplayName + "?";
                Detail = "Move " + World.StorageName + " to the Recycle Bin? Its character saves stay on disk.";
            }
            else if (Page == Pages.Rules)
            {
                Title = "Life Sim   /   " + World.DisplayName + "   /   Rules";
                Detail = "The characters of this map follow the rules you choose the next time it opens.";
                if (Row < ListRulesChoice.Count && ListRulesChoice[Row].Description.Length > 0)
                {
                    Detail = ListRulesChoice[Row].Description;
                }
            }
            else if (Page == Pages.Checkpoints)
            {
                Title = "Life Sim   /   " + World.DisplayName + "   /   Checkpoints";
                Detail = "Named copies of this map. Select one to see what restoring it changes.";
            }
            else if (Page == Pages.Checkpoint)
            {
                Title = "Checkpoint   " + SelectedCheckpoint.Name;
                Detail = "Saved " + SelectedCheckpoint.SavedTime.ToString("yyyy-MM-dd HH:mm") + ". Restoring it changes:";
            }
            else if (Page == Pages.RestoreCheckpoint)
            {
                Title = "Restore " + SelectedCheckpoint.Name + "?";
                Detail = "The map as it is now is kept as a Before restore checkpoint first.";
            }
            else if (Page == Pages.DeleteCheckpoint)
            {
                Title = "Delete checkpoint " + SelectedCheckpoint.Name + "?";
                Detail = "Move this checkpoint to the Recycle Bin? The map itself stays as it is.";
            }
            else if (Page == Pages.Generate)
            {
                Title = "Life Sim   /   New map";
                Detail = "Choose a size, a seed and rules. Select the seed to type a number.";
            }
            else if (Job != null)
            {
                Title = "Life Sim   /   Generating map";
                Detail = Job.Status;
                Picture = Job.Preview(GraphicsDevice);
            }
            g.DrawString(Font, Title, new Vector2(24, 18), Color.White);
            g.DrawString(Font, Detail, new Vector2(24, 53), Color.LightGray);
            for (int R = First; R < Math.Min(ListRows.Count, First + VisibleRows()); R++)
            {
                Rectangle Bounds = RowBounds(R);
                Color Fill = new Color(40, 54, 57);
                if (R == Row)
                {
                    Fill = new Color(48, 103, 84);
                }
                g.Draw(sprPixel, Bounds, Fill);
                g.DrawString(Font, ListRows[R], new Vector2(Bounds.X + 9, Bounds.Y + 2), Color.White);
            }
            if (Page == Pages.Checkpoint)
            {
                DrawCheckpointPreview(g);
            }
            if (Picture != null)
            {
                int Side = Math.Min(Width / 2 - 46, Height - 156);
                int Top = 94;
                int Left = Width / 2 + 12;
                if (Width < 750 || Page == Pages.Progress)
                {
                    Top += ListRows.Count * 32 + 12;
                    Side = Math.Min(Width - 48, Height - Top - 55);
                    Left = 24;
                }
                if (Side > 0)
                {
                    g.Draw(Picture, new Rectangle(Left, Top, Side, Side), Color.White);
                }
            }
            string Footer = Message;
            if (Footer.Length == 0)
            {
                Footer = "Up / Down to browse     Enter / A to select     Esc / B to go back";
            }
            g.DrawString(Font, Footer, new Vector2(24, Height - 38), Color.LightGray);
            if (TextPrompt.Keyboard.IsOpen())
            {
                ScreenKeys.Draw(g, Font, sprPixel, Width, Height);
            }
        }

        // What restoring the checkpoint changes, under its rows, once the comparison is done.
        void DrawCheckpointPreview(CustomSpriteBatch g)
        {
            Vector2 Line = new Vector2(24, 94 + ListRows.Count * 32 + 16);
            if (!Preview.IsReady())
            {
                g.DrawString(Font, "Comparing the checkpoint with the map...", Line, Color.LightGray);
                return;
            }
            foreach (string PreviewLine in Preview.ListLines)
            {
                g.DrawString(Font, PreviewLine, Line, Color.White);
                Line.Y += 26;
            }
        }

        void ReleaseMinimap()
        {
            if (Minimap != null)
            {
                Minimap.Dispose();
                Minimap = null;
            }
        }

        public override void Unload()
        {
            ReleaseMinimap();
            if (Job != null)
            {
                Job.Cancel();
                Job = null;
            }
            base.Unload();
        }
    }
}

