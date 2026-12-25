namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A way to open a closed gate of a dungeon floor built in the world, the one the activation context targets.
    /// </summary>
    public abstract class DungeonGateEffect : DungeonFurnitureEffect
    {
        protected DungeonGateEffect(string EffectTypeName)
            : base(EffectTypeName, DungeonGate.ArrayFurnitureName)
        {
        }

        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            return base.CanActivate(ActionToExecute) && !GetLock().IsOpen;
        }

        protected DungeonPlace GetPlace()
        {
            return WorldStream.DungeonPlaces.GetGroupOf(Params.ActivationContext.User).Place;
        }

        protected DungeonLock GetLock()
        {
            return GetPlace().GetLock(Params.ActivationContext.TargetObject.Furniture);
        }
    }
}
