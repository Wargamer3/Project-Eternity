using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// The world of a game, with the sorcerer who plays it. A new game starts in the middle of its area named Start.
    /// </summary>
    public sealed class SorcererSimWorld : NavMapGameManager
    {
        private const string StartAreaName = "Start";
        // Tall pale walls send light back into the shade, so cover takes away less of the sky's light than among houses and trees.
        private const float StoneSkyBlock = 0.3f;
        // The castle and its cliff are seen from all over the city, much farther than a Life Sim town.
        private const int FarTextureSize = 512;

        private readonly Sorcerer PlayedSorcerer;
        // What the player chose for Life Sim, given back when they leave.
        private readonly bool HadBakedLight;

        public SorcererSimWorld(WorldSlot SelectedWorld, Sorcerer PlayedSorcerer)
            : base(SelectedWorld)
        {
            this.PlayedSorcerer = PlayedSorcerer;
            // The light Life Sim bakes on its own is made for the rooms of a house. On a castle, its edge shows across the walls.
            HadBakedLight = PictureOptions.BakedLight;
            PictureOptions.BakedLight = false;
            TownTexture.Size = FarTextureSize;
        }

        // Puts the sorcerer in the world where they were last saved, or at the start of the world when they never were.
        public void EnterSorcerer()
        {
            PlayerOverseer SorcererPlayer = ListLocalPlayer[0];
            CharacterSave LastBody = null;
            foreach (CharacterSave SavedBody in CharacterSave.GetCharacters(CharacterSave.GetWorldName(WorldStream.Slot)))
            {
                if (SavedBody.Id == PlayedSorcerer.BodySaveId)
                {
                    LastBody = SavedBody;
                }
            }

            if (LastBody != null)
            {
                SorcererPlayer.ActionHolder.AddToPanelListAndSelect(new ActionPanelClaimCharacter(SorcererPlayer, this, SorcererPlayer.ActionHolder, LastBody));
            }
            else
            {
                Vector3 StartPosition;
                MapInfo StartChunk = ArenaGround.GetChunkAt(WorldStream.Slot.Logic.GetArea(StartAreaName).GetCenter(), out StartPosition);
                AwakeMap(StartChunk);
                // The cursor keeps its height in the middle, where the ground has it last.
                SorcererPlayer.Cursor.Place(StartChunk, CursorGround.From(StartPosition));
                SorcererPlayer.ActionHolder.AddToPanelListAndSelect(new ActionPanelClaimCharacter(SorcererPlayer, this, SorcererPlayer.ActionHolder, PlayedSorcerer.BodyTemplate, false));
            }

            SorcererPlayer.Session.View = CameraStyle.Orbit;
            PlayedSorcerer.Body = SorcererPlayer.Session.Controlled;
            PlayedSorcerer.Body.CharacterSaveId = PlayedSorcerer.BodySaveId;
            PlayingSorcerers.Add(PlayedSorcerer);
            LifeSimRenderResources.Get(GraphicsDevice).Shadows.SkyBlock = StoneSkyBlock;
            if (LastBody == null)
            {
                FaceNearestBoard();
                // The camera stood behind the body as it was when they took control of it.
                SorcererPlayer.ActionHolder.Remove(SorcererPlayer.ActionHolder.Last());
                SorcererPlayer.ControlCharacter(PlayedSorcerer.Body);
            }
        }

        // A new game starts looking toward the first board to play.
        private void FaceNearestBoard()
        {
            IniFile IniPlaces = BoardPlace.ReadPlaces(WorldStream.Slot.Folder);
            Vector3 BodyPosition = ArenaGround.GetWorldPosition(PlayedSorcerer.Body);
            string NearestBoardPath = BoardPlace.GetNearestBoardPath(IniPlaces, BodyPosition);
            if (NearestBoardPath != string.Empty)
            {
                Vector3 TowardBoard = new BoardPlace(IniPlaces, NearestBoardPath).Position - BodyPosition;
                PlayedSorcerer.Body.RotationMatrix = Matrix.CreateRotationY(MathF.Atan2(TowardBoard.X, TowardBoard.Y));
            }
        }

        // The board nearest to them is the one they are most likely to play first.
        public void PrepareNearestMatch()
        {
            string NearestBoardPath = BoardPlace.GetNearestBoardPath(BoardPlace.ReadPlaces(WorldStream.Slot.Folder), ArenaGround.GetWorldPosition(PlayedSorcerer.Body));
            if (NearestBoardPath != string.Empty)
            {
                PlayedSorcerer.PrepareMatch(NearestBoardPath);
            }
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);
            if (PlayedSorcerer.HasReadyMatch())
            {
                // The match shows the world from its first frame.
                TownMass.PrepareViewDepth(GraphicsDevice, null);
            }
        }

        public override void Unload()
        {
            PlayedSorcerer.DropReadyMatch();
            PlayingSorcerers.Remove(PlayedSorcerer);
            PictureOptions.BakedLight = HadBakedLight;
            TownTexture.Size = TownTexture.DefaultSize;
            LifeSimRenderResources.Get(GraphicsDevice).Shadows.SkyBlock = CharacterShadow.DefaultSkyBlock;
            base.Unload();
        }
    }
}
