using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.Core.Online
{
    public abstract class OnlineScriptHolder : Holder<OnlineScript>
    {
        public static Dictionary<string, OnlineScript> LoadAllScripts(params object[] Args)
        {
            Dictionary<string, List<OnlineScript>> DicAllScript = GetAllScriptsByCategory(Args);
            Dictionary<string, OnlineScript> DicReturnValue = new Dictionary<string, OnlineScript>();
            foreach (KeyValuePair<string, List<OnlineScript>> ActiveListScript in DicAllScript)
            {
                for (int S = ActiveListScript.Value.Count - 1; S >= 0; --S)
                {
                    DicReturnValue.Add(ActiveListScript.Value[S].Name, ActiveListScript.Value[S]);
                }
            }


            return DicReturnValue;
        }

        public static Dictionary<string, List<OnlineScript>> GetAllScriptsByCategory(params object[] Args)
        {
            return ReflectionHelper.GetContentByName<OnlineScript>(ReflectionHelper.GetPluginAssemblyFiles("Online", SearchOption.TopDirectoryOnly), Args);
        }
    }
}
