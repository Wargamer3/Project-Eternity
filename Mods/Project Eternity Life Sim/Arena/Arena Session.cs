using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An Outpost match played in the loaded world. Local players join it once they control a character, then bots fill every
    // team to TeamSize. Bodies that join or come back to life are put in their team's base, and each hatched egg becomes a
    // guardian creature in its outpost. Local players wear the class chosen at launch and bots take the classes in turn.
    public sealed class ArenaSession
    {
        public const string StartingWeaponName = "Sword";
        public const string GuardianCreatureName = "Goblin Guard";
        public const string BotProfileName = "Arena";

        public readonly ArenaMatch Match;
        private readonly ArenaWeapon StartingWeapon;
        private readonly ArenaCreature GuardianCreature;
        private readonly ArenaWeapon GuardianWeapon;
        private readonly BestiaryEntry GuardianBody;
        private readonly CharacterAIProfile BotProfile;
        private readonly List<string> ListBotTemplate;
        private readonly List<ArenaClass> ListClass;
        // What the teams can buy, from Content/Life Sim/Arena Deployables, in name order.
        public readonly List<ArenaDeployable> ListDeployable;
        public readonly int TeamSize;
        // The class local players wear, relative to Content/Life Sim/Arena Classes. Empty when they wear none.
        public readonly string PlayerClassName;
        private bool BotsAdded;

        public ArenaSession(List<WorldArea> ListArea, int TeamSize, string PlayerClassName)
        {
            this.TeamSize = TeamSize;
            this.PlayerClassName = PlayerClassName;
            BotsAdded = false;
            Match = new ArenaMatch(ListArea);
            BotProfile = new CharacterAIProfile(BotProfileName);
            BotProfile.LoadBehaviorSets();
            ListBotTemplate = new List<string>();
            foreach (string TemplatePath in Directory.GetFiles(Path.Combine("Content", "Life Sim", "Characters"), "*.pec"))
            {
                ListBotTemplate.Add(Path.GetFileNameWithoutExtension(TemplatePath));
            }

            ListBotTemplate.Sort(StringComparer.OrdinalIgnoreCase);
            ListClass = new List<ArenaClass>();
            foreach (string ClassName in GetClassNames())
            {
                ArenaClass LoadedClass = new ArenaClass(ClassName);
                LoadedClass.LoadTraits();
                ListClass.Add(LoadedClass);
            }

            ListDeployable = new List<ArenaDeployable>();
            foreach (string DeployableName in ArenaDeployable.GetNames())
            {
                ListDeployable.Add(new ArenaDeployable(DeployableName));
            }

            StartingWeapon = new ArenaWeapon(StartingWeaponName);
            GuardianCreature = new ArenaCreature(GuardianCreatureName);
            GuardianWeapon = new ArenaWeapon(GuardianCreature.WeaponName);
            GuardianBody = new BestiaryEntry(GuardianCreature.BestiaryEntry);
        }

        public void Update(NavMapGameManager Manager, double Seconds)
        {
            JoinLocalPlayers(Manager);
            if (!BotsAdded && Match.Fight.ListFighter.Count > 0)
            {
                AddBots(Manager);
                BotsAdded = true;
            }

            Match.Update(Seconds);
            foreach (ArenaFighter ActiveFighter in Match.ListFighterToPlace)
            {
                PlaceInWorld(Manager, ActiveFighter.Character, Match.GetSpawnPoint(ActiveFighter));
            }

            Match.ListFighterToPlace.Clear();
            foreach (ArenaOutpost ActiveOutpost in Match.ListOutpostToHatch)
            {
                Hatch(Manager, ActiveOutpost);
            }

            Match.ListOutpostToHatch.Clear();
        }

        private void JoinLocalPlayers(NavMapGameManager Manager)
        {
            foreach (PlayerOverseer LocalPlayer in Manager.ListLocalPlayer)
            {
                if (LocalPlayer.Session == null || LocalPlayer.Session.Controlled == null || Match.Fight.IsFighting(LocalPlayer.Session.Controlled))
                {
                    continue;
                }

                ArenaFighter PlayerFighter = Match.Join(LocalPlayer.Session.Controlled, Match.GetSmallestTeam(), StartingWeapon);
                LocalPlayer.Session.View = CameraStyle.Orbit;
                foreach (ArenaClass ActiveClass in ListClass)
                {
                    if (ActiveClass.RelativePath == PlayerClassName)
                    {
                        Wear(PlayerFighter, ActiveClass, Manager.Content);
                    }
                }
            }
        }

        // The classes in Content/Life Sim/Arena Classes, relative to it without their extension, in name order.
        public static List<string> GetClassNames()
        {
            List<string> ListClassName = new List<string>();
            foreach (string ClassPath in Directory.GetFiles(ArenaClass.ContentFolder, "*" + ArenaClass.FileExtension))
            {
                ListClassName.Add(Path.GetFileNameWithoutExtension(ClassPath));
            }

            ListClassName.Sort(StringComparer.OrdinalIgnoreCase);
            return ListClassName;
        }

        public bool HasDeployables()
        {
            return ListDeployable.Count > 0;
        }

        public ArenaDeployable GetSelectedDeployable(ArenaFighter Placer)
        {
            return ListDeployable[Placer.SelectedDeployable % ListDeployable.Count];
        }

        public void SelectNextDeployable(ArenaFighter Placer)
        {
            Placer.SelectedDeployable = (Placer.SelectedDeployable + 1) % ListDeployable.Count;
        }

        // Puts the costume on the fighter: the passive bonuses of its traits, its model, and its own copy of each active ability.
        public static void Wear(ArenaFighter Wearer, ArenaClass Costume, ContentManager Content)
        {
            PlayerCharacter Body = Wearer.Character;
            Body.Costume = Costume;
            Body.RefreshPassiveBonuses();
            if (Costume.HasModel() && GameScreen.GraphicsDevice != null)
            {
                Body.Animation.LoadBody(GameScreen.GraphicsDevice, Costume.GetModelFile());
            }

            Wearer.ListAbility.Clear();
            foreach (ArenaClassAbility ClassAbility in Costume.Abilities)
            {
                Wearer.ListAbility.Add(new ArenaAbility(new CharacterCapability(ClassAbility.CapabilityPath, Content), ClassAbility.CooldownSeconds));
            }
        }

        // Every team gets bots until it has TeamSize fighters. They live by the Arena AI profile and swing on their own.
        private void AddBots(NavMapGameManager Manager)
        {
            int BotNumber = 0;
            foreach (ArenaTeam ActiveTeam in Match.ListTeam)
            {
                while (ActiveTeam.ListFighter.Count < TeamSize)
                {
                    string Template = ListBotTemplate[BotNumber % ListBotTemplate.Count];
                    BotNumber++;
                    Vector3 Feet;
                    MapInfo Chunk = ArenaGround.GetChunkAt(ActiveTeam.Base.GetCenter(), out Feet);
                    Manager.AwakeMap(Chunk);
                    PlayerCharacter Bot = new PlayerCharacter(Template, Manager.Content, Manager, Chunk);
                    Bot.Name = Template + " " + BotNumber;
                    Bot.AI.AIControlled = true;
                    Bot.AI.AIProfilePath = BotProfileName;
                    Bot.AI.AIProfile = BotProfile;
                    Bot.Movement.Body.CanJump = true;
                    Bot.Movement.Body.CanWallRun = true;
                    Chunk.Adopt(Bot);
                    Bot.Movement.SetPosition(Feet);
                    Bot.AI.SeedBelief();
                    Bot.Init();
                    ArenaFighter BotFighter = Match.Join(Bot, ActiveTeam, StartingWeapon);
                    BotFighter.SwingsOnItsOwn = true;
                    if (ListClass.Count > 0)
                    {
                        Wear(BotFighter, ListClass[(BotNumber - 1) % ListClass.Count], Manager.Content);
                    }
                }
            }
        }

        // The creature of the egg stands in the middle of the outpost. The body of the guardian killed there before is taken away.
        private void Hatch(NavMapGameManager Manager, ArenaOutpost Outpost)
        {
            if (Outpost.FallenGuardian != null)
            {
                RemoveFromWorld(Outpost.FallenGuardian);
                Outpost.FallenGuardian = null;
            }

            Vector3 Feet;
            MapInfo Chunk = ArenaGround.GetChunkAt(Outpost.Area.GetCenter(), out Feet);
            Manager.AwakeMap(Chunk);
            PlayerCharacter Body = new PlayerCharacter(GuardianBody, Manager.Content, Manager, Chunk);
            Body.Name = GuardianCreature.Name;
            Body.AI.AIControlled = false;
            Body.Movement.Body.CanJump = true;
            Chunk.Adopt(Body);
            Body.Movement.SetPosition(Feet);
            Body.AI.SeedBelief();
            Body.Init();
            Match.AddGuardian(Outpost, Body, GuardianWeapon, GuardianCreature.HitPoints);
        }

        // Leaving the chunk is not enough: a body still in the physics world keeps moving and gets adopted again.
        private static void RemoveFromWorld(PlayerCharacter Body)
        {
            if (Body.Movement.ResidentChunk != null)
            {
                Body.Movement.ResidentChunk.Drop(Body);
            }

            if (Body.Movement.BodyPhysics != null)
            {
                Body.Movement.BodyPhysics.Release(Body);
            }
        }

        // Moves the body to the world point, standing on the ground of its chunk, with nothing left from what it was doing.
        private static void PlaceInWorld(NavMapGameManager Manager, PlayerCharacter Body, Vector2 WorldPoint)
        {
            Vector3 Feet;
            MapInfo Chunk = ArenaGround.GetChunkAt(WorldPoint, out Feet);
            Manager.AwakeMap(Chunk);
            while (Body.Orders.TopObjective() != null)
            {
                Body.Orders.PopTopObjective();
            }

            if (Body.Movement.Seating.Active)
            {
                Body.Movement.Seating.Cancel(Body);
            }

            Body.Orders.ReleaseFurnitureReservations();
            Chunk.Adopt(Body);
            Body.Movement.SetPosition(Feet);
            foreach (PlayerOverseer LocalPlayer in Manager.ListLocalPlayer)
            {
                if (LocalPlayer.Session != null && LocalPlayer.Session.Controlled == Body)
                {
                    LocalPlayer.Cursor.Place(Chunk, Feet);
                }
            }
        }
    }
}
