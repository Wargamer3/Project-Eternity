using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The people of a map while the party is there (CVillagerMngr).
    /// </summary>
    public class MapPeople
    {
        /// <summary>
        /// Holds a person with the shadow.
        /// </summary>
        private const float PersonRadius = 80f;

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

        /// <summary>
        /// Only those the picture shows are drawn, and in Palm Brinks only those of the district around the party.
        /// </summary>
        public void CheckView(StoryEventScene Scene, TownDistrictView Districts, Matrix View, Matrix Projection)
        {
            foreach (MapPerson ActivePerson in ListPerson)
            {
                StoryEventObject Person = Scene.GetCharacter(ActivePerson.GetCharacter());
                if (Person == null)
                {
                    continue;
                }

                bool IsThere = Districts == null || Districts.HasPeople(ActivePerson.Place.MapNumber);
                BoundingSphere Sphere = new BoundingSphere(Person.GetPosition(), PersonRadius);
                Scene.SetOutOfView(ActivePerson.GetCharacter(), !IsThere || !TownModelLight.IsInView(Sphere, Matrix.Identity, View, Projection));
            }
        }
    }
}
