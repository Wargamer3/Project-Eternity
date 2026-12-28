using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A new game from the title's NEW GAME to its first map (TITLE_STEP_OPENING_BOOK, then map 400): the storybook with the title's music, the
    /// name board for Toan over the open book, and the opening, in which he already has the name given.
    /// </summary>
    public class NewGameStory
    {
        public enum Steps { Storybook, NameEntry, Opening, Done }

        private const float TickSeconds = 1f / 60f;
        private const int MaximumTicksPerUpdate = 4;
        private const int NamedCharacter = 0;
        private const float MusicVolume = 100f;
        private const int BookSoundProgram = 16;
        private const int BookSoundKey = 24;
        private const float BookSoundVolume = 0.5f;

        private readonly GraphicsDevice Device;
        private readonly ContentManager Content;
        private readonly BrightSkyInterface Interface;
        private readonly DungeonDefinition Definition;
        private readonly FMOD.SoundSystem SoundSystem;
        private readonly string[] ArrayCharacterName;
        private readonly Random Randomizer;
        private readonly List<string> ListLoadError;
        private readonly OpeningSounds BookSounds;
        private readonly Texture2D BookSheet;
        private readonly OpeningStorybook Book;
        private readonly NameEntry Naming;
        private readonly NameEntryBoard Board;

        private OpeningPlayer Player;
        private float TickTimeLeft;
        private int WaitingPad;

        public Steps ActiveStep;

        /// <summary>
        /// The menu sound of the last update, or NameEntry.NoSound.
        /// </summary>
        public int Sound;

        /// <summary>
        /// ArrayCharacterName holds the names the characters have without the player's; the first takes the one given.
        /// </summary>
        public NewGameStory(GraphicsDevice g, ContentManager Content, BrightSkyInterface Interface, DungeonDefinition Definition, FMOD.SoundSystem SoundSystem,
            string[] ArrayCharacterName, byte[] ArraySystemMessage, Random Randomizer, List<string> ListLoadError)
        {
            Device = g;
            this.Content = Content;
            this.Interface = Interface;
            this.Definition = Definition;
            this.SoundSystem = SoundSystem;
            this.ArrayCharacterName = ArrayCharacterName;
            this.Randomizer = Randomizer;
            this.ListLoadError = ListLoadError;
            Player = null;
            TickTimeLeft = 0f;
            WaitingPad = 0;
            ActiveStep = Steps.Storybook;
            Sound = NameEntry.NoSound;

            BookSheet = GetSheet(OpeningContent.BookPictureName);
            Book = new OpeningStorybook(ReadFile(OpeningContent.StorybookMessagePath), ArrayCharacterName);
            Naming = new NameEntry(NamedCharacter, ArrayCharacterName[NamedCharacter], new List<string>());
            Board = CreateBoard(g, Interface, Naming, ArraySystemMessage, ArrayCharacterName, ListLoadError);

            BookSounds = new OpeningSounds(SoundSystem);
            BookSounds.UseList(OpeningContent.TitleSoundList);
            BookSounds.PlayMusic(OpeningContent.TitleSoundList, MusicVolume);
            BookSounds.Play(OpeningSounds.Ports.Scene, BookSoundProgram, BookSoundKey, BookSoundVolume);
        }

        public bool IsDone
        {
            get
            {
                return ActiveStep == Steps.Done;
            }
        }

        /// <summary>
        /// The name given to Toan.
        /// </summary>
        public string GivenName
        {
            get
            {
                return ArrayCharacterName[NamedCharacter];
            }
        }

        public OpeningStorybook SharedBook
        {
            get
            {
                return Book;
            }
        }

        public NameEntry SharedNaming
        {
            get
            {
                return Naming;
            }
        }

        public OpeningPlayer SharedPlayer
        {
            get
            {
                return Player;
            }
        }

        /// <summary>
        /// The name board of a character with its pictures and messages.
        /// </summary>
        public static NameEntryBoard CreateBoard(GraphicsDevice g, BrightSkyInterface Interface, NameEntry Naming, byte[] ArraySystemMessage,
            string[] ArrayCharacterName, List<string> ListLoadError)
        {
            string Folder = OpeningContent.PictureFolderName + OpeningContent.NamePicturePrefix;
            return new NameEntryBoard(Interface, Naming, Interface.GetCharacterSheet(g, Folder + "nametemp", ListLoadError),
                Interface.GetCharacterSheet(g, Folder + "charaface", ListLoadError), Interface.GetCharacterSheet(g, Folder + "alphabet", ListLoadError),
                Interface.GetCharacterSheet(g, Folder + "window", ListLoadError), ReadFile(OpeningContent.NameHelpMessagePath), ReadFile(OpeningContent.NameMessagePath),
                ArraySystemMessage, ArrayCharacterName);
        }

        /// <summary>
        /// The ticks the time that passed holds, with the pads held now (NameEntry's bits). PressedPad is what was pressed since the last call,
        /// which waits for the next tick.
        /// </summary>
        public void Update(GameTime gameTime, int Pad, int PressedPad)
        {
            Sound = NameEntry.NoSound;
            if (ActiveStep == Steps.Opening)
            {
                Player.Update(gameTime, (PressedPad & NameEntry.PadCross) != 0, (PressedPad & NameEntry.PadCircle) != 0, (PressedPad & NameEntry.PadStart) != 0);
                if (Player.IsDone)
                {
                    ActiveStep = Steps.Done;
                }

                return;
            }

            WaitingPad |= PressedPad;
            TickTimeLeft += (float)gameTime.ElapsedGameTime.TotalSeconds;
            int Ticks = 0;
            while (TickTimeLeft >= TickSeconds)
            {
                TickTimeLeft -= TickSeconds;
                if (Ticks < MaximumTicksPerUpdate)
                {
                    Step(Pad, WaitingPad);
                    WaitingPad = 0;
                }

                ++Ticks;
            }
        }

        /// <summary>
        /// A tick of the storybook or the name board; the opening starts once the name is given.
        /// </summary>
        public void Step(int Pad, int PressedPad)
        {
            switch (ActiveStep)
            {
                case Steps.Storybook:
                    if ((PressedPad & NameEntry.PadStart) != 0)
                    {
                        Book.Skip();
                    }

                    Book.Step((PressedPad & NameEntry.PadCross) != 0);
                    if (Book.ActiveStep == OpeningStorybook.Steps.Done)
                    {
                        ActiveStep = Steps.NameEntry;
                    }
                    break;

                case Steps.NameEntry:
                    Naming.Step(Pad | PressedPad);
                    if (Naming.Sound != NameEntry.NoSound)
                    {
                        Sound = Naming.Sound;
                    }

                    if (Naming.IsDone)
                    {
                        StartOpening();
                    }
                    break;
            }

            if (ActiveStep != Steps.Opening)
            {
                BookSounds.Step();
            }
        }

        /// <summary>
        /// The batch is not begun, and is not when it returns.
        /// </summary>
        public void Draw(CustomSpriteBatch g)
        {
            if (ActiveStep == Steps.Opening)
            {
                Player.Draw(g);
                return;
            }

            Device.Clear(Color.Black);
            if (ActiveStep == Steps.Done)
            {
                return;
            }

            g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            Book.Draw(g, Interface, BookSheet);
            if (ActiveStep == Steps.NameEntry)
            {
                Board.Draw(g);
            }

            g.End();
        }

        public void Release()
        {
            BookSounds.Release();
            if (Player != null)
            {
                Player.Release();
            }
        }

        private void StartOpening()
        {
            ArrayCharacterName[NamedCharacter] = Naming.Name;
            BookSounds.StopAll();
            Player = new OpeningPlayer(Device, Content, Interface, Definition, SoundSystem, ArrayCharacterName, Randomizer, ListLoadError);
            ActiveStep = Steps.Opening;
        }

        private Texture2D GetSheet(string PictureName)
        {
            return Interface.GetCharacterSheet(Device, OpeningContent.PictureFolderName + PictureName, ListLoadError);
        }

        private static byte[] ReadFile(string RelativePath)
        {
            return File.ReadAllBytes(BrightSkyContent.DataPath + RelativePath);
        }
    }
}
