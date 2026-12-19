using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The base of the actions the Scripts plugins add to world logic. Each acts on the world, then continues through its output.
    public abstract class WorldTrigger : MapTrigger
    {
        protected readonly WorldLogic Logic;

        protected WorldTrigger(WorldLogic Logic, string Name, string[] ArrayNameTrigger, string[] ArrayNameCondition)
            : base(140, 70, Name, ArrayNameTrigger, ArrayNameCondition)
        {
            this.Logic = Logic;
        }
    }
}
