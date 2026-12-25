using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Lists the creatures that have a body to walk a dungeon with, or their traits.
    public sealed class DungeonResidentNameConverter : StringConverter
    {
        // The folder of the traits proper, among the abilities of a creature.
        const string TraitFolder = "/Traits/";

        public override bool GetStandardValuesSupported(ITypeDescriptorContext context)
        {
            return true;
        }

        // Nobody else can come.
        public override bool GetStandardValuesExclusive(ITypeDescriptorContext context)
        {
            return true;
        }

        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
        {
            List<string> ListName = new List<string>();
            object KindValue = context.PropertyDescriptor.ComponentType.GetProperty(nameof(DungeonResident.Kind)).GetValue(context.Instance);
            foreach (BestiaryEntry Creature in LifeSimCharacterParams.GetBestiaryEntries())
            {
                if (KindValue.Equals(DungeonResident.Kinds.Creature) && Creature.ModelPath.Length > 0)
                {
                    AddName(ListName, Creature.Name);
                }
                else if (KindValue.Equals(DungeonResident.Kinds.Trait) && DungeonTheme.SuitsHalls(Creature))
                {
                    AddTraitNames(ListName, Creature);
                }
            }

            ListName.Sort(StringComparer.Ordinal);
            return new StandardValuesCollection(ListName);
        }

        static void AddTraitNames(List<string> ListName, BestiaryEntry Creature)
        {
            foreach (string AbilityPath in Creature.GetAbilityPaths())
            {
                if (AbilityPath.Contains(TraitFolder))
                {
                    AddName(ListName, SaveEffect.GetTraitName(AbilityPath));
                }
            }
        }

        static void AddName(List<string> ListName, string Name)
        {
            if (!ListName.Contains(Name))
            {
                ListName.Add(Name);
            }
        }
    }
}
