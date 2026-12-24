namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The buttons pressed on one update of the village's building menu.
    /// </summary>
    public class VillageMenuPad
    {
        public bool IsUpPressed;
        public bool IsDownPressed;
        public bool IsLeftPressed;
        public bool IsRightPressed;
        public bool IsConfirmPressed;
        public bool IsCancelPressed;
        public bool IsSquarePressed;
        public bool IsTrianglePressed;
        public bool IsPageUpPressed;
        public bool IsPageDownPressed;

        public VillageMenuPad()
        {
        }

        /// <summary>
        /// MenuListSelectKeyCheck: a line up or down, or a whole board with the L and R buttons.
        /// </summary>
        public int GetLineStep(int PageSize)
        {
            int Step = 0;
            if (IsUpPressed)
            {
                --Step;
            }

            if (IsDownPressed)
            {
                ++Step;
            }

            if (IsPageUpPressed)
            {
                Step -= PageSize;
            }

            if (IsPageDownPressed)
            {
                Step += PageSize;
            }

            return Step;
        }

        /// <summary>
        /// One less or more with left and right, five with the L and R buttons.
        /// </summary>
        public int GetCountStep()
        {
            int Step = 0;
            if (IsLeftPressed)
            {
                --Step;
            }

            if (IsRightPressed)
            {
                ++Step;
            }

            if (IsPageUpPressed)
            {
                Step -= 5;
            }

            if (IsPageDownPressed)
            {
                Step += 5;
            }

            return Step;
        }
    }
}
