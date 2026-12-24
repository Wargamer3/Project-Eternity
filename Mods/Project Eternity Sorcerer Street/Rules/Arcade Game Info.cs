using System.IO;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Story matches played again without their scenes.
    /// </summary>
    public class ArcadeGameInfo : GameModeInfo
    {
        public const string ModeName = "Arcade";
        public const string ModeDescription = "Matches of the story without the scenes: the chapters already won, and rematches on their boards.";

        public ArcadeGameInfo(bool IsUnlocked, Texture2D sprPreview)
            : base(ModeName, ModeDescription, CategoryPVE, IsUnlocked, sprPreview)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        public override void Load(BinaryReader BR)
        {
        }

        public override IGameRule GetRule(BattleMap Map)
        {
            return new CampaignGameRule(ModeName, (SorcererStreetMap)Map);
        }

        public override void OnBotChanged(RoomInformations Room)
        {
            Room.MaxNumberOfBots = 0;
        }

        public override GameModeInfo Copy()
        {
            return new ArcadeGameInfo(IsUnlocked, sprPreview);
        }
    }
}
