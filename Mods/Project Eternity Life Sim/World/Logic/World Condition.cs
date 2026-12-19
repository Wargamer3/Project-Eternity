using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The base of the conditions the Scripts plugins add to world logic. Each reads the logic's event context and continues
    // through one of its outputs with Logic.ExecuteFollowingScripts.
    public abstract class WorldCondition : MapCondition
    {
        protected readonly WorldLogic Logic;

        protected WorldCondition(WorldLogic Logic, string Name, string[] ArrayNameTrigger, string[] ArrayNameCondition)
            : base(140, 70, Name, ArrayNameTrigger, ArrayNameCondition)
        {
            this.Logic = Logic;
        }
    }
}
