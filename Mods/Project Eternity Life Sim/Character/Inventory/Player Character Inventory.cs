using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Units;
using ProjectEternity.Core.Graphics;
using static ProjectEternity.Core.Characters.Character;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public partial class PlayerCharacter
    {
        public void Equip(Weapon Weapon)
        {
            this.Weapon = Weapon;
            OtherWeapon = null;
            if (ListWeapon == null)
            {
                ListWeapon = new List<Weapon>();
            }

            ListWeapon.Clear();
            if (Weapon != null)
            {
                ListWeapon.Add(Weapon);
            }
        }

        public void Hold(Weapon Weapon)
        {
            if (ListWeapon == null)
            {
                ListWeapon = new List<Weapon>();
            }

            if (Weapon != null)
            {
                ListWeapon.Add(Weapon);
                if (this.Weapon == null)
                {
                    this.Weapon = Weapon;
                }
                else if (OtherWeapon == null)
                {
                    OtherWeapon = Weapon;
                }
            }
        }

        public Weapon EquippedWeapon()
        {
            if (ListWeapon == null || ListWeapon.Count == 0)
            {
                return null;
            }

            return ListWeapon[0];
        }

        public void AddItem(ItemInfo ItemToAdd)
        {
            InventoryContainer CurrentUnitContainer = RootInventoryContainer;

            CurrentUnitContainer.AddItem(ItemToAdd);

            foreach (string ActiveTag in ItemToAdd.OwnedItem.ArrayTags)
            {
                CurrentUnitContainer = RootInventoryContainer;

                CurrentUnitContainer.AddItem(ItemToAdd);

                string[] ArraySubFolders = ActiveTag.Split(new[] { "/" }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string ActiveFolder in ArraySubFolders)
                {
                    InventoryContainer NewContainer;
                    if (!CurrentUnitContainer.DicFolderByName.TryGetValue(ActiveFolder, out NewContainer))
                    {
                        NewContainer = new InventoryContainer(ActiveFolder);
                        CurrentUnitContainer.DicFolderByName.Add(ActiveFolder, NewContainer);
                        CurrentUnitContainer.ListFolder.Add(NewContainer);
                    }

                    CurrentUnitContainer = NewContainer;

                    CurrentUnitContainer.AddItem(ItemToAdd);
                }
            }
        }

        public void AddKnowledge(KnowledgeInfo KnowledgeToAdd)
        {
            KnowledgeContainer CurrentUnitContainer = RootKnowledgeContainer;

            CurrentUnitContainer.AddKnowledge(KnowledgeToAdd);

            foreach (string ActiveTag in KnowledgeToAdd.ArrayTags)
            {
                CurrentUnitContainer = RootKnowledgeContainer;

                CurrentUnitContainer.AddKnowledge(KnowledgeToAdd);

                string[] ArraySubFolders = ActiveTag.Split(new[] { "/" }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string ActiveFolder in ArraySubFolders)
                {
                    KnowledgeContainer NewContainer;
                    if (!CurrentUnitContainer.DicFolderByName.TryGetValue(ActiveFolder, out NewContainer))
                    {
                        NewContainer = new KnowledgeContainer(ActiveFolder);
                        CurrentUnitContainer.DicFolderByName.Add(ActiveFolder, NewContainer);
                        CurrentUnitContainer.ListFolder.Add(NewContainer);
                    }

                    CurrentUnitContainer = NewContainer;

                    CurrentUnitContainer.AddKnowledge(KnowledgeToAdd);
                }
            }
        }

        public bool HasItem(string ItemName)
        {
            return RootInventoryContainer.HasItem(ItemName);
        }

        public void CopyCarried(List<ItemInfo> Into)
        {
            Into.Clear();
            if (RootInventoryContainer.DicItemByName == null)
            {
                return;
            }

            foreach (ItemInfo Info in RootInventoryContainer.DicItemByName.Values)
            {
                if (Info.OwnedItem != null)
                {
                    Into.Add(Info);
                }
            }
        }

        public bool RemoveCarried(ItemInfo Carried)
        {
            return RootInventoryContainer.ConsumeItem(Carried);
        }

        public bool TryFindCarriedFood(out string FoodName)
        {
            ItemInfo Food;
            if (RootInventoryContainer.TryFindTagged("Food", out Food) || RootInventoryContainer.TryFindInCategory("Food", out Food) || RootInventoryContainer.TryFindTagged("Jerky", out Food))
            {
                FoodName = Food.OwnedItem.Name;
                return !string.IsNullOrEmpty(FoodName);
            }

            FoodName = string.Empty;
            return false;
        }

        public bool HasItemInCategory(string ItemCategory)
        {
            return RootInventoryContainer.HasItemInCategory(ItemCategory);
        }

        public bool HasKnowledge(string KnowledgeName)
        {
            return RootKnowledgeContainer.HasItem(KnowledgeName);
        }

        public bool HasKnowledgeInCategory(string KnowledgeCategory)
        {
            if (Belief != null && Belief.HasCategory(KnowledgeCategory))
            {
                return true;
            }

            return RootKnowledgeContainer.ContainsCategory(KnowledgeCategory);
        }

    }
}
