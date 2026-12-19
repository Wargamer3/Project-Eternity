using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A cutscene step that acts on the streamed world through its logic, such as a character's line in a speech bubble.
    public abstract class WorldCutsceneScript : CutsceneActionScript
    {
        protected readonly WorldLogic Logic;

        protected WorldCutsceneScript(WorldLogic Logic, int ScriptWidth, int ScriptHeight, string Name, string[] NameTriggers, string[] NameEvents)
            : base(ScriptWidth, ScriptHeight, Name, NameTriggers, NameEvents)
        {
            this.Logic = Logic;
        }
    }
}
