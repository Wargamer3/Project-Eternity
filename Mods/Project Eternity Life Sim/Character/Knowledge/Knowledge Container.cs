using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public struct KnowledgeContainer
    {
        internal Dictionary<string, KnowledgeContainer> DicFolderByName;
        internal List<KnowledgeContainer> ListFolder;//Share the same folders as the dictionnary
        internal Dictionary<string, KnowledgeInfo> DicKnowledgeByName;

        public string Name;

        public KnowledgeContainer(string Name)
        {
            this.Name = Name;

            DicFolderByName = new Dictionary<string, KnowledgeContainer>();
            ListFolder = new List<KnowledgeContainer>();
            DicKnowledgeByName = new Dictionary<string, KnowledgeInfo>();
        }

        public bool HasItemInCategory(string Category)
        {
            return DicFolderByName.ContainsKey(Category);
        }

        public bool ContainsCategory(string Category)
        {
            if (Name == Category)
            {
                return true;
            }

            foreach (KnowledgeInfo KnowledgeEntry in DicKnowledgeByName.Values)
            {
                if (KnowledgeEntry.ArrayTags == null)
                {
                    continue;
                }

                foreach (string Tag in KnowledgeEntry.ArrayTags)
                {
                    if (Tag == Category)
                    {
                        return true;
                    }
                }
            }

            foreach (KnowledgeContainer Child in ListFolder)
            {
                if (Child.ContainsCategory(Category))
                {
                    return true;
                }
            }

            return false;
        }

        public bool HasItem(string ItemName)
        {
            return DicKnowledgeByName.ContainsKey(ItemName);
        }

        public void AddKnowledge(KnowledgeInfo KnowledgeToAdd)
        {
            if (!DicKnowledgeByName.ContainsKey(KnowledgeToAdd.KnowledgeName))
            {
                DicKnowledgeByName.Add(KnowledgeToAdd.KnowledgeName, KnowledgeToAdd);
            }
        }
    }

    public struct KnowledgeInfo
    {
        public string KnowledgeName;
        public string[] ArrayTags;
        public object KnowledgeDetail;

        public KnowledgeInfo(string KnowledgeName, string[] ArrayTags, object KnowledgeDetail)
        {
            this.KnowledgeName = KnowledgeName;
            this.ArrayTags = ArrayTags;
            this.KnowledgeDetail = KnowledgeDetail;
        }
    }

    public struct BuildingKnowledgeInfo
    {
        public Vector3[] ArrayDoorLocation;
        public Vector3[] ArrayWindowLocation;
        public string MapAreaName;
    }

    public struct MonsterKnowledgeInfo
    {
        public string[] ArrayWeakness;
        public string[] ArrayResistence;
        public string MonsterName;
    }
}
