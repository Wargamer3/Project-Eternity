using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The people of a map while the party is there (CVillagerMngr).
    /// </summary>
    public class MapPeople
    {
        public readonly List<MapPerson> ListPerson;

        public MapPeople(StoryEventScene Scene, List<MapPerson> ListPerson)
        {
            this.ListPerson = ListPerson;
            foreach (MapPerson ActivePerson in ListPerson)
            {
                ActivePerson.Load(Scene);
            }
        }

        /// <summary>
        /// One tick while the party walks; those the script hides stay where they are.
        /// </summary>
        public void Step(StoryEventScene Scene, DungeonCollision Collision)
        {
            foreach (MapPerson ActivePerson in ListPerson)
            {
                StoryEventObject Person = Scene.GetCharacter(ActivePerson.GetCharacter());
                if (Person != null && Person.IsActive)
                {
                    ActivePerson.Step(Person, Collision);
                }
            }
        }
    }
}
