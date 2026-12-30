using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The user takes something from someone's pockets without being noticed, or tries to: the coins of their purse or a light item they carry.
    /// </summary>
    public sealed class StealEffect : ActionEffect
    {
        public const string StealEffectName = "Steal";

        private int _PocketDifficulty = 5;
        private string _CaughtLines = string.Empty;

        public StealEffect()
            : base(StealEffectName)
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_PocketDifficulty);
            BW.Write(_CaughtLines);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            StealEffect LoadedEffect = new StealEffect();
            LoadedEffect._PocketDifficulty = BR.ReadInt32();
            LoadedEffect._CaughtLines = BR.ReadString();
            return LoadedEffect;
        }

        public override void OnEquip()
        {
        }

        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            PlayerCharacter Thief = Params.ActivationContext.User;
            PlayerCharacter Victim = Params.ActivationContext.Target;
            return SocialStep.CanMeet(Thief, Victim) && WorkSchedule.GetPerson(Victim) != null && TownLife.Game.HasCrimes && !AttitudeRules.IsOfHousehold(Victim)
                && (Victim.Inventory.GetCarriedCoins() > 0 || GetLightItems(Thief, Victim).Count > 0);
        }

        public override void ActivateFromMenu(CharacterCapability ActionToExecute)
        {
            PlayerCharacter Thief = Params.ActivationContext.User;
            PlayerCharacter Victim = Params.ActivationContext.Target;
            PlayerOverseer Player = Params.User;
            NavMapGameManager MapManager = Params.RootMapContainer;
            List<ActionPanel> ListChoice = new List<ActionPanel>();
            TheftRules Rules = new TheftRules(_PocketDifficulty, _CaughtLines);
            if (Victim.Inventory.GetCarriedCoins() > 0)
            {
                ListChoice.Add(new ActionPanelStealChoice(Player, MapManager, Player.ActionHolder, new StealStep(Thief, Victim, null, Rules), "The purse"));
            }

            foreach (ItemInfo LightItem in GetLightItems(Thief, Victim))
            {
                ListChoice.Add(new ActionPanelStealChoice(Player, MapManager, Player.ActionHolder, new StealStep(Thief, Victim, LightItem.OwnedItem, Rules), LightItem.OwnedItem.Name));
            }

            Player.ActionHolder.AddToPanelListAndSelect(new ActionPanelExplorationChoice(Player, MapManager, Player.ActionHolder, "Steal what from " + Victim.Name + "?", ListChoice));
        }

        public override void ActivateAutomatedAction()
        {
        }

        // What fits in a hand without anyone minding it, and for the best thieves whatever the victim wears.
        private static List<ItemInfo> GetLightItems(PlayerCharacter Thief, PlayerCharacter Victim)
        {
            List<ItemInfo> ListCarried = new List<ItemInfo>();
            Victim.Inventory.CopyCarried(ListCarried);
            for (int C = ListCarried.Count - 1; C >= 0; C--)
            {
                bool IsWorn = Victim.Inventory.IsWorn(ListCarried[C].OwnedItem);
                if ((IsWorn && !Thief.TheftTraining.TakesWornItems) || (!IsWorn && CharacterInventory.GetBulkUnits(ListCarried[C].OwnedItem.Bulk) > 1))
                {
                    ListCarried.RemoveAt(C);
                }
            }

            return ListCarried;
        }

        #region Properties

        [Category("Theft")]
        [Description("What a pocket adds to the DC, for those who aren't used to pick them.")]
        [DefaultValue(5)]
        public int PocketDifficulty
        {
            get
            {
                return _PocketDifficulty;
            }

            set
            {
                _PocketDifficulty = value;
            }
        }

        [Category("Theft")]
        [Description("What someone who notices the hand in their pocket says, one of the lines separated by |. Empty for nothing.")]
        [DefaultValue("")]
        public string CaughtLines
        {
            get
            {
                return _CaughtLines;
            }

            set
            {
                _CaughtLines = value;
            }
        }

        #endregion
    }
}
