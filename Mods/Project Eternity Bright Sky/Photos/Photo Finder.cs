using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Who and what is in the middle of the camera's picture (CScene::InScreenChara, CMonsterMan::CheckPhoto, CScene::InScreenFunc).
    /// </summary>
    public class PhotoFinder
    {
        /// <summary>
        /// The ideas of the sky, by GridSky.DayBands: the sun by day, in the evening, the moon, the sun in the morning.
        /// </summary>
        private static readonly int[] ArraySkyIdea = { 0xC2, EveningSunIdea, 0xC1, 0xC3 };

        private const float SightDistance = 300f;
        private const float MiddleReach = 50f;
        private const float AimReach = 10f;

        /// <summary>
        /// A person is taken a little before it is reached, and still when just behind what the picture shows.
        /// </summary>
        private const float PersonDepth = 10f;
        private const float PersonMargin = 5f;
        private const float PersonHalfWidth = 2f;
        private const float DefaultPersonHeight = 32f;
        private const float MonsterReach = 5f;
        private const float SunReach = 100f;
        private const float SunMargin = 4f;

        /// <summary>
        /// The sheriff gives the idea of his belt, and the evening sun is a scoop in Veniccio.
        /// </summary>
        private const int SheriffNumber = 14;
        private const int BeltIdea = 36;
        private const int EveningSunIdea = 0xC4;
        private const int EveningSunScoop = 2006;
        private const int VeniccioMap = 2;

        /// <summary>
        /// The idea that is a person of the dungeon.
        /// </summary>
        private const int GuestIdea = 30001;
        private const int GuestPerson = 260;

        private readonly GridFloorCamera Camera;
        private readonly Matrix ViewProjection;

        /// <summary>
        /// For the picture as Camera shows it.
        /// </summary>
        public PhotoFinder(GridFloorCamera Camera)
        {
            this.Camera = Camera;
            ViewProjection = Camera.View * PhotoLens.GetProjection(Camera.Projection);
        }

        /// <summary>
        /// Whether a box round Center meets the middle of the picture, Reach points wide on each side.
        /// </summary>
        private bool IsInMiddle(Vector3 Center, Vector3 HalfSize, float Reach)
        {
            Vector2 Minimum = new Vector2(float.MaxValue);
            Vector2 Maximum = new Vector2(float.MinValue);
            foreach (Vector3 ActiveCorner in new BoundingBox(Center - HalfSize, Center + HalfSize).GetCorners())
            {
                Vector2 Place;
                if (!PhotoLens.GetPicturePlace(ActiveCorner, ViewProjection, out Place))
                {
                    return false;
                }

                Minimum = Vector2.Min(Minimum, Place);
                Maximum = Vector2.Max(Maximum, Place);
            }

            return Maximum.X >= -Reach && Minimum.X <= Reach && Maximum.Y >= -Reach && Minimum.Y <= Reach;
        }

        /// <summary>
        /// InScreenChara: the nearest person the camera is on, or null; how far it is, and whether it is right in the middle.
        /// </summary>
        public MapPerson GetPerson(MapPeople People, StoryEventScene Scene, out float PersonDistance, out bool IsAimedAt)
        {
            MapPerson Nearest = null;
            PersonDistance = 0f;
            IsAimedAt = false;
            foreach (MapPerson ActivePerson in People.ListPerson)
            {
                StoryEventObject Person = Scene.GetCharacter(ActivePerson.GetCharacter());
                if (Person == null || !Person.IsActive)
                {
                    continue;
                }

                float Height = 2f * Person.GetBodyHeight();
                if (Height < 1f)
                {
                    Height = DefaultPersonHeight;
                }

                Vector3 Aim;
                Vector3 Middle;
                if (Person.GetTargetPosition(out Aim))
                {
                    Middle = Aim + new Vector3(0f, Height / 4f, 0f);
                }
                else
                {
                    Aim = Person.GetPosition() + new Vector3(0f, 0.4f * Height, 0f);
                    Middle = Person.GetPosition() + new Vector3(0f, 0.7f * Height, 0f);
                }

                float Distance = Vector3.Distance(Camera.Position, Middle);
                if (Distance > SightDistance || (Nearest != null && Distance >= PersonDistance)
                    || !IsInMiddle(Middle, new Vector3(PersonHalfWidth, Height / 4f, PersonHalfWidth), MiddleReach))
                {
                    continue;
                }

                Nearest = ActivePerson;
                PersonDistance = Distance;
                IsAimedAt = IsInMiddle(Aim, new Vector3(PersonHalfWidth, Height / 10f, PersonHalfWidth), AimReach);
            }

            PersonDistance -= PersonDepth;
            return Nearest;
        }

        /// <summary>
        /// CheckPhoto: the nearest monster the camera is on, or null.
        /// </summary>
        private ActionMonster GetMonster(ActionMonsters Monsters)
        {
            ActionMonster Nearest = null;
            float NearestDistance = 0f;
            foreach (ActionMonster ActiveMonster in Monsters.GetMonsters())
            {
                if (ActiveMonster.State == ActionMonster.StateNone || ActiveMonster.Alpha < 1f)
                {
                    continue;
                }

                Vector3 Middle;
                float Size;
                ActiveMonster.GetEntryObjectPosition(ActionEntryObject.GroupTarget, 0, out Middle, out Size);
                float Distance = Vector3.Distance(Camera.Position, Middle);
                if ((Distance > SightDistance && !ActiveMonster.Definition.IsBoss) || (Nearest != null && Distance >= NearestDistance)
                    || !IsInMiddle(Middle, new Vector3(MonsterReach * Size), MiddleReach))
                {
                    continue;
                }

                Nearest = ActiveMonster;
                NearestDistance = Distance;
            }

            return Nearest;
        }

        /// <summary>
        /// The idea of the map in the middle of the picture, or the one of its sun or moon.
        /// </summary>
        private int GetMapIdea(GridFloor Floor, GridSky Sky, float Hour, float ShownDistance)
        {
            GridMapSubject Subject = Floor.GetSubject(Camera.Position, Vector3.Normalize(Camera.Target - Camera.Position), ShownDistance);
            if (Subject != null)
            {
                return Subject.IdeaNumber;
            }

            Vector3 SunPlace;
            if (Sky != null && Sky.GetSunPlace(Camera.Position, Hour, out SunPlace) && IsInMiddle(SunPlace, new Vector3(SunReach), MiddleReach)
                && Vector3.Distance(Camera.Position, SunPlace) - 2f * SunReach <= SunMargin + ShownDistance)
            {
                return ArraySkyIdea[(int)Sky.GetShownBand(Hour)];
            }

            return Photo.NoSubject;
        }

        /// <summary>
        /// The subject of a photo taken in a town.
        /// </summary>
        public PhotoSubject GetTownSubject(GridFloor Floor, GridSky Sky, float Hour, int MapNumber, MapPeople People, StoryEventScene Scene, float ShownDistance)
        {
            float PersonDistance;
            bool IsAimedAt;
            MapPerson Person = GetPerson(People, Scene, out PersonDistance, out IsAimedAt);
            float NearestDistance = ShownDistance;
            if (IsAimedAt && PersonDistance < NearestDistance)
            {
                NearestDistance = PersonDistance;
            }

            int IdeaNumber = GetMapIdea(Floor, Sky, Hour, NearestDistance);
            int PersonNumber = Photo.NoSubject;
            if (IdeaNumber == EveningSunIdea && MapNumber == VeniccioMap)
            {
                IdeaNumber = EveningSunScoop;
            }

            if (Person != null && PersonDistance < PersonMargin + ShownDistance)
            {
                PersonNumber = Person.Number;
                if (IsAimedAt && PersonNumber == SheriffNumber)
                {
                    IdeaNumber = BeltIdea;
                    PersonNumber = Photo.NoSubject;
                }
            }

            return new PhotoSubject(IdeaNumber, Photo.NoSubject, PersonNumber);
        }

        /// <summary>
        /// The subject of a photo taken on a floor.
        /// </summary>
        public PhotoSubject GetFloorSubject(GridFloor Floor, GridSky Sky, float Hour, ActionMonsters Monsters, float ShownDistance)
        {
            int IdeaNumber = GetMapIdea(Floor, Sky, Hour, ShownDistance);
            int PersonNumber = Photo.NoSubject;
            if (IdeaNumber == GuestIdea)
            {
                IdeaNumber = Photo.NoSubject;
                PersonNumber = GuestPerson;
            }

            int MonsterNumber = Photo.NoSubject;
            ActionMonster Monster = GetMonster(Monsters);
            if (Monster != null)
            {
                MonsterNumber = Monster.Definition.Number;
                if (Monster.GetScoop() > 0)
                {
                    IdeaNumber = Monster.GetScoop();
                }
            }

            return new PhotoSubject(IdeaNumber, MonsterNumber, PersonNumber);
        }
    }
}
