using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>A turn of a rotating model, such as a gear, that the Map Change Switch plays with the platforms.</summary>
    public class ModelRotation
    {
        public readonly BattleMapRotatingModel TurningModel;
        private readonly float StartYaw;
        private readonly float EndYaw;

        public ModelRotation(BattleMapRotatingModel TurningModel, float StartYaw, float EndYaw)
        {
            this.TurningModel = TurningModel;
            this.StartYaw = StartYaw;
            this.EndYaw = EndYaw;
        }

        public void SetProgress(float Progress)
        {
            TurningModel.Yaw = MathHelper.Lerp(StartYaw, EndYaw, Progress);
        }
    }
}
