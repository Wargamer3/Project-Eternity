using System.Collections.Generic;
using ProjectEternity.Core;
using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Lists every world cutscene script of this plugin, built with the world logic it gets.
    public sealed class WorldCutsceneScriptHolder : LifeSimCutsceneScriptHolder
    {
        public override KeyValuePair<string, List<CutsceneScript>> GetNameAndContent(params object[] args)
        {
            List<CutsceneScript> ListScript = ReflectionHelper.GetObjectsFromBaseTypes<CutsceneScript>(typeof(WorldCutsceneScript), typeof(WorldCutsceneScriptHolder).Assembly.GetTypes(), args);
            return new KeyValuePair<string, List<CutsceneScript>>("Life Sim world", ListScript);
        }
    }
}
