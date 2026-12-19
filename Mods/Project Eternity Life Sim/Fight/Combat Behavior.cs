using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A behavior the AI may pick for its turn in an overworld encounter. Its plan is a list of steps that each use one turn action.
    /// </summary>
    public abstract class OverworldCombatBehavior : LifeSimBehavior
    {
        protected OverworldCombatBehavior(string Name)
            : base("Fight", Name)
        {
            ActionCost = 1;
        }
    }
}
