using Microsoft.Xna.Framework;
using ProjectEternity.Core.Rendering;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A scene about to show in the world. It finds the people the scene names, waits for them to end what they are doing and reads their animations.
    /// </summary>
    public sealed class SceneOpening
    {
        // How long it waits for someone of the scene to end what they are doing.
        private const double LongestWaitSeconds = 4d;

        private readonly NavMapGameManager MapManager;
        private readonly PlayerCharacter WatchingCharacter;
        private readonly SceneChain Chain;
        private readonly SceneCast Cast;
        public readonly LifeSimSceneWorld SceneWorld;
        private double WaitedSeconds;

        // WatchingCharacter: the one the scene calls Player, or null while nobody is controlled. Cast: finds the people the scene names. Anchor: what the scene counts
        // its positions from.
        public SceneOpening(PlayerOverseer Owner, NavMapGameManager MapManager, SceneChain Chain, PlayerCharacter WatchingCharacter, SceneCast Cast, SceneAnchor Anchor)
        {
            this.MapManager = MapManager;
            this.WatchingCharacter = WatchingCharacter;
            this.Chain = Chain;
            this.Cast = Cast;
            SceneWorld = new LifeSimSceneWorld(Owner, MapManager, Anchor, Cast);
        }

        // Called at each update until it is true or gives a refusal: why the scene can't show now.
        public bool IsReady(GameTime gameTime, out string Refusal)
        {
            Refusal = Cast.GetRefusal(Chain);
            if (Refusal.Length > 0)
            {
                return false;
            }

            PlayerCharacter CharacterInMotion = Cast.GetCharacterInMotion(Chain);
            if (CharacterInMotion != null)
            {
                WaitedSeconds += gameTime.ElapsedGameTime.TotalSeconds;
                if (WaitedSeconds > LongestWaitSeconds)
                {
                    Refusal = SceneCast.GetBusyRefusal(CharacterInMotion);
                }

                return false;
            }

            Refusal = Cast.GetMissingClip(Chain);
            return Refusal.Length == 0 && Cast.ReadClips(Chain);
        }

        public CinematicPlayback CreatePlayback()
        {
            return new CinematicPlayback(Chain.ListScene[0], GameScreen.GraphicsDevice, MapManager.Content, GetPlayerName(), string.Empty, string.Empty, SceneWorld);
        }

        // The model files stay in Library, for a scene taken again after each change.
        public CinematicPlayback CreateEditedPlayback(ModelLibrary Library)
        {
            return new CinematicPlayback(Chain.ListScene[0], GameScreen.GraphicsDevice, MapManager.Content, GetPlayerName(), string.Empty, string.Empty, SceneWorld, Library);
        }

        private string GetPlayerName()
        {
            if (WatchingCharacter == null)
            {
                return string.Empty;
            }

            return WatchingCharacter.Name;
        }
    }
}
