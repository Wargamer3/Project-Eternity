using System.Collections.Generic;
using System.IO;
using System.Reflection;
using ProjectEternity.Core;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// A mutator of the room. Use it for the rules of the books, and BoardMutator for what happens during the match.
    /// </summary>
    public abstract class SorcererStreetMutator : Mutator
    {
        protected SorcererStreetMutator(string Name, string Description)
            : base(Name, Description)
        {
        }

        public static List<SorcererStreetMutator> LoadAvailableMutators()
        {
            List<SorcererStreetMutator> ListAvailableMutator = new List<SorcererStreetMutator>();
            const string Folder = "Mutators/Sorcerer Street";
#if !WINDOWS_UAP
            if (!Directory.Exists(Folder))
            {
                return ListAvailableMutator;
            }
#endif
            foreach (Assembly PluginAssembly in ReflectionHelper.GetPluginAssemblies(Folder, SearchOption.TopDirectoryOnly))
            {
                ListAvailableMutator.AddRange(ReflectionHelper.GetObjectsFromBaseTypes<SorcererStreetMutator>(typeof(SorcererStreetMutator), PluginAssembly.GetTypes()));
            }
            return ListAvailableMutator;
        }

        /// <summary>Tells if the books of the room can hold this card.</summary>
        public virtual bool IsCardAllowed(SorcererStreetRoomInformations Room, Card BookCard)
        {
            return true;
        }

        /// <summary>Tells the player which cards are allowed when IsCardAllowed refuses one.</summary>
        public virtual string GetAllowedCardsText(SorcererStreetRoomInformations Room)
        {
            return Description;
        }

        /// <summary>Adds the mutator to a match that is about to load. A mutator that only checks the books has nothing to add.</summary>
        public virtual void AddToMap(SorcererStreetMap Map)
        {
        }
    }
}
