namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a defeat in a dungeon leaves of a character: alive, at 1 Hit Point, with everything it carried.
    public static class DungeonRecovery
    {
        public static void Recover(PlayerCharacter Character)
        {
            Character.Combat.Dead = false;
            FightRoll.RecoverFromDying(Character);
            Character.Combat.DyingValue = 0;
            Character.Combat.DyingRecoveryRemaining = 0d;
            Character.Combat.KnockedOut = false;
            Character.CurrentHP = 1;
            Character.Combat.TempHP = 0;
            Character.Combat.ClearPersistentDamage();
            Character.RealTimeAction.RecoveryRemaining = 0d;
            Character.Combat.Grabbed = false;
            Character.Combat.Prone = false;
            Character.Orders.RecoverFromIncapacitation();
            Character.Logs.AddLog("Party defeated. Rescued to the surface at 1 HP; equipment, loot and spent spell slots are unchanged.");
        }
    }
}
