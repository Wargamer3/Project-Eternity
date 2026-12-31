using System.Collections.Generic;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// Facts kept as a list: those in it are true, and no other one is.
    /// </summary>
    public sealed class SceneListedFacts : ICinematicFacts
    {
        private readonly List<string> ListTrueFact;

        public SceneListedFacts(List<string> ListTrueFact)
        {
            this.ListTrueFact = ListTrueFact;
        }

        public bool IsTrue(string FactName)
        {
            return ListTrueFact.Contains(FactName);
        }
    }
}
