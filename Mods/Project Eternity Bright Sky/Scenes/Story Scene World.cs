using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What Dark Cloud 2 gives a scene of the scene editor played in place of one of its own: its map and its characters.
    /// </summary>
    public interface IStorySceneWorld : ICinematicWorld
    {
        /// <summary>
        /// The character of that name (StorySceneCharacter), or null when the game has no such model.
        /// </summary>
        StoryEventCharacter CreateSceneCharacter(string WorldName);

        /// <summary>
        /// The part of the map of that name (StoryScenePart), or null when the map has no such part.
        /// </summary>
        StoryScenePart CreateScenePart(string WorldName);

        /// <summary>
        /// Starts one of Max's effects (_ESM_CREATE), or returns null when there is none of that name. It follows Holder and goes for Target, null for none; its script
        /// knows Holder by HandleNumber as well.
        /// </summary>
        ActionEffect CreateSceneEffect(string EffectName, StoryEventObject Holder, int HandleNumber, StoryEventObject Target);

        void DeleteSceneEffect(ActionEffect DeletedEffect);

        /// <summary>
        /// The effects the program started before the scene are gone: the scene shows its own.
        /// </summary>
        void ClearSceneEffects();

        /// <summary>
        /// The hour of the day, which lights the map, the set of lights of the map and the colour behind everything.
        /// </summary>
        void SetEventHour(float Hour);

        void SetEventLight(int LightSet);

        void SetEventBackColor(Color BackColor);

        /// <summary>
        /// Bends the picture for a tick: how far its lines slide, how fast and the turn between two lines (StorySceneWaves).
        /// </summary>
        void ShowWaves(Vector3 Wave);

        void ShowMonsters(bool AreShown);

        /// <summary>
        /// _SET_RAIN and _SET_RAIN_CHARA_NO: the rain, and whose hat it splashes on, null for nobody. StepSceneRain is a tick of it.
        /// </summary>
        void SetSceneRain(bool IsFalling, StoryEventObject RainedObject);

        void StepSceneRain();

        /// <summary>
        /// _HIT_EFFECT: the sparks of a blow.
        /// </summary>
        void AddEventHit(Vector3 Position);

        /// <summary>
        /// _FUNC_POINT_SHOW: a lamp, a fire or an event box of a part of the map, or of the map itself with no part.
        /// </summary>
        void ShowMapPoint(string PartName, string PointName, bool IsShown);

        /// <summary>
        /// _SET_MPCHARA_MOTION: the motion of a piece of the map that moves by itself.
        /// </summary>
        void SetPieceMotion(string PartName, string PieceName, string MotionName);

        /// <summary>
        /// The last picture shown dissolves over the next ones for that many ticks.
        /// </summary>
        void DissolvePicture(int TickCount);
    }
}
