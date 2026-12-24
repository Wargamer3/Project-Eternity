using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The traits the feats of a creature add to some of its actions, as the rage trait to an action that frightens foes.
    public sealed class AddedActionTraits
    {
        private readonly Dictionary<string, List<string>> DicTraitPathsByCapabilityPath;

        public AddedActionTraits()
        {
            DicTraitPathsByCapabilityPath = new Dictionary<string, List<string>>();
        }

        public void Clear()
        {
            DicTraitPathsByCapabilityPath.Clear();
        }

        public void Add(string CapabilityPath, string TraitPath)
        {
            if (!DicTraitPathsByCapabilityPath.ContainsKey(CapabilityPath))
            {
                DicTraitPathsByCapabilityPath.Add(CapabilityPath, new List<string>());
            }

            DicTraitPathsByCapabilityPath[CapabilityPath].Add(TraitPath);
        }

        // The traits of the capability with those added to it.
        public List<string> GetTraitsWith(CharacterCapability Capability)
        {
            List<string> ListAddedTrait;
            if (!DicTraitPathsByCapabilityPath.TryGetValue(Capability.RelativePath, out ListAddedTrait))
            {
                return Capability.ListTraitsRelativePath;
            }

            List<string> ListActionTrait = new List<string>(Capability.ListTraitsRelativePath);
            ListActionTrait.AddRange(ListAddedTrait);
            return ListActionTrait;
        }
    }
}
