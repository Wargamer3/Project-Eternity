using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Xna.Framework.Content;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class SorcererStreetUnlockConditionsEvaluator : ItemUnlockConditionsEvaluator
    {
        private Player ConditionsOwner;

        public bool IsInit;
        public Task PopulatePlayerItemsTask;

        public SorcererStreetUnlockConditionsEvaluator(Player ConditionsOwner)
        {
            this.ConditionsOwner = ConditionsOwner;
        }

        public List<GameScreen> Evaluate(ContentManager Content)
        {
            List<GameScreen> ListPendingUnlocks = new List<GameScreen>();
            bool NewUnlocks = false;

            if (SorcererStreetPlayerUnlockInventory.AreAssetsAllLoaded && ConditionsOwner.UnlockInventory.HasFinishedReadingPlayerShopItems)
            {
                if (!UpdateAvailableItemsIfNeeded())
                {
                    return ListPendingUnlocks;
                }

                for (int U = ConditionsOwner.UnlockInventory.RootBookContainer.ListLockedBook.Count - 1; U >= 0; U--)
                {
                    UnlockableBook ActiveBook = ConditionsOwner.UnlockInventory.RootBookContainer.ListLockedBook[U];
                    if (IsValid(ActiveBook.UnlockConditions, ConditionsOwner))
                    {
                        NewUnlocks = true;

                        foreach (string UnlockMessage in ActiveBook.Unlock(ConditionsOwner))
                        {
                            if (ActiveBook.UnlockConditions.ListUnlockConditions.Count > 0)
                            {
                                ListPendingUnlocks.Add(new PendingUnlockScreen(UnlockMessage));
                            }
                        }
                    }
                }

                for (int U = ConditionsOwner.UnlockInventory.RootCardContainer.ListLockedCard.Count - 1; U >= 0; U--)
                {
                    UnlockableCard ActiveCard = ConditionsOwner.UnlockInventory.RootCardContainer.ListLockedCard[U];
                    if (IsValid(ActiveCard.UnlockConditions, ConditionsOwner))
                    {
                        NewUnlocks = true;

                        foreach (string UnlockMessage in ActiveCard.Unlock(ConditionsOwner))
                        {
                            if (ActiveCard.UnlockConditions.ListUnlockConditions.Count > 0)
                            {
                                ListPendingUnlocks.Add(new PendingUnlockScreen(UnlockMessage, ActiveCard.UnlockScenePath, ConditionsOwner));
                            }
                        }
                    }
                }

                for (int U = ConditionsOwner.UnlockInventory.RootCharacterContainer.ListLockedCharacter.Count - 1; U >= 0; U--)
                {
                    UnlockablePlayerCharacter ActiveUnit = ConditionsOwner.UnlockInventory.RootCharacterContainer.ListLockedCharacter[U];
                    if (IsValid(ActiveUnit.UnlockConditions, ConditionsOwner))
                    {
                        NewUnlocks = true;

                        foreach (string UnlockMessage in ActiveUnit.Unlock(ConditionsOwner))
                        {
                            if (ActiveUnit.UnlockConditions.ListUnlockConditions.Count > 0)
                            {
                                ListPendingUnlocks.Add(new PendingUnlockScreen(UnlockMessage));
                            }
                        }
                    }
                }

                List<string> ListMissionMessage = new List<string>();
                for (int M = ConditionsOwner.UnlockInventory.ListLockedMission.Count - 1; M >= 0; M--)
                {
                    UnlockableMission ActiveMission = ConditionsOwner.UnlockInventory.ListLockedMission[M];
                    if (IsValid(ActiveMission.UnlockConditions, ConditionsOwner))
                    {
                        NewUnlocks = true;

                        List<string> ListUnlockMessage = ActiveMission.Unlock(ConditionsOwner);
                        if (ActiveMission.UnlockConditions.ListUnlockConditions.Count > 0)
                        {
                            ListMissionMessage.InsertRange(0, ListUnlockMessage);
                        }
                    }
                }

                // One chapter can open many missions, so they share a window.
                if (ListMissionMessage.Count > 0)
                {
                    ListPendingUnlocks.Add(new PendingUnlockScreen("You just received:\n" + string.Join("\n", ListMissionMessage)));
                }

                foreach (RaisedCreature NewCreature in RaisedCreatureUnlocks.GiveUnlockedCreatures(ConditionsOwner))
                {
                    NewUnlocks = true;
                    Card NewCard = ConditionsOwner.Inventory.GlobalBook.DicCardsByType[CreatureCard.CreatureCardType][NewCreature.CardPath].Card;
                    ListPendingUnlocks.Add(new PendingUnlockScreen("You got a new creature!\nIts card grows and changes\nwith the parts you build into it.\nRaise it in the inventory.", NewCard));
                }
            }

            if (NewUnlocks)
            {
                ConditionsOwner.SaveLocally();
            }

            return ListPendingUnlocks;
        }

        public bool UpdateAvailableItemsIfNeeded()
        {
            if (!IsInit)
            {
                UpdateAvailableItemsTask();
            }

            return IsInit;
        }

        private void UpdateAvailableItemsTask()
        {
            UpdateAvailableBooksTask();
            UpdateAvailableCardsTask();
            UpdateAvailableCharactersTask();
            UpdateAvailableMissionsTask();

            PopulatePlayerItemsTask = Task.CompletedTask;
            IsInit = true;
        }

        private void UpdateAvailableBooksTask()
        {
            foreach (UnlockableBook ActiveBookUnlock in SorcererStreetPlayerUnlockInventory.BookLoader.DicUnlockableBook.Values)
            {
                UnlockableBook PlayerBook = ConditionsOwner.UnlockInventory.FindPlayerBook(ActiveBookUnlock.Path);
                if (PlayerBook == null)
                {
                    PlayerBook = ActiveBookUnlock.Copy();
                }

                SorcererStreetPlayerUnlockInventory.BookUnlockContainer Root = ConditionsOwner.UnlockInventory.RootBookContainer;
                bool IsUnlocked = Root.ListUnlockedBook.Contains(PlayerBook) || ActiveBookUnlock.UnlockConditions.ListUnlockConditions.Count == 0;
                if (IsUnlocked)
                {
                    Root.AddToUnlocked(PlayerBook);
                }
                else
                {
                    Root.AddToLocked(PlayerBook);
                }

                string[] ArrayTag = PlayerBook.BookToBuy.Tags.Split(new[] { ", " }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string ActiveTag in ArrayTag)
                {
                    SorcererStreetPlayerUnlockInventory.BookUnlockContainer CurrentFolder = Root;
                    string[] ArraySubfolder = ActiveTag.Split(new[] { "/" }, StringSplitOptions.RemoveEmptyEntries);
                    foreach (string ActiveFolder in ArraySubfolder)
                    {
                        CurrentFolder = CurrentFolder.GetOrAddFolder(ActiveFolder);
                        if (IsUnlocked)
                        {
                            CurrentFolder.AddToUnlocked(PlayerBook);
                        }
                        else
                        {
                            CurrentFolder.AddToLocked(PlayerBook);
                        }
                    }
                }
            }
        }

        private void UpdateAvailableCardsTask()
        {
            foreach (UnlockableCard ActiveCardUnlock in SorcererStreetPlayerUnlockInventory.CardLoader.DicUnlockableCard.Values)
            {
                UnlockableCard PlayerCard = ConditionsOwner.UnlockInventory.FindPlayerCard(ActiveCardUnlock.Path);
                if (PlayerCard == null)
                {
                    PlayerCard = ActiveCardUnlock.Copy();
                }

                SorcererStreetPlayerUnlockInventory.CardUnlockContainer Root = ConditionsOwner.UnlockInventory.RootCardContainer;
                bool IsUnlocked = Root.ListUnlockedCard.Contains(PlayerCard) || ActiveCardUnlock.UnlockConditions.ListUnlockConditions.Count == 0;
                if (IsUnlocked)
                {
                    Root.AddToUnlocked(PlayerCard);
                }
                else
                {
                    Root.AddToLocked(PlayerCard);
                }

                string[] ArrayTag = PlayerCard.CardToBuy.Tags.Split(new[] { ", " }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string ActiveTag in ArrayTag)
                {
                    SorcererStreetPlayerUnlockInventory.CardUnlockContainer CurrentFolder = Root;
                    string[] ArraySubfolder = ActiveTag.Split(new[] { "/" }, StringSplitOptions.RemoveEmptyEntries);
                    foreach (string ActiveFolder in ArraySubfolder)
                    {
                        CurrentFolder = CurrentFolder.GetOrAddFolder(ActiveFolder);
                        if (IsUnlocked)
                        {
                            CurrentFolder.AddToUnlocked(PlayerCard);
                        }
                        else
                        {
                            CurrentFolder.AddToLocked(PlayerCard);
                        }
                    }
                }
            }
        }

        private void UpdateAvailableCharactersTask()
        {
            foreach (UnlockablePlayerCharacter ActiveCharacterUnlock in SorcererStreetPlayerUnlockInventory.CharacterLoader.DicUnlockableCharacter.Values)
            {
                UnlockablePlayerCharacter PlayerCharacter = ConditionsOwner.UnlockInventory.FindPlayerCharacter(ActiveCharacterUnlock.Path);
                if (PlayerCharacter == null)
                {
                    PlayerCharacter = ActiveCharacterUnlock.Copy();
                }

                SorcererStreetPlayerUnlockInventory.CharacterUnlockContainer Root = ConditionsOwner.UnlockInventory.RootCharacterContainer;
                bool IsUnlocked = Root.ListUnlockedCharacter.Contains(PlayerCharacter) || ActiveCharacterUnlock.UnlockConditions.ListUnlockConditions.Count == 0;
                if (IsUnlocked)
                {
                    Root.AddToUnlocked(PlayerCharacter);
                }
                else
                {
                    Root.AddToLocked(PlayerCharacter);
                }

                string[] ArrayTag = PlayerCharacter.CharacterToBuy.Tags.Split(new[] { ", " }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string ActiveTag in ArrayTag)
                {
                    SorcererStreetPlayerUnlockInventory.CharacterUnlockContainer CurrentFolder = Root;
                    string[] ArraySubfolder = ActiveTag.Split(new[] { "/" }, StringSplitOptions.RemoveEmptyEntries);
                    foreach (string ActiveFolder in ArraySubfolder)
                    {
                        CurrentFolder = CurrentFolder.GetOrAddFolder(ActiveFolder);
                        if (IsUnlocked)
                        {
                            CurrentFolder.AddToUnlocked(PlayerCharacter);
                        }
                        else
                        {
                            CurrentFolder.AddToLocked(PlayerCharacter);
                        }
                    }
                }
            }
        }

        private void UpdateAvailableMissionsTask()
        {
            foreach (UnlockableMission ActiveMissionUnlock in SorcererStreetPlayerUnlockInventory.MissionLoader.DicUnlockableMission.Values)
            {
                // A mission the player received stays unlocked, even when a scene played again changed the answer that gave it.
                bool Valid = ConditionsOwner.Inventory.DicOwnedMission.ContainsKey(ActiveMissionUnlock.Path) || IsValid(ActiveMissionUnlock.UnlockConditions, ConditionsOwner);
                if (Valid)
                {
                    if (!ConditionsOwner.UnlockInventory.ListUnlockedMission.Contains(ActiveMissionUnlock))
                    {
                        ConditionsOwner.UnlockInventory.ListUnlockedMission.Add(ActiveMissionUnlock);
                    }

                    if (!ConditionsOwner.Inventory.DicOwnedMission.ContainsKey(ActiveMissionUnlock.Path))
                    {
                        ConditionsOwner.Inventory.DicOwnedMission.Add(ActiveMissionUnlock.Path, new MissionInfo(ActiveMissionUnlock.Path, ActiveMissionUnlock.UnlockQuantity));
                    }

                    ConditionsOwner.UnlockInventory.ListLockedMission.Remove(ActiveMissionUnlock);
                }
                else
                {
                    if (!ConditionsOwner.UnlockInventory.ListLockedMission.Contains(ActiveMissionUnlock))
                    {
                        ConditionsOwner.UnlockInventory.ListLockedMission.Add(ActiveMissionUnlock);
                    }

                    ConditionsOwner.UnlockInventory.ListUnlockedMission.Remove(ActiveMissionUnlock);
                }
            }
        }

        public static bool IsValid(ItemUnlockConditions ConditionsToCheck, Player ConditionsOwner)
        {
            foreach (List<Tuple<string, string>> ListActiveRootCondition in ConditionsToCheck.ListUnlockConditions)
            {
                bool AllConditionsValid = true;

                foreach (Tuple<string, string> ActiveCondition in ListActiveRootCondition)
                {
                    switch (ActiveCondition.Item1)
                    {
                        case "Campaign Progression":

                            bool CampaignLevelFound = false;

                            foreach (KeyValuePair<string, CampaignRecord> ActiveMission in ConditionsOwner.Records.DicCampaignLevelInformation)
                            {
                                if (ActiveMission.Value.Name == ActiveCondition.Item2)
                                {
                                    CampaignLevelFound = true;
                                    break;
                                }
                            }

                            if (!CampaignLevelFound)
                            {
                                AllConditionsValid = false;
                            }
                            break;

                        case "Story Answer":
                            if (!ConditionsOwner.Inventory.ListStoryAnswer.Contains(ActiveCondition.Item2))
                            {
                                AllConditionsValid = false;
                            }
                            break;

                        case "Map Victories":
                            string[] ArrayVictoryCondition = ActiveCondition.Item2.Split(';');
                            if (ConditionsOwner.Records.GetVictoryCount(ArrayVictoryCondition[0]) < int.Parse(ArrayVictoryCondition[1]))
                            {
                                AllConditionsValid = false;
                            }
                            break;

                        case "Card Collection":
                            if (!CardCollection.HasCompletedCollection(ActiveCondition.Item2, ConditionsOwner))
                            {
                                AllConditionsValid = false;
                            }
                            break;

                        case "Play Time":
                            double SecondsToReach = GetSecondsFromTime(ActiveCondition.Item2);
                            if (ConditionsOwner.Records.TotalSecondsPlayed < SecondsToReach)
                            {
                                AllConditionsValid = false;
                            }
                            break;

                        case "Game Played":

                            break;

                        case "Player Level":
                            if (ConditionsOwner.Level < int.Parse(ActiveCondition.Item2))
                            {
                                AllConditionsValid = false;
                            }
                            break;

                        case "Total Kills":
                            if (ConditionsOwner.Records.TotalKills < int.Parse(ActiveCondition.Item2))
                            {
                                AllConditionsValid = false;
                            }
                            break;
                    }
                }

                if (AllConditionsValid)
                {
                    return true;
                }
            }

            return ConditionsToCheck.ListUnlockConditions.Count == 0;
        }

        private static double GetSecondsFromTime(string Time)
        {
            string[] ArrayTimeSection = Time.Split(new string[] { " " }, StringSplitOptions.RemoveEmptyEntries);

            double TotalTime = 0;

            for (int T = 0; T < ArrayTimeSection.Length; T += 2)
            {
                double TimeValue = double.Parse(ArrayTimeSection[T]);
                double TimeMultiplier = 1;
                switch (ArrayTimeSection[T + 1])
                {
                    case "minute":
                    case "minutes":
                        TimeMultiplier = 60f;
                        break;

                    case "hour":
                    case "hours":
                        TimeMultiplier = 3600f;
                        break;
                }

                TotalTime += TimeValue * TimeMultiplier;
            }

            return TotalTime;
        }
    }
}
