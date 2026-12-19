using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The base of the Scripts plugins' holders of world cutscene scripts. WorldLogic loads them with itself as the argument,
    // next to the core and visual novel scripts, for the cutscenes that the Play cutscene action starts.
    public abstract class LifeSimCutsceneScriptHolder : CutsceneScriptHolder
    {
    }
}
