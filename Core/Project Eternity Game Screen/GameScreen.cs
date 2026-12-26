using System;
using System.Collections.Generic;
using FMOD;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens
{
    /// <summary>
    /// Represent a basic class for every screen that will need the be drawn.
    /// </summary>
    public abstract partial class GameScreen
    {
        public ContentManager Content;
        public static IServiceProvider serviceProvider;
        public static ContentManager ContentFallback; //If there is no service provider because of running inside a GUI, use this content manager instead of creating a new one.
        public List<GameScreen> ListGameScreen;// The GameScreen list is shared through every GameScreen of the game but each GameScreen inside a GUI will have its separated list.
        public static SoundSystem FMODSystem;
        public static GraphicsDevice GraphicsDevice;
        public static string GameLanguage = "eng";
        public static bool UseDebugMode = true;

        /// <summary>
        /// Decide if the current GameScreen is active or need to be removed.
        /// </summary>
        public bool Alive = true;

        /// <summary>
        /// Tell if the current GameScreen is on the of the screen.
        /// </summary>
        public bool IsOnTop = true;

        /// <summary>
        /// Force the screen to idle if the current GameScreen IsOnTop is false.
        /// </summary>
        public bool RequireFocus = true;

        /// <summary>
        /// Force the screen to hide if the current GameScreen IsOnTop is false.
        /// </summary>
        public bool RequireDrawFocus = false;

        /// <summary>
        /// Tell that this GameScreen fills the picture, the screens below it are not drawn.
        /// </summary>
        public bool CoversScreensBelow = false;

        // Set after presenting the loading screen, before the update that blocks.
        public bool NextUpdateLoadsContent;

        /// <summary>
        /// Instanciate a new GameScreen object.
        /// </summary>
        /// <param name="serviceProvider">A IServiceProvider used to create a new ContentManager.</param>
        public GameScreen()
        {
            if (serviceProvider != null)
            {
                Content = new ContentManager(serviceProvider);
                Content.RootDirectory = "Content";
            }
            else
            {
                Content = ContentFallback;
            }
        }

        /// <summary>
        /// Instanciate a GameScreen that loads into the given ContentManager instead of its own.
        /// The game never unloads its own ContentManager, so a screen built on it keeps its assets for the whole session.
        /// </summary>
        protected GameScreen(ContentManager Content)
        {
            this.Content = Content;
        }

        public void PushScreen(GameScreen Screen)
        {
            Screen.ListGameScreen = ListGameScreen;
            ListGameScreen.Insert(0, Screen);
            Screen.Load();//Load after the insertion so that Load can use PushScreen
        }

        protected void RemoveWithoutUnloading(GameScreen Screen)
        {
            ListGameScreen.Remove(Screen);
        }

        public void RemoveScreen(int Pos)
        {
            ListGameScreen[Pos].Alive = false;
        }

        public void RemoveScreen(GameScreen Screen)
        {
            Screen.Alive = false;
        }

        public void RemoveAllScreens(GameScreen ExcludedScreen = null)
        {
            for (int S = 0; S < ListGameScreen.Count; S++)
            {
                if (ListGameScreen[S] != ExcludedScreen)
                {
                    ListGameScreen[S].Alive = false;
                }
            }
        }

        /// <summary>
        /// Index of the last screen of the list that can be seen, or -1 when the list is empty.
        /// </summary>
        public static int GetLowestVisibleScreenIndex(List<GameScreen> ListScreen)
        {
            int LowestVisibleScreenIndex = ListScreen.Count - 1;
            for (int S = ListScreen.Count - 1; S >= 0; --S)
            {
                if (ListScreen[S].CoversScreensBelow)
                {
                    LowestVisibleScreenIndex = S;
                }
            }

            return LowestVisibleScreenIndex;
        }

        public abstract void Load();

        public virtual void Unload()
        {
        }

        /// <summary>
        /// Override the Update to make your own game logic for the screen.
        /// </summary>
        public abstract void Update(GameTime gameTime);

        /// <summary>
        /// Override the Draw to make your own drawing logic for the screen.
        /// </summary>
        public abstract void Draw(CustomSpriteBatch g);

        /// <summary>
        /// Called before the Draw method, used to avoid messing with the main RenderTarget. Will be called even if it doesn't have focus.
        /// </summary>
        public virtual void BeginDraw(CustomSpriteBatch g)
        {
        }

        /// <summary>
        /// Called after the Draw method, used to draw on top of everything. Will be called even if it doesn't have focus.
        /// </summary>
        public virtual void EndDraw(CustomSpriteBatch g)
        {
        }
    }

    /// <summary>
    /// Represent a temporary GameScreen that will unload every other GameScreen then load a new one.
    /// </summary>
    public class LoadScreen : GameScreen
    {
        private GameScreen[] Screens;
        private Texture2D BackgroundBuffer;
        /// <summary>
        /// Initialize a new LoadScreen that will clear the other screens and load the new one automatically.
        /// </summary>
        /// <param name="Game">Requires the main form of the project to have access to its members.</param>
        /// <param name="Screens">An array of GameScreen to create while loading.</param>
        /// <param name="BackgroundBuffer">A background picture to use for the loading screen. Can be null.</param>
        public LoadScreen(GameScreen[] Screens, Texture2D BackgroundBuffer)
            : base()
        {
            this.Screens = Screens;
            this.BackgroundBuffer = BackgroundBuffer;
            //Remove everything else.
            for (int G = 0; G < ListGameScreen.Count; G++)
            {
                RemoveScreen(G);
            }
        }

        public override void Load()
        {
        }

        public override void Update(GameTime gameTime)
        { //If all the GameScreen are unloaded and only this GameScreen is loaded.
            if (ListGameScreen.Count == 1)
            { //Ask the Game to remove this GameScreen the next time it update.
                RemoveScreen(this);
                //Create and load the pending GameScreen array.
                for (int S = 0; S < Screens.Length; S++)
                {
                    PushScreen(Screens[S]);
                }
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (BackgroundBuffer != null)
            {
                g.Draw(BackgroundBuffer, new Vector2(0, 0), Color.White);
            }
        //g.DrawString(Game.fntArial, "Loading", new Vector2(Game.Width - 100, Game.Height - 80), Color.Black);
        }
    }
}
