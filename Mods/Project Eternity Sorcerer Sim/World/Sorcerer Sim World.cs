using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// The world of a game, with the sorcerer who plays it. A new game starts in the middle of its area named Start.
    /// </summary>
    public sealed class SorcererSimWorld : NavMapGameManager
    {
        private const string StartAreaName = "Start";

        private readonly Sorcerer PlayedSorcerer;

        public SorcererSimWorld(WorldSlot SelectedWorld, Sorcerer PlayedSorcerer)
            : base(SelectedWorld)
        {
            this.PlayedSorcerer = PlayedSorcerer;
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
        }

        public override void Unload()
        {
            PlayingSorcerers.Remove(PlayedSorcerer);
            base.Unload();
        }
    }
}
