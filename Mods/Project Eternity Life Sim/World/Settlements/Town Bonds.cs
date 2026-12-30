using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The friendships and grudges of the people of the world, kept with its towns between play sessions. Someone without a key, such as a monster or a
    // character never saved, is left out.
    public sealed class TownBonds
    {
        private readonly Dictionary<string, List<TownBond>> DicBondsByPersonKey;

        public TownBonds()
        {
            DicBondsByPersonKey = new Dictionary<string, List<TownBond>>();
        }

        public bool IsEmpty()
        {
            return DicBondsByPersonKey.Count == 0;
        }

        // Keeps how the person feels now about everyone they know. What they felt about people they have not met since the world opened stays.
        public void Remember(PlayerCharacter Person)
        {
            string PersonKey = WorldLogic.GetPersonKey(Person);
            if (PersonKey.Length == 0)
            {
                return;
            }

            foreach (CharacterRelationship ActiveRelationship in Person.DicRelationshipByCharacter.Values)
            {
                string OtherKey = WorldLogic.GetPersonKey(ActiveRelationship.Other);
                if (OtherKey.Length > 0 && (HasBond(PersonKey, OtherKey) || !ActiveRelationship.IsStrangers()))
                {
                    GetOrAddBond(PersonKey, OtherKey).Remember(ActiveRelationship);
                }
            }
        }

        // Gives the person back what they felt about the other one.
        public void Restore(PlayerCharacter Person, PlayerCharacter Other)
        {
            string PersonKey = WorldLogic.GetPersonKey(Person);
            string OtherKey = WorldLogic.GetPersonKey(Other);
            if (PersonKey.Length > 0 && OtherKey.Length > 0 && HasBond(PersonKey, OtherKey))
            {
                GetOrAddBond(PersonKey, OtherKey).Restore(Person.RelationshipWith(Other));
            }
        }

        // A person's key changes when a town takes them in.
        public void ChangeKey(string EarlierKey, string NewKey)
        {
            if (EarlierKey.Length == 0 || NewKey.Length == 0 || EarlierKey == NewKey)
            {
                return;
            }

            if (DicBondsByPersonKey.ContainsKey(EarlierKey))
            {
                DicBondsByPersonKey[NewKey] = DicBondsByPersonKey[EarlierKey];
                DicBondsByPersonKey.Remove(EarlierKey);
            }

            foreach (List<TownBond> ListBond in DicBondsByPersonKey.Values)
            {
                foreach (TownBond ActiveBond in ListBond)
                {
                    if (ActiveBond.OtherKey == EarlierKey)
                    {
                        ActiveBond.OtherKey = NewKey;
                    }
                }
            }
        }

        private bool HasBond(string PersonKey, string OtherKey)
        {
            if (!DicBondsByPersonKey.ContainsKey(PersonKey))
            {
                return false;
            }

            foreach (TownBond ActiveBond in DicBondsByPersonKey[PersonKey])
            {
                if (ActiveBond.OtherKey == OtherKey)
                {
                    return true;
                }
            }

            return false;
        }

        private TownBond GetOrAddBond(string PersonKey, string OtherKey)
        {
            if (!DicBondsByPersonKey.ContainsKey(PersonKey))
            {
                DicBondsByPersonKey.Add(PersonKey, new List<TownBond>());
            }

            List<TownBond> ListBond = DicBondsByPersonKey[PersonKey];
            foreach (TownBond ActiveBond in ListBond)
            {
                if (ActiveBond.OtherKey == OtherKey)
                {
                    return ActiveBond;
                }
            }

            TownBond NewBond = new TownBond(OtherKey);
            ListBond.Add(NewBond);
            return NewBond;
        }

        public void Read(BinaryReader BR)
        {
            int PersonCount = BR.ReadInt32();
            for (int P = 0; P < PersonCount; P++)
            {
                List<TownBond> ListBond = new List<TownBond>();
                DicBondsByPersonKey.Add(BR.ReadString(), ListBond);

                int BondCount = BR.ReadInt32();
                for (int B = 0; B < BondCount; B++)
                {
                    ListBond.Add(new TownBond(BR));
                }
            }
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(DicBondsByPersonKey.Count);
            foreach (KeyValuePair<string, List<TownBond>> PersonBonds in DicBondsByPersonKey)
            {
                BW.Write(PersonBonds.Key);
                BW.Write(PersonBonds.Value.Count);
                foreach (TownBond ActiveBond in PersonBonds.Value)
                {
                    ActiveBond.Write(BW);
                }
            }
        }
    }
}
