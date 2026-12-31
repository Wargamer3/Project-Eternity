using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The traits the feats of a creature add to the checks of some of its actions, by the name of the action, as a threat made with bravado.
    public sealed class CheckTraits
    {
        private readonly Dictionary<string, List<string>> DicTraitPathsByActionName;

        public CheckTraits()
        {
            DicTraitPathsByActionName = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        }

        public void Clear()
        {
            DicTraitPathsByActionName.Clear();
        }

        // ActionNames: the names of the actions, separated by |.
        public void Add(string ActionNames, string TraitPath)
        {
            foreach (string ActionName in ActionNames.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (!DicTraitPathsByActionName.ContainsKey(ActionName))
                {
                    DicTraitPathsByActionName.Add(ActionName, new List<string>());
                }

                DicTraitPathsByActionName[ActionName].Add(TraitPath);
            }
        }

        // The trait is given by its name, as Bravado, or by its path.
        public bool Has(string ActionName, string TraitName)
        {
            return DicTraitPathsByActionName.ContainsKey(ActionName) && SaveEffect.HasTraitName(DicTraitPathsByActionName[ActionName], TraitName);
        }

        // True when one of the names, separated by commas, is a trait of the check.
        public bool HasOneOf(string ActionName, string TraitNames)
        {
            if (!DicTraitPathsByActionName.ContainsKey(ActionName))
            {
                return false;
            }

            foreach (string TraitName in TraitNames.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (Has(ActionName, TraitName))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
