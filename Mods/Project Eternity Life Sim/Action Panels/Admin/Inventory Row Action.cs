namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a button of the inspector's inventory page does, and the gear it does it to.
    public sealed class InventoryRowAction
    {
        public enum Actions { ToggleWorn, AddOne, RemoveOne, RemoveItem, WieldWeapon, RemoveWeapon, RemoveArmor, RemoveShield, AddCoins, RemoveCoins, BrowseGear }

        public const int CoinStep = 100;

        public readonly Actions Action;
        public readonly Item TargetItem;
        public readonly Weapon TargetWeapon;

        public InventoryRowAction(Actions Action, Item TargetItem, Weapon TargetWeapon)
        {
            this.Action = Action;
            this.TargetItem = TargetItem;
            this.TargetWeapon = TargetWeapon;
        }

        public string Apply(PlayerCharacter Who)
        {
            switch (Action)
            {
                case Actions.ToggleWorn:
                    return InventoryEditing.ToggleWornItem(Who, TargetItem);

                case Actions.AddOne:
                    return InventoryEditing.ChangeItemCount(Who, TargetItem, 1);

                case Actions.RemoveOne:
                    return InventoryEditing.ChangeItemCount(Who, TargetItem, -1);

                case Actions.RemoveItem:
                    return InventoryEditing.RemoveItem(Who, TargetItem);

                case Actions.WieldWeapon:
                    return InventoryEditing.MakePrimaryWeapon(Who, TargetWeapon);

                case Actions.RemoveWeapon:
                    return InventoryEditing.RemoveWeapon(Who, TargetWeapon);

                case Actions.RemoveArmor:
                    return InventoryEditing.RemoveArmor(Who);

                case Actions.RemoveShield:
                    return InventoryEditing.RemoveShield(Who);

                case Actions.AddCoins:
                    return InventoryEditing.ChangeCoins(Who, CoinStep);

                case Actions.RemoveCoins:
                    return InventoryEditing.ChangeCoins(Who, -CoinStep);

                default:
                    return "";
            }
        }
    }
}
