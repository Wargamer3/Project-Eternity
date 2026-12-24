using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the game gives a scene of the scene editor played over it: its map, its characters and its music.
    /// </summary>
    public interface IEditedSceneWorld : ICinematicWorld
    {
        /// <summary>
        /// The character of that name (EditedSceneCharacter), or null when the game has no such model.
        /// </summary>
        EditedSceneCharacter CreateSceneCharacter(string WorldName);

        /// <summary>
        /// The part of the map of that name (EditedScenePart), or null when the map has no such part.
        /// </summary>
        EditedScenePart CreateScenePart(string WorldName);

        DungeonWind GetClothWind();

        /// <summary>
        /// The music goes on when it already plays; DungeonMusic.NoMusic stops it.
        /// </summary>
        void PlayMusic(int MusicSet);

        void FadeOutMusic(int Ticks);

        void FadeInMusic(int Ticks);
    }
}
