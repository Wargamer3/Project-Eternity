using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class ScenePlaySession
    {
        internal sealed class Choice
        {
            internal string Label, Kind, Key;
            internal CharacterSave Saved;
        }

        internal readonly List<Choice> ListChoices;
        internal bool Choosing, Resuming;
        internal int First, Selected;
        internal string Message = "";
        internal static string ChildRoot { get; private set; }
        internal static string CharacterFolder { get { return Path.Combine(ChildRoot, "Characters"); } }
        internal static bool InPreview { get { return ChildRoot != null; } }
        const string Prefix = "ProjectEternity-Play-";
        const string Switch = "--life-sim-play";
        static int StartX, StartZ;
        static Vector3 Feet;
        static string CharacterKind, CharacterKey;
        string CopyRoot;
        WorldSlot SourceWorld;
        Task Copying;
        Process Child;
        int ChunkX, ChunkZ;
        Vector3 Spawn;
        static MouseState LastMouse;
        static readonly bool[] ArrayLastBack = new bool[4];

        internal ScenePlaySession()
        {
            ListChoices = new List<Choice>();
        }

        internal void Open()
        {
            ListChoices.Clear();
            foreach (CharacterSave Saved in CharacterSave.GetCharacters(CharacterSave.GetWorldName(WorldStream.Slot)))
            {
                ListChoices.Add(new Choice { Label = "Saved / " + Saved.Name, Kind = "Saved", Key = Saved.Id.ToString("N"), Saved = Saved });
            }
            if (TownLife.Book != null)
            {
                foreach (TownPerson Resident in TownLife.Book.People)
                {
                    if (Resident.Playable && !Resident.Traveling && Resident.Template.Length > 0)
                    {
                        ListChoices.Add(new Choice { Label = "Resident / " + Resident.Name, Kind = "Resident", Key = Resident.Id });
                    }
                }
            }
            string Folder = Path.Combine(AppContext.BaseDirectory, "Content", "Life Sim", "Characters");
            if (Directory.Exists(Folder))
            {
                foreach (string FilePath in Directory.EnumerateFiles(Folder, "*.pec"))
                {
                    string Name = Path.GetFileNameWithoutExtension(FilePath);
                    ListChoices.Add(new Choice { Label = "New / " + Name, Kind = "New", Key = Name });
                }
            }
            if (ListChoices.Count == 0)
            {
                ListChoices.Add(new Choice { Label = "Wanderer", Kind = "New", Key = "Wanderer" });
            }
            First = 0;
            Selected = 0;
            Choosing = true;
            Message = "Choose a character, then click a walkable spot to start.";
        }

        internal void Start(ChunkSurfaceHit Hit)
        {
            if (Hit.Chunk == null || Hit.Normal.Y < MathF.Cos(MathF.PI * .3f) || Hit.Furniture != null || Hit.ScatterIndex.HasValue)
            {
                Message = "Choose open ground, a floor or a landing.";
                return;
            }
            Spawn = CursorGround.From(Hit.LocalPosition);
            float Radius = PhysicsManager.CharacterRadius;
            List<BoxVolume> ListSolids = new List<BoxVolume>();
            StructureWorld.SolidsWithin(Hit.Chunk, Spawn.X - Radius, Spawn.Y - Radius, Spawn.X + Radius, Spawn.Y + Radius, ListSolids);
            if (!SeatMotion.RoomToStand(Spawn, ListSolids))
            {
                Message = "There is no standing room here.";
                return;
            }
            ChunkX = Hit.Chunk.ChunkX;
            ChunkZ = Hit.Chunk.ChunkZ;
            CopyRoot = Path.Combine(Path.GetTempPath(), Prefix + Guid.NewGuid().ToString("N"));
            SourceWorld = WorldStream.Slot;
            Choosing = false;
            Message = "Preparing the playtest world...";
            Copying = Task.Run(CopyWorldFiles);
        }

        void CopyWorldFiles()
        {
            WorldSnapshot.CopyWorld(SourceWorld, Path.Combine(CopyRoot, "Overworld"));
            Choice Character = ListChoices[Selected];
            if (Character.Saved != null)
            {
                Character.Saved.CopyTo(Path.Combine(CopyRoot, "Characters"));
            }
        }

        void Launch()
        {
            string Folder = Path.Combine(CopyRoot, "Overworld");
            WorldSlot Copy = WorldSnapshot.WriteUnsaved(Folder);
            Copy.CharacterKey = CharacterSave.GetWorldName(WorldStream.Slot);
            Copy.Write();

            ProcessStartInfo StartInfo = new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory, "Project Eternity.exe"));
            StartInfo.WorkingDirectory = Environment.CurrentDirectory;
            StartInfo.UseShellExecute = false;
            StartInfo.ArgumentList.Add(Switch);
            StartInfo.ArgumentList.Add(CopyRoot);
            StartInfo.ArgumentList.Add(ListChoices[Selected].Kind);
            StartInfo.ArgumentList.Add(ListChoices[Selected].Key);
            StartInfo.ArgumentList.Add(ChunkX.ToString(CultureInfo.InvariantCulture));
            StartInfo.ArgumentList.Add(ChunkZ.ToString(CultureInfo.InvariantCulture));
            StartInfo.ArgumentList.Add(Spawn.X.ToString("R", CultureInfo.InvariantCulture));
            StartInfo.ArgumentList.Add(Spawn.Y.ToString("R", CultureInfo.InvariantCulture));
            StartInfo.ArgumentList.Add(Spawn.Z.ToString("R", CultureInfo.InvariantCulture));
            Child = Process.Start(StartInfo);
            Message = "Playtest running. Return to editor in the playtest window.";
        }

        internal bool Paused()
        {
            if (Copying == null && Child == null)
            {
                return false;
            }
            try
            {
                if (Copying != null)
                {
                    if (!Copying.IsCompleted)
                    {
                        return true;
                    }
                    Task Ready = Copying;
                    Copying = null;
                    Ready.GetAwaiter().GetResult();
                    Launch();
                }
                if (!Child.HasExited)
                {
                    return true;
                }
                Message = "Returned to editor. Playtest changes discarded.";
                if (Child.ExitCode != 0)
                {
                    Message = "The playtest closed with an error. Your editor view is restored.";
                }
                Child.Dispose();
                Child = null;
            }
            catch (Exception Error) when (Error is IOException || Error is UnauthorizedAccessException || Error is System.ComponentModel.Win32Exception || Error is InvalidDataException)
            {
                Message = "Could not start the playtest. " + Error.Message;
            }
            try
            {
                if (Directory.Exists(CopyRoot))
                {
                    Directory.Delete(CopyRoot, true);
                }
            }
            catch (Exception Error) when (Error is IOException || Error is UnauthorizedAccessException)
            {
                Message += " Temporary copy retained at " + CopyRoot;
            }
            CopyRoot = null;
            Resuming = true;
            return true;
        }

        internal static LifeSimLoadScreen ReadLaunch(string[] ArrayArgs)
        {
            if (ArrayArgs.Length != 10 || ArrayArgs[1] != Switch)
            {
                return null;
            }
            string Root = Path.GetFullPath(ArrayArgs[2]);
            string Name = Path.GetFileName(Root);
            if (!string.Equals(Path.GetDirectoryName(Root), Path.TrimEndingDirectorySeparator(Path.GetTempPath()), StringComparison.OrdinalIgnoreCase)
                || !Name.StartsWith(Prefix, StringComparison.Ordinal) || !Guid.TryParseExact(Name.Substring(Prefix.Length), "N", out Guid Id))
            {
                return null;
            }
            ChildRoot = Root;
            CharacterKind = ArrayArgs[3];
            CharacterKey = ArrayArgs[4];
            StartX = int.Parse(ArrayArgs[5], CultureInfo.InvariantCulture);
            StartZ = int.Parse(ArrayArgs[6], CultureInfo.InvariantCulture);
            Feet = new Vector3(float.Parse(ArrayArgs[7], CultureInfo.InvariantCulture), float.Parse(ArrayArgs[8], CultureInfo.InvariantCulture), float.Parse(ArrayArgs[9], CultureInfo.InvariantCulture));
            return new LifeSimLoadScreen(null, Path.Combine(Root, "Overworld"), null, null, false, 0, string.Empty);
        }

        internal static bool Enter(NavMapGameManager Manager, PlayerOverseer Player)
        {
            MapInfo Destination = WorldStream.ChunkAt(StartX, StartZ, true);
            if (Destination == null)
            {
                return false;
            }
            Manager.AwakeMap(Destination);
            Vector3 ViewPoint = new Vector3(Feet.X, Feet.Z, Feet.Y);
            Player.Cursor.Place(Destination, ViewPoint);
            ActionPanelClaimCharacter Claim;
            if (CharacterKind == "Saved")
            {
                CharacterSave Saved = CharacterSave.GetCharacters(CharacterSave.GetWorldName(WorldStream.Slot)).Find(Item => Item.Id.ToString("N") == CharacterKey);
                if (Saved == null)
                {
                    return false;
                }
                Claim = new ActionPanelClaimCharacter(Player, Manager, Player.ActionHolder, Saved);
            }
            else if (CharacterKind == "Resident")
            {
                TownPerson Resident = TownLife.Book.Find(CharacterKey);
                if (Resident == null)
                {
                    return false;
                }
                Claim = new ActionPanelClaimCharacter(Player, Manager, Player.ActionHolder, Resident);
            }
            else
            {
                Claim = new ActionPanelClaimCharacter(Player, Manager, Player.ActionHolder, CharacterKey, false);
            }
            Player.ActionHolder.AddToPanelListAndSelect(Claim);
            PlayerCharacter Person = Player.Session.Controlled;
            if (Person == null)
            {
                return false;
            }
            while (Person.Orders.TopObjective() != null)
            {
                Person.Orders.PopTopObjective();
            }
            Person.Movement.Seating.Cancel(Person);
            Person.Orders.ReleaseFurnitureReservations();
            Destination.Adopt(Person);
            Person.Movement.SetPosition(Feet);
            Player.Session.View = CameraStyle.Orbit;
            Player.CyclePlayPanel(Player.ActionHolder.Last());
            Player.Cursor.Place(Destination, ViewPoint);
            LastMouse = Mouse.GetState();
            for (int P = 0; P < ArrayLastBack.Length; P++)
            {
                ArrayLastBack[P] = GamePad.GetState((PlayerIndex)P).Buttons.Back == ButtonState.Pressed;
            }
            return true;
        }

        internal static Rectangle ReturnButton(int Width)
        {
            return new Rectangle(Width - 199, 8, 191, 34);
        }

        internal static bool Returning(int Width)
        {
            MouseState MouseNow = Mouse.GetState();
            bool BackPressed = false;
            for (int P = 0; P < ArrayLastBack.Length; P++)
            {
                bool Back = GamePad.GetState((PlayerIndex)P).Buttons.Back == ButtonState.Pressed;
                BackPressed |= Back && !ArrayLastBack[P];
                ArrayLastBack[P] = Back;
            }
            bool Click = MouseNow.LeftButton == ButtonState.Pressed && LastMouse.LeftButton == ButtonState.Released && ReturnButton(Width).Contains(MouseNow.Position);
            bool Return = Click || Keyboard.GetState().IsKeyDown(Keys.F1) || BackPressed;
            LastMouse = MouseNow;
            return Return;
        }
    }
}
