using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The people of a map of the future while the party is there (CVillagerMngr).
    /// </summary>
    public class FuturePeople
    {
        public readonly FuturePerson[] ArrayPerson;

        public FuturePeople(StoryEventScene Scene, int MapNumber)
        {
            ArrayPerson = FuturePerson.CreatePeople(MapNumber);
            foreach (FuturePerson ActivePerson in ArrayPerson)
            {
                ActivePerson.Load(Scene);
            }
        }

        /// <summary>
        /// One tick while the party walks; those the script hides stay where they are.
        /// </summary>
        public void Step(StoryEventScene Scene, DungeonCollision Collision)
        {
            foreach (FuturePerson ActivePerson in ArrayPerson)
            {
                StoryEventObject Person = Scene.GetCharacter(ActivePerson.Number);
                if (Person != null && Person.IsActive)
                {
                    ActivePerson.Step(Person, Collision);
                }
            }
        }

        public FuturePerson GetPerson(int CharacterNumber)
        {
            foreach (FuturePerson ActivePerson in ArrayPerson)
            {
                if (ActivePerson.Number == CharacterNumber)
                {
                    return ActivePerson;
                }
            }

            return null;
        }
    }
}
