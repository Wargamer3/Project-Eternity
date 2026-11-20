using System;
using System.Collections.Generic;
using FMOD;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public partial class NavMapGameManager
    {
        public void SetPlayerOne(PlayerOneDevices Choice)
        {
            PlayerOneChoice = Choice;
            SyncPlayers(true);
        }

        void SyncPlayers(bool Force)
        {
            bool[] ArrayConnected = new bool[4];
            for (int P = 0; P < 4; P++)
            {
                PadHelpers[P].Update();
                ArrayConnected[P] = PadHelpers[P].IsConnected;
            }

            bool Same = SeatsReady && PlayerOneChoice == SeenChoice;
            if (Same)
            {
                for (int C = 0; C < 4; C++)
                {
                    if (ArrayConnected[C] != SeenConnected[C])
                    {
                        Same = false;
                    }
                }
            }

            if (Same && !Force)
            {
                return;
            }

            SeatsReady = true;
            SeenChoice = PlayerOneChoice;
            for (int S = 0; S < 4; S++)
            {
                SeenConnected[S] = ArrayConnected[S];
            }

            List<List<LocalDevice>> ListResolved = LocalSeats.Resolve(PlayerOneChoice, ArrayConnected[0], ArrayConnected[1], ArrayConnected[2], ArrayConnected[3]);
            ListLocalPlayer.Clear();
            for (int R = 0; R < 4; R++)
            {
                if (ListResolved[R].Count == 0)
                {
                    if (Seats[R] != null && Seats[R].Session != null)
                    {
                        PartyMember Left = Home.Party.Leave(Seats[R].Session.Seat);
                        if (Left != null && Left.Body != null)
                        {
                            Left.Body.AI.AIControlled = true;
                            Left.Body.AI.RemoveControl();
                        }
                    }

                    Seats[R] = null;
                    continue;
                }

                bool Fresh = Seats[R] == null;
                if (Fresh)
                {
                    Seats[R] = new PlayerOverseer(this, RootMapContainer);
                }

                Seats[R].Session.Home = Home;
                Seats[R].Session.Seat = R;
                if (Fresh)
                {
                    Seats[R].OfferJoin();
                }

                Seats[R].Bind(ListResolved[R], PadHelpers);
                ListLocalPlayer.Add(Seats[R]);
            }

            Home.Party.Note(ListLocalPlayer.Count);
        }

        public void CreateNewCharacter(string CharacterName, Vector3 Position)
        {
        }

    }
}
