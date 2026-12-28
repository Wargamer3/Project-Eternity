using System.Collections.Generic;
using System.IO;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// The habitats of the world a sorcerer walks through, and which of their creatures that sorcerer already beat or drove away.
    /// </summary>
    public sealed class Wildlife
    {
        // One of the same habitat this close to a fight takes part in it.
        private const float PackDistance = 14f * PracticeMath.UnitsPerMeter;
        private const float StrikingDistance = 6f * PracticeMath.UnitsPerMeter;

        private readonly List<WildHabitat> ListHabitat;
        private readonly Dictionary<string, List<double>> DicReturnHoursByHabitat;

        public Wildlife()
        {
            ListHabitat = new List<WildHabitat>();
            DicReturnHoursByHabitat = new Dictionary<string, List<double>>();
        }

        public Wildlife(BinaryReader BR)
            : this()
        {
            int HabitatCount = BR.ReadInt32();
            for (int H = 0; H < HabitatCount; H++)
            {
                string HabitatName = BR.ReadString();
                int EmptyPlaceCount = BR.ReadInt32();
                List<double> ListReturnHours = new List<double>(EmptyPlaceCount);
                for (int P = 0; P < EmptyPlaceCount; P++)
                {
                    ListReturnHours.Add(BR.ReadDouble());
                }

                DicReturnHoursByHabitat.Add(HabitatName, ListReturnHours);
            }
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(DicReturnHoursByHabitat.Count);
            foreach (KeyValuePair<string, List<double>> SavedHabitat in DicReturnHoursByHabitat)
            {
                BW.Write(SavedHabitat.Key);
                BW.Write(SavedHabitat.Value.Count);
                foreach (double ReturnHours in SavedHabitat.Value)
                {
                    BW.Write(ReturnHours);
                }
            }
        }

        public void Settle(WildKind Kind, WorldArea Area, HabitatRun Run)
        {
            string HabitatName = WildHabitat.GetSaveName(Kind, Area);
            List<double> ListReturnHours;
            if (!DicReturnHoursByHabitat.TryGetValue(HabitatName, out ListReturnHours))
            {
                ListReturnHours = new List<double>();
                DicReturnHoursByHabitat.Add(HabitatName, ListReturnHours);
            }

            ListHabitat.Add(new WildHabitat(Kind, Area, Run, ListReturnHours));
        }

        // The world closes: the habitats settle again with the next one.
        public void Leave()
        {
            foreach (WildHabitat LeftHabitat in ListHabitat)
            {
                LeftHabitat.Empty();
            }

            ListHabitat.Clear();
        }

        public void Update(NavMapGameManager MapManager, PlayerCharacter Visitor, CepterRank.Ranks VisitorRank, double Seconds, double Hours)
        {
            foreach (WildHabitat LivingHabitat in ListHabitat)
            {
                LivingHabitat.Update(MapManager, Visitor, VisitorRank, Seconds, Hours);
            }
        }

        // The closest creature the sorcerer can strike from where they stand, or null.
        public WildCreature GetCreatureInReach(PlayerCharacter Visitor)
        {
            WildCreature NearestCreature = null;
            float NearestDistance = StrikingDistance;
            foreach (WildHabitat LivingHabitat in ListHabitat)
            {
                foreach (WildCreature LivingCreature in LivingHabitat.GetCreatures())
                {
                    float Distance = LivingCreature.GetDistance(Visitor);
                    if (LivingCreature.IsStanding() && Distance <= NearestDistance)
                    {
                        NearestCreature = LivingCreature;
                        NearestDistance = Distance;
                    }
                }
            }

            return NearestCreature;
        }

        // The first one that attacks the sorcerer by itself, or null.
        public WildCreature GetAttackingCreature()
        {
            foreach (WildHabitat LivingHabitat in ListHabitat)
            {
                foreach (WildCreature LivingCreature in LivingHabitat.GetCreatures())
                {
                    if (LivingCreature.IsAttacking())
                    {
                        return LivingCreature;
                    }
                }
            }

            return null;
        }

        public WildHabitat GetHabitat(WildCreature Creature)
        {
            foreach (WildHabitat LivingHabitat in ListHabitat)
            {
                foreach (WildCreature LivingCreature in LivingHabitat.GetCreatures())
                {
                    if (LivingCreature == Creature)
                    {
                        return LivingHabitat;
                    }
                }
            }

            return null;
        }

        // Those who fight along with it, itself first. The others of a shy kind run away instead.
        public static List<WildCreature> GetPack(WildHabitat Habitat, WildCreature Creature)
        {
            List<WildCreature> ListPack = new List<WildCreature>();
            ListPack.Add(Creature);
            foreach (WildCreature OtherCreature in Habitat.GetCreatures())
            {
                if (OtherCreature != Creature && Habitat.Kind.Temper != WildKind.Tempers.Shy && OtherCreature.IsStanding() && OtherCreature.GetDistance(Creature.Body) <= PackDistance)
                {
                    ListPack.Add(OtherCreature);
                }
            }

            return ListPack;
        }
    }
}
