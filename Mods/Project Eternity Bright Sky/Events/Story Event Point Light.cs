using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A point light of the event's map (_EOH_SYNC_FUNCP), moved by the script.
    /// </summary>
    public class StoryEventPointLight : StoryEventObject
    {
        private readonly GridMapPointLight Light;

        public StoryEventPointLight(GridMapPointLight Light)
        {
            this.Light = Light;
        }

        public override Vector3 GetPosition()
        {
            return Light.Position;
        }

        public override void SetPosition(Vector3 NewPosition)
        {
            Light.Position = NewPosition;
        }

        public override void SetShown(bool IsNowShown)
        {
            Light.IsShown = IsNowShown;
        }
    }
}
