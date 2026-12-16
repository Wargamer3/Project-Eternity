using System.Collections.Generic;
using ProjectEternity.Core;
using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public partial class SorcererStreetScriptHolder : SorcererStreetMapCutsceneScriptHolder
    {
        public override KeyValuePair<string, List<CutsceneScript>> GetNameAndContent(params object[] args)
        {
            List<CutsceneScript> ListScript = ReflectionHelper.GetNestedTypes<CutsceneScript>(typeof(SorcererStreetScriptHolder), args);
            ListScript.AddRange(ReflectionHelper.GetObjectsFromBaseTypes<CutsceneScript>(typeof(CutsceneScript), new[] { typeof(ScriptPlaySorcererStreetCinematic) }, args));

            return new KeyValuePair<string, List<CutsceneScript>>("Sorcerer Street", ListScript);
        }
    }
}
