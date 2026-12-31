using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a player asks of its character this frame in an action fight.
    public sealed class ActionInput
    {
        private const int NoShortcut = -1;

        // Where it moves, X to the right and Y away from the camera, each from -1 to 1.
        public Vector2 Move;
        // How far the pad turns the camera, each from -1 to 1.
        public Vector2 Look;
        public bool Sprints;
        public bool Attacks;
        public bool Guards;
        public bool Dodges;
        public bool SwitchesTarget;
        // The player goes on with another character of its group: 1 for the next one, -1 for the one before, 0 for none.
        public int CharacterStep;
        // What it calls out to the other characters of its group.
        public ActionOrders.Orders PartyOrder;
        // The shortcut it uses, from 0. NoShortcut without one.
        public int Shortcut;
        public bool OpensShortcuts;
        public bool TakesStairs;
        // The wheel of the shortcuts.
        public readonly WheelInput Wheel;

        public ActionInput()
        {
            Shortcut = NoShortcut;
            Wheel = new WheelInput();
        }

        public bool UsesShortcut()
        {
            return Shortcut != NoShortcut;
        }

        public void ForgetShortcut()
        {
            Shortcut = NoShortcut;
        }
    }
}
