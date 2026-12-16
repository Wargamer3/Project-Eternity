using System.Collections.Generic;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>The rumble of the controllers of the players a group spell hits.</summary>
    public sealed class SpellGroupControllerRumble
    {
        private readonly List<int> ListRumbleController;
        private bool Started;
        private int RumbleStep;

        public SpellGroupControllerRumble(List<int> ListRumbleController)
        {
            this.ListRumbleController = ListRumbleController;
        }

        public void SetStep(int Step)
        {
            if (Started && Step == RumbleStep)
            {
                return;
            }

            Started = true;
            RumbleStep = Step;
            foreach (int ControllerIndex in ListRumbleController)
            {
                BoardRumble.SetController(ControllerIndex, Step);
            }
        }

        public void Stop()
        {
            if (Started && RumbleStep < BoardRumble.EndStep)
            {
                SetStep(BoardRumble.EndStep);
            }
        }
    }
}
