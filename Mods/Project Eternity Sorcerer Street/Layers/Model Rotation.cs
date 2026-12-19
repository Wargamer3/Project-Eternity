using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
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
