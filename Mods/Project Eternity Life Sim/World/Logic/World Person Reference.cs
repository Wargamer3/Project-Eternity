using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A setting that names one person of the world by the key saved playtests use, town/<id> or character/<guid>. The world
    // editor sets it by picking a character in the world.
    public sealed class WorldPersonReference
    {
        public readonly string PersonKey;
        public readonly string PersonName;

        public WorldPersonReference(string PersonKey, string PersonName)
        {
            this.PersonKey = PersonKey;
            this.PersonName = PersonName;
        }

        public WorldPersonReference(BinaryReader BR)
        {
            PersonKey = BR.ReadString();
            PersonName = BR.ReadString();
        }

        public static WorldPersonReference From(PlayerCharacter Person)
        {
            return new WorldPersonReference(WorldLogic.GetPersonKey(Person), Person.Name);
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(PersonKey);
            BW.Write(PersonName);
        }

        // Whether a town person with the key is still in the town book. Saved characters are not checked, so they count as known.
        public bool IsKnown()
        {
            if (!PersonKey.StartsWith("town/", System.StringComparison.Ordinal) || TownLife.Book == null)
            {
                return true;
            }
            return TownLife.Book.Find(PersonKey.Substring(5)) != null;
        }

        public bool IsPerson(PlayerCharacter Person)
        {
            return PersonKey.Length > 0 && WorldLogic.GetPersonKey(Person) == PersonKey;
        }

        public override string ToString()
        {
            if (PersonKey.Length == 0)
            {
                return "(nobody)";
            }
            return PersonName;
        }
    }
}
