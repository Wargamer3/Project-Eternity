using System;
using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class ActionPanelJoinParty : ActionPanelLifeSimPlayer
    {
        public ActionPanelJoinParty(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice)
            : base("JoinParty", Owner, MapManager, ListActionMenuChoice, true)
        {
        }

        public override void OnSelect()
        {
            ListNextChoice.Clear();
            DungeonParty Party = MapManager.Home.Party;
            JoinKind Kind = DungeonParty.Kind(Party.Started, false, Party.Uncontrolled());
            if (Kind == JoinKind.PickNew)
            {
                foreach (CharacterSave SavedCharacter in CharacterSave.GetCharacters(CharacterSave.GetWorldName(WorldStream.Slot)))
                {
                    AddChoiceToCurrentPanel(new ActionPanelClaimCharacter(Owner, MapManager, ListActionMenuChoice, SavedCharacter));
                }
                int Added = 0;
                try
                {
                    string[] ArrayFiles = Directory.GetFiles("Content/Life Sim/Characters/", "*.pec");
                    for (int F = 0; F < ArrayFiles.Length; F++)
                    {
                        string File = Path.GetFileNameWithoutExtension(ArrayFiles[F]);
                        AddChoiceToCurrentPanel(new ActionPanelClaimCharacter(Owner, MapManager, ListActionMenuChoice, File, false));
                        Added++;
                    }
                }
                catch (Exception)
                {
                    Added = 0;
                }

                if (Added == 0)
                {
                    AddChoiceToCurrentPanel(new ActionPanelClaimCharacter(Owner, MapManager, ListActionMenuChoice, "Wanderer", false));
                }
            }
            else if (Kind == JoinKind.TakeExisting)
            {
                for (int R = 0; R < Party.Roster.Count; R++)
                {
                    PartyMember Who = Party.Roster[R];
                    if (Who.Seat < 0)
                    {
                        AddChoiceToCurrentPanel(new ActionPanelClaimCharacter(Owner, MapManager, ListActionMenuChoice, Who.Id, true));
                    }
                }
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (NavigateThroughNextChoices(MapManager.sndSelection))
            {
            }
            else if (ConfirmNextChoices(MapManager.sndConfirm))
            {
            }
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelJoinParty(Owner, MapManager, ListActionMenuChoice);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            string Line;
            if (MapManager.Home.Party.Started)
            {
                Line = "Choose someone already here";
            }
            else
            {
                Line = "Choose your character";
            }
            if (MapManager.Home.Party.Started && MapManager.Home.Party.Uncontrolled() == 0)
            {
                Line = "Wait for a free character";
            }

            TextHelper.DrawText(g, Line, new Vector2(40, 48), Color.White);
            DrawNextChoice(g);
        }

        public override string ToString()
        {
            return "Join";
        }
    }

    public class ActionPanelClaimCharacter : ActionPanelLifeSimPlayer
    {
        readonly string Key;
        readonly bool Existing;
        readonly CharacterSave Save;
        readonly TownPerson Resident;

        public ActionPanelClaimCharacter(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, string Key, bool Existing)
            : this(Owner, MapManager, ListActionMenuChoice, Key, Existing, null)
        {
        }

        internal ActionPanelClaimCharacter(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, CharacterSave Save)
            : this(Owner, MapManager, ListActionMenuChoice, Save.Name, false, Save)
        {
        }

        internal ActionPanelClaimCharacter(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, TownPerson Resident)
            : this(Owner, MapManager, ListActionMenuChoice, Resident.Name, false, null)
        {
            this.Resident = Resident;
        }

        private ActionPanelClaimCharacter(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, string Key, bool Existing, CharacterSave Save)
            : base("ClaimCharacter", Owner, MapManager, ListActionMenuChoice, true)
        {
            this.Key = Key;
            this.Existing = Existing;
            this.Save = Save;
        }

        public override void OnSelect()
        {
            PlayerCharacter Who;
            if (Save != null)
            {
                Who = LoadSavedCharacter();
                if (Who == null)
                {
                    RemoveFromPanelList(this);
                    return;
                }
            }
            else if (Resident != null)
            {
                Who = TownLife.BodyForPlacement(MapManager, Resident);
                if (Who != null)
                {
                    FinishClaim(Who);
                }
            }
            else if (Existing)
            {
                Who = TakeExisting();
            }
            else
            {
                Who = PickNew();
            }
            MapManager.Home.Party.Note(MapManager.ListLocalPlayer.Count);
            RemoveAllSubActionPanels();
            if (Who != null)
            {
                Owner.ControlCharacter(Who);
            }
        }

        PlayerCharacter PickNew()
        {
            PlayerCharacter Who;
            MapInfo Here = Owner.Cursor.CurrentMapInfo;
            if (Key != "Wanderer")
            {
                if (MapManager.Content == null)
                {
                    throw new InvalidOperationException("Character selection requires a content manager.");
                }
                Who = new PlayerCharacter(Key, MapManager.Content, MapManager, Here);
            }
            else
            {
                Who = Spellcast.Unlisted(Key);
                if (GameScreen.GraphicsDevice != null)
                {
                    Who.Animation.LoadSelectedBodyModel(GameScreen.GraphicsDevice);
                }
                if (Who.SharedMapContex != null)
                {
                    Who.SharedMapContex.RootMapContainer = MapManager;
                    Who.SharedMapContex.CurrentMapInfo = Here;
                }
            }
            Who.Combat.Side = SkirmishSide.Hero;

            LifeSimMap Map;
            if (Here == null || Here.MapMapContainer == null)
            {
                Map = null;
            }
            else
            {
                Map = Here.MapMapContainer.ActiveMap as LifeSimMap;
            }
            Vector3 Spot = CursorGround.From(Owner.Cursor.LocalPosition);
            if (Here != null && Here.Heights != null)
            {
                Spot.Z = HeightField.Stand(Here, Spot.X, Spot.Y);
            }
            else
            {
                Spot.Z += 1f;
            }

            if (Map != null)
            {
                Map.SpawnCharacter(Who, 0, Spot);
            }
            else if (Here != null)
            {
                Who.Movement.SetPosition(Spot);
                Who.Movement.Body.CanJump = true;
                Who.Movement.Body.CanWallRun = true;
                Who.AI.SeedBelief();
                Who.Init();
                Here.Adopt(Who);
            }

            FinishClaim(Who);
            return Who;
        }

        private PlayerCharacter LoadSavedCharacter()
        {
            WorldSlot Slot = WorldStream.Slot;
            if (Save.World != CharacterSave.GetWorldName(Slot) || !Slot.Holds(Save.ChunkX, Save.ChunkZ))
            {
                Owner.ReportCharacterSave("The saved location is unavailable in this world.");
                return null;
            }

            foreach (PartyMember PartyCharacter in MapManager.Home.Party.Roster)
            {
                if (PartyCharacter.Body != null && PartyCharacter.Body.CharacterSaveId == Save.Id)
                {
                    Owner.ReportCharacterSave("That character is already in the party.");
                    return null;
                }
            }

            PlayerCharacter Who = Save.Load(MapManager, MapManager.Content, out string Message);
            if (Who == null)
            {
                Owner.ReportCharacterSave(Message);
                return null;
            }
            if (!TownLife.AttachSavedCharacter(MapManager, Who))
            {
                Owner.ReportCharacterSave("That character is already in use.");
                return null;
            }
            MapInfo Here = WorldStream.ChunkAt(Save.ChunkX, Save.ChunkZ, true);
            MapManager.AwakeMap(Here);
            LifeSimMap Map = null;
            if (Here.MapMapContainer != null)
            {
                Map = Here.MapMapContainer.ActiveMap as LifeSimMap;
            }
            if (Map != null)
            {
                Map.PlaceCharacter(Who, Save.Position);
            }
            else
            {
                Here.Adopt(Who);
                Who.Movement.Body.CanJump = true;
                Who.Movement.Body.CanWallRun = true;
            }
            Who.AI.SeedBelief();
            Owner.Cursor.Place(Here, Save.Position);
            FinishClaim(Who);
            Owner.ReportCharacterSave("Loaded " + Who.Name + ".");
            return Who;
        }

        private void FinishClaim(PlayerCharacter Who)
        {
            string Id = Who.Name + "#" + Owner.Session.Seat;
            Who.PartyId = Id;
            TownLife.FileStanding(Who);

            Who.AI.AIControlled = false;
            PartyMember Member = MapManager.Home.Party.Pick(Owner.Session.Seat, Id, Who.Name);
            if (Member != null)
            {
                Member.Body = Who;
                Owner.Session.PartyId = Id;
                Owner.Session.LifeSelection = Who;
            }

        }

        PlayerCharacter TakeExisting()
        {
            if (!MapManager.Home.Party.LateJoin(Owner.Session.Seat, Key))
            {
                return null;
            }

            PartyMember Member = MapManager.Home.Party.Find(Key);
            Owner.Session.PartyId = Key;
            if (Member == null || Member.Body == null)
            {
                return null;
            }

            Member.Body.PartyId = Key;
            Owner.Session.LifeSelection = Member.Body;
            return Member.Body;
        }

        public override void DoUpdate(GameTime gameTime)
        {
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelClaimCharacter(Owner, MapManager, ListActionMenuChoice, Key, Existing, Save);
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }

        public override string ToString()
        {
            if (Save != null)
            {
                return "Load " + Save.Name;
            }
            return Key;
        }
    }
}
