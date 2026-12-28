using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// The part of the world a board covers during its match. Whoever stands there is not seen until the board is gone.
    /// </summary>
    public sealed class ClearedBoard
    {
        private readonly List<PlayerCharacter> ListHiddenCharacter;

        // BoardSize: in tiles.
        public ClearedBoard(NavMapGameManager MapManager, BoardPlace Place, Point BoardSize)
        {
            ListHiddenCharacter = new List<PlayerCharacter>();
            foreach (MapInfo AwakeChunk in MapManager.UpdatedMaps)
            {
                foreach (PlayerCharacter Bystander in AwakeChunk.People)
                {
                    if (!Bystander.Life.Away.Busy && Place.Covers(ArenaGround.GetWorldPosition(Bystander), BoardSize))
                    {
                        ListHiddenCharacter.Add(Bystander);
                        // Life Sim draws neither the body nor the shadow of someone who is away.
                        Bystander.Life.Away.Busy = true;
                    }
                }
            }
        }

        public void ShowEveryone()
        {
            foreach (PlayerCharacter HiddenCharacter in ListHiddenCharacter)
            {
                HiddenCharacter.Life.Away.Busy = false;
            }

            ListHiddenCharacter.Clear();
        }
    }
}
