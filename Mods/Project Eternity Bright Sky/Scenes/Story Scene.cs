using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A scene of the scene editor played in place of what a program of Dark Cloud 2's scripts shows from _INIT_DRAMA_SCENE on. Its file stands in
    /// Content/Scenes/Bright Sky 2, in the folder of its script, and starts with its place among the scenes of the script: "g02/5 e302 Balance Valley.pes" for the
    /// fifth of g02. Once it is over the script goes on as when the player skips its own scene. The world draws the map and the
    /// characters the scene asks for by their World Name (StorySceneCharacter); the scene brings its camera, sounds, fades and dialogues. An opacity key for
    /// "Max.hat" hides that part of the character at 0 and shows it again above; one for "Max.Face 2" plays a texture animation of the character at 100, stops it
    /// at 0, and at 50 plays it only while a line is spoken or written, for the mouth of the one who speaks. One for "Dissolve 40" dissolves the last picture
    /// into the scene for 40 frames; those of the light are StorySceneLight's. "Max.Main Weapon" puts the weapon Max carries in his hand, "Max.Sub Weapon" the other,
    /// and "Max.Spin wheel 0 90 0" turns that part of him by so many degrees a second.
    /// </summary>
    public class StoryScene
    {
        public const string ScenesFolder = "Scenes/Bright Sky 2/";
        private const char NumberEnd = ' ';
        private const string DissolveName = "Dissolve ";

        /// <summary>
        /// The frames of a scene in a tick of the game.
        /// </summary>
        private const int FramesPerTick = 2;
        private const int NoFrame = -1;

        private readonly IStorySceneWorld World;
        private CinematicPlayback Playback;
        private SceneButtonReader ButtonReader;

        /// <summary>
        /// The characters the game lends to the scene, by their World Names and by the names the scene gives them.
        /// </summary>
        private readonly Dictionary<string, StorySceneCharacter> DicCharacter;
        private readonly Dictionary<string, StorySceneCharacter> DicCharacterByModelName;

        /// <summary>
        /// The parts of the map the game lends to the scene, by their World Names.
        /// </summary>
        private readonly Dictionary<string, StoryScenePart> DicPart;
        private readonly Dictionary<string, StorySceneEffect> DicEffect;

        /// <summary>
        /// All of them but the effects, by the names the scene gives them.
        /// </summary>
        private readonly Dictionary<string, StoryEventObject> DicObjectByModelName;
        private readonly StorySceneMusic Music;
        private readonly StorySceneLight Light;
        private readonly StorySceneWaves Waves;
        private readonly StorySceneRain Rain;

        /// <summary>
        /// Who the game draws: the same, as it knows them.
        /// </summary>
        public readonly List<StoryEventCharacter> ListLentCharacter;

        /// <summary>
        /// The scene the cues were read from: an answer goes on with another one.
        /// </summary>
        private CinematicScene ReadRoute;
        private readonly List<SceneShadow> ListShadowCue;
        private readonly List<SceneOpacity> ListPartCue;
        public const string MainWeaponName = "Main Weapon";
        public const string SubWeaponName = "Sub Weapon";
        private const string SpinName = "Spin ";
        private const float FramesPerSecond = 60f;

        /// <summary>
        /// The pictures that dissolve, and the frame of the scene they were done up to.
        /// </summary>
        private readonly List<SceneOpacity> ListDissolveCue;
        private int DissolveFrame;
        private readonly EditedSceneFaces Faces;
        private readonly EditedScenePageClock PageClock;

        public StoryScene(IStorySceneWorld World, ActionMusic GameMusic)
        {
            this.World = World;
            Music = new StorySceneMusic(GameMusic);
            Light = new StorySceneLight(World);
            Waves = new StorySceneWaves(World);
            Rain = new StorySceneRain(World);
            DicPart = new Dictionary<string, StoryScenePart>();
            DicEffect = new Dictionary<string, StorySceneEffect>();
            DicObjectByModelName = new Dictionary<string, StoryEventObject>();
            Playback = null;
            DicCharacter = new Dictionary<string, StorySceneCharacter>();
            DicCharacterByModelName = new Dictionary<string, StorySceneCharacter>();
            ListLentCharacter = new List<StoryEventCharacter>();
            ReadRoute = null;
            ListShadowCue = new List<SceneShadow>();
            ListPartCue = new List<SceneOpacity>();
            ListDissolveCue = new List<SceneOpacity>();
            DissolveFrame = NoFrame;
            Faces = new EditedSceneFaces();
            PageClock = new EditedScenePageClock();
        }

        public bool IsPlaying
        {
            get
            {
                return Playback != null;
            }
        }

        public bool IsFinished
        {
            get
            {
                return Playback.Finished;
            }
        }

        public int Frame
        {
            get
            {
                return Playback.Frame;
            }
        }

        /// <summary>
        /// The scene file that replaces a scene of a script, by its place there from 1, or an empty text.
        /// </summary>
        public static string FindScene(string ScriptName, int SceneNumber)
        {
            string Folder = EditedScene.ContentFolder + ScenesFolder + ScriptName;
            if (!Directory.Exists(Folder))
            {
                return string.Empty;
            }

            foreach (string ScenePath in Directory.GetFiles(Folder, "*" + EditedScene.SceneExtension))
            {
                if (Path.GetFileNameWithoutExtension(ScenePath).Split(NumberEnd)[0] == SceneNumber.ToString())
                {
                    return ScenePath;
                }
            }

            return string.Empty;
        }

        /// <summary>
        /// Loads a scene and shows its first frame. Returns what keeps it from playing, or an empty text: a character the game does not have.
        /// </summary>
        public string Start(string ScenePath, GraphicsDevice Device, ContentManager Content)
        {
            CinematicScene Scene = new CinematicScene(ScenePath);
            DicCharacter.Clear();
            DicCharacterByModelName.Clear();
            DicPart.Clear();
            DicEffect.Clear();
            DicObjectByModelName.Clear();
            ListLentCharacter.Clear();
            foreach (SceneWorldModel WorldModel in Scene.ListWorldModel)
            {
                if (WorldModel.WorldName.Length == 0)
                {
                    continue;
                }

                if (WorldModel.WorldName.StartsWith(StorySceneEffect.NameStart, StringComparison.Ordinal))
                {
                    DicEffect[WorldModel.WorldName] = new StorySceneEffect(World, WorldModel.WorldName);
                    continue;
                }

                if (WorldModel.WorldName.StartsWith(StoryScenePart.NameStart, StringComparison.Ordinal)
                    || WorldModel.WorldName.StartsWith(StoryScenePart.LampNameStart, StringComparison.Ordinal))
                {
                    if (!AddPart(WorldModel.WorldName))
                    {
                        return ScenePath + " asks the game for the map part " + WorldModel.WorldName;
                    }

                    DicObjectByModelName[WorldModel.Name] = DicPart[WorldModel.WorldName].MovedObject;
                    continue;
                }

                if (!DicCharacter.ContainsKey(WorldModel.WorldName))
                {
                    StoryEventCharacter NewCharacter = World.CreateSceneCharacter(GetPackName(WorldModel.WorldName));
                    if (NewCharacter == null)
                    {
                        return ScenePath + " asks the game for the character " + WorldModel.WorldName;
                    }

                    DicCharacter.Add(WorldModel.WorldName, new StorySceneCharacter(NewCharacter));
                    ListLentCharacter.Add(NewCharacter);
                }

                DicCharacterByModelName[WorldModel.Name] = DicCharacter[WorldModel.WorldName];
                DicObjectByModelName[WorldModel.Name] = DicCharacter[WorldModel.WorldName].Character;
            }

            foreach (string WorldName in DicCharacter.Keys)
            {
                string Warning = HoldCharacter(WorldName);
                if (Warning.Length > 0)
                {
                    return ScenePath + Warning;
                }
            }

            World.ClearSceneEffects();
            Music.TakeCues(Scene);
            Light.Restart();
            Rain.Restart();
            Playback = new CinematicPlayback(Scene, Device, Content, string.Empty, string.Empty, string.Empty, World);
            ButtonReader = new SceneButtonReader();
            Playback.PlayFrom(0);
            PageClock.Restart();
            DissolveFrame = NoFrame;
            ReadCues(Playback.PlayingRoute);
            Music.PlayTo(Playback.Frame);
            Light.StepTo(Playback.Frame);
            return string.Empty;
        }

        private bool AddPart(string WorldName)
        {
            if (DicPart.ContainsKey(WorldName))
            {
                return true;
            }

            StoryScenePart NewPart = World.CreateScenePart(WorldName);
            if (NewPart == null)
            {
                return false;
            }

            DicPart.Add(WorldName, NewPart);
            return true;
        }

        /// <summary>
        /// The character whose World Name starts with that name, such as Max, or null when the scene does not show it.
        /// </summary>
        public StoryEventCharacter FindCharacter(string FirstName)
        {
            foreach (KeyValuePair<string, StorySceneCharacter> ActiveCharacter in DicCharacter)
            {
                if (GetPackName(ActiveCharacter.Key).Split(new string[] { StorySceneCharacter.PackSeparator }, StringSplitOptions.None)[0] == FirstName)
                {
                    return ActiveCharacter.Value.Character;
                }
            }

            return null;
        }

        /// <summary>
        /// A World Name without what comes after its packs.
        /// </summary>
        private static string GetPackName(string WorldName)
        {
            foreach (string Separator in new string[] { StorySceneCharacter.HolderSeparator, StorySceneCharacter.CopySeparator })
            {
                int SeparatorIndex = WorldName.IndexOf(Separator, StringComparison.Ordinal);
                if (SeparatorIndex >= 0)
                {
                    WorldName = WorldName.Substring(0, SeparatorIndex);
                }
            }

            return WorldName;
        }

        /// <summary>
        /// Hangs what a World Name says is held. Returns what is wrong with it, or an empty text.
        /// </summary>
        private string HoldCharacter(string WorldName)
        {
            int HolderStart = WorldName.IndexOf(StorySceneCharacter.HolderSeparator, StringComparison.Ordinal);
            if (HolderStart < 0)
            {
                return string.Empty;
            }

            string HolderName = WorldName.Substring(HolderStart + StorySceneCharacter.HolderSeparator.Length);
            int CopyStart = HolderName.IndexOf(StorySceneCharacter.CopySeparator, StringComparison.Ordinal);
            if (CopyStart >= 0)
            {
                HolderName = HolderName.Substring(0, CopyStart);
            }

            string[] ArrayHolder = HolderName.Split(StorySceneCharacter.NodeSeparator);
            StorySceneCharacter Holder;
            if (ArrayHolder.Length != 2 || !DicCharacterByModelName.TryGetValue(ArrayHolder[0], out Holder))
            {
                return " has nobody to hold " + WorldName;
            }

            DicCharacter[WorldName].Character.SetParent(Holder.Character, ArrayHolder[1]);
            return string.Empty;
        }

        private void ReadCues(CinematicScene PlayedRoute)
        {
            ReadRoute = PlayedRoute;
            Light.ReadCues(PlayedRoute);
            Waves.ReadCues(PlayedRoute);
            Rain.ReadCues(PlayedRoute);
            ListShadowCue.Clear();
            ListShadowCue.AddRange(PlayedRoute.ListShadow);
            ListPartCue.Clear();
            ListDissolveCue.Clear();
            foreach (SceneOpacity ActiveCue in PlayedRoute.ListOpacity)
            {
                if (ActiveCue.ObjectName.StartsWith(DissolveName, StringComparison.Ordinal))
                {
                    ListDissolveCue.Add(ActiveCue);
                }

                if (ActiveCue.ObjectName.IndexOf(EditedSceneFaces.PartSeparator) > 0)
                {
                    ListPartCue.Add(ActiveCue);
                }
            }

            ListPartCue.Sort(CompareFrame);
        }

        private static int CompareFrame(SceneOpacity FirstCue, SceneOpacity SecondCue)
        {
            return FirstCue.Frame.CompareTo(SecondCue.Frame);
        }

        /// <summary>
        /// The character the game lends under that name, for the scene to pose and place.
        /// </summary>
        public CinematicWorldCharacter LendCharacter(string WorldName)
        {
            StoryScenePart LentPart;
            if (DicPart.TryGetValue(WorldName, out LentPart))
            {
                Matrix Place = LentPart.GetStartPlace();
                return new CinematicWorldCharacter(WorldName, LentPart.Model, Place.Translation, Quaternion.CreateFromRotationMatrix(Place), LentPart.GetStartScale());
            }

            StorySceneEffect LentEffect;
            if (DicEffect.TryGetValue(WorldName, out LentEffect))
            {
                return new CinematicWorldCharacter(WorldName, LentEffect.Model, Vector3.Zero, Quaternion.Identity, Vector3.One);
            }

            StorySceneCharacter Lent = DicCharacter[WorldName];
            return new CinematicWorldCharacter(WorldName, Lent, Vector3.Zero, Quaternion.Identity, Lent.Character.GetScale());
        }

        /// <summary>
        /// The lent characters take the places the scene gives them on the picture drawn.
        /// </summary>
        public void PlaceCharacters(List<CinematicWorldCharacter> ListPlacedCharacter)
        {
            // The pieces of a part of the map stand in it, wherever it goes.
            PlaceParts(ListPlacedCharacter, false);
            PlaceParts(ListPlacedCharacter, true);
            foreach (CinematicWorldCharacter PlacedCharacter in ListPlacedCharacter)
            {
                if (DicPart.ContainsKey(PlacedCharacter.Name))
                {
                    continue;
                }

                StorySceneEffect PlacedEffect;
                if (DicEffect.TryGetValue(PlacedCharacter.Name, out PlacedEffect))
                {
                    PlacedEffect.Place(PlacedCharacter.Position, PlacedCharacter.Opacity, DicObjectByModelName);
                    continue;
                }

                DicCharacter[PlacedCharacter.Name].Place(PlacedCharacter.Position, PlacedCharacter.Rotation, PlacedCharacter.Scale, PlacedCharacter.Opacity);
            }

            foreach (KeyValuePair<string, StorySceneCharacter> ActiveCharacter in DicCharacterByModelName)
            {
                ActiveCharacter.Value.Character.SetShadow(HasShadow(ActiveCharacter.Key));
                ActiveCharacter.Value.Character.SetHiddenNodes(GetHiddenNodes(ActiveCharacter.Key));
                LightCharacter(ActiveCharacter.Key, ActiveCharacter.Value.Character);
                SpinParts(ActiveCharacter.Key, ActiveCharacter.Value.Character);
            }
        }

        private bool HasShadow(string ModelName)
        {
            SceneShadow ActiveCue = null;
            foreach (SceneShadow ShadowCue in ListShadowCue)
            {
                if (ShadowCue.ModelName == ModelName && ShadowCue.Frame <= Playback.Frame && (ActiveCue == null || ShadowCue.Frame >= ActiveCue.Frame))
                {
                    ActiveCue = ShadowCue;
                }
            }

            return ActiveCue == null || ActiveCue.Enabled;
        }

        private void PlaceParts(List<CinematicWorldCharacter> ListPlacedCharacter, bool ArePieces)
        {
            foreach (CinematicWorldCharacter PlacedCharacter in ListPlacedCharacter)
            {
                StoryScenePart PlacedPart;
                if (DicPart.TryGetValue(PlacedCharacter.Name, out PlacedPart) && PlacedPart.IsPiece == ArePieces)
                {
                    PlacedPart.Place(PlacedCharacter.Position, PlacedCharacter.Rotation, PlacedCharacter.Scale, PlacedCharacter.Opacity);
                }
            }
        }

        /// <summary>
        /// The light of its own the last of a character's keys gave it on the frame reached.
        /// </summary>
        private void LightCharacter(string ModelName, StoryEventCharacter Character)
        {
            string LightStart = ModelName + EditedSceneFaces.PartSeparator + StorySceneLight.OwnLightName;
            foreach (SceneOpacity ActiveCue in ListPartCue)
            {
                if (ActiveCue.Frame <= Playback.Frame && ActiveCue.ObjectName.StartsWith(LightStart, StringComparison.Ordinal))
                {
                    StorySceneLight.LightCharacter(Character, ActiveCue.ObjectName.Substring(LightStart.Length));
                }
            }
        }

        /// <summary>
        /// Turns the parts of a character that spin: its name, then its degrees a second on each axis. What stopped keeps the turn it had.
        /// </summary>
        private void SpinParts(string ModelName, StoryEventCharacter Character)
        {
            string SpinStart = ModelName + EditedSceneFaces.PartSeparator + SpinName;
            Dictionary<string, Vector3> DicTurn = new Dictionary<string, Vector3>();
            foreach (SceneOpacity ActiveCue in ListPartCue)
            {
                if (ActiveCue.Frame > Playback.Frame || ActiveCue.Percent <= 0 || !ActiveCue.ObjectName.StartsWith(SpinStart, StringComparison.Ordinal))
                {
                    continue;
                }

                string SpinText = ActiveCue.ObjectName.Substring(SpinStart.Length);
                int NameEnd = SpinText.IndexOf(' ');
                Vector3 Degrees;
                if (NameEnd < 0 || !StorySceneWaves.ReadNumbers(SpinText.Substring(NameEnd + 1), out Degrees))
                {
                    continue;
                }

                string NodeName = SpinText.Substring(0, NameEnd);
                Vector3 Turn;
                DicTurn.TryGetValue(NodeName, out Turn);
                DicTurn[NodeName] = Turn + Degrees * (MathHelper.ToRadians(1f) * (GetSpinEnd(ActiveCue) - ActiveCue.Frame) / FramesPerSecond);
            }

            foreach (KeyValuePair<string, Vector3> ActiveTurn in DicTurn)
            {
                Character.TurnNode(ActiveTurn.Key, ActiveTurn.Value);
            }
        }

        /// <summary>
        /// The frame a spin has gone on to: the one reached, or the one of the key that stops it.
        /// </summary>
        private int GetSpinEnd(SceneOpacity StartCue)
        {
            foreach (SceneOpacity ActiveCue in ListPartCue)
            {
                if (ActiveCue.Percent <= 0 && ActiveCue.Frame > StartCue.Frame && ActiveCue.Frame < Playback.Frame && ActiveCue.ObjectName == StartCue.ObjectName)
                {
                    return ActiveCue.Frame;
                }
            }

            return Playback.Frame;
        }

        /// <summary>
        /// The character that has that weapon (MainWeaponName, SubWeaponName) in its hand on the frame reached, or null.
        /// </summary>
        public StoryEventCharacter GetWeaponHolder(string WeaponName)
        {
            StoryEventCharacter Holder = null;
            foreach (KeyValuePair<string, StorySceneCharacter> ActiveCharacter in DicCharacterByModelName)
            {
                foreach (SceneOpacity ActiveCue in ListPartCue)
                {
                    if (ActiveCue.Frame > Playback.Frame || ActiveCue.ObjectName != ActiveCharacter.Key + EditedSceneFaces.PartSeparator + WeaponName)
                    {
                        continue;
                    }

                    if (ActiveCue.Percent > 0)
                    {
                        Holder = ActiveCharacter.Value.Character;
                    }
                    else if (Holder == ActiveCharacter.Value.Character)
                    {
                        Holder = null;
                    }
                }
            }

            return Holder;
        }

        /// <summary>
        /// The parts of a character the scene hides on the frame reached.
        /// </summary>
        private List<string> GetHiddenNodes(string ModelName)
        {
            List<string> ListHiddenNode = new List<string>();
            foreach (SceneOpacity ActiveCue in ListPartCue)
            {
                if (ActiveCue.Frame > Playback.Frame || !ActiveCue.ObjectName.StartsWith(ModelName + EditedSceneFaces.PartSeparator, StringComparison.Ordinal))
                {
                    continue;
                }

                string NodeName = ActiveCue.ObjectName.Substring(ModelName.Length + 1);
                if (NodeName.StartsWith(EditedSceneFaces.FaceName, StringComparison.Ordinal) || NodeName.StartsWith(StorySceneLight.OwnLightName, StringComparison.Ordinal)
                    || NodeName.StartsWith(SpinName, StringComparison.Ordinal) || NodeName == MainWeaponName || NodeName == SubWeaponName)
                {
                    continue;
                }

                ListHiddenNode.Remove(NodeName);
                if (ActiveCue.Percent <= 0)
                {
                    ListHiddenNode.Add(NodeName);
                }
            }

            return ListHiddenNode;
        }

        /// <summary>
        /// The texture animations of the characters go on for a tick, those the scene plays or stops first.
        /// </summary>
        private void StepFaces()
        {
            bool IsSpeaking = EditedSceneFaces.IsTextWriting(Playback) || Playback.GetVoiceMouthShape() != VoiceMouthMovement.MouthShapes.AtRest;
            foreach (KeyValuePair<string, StorySceneCharacter> ActiveCharacter in DicCharacterByModelName)
            {
                StoryEventCharacter Character = ActiveCharacter.Value.Character;
                Faces.ReadCues(ListPartCue, ActiveCharacter.Key, Playback.Frame, PageClock);
                for (int F = 0; F < Character.TextureAnimationCount && F < MonsterTextureGroup.GroupCount; ++F)
                {
                    bool IsFacePlaying = Character.IsTextureAnimationPlaying(F);
                    bool IsPlayed = Faces.IsPlayed(F, IsFacePlaying, IsSpeaking);
                    if (IsFacePlaying != IsPlayed)
                    {
                        Character.SetTextureAnimation(F, IsPlayed);
                    }
                }

                Character.StepTextures();
            }
        }

        /// <summary>
        /// Gives the scene the buttons the player presses. Once for each frame of the game, which can have no tick, or several.
        /// </summary>
        public void ReadButtons()
        {
            ButtonReader.Read(Playback);
        }

        /// <summary>
        /// Step moves the hand of a choice: -1 up, 1 down.
        /// </summary>
        public void Update(float ElapsedSeconds, bool IsConfirmPressed, int Step)
        {
            if (Step != 0 && Playback.ChoosingAnswer)
            {
                Playback.MoveAnswerSelection(Step);
            }

            if (IsConfirmPressed && !Playback.HoldsButtons && PassLine())
            {
                IsConfirmPressed = false;
            }

            Playback.Update(ElapsedSeconds, IsConfirmPressed);
            PageClock.Step(Playback);
            if (Playback.PlayingRoute != ReadRoute)
            {
                ReadCues(Playback.PlayingRoute);
            }

            if (Playback.PendingSignal.Length > 0)
            {
                // The script does what the game has to do once the scene is over.
                Playback.CompleteSignal(Playback.PendingSignal);
            }

            Music.PlayTo(Playback.Frame);
            Light.StepTo(Playback.Frame);
            Waves.StepTo(Playback.Frame);
            Rain.StepTo(Playback.Frame, DicObjectByModelName);
            DissolvePictures();
            StepFaces();
        }

        /// <summary>
        /// A line spoken in the time of the scene, then held until the button (EditedScenePages), ends at once with the button when all its letters are there: the
        /// scene goes on after it.
        /// </summary>
        private bool PassLine()
        {
            SceneDialogue SpokenLine = GetSpokenLine();
            if (SpokenLine == null)
            {
                return false;
            }

            string Text = Playback.GetDialogueText();
            if (Playback.GetVisibleDialogueCharacterCount() < Text.Length)
            {
                return false;
            }

            foreach (SceneDialogue ActiveDialogue in Playback.PlayingRoute.ListDialogue)
            {
                if (ActiveDialogue.WaitForConfirm && ActiveDialogue.Frame > Playback.Frame && ActiveDialogue.ListPage.Count > 0 && ActiveDialogue.ListPage[0].Text == Text
                    && EditedScenePages.IsContinued(Playback.PlayingRoute, ActiveDialogue))
                {
                    Playback.PlayFrom(ActiveDialogue.Frame + 1);
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The line on screen in the time of the scene, null while there is none or while it waits for the button.
        /// </summary>
        private SceneDialogue GetSpokenLine()
        {
            foreach (SceneDialogue ActiveDialogue in Playback.PlayingRoute.ListDialogue)
            {
                if (!Playback.WaitingForConfirm && !ActiveDialogue.WaitForConfirm && ActiveDialogue.Frame <= Playback.Frame
                    && Playback.Frame < ActiveDialogue.Frame + ActiveDialogue.Duration)
                {
                    return ActiveDialogue;
                }
            }

            return null;
        }

        private void DissolvePictures()
        {
            foreach (SceneOpacity ActiveCue in ListDissolveCue)
            {
                int FrameCount;
                if (ActiveCue.Frame > DissolveFrame && ActiveCue.Frame <= Playback.Frame
                    && int.TryParse(ActiveCue.ObjectName.Substring(DissolveName.Length), out FrameCount))
                {
                    World.DissolvePicture(FrameCount / FramesPerTick);
                }
            }

            DissolveFrame = Math.Max(DissolveFrame, Playback.Frame);
        }

        /// <summary>
        /// The batch is begun before and after.
        /// </summary>
        public void Draw(CustomSpriteBatch g)
        {
            Playback.Draw(g, new Rectangle(0, 0, Constants.Width, Constants.Height));
        }

        public void End()
        {
            if (Playback == null)
            {
                return;
            }

            Playback.Dispose();
            Playback = null;
            Waves.End();
            foreach (StoryEventCharacter ActiveCharacter in ListLentCharacter)
            {
                ActiveCharacter.Dispose();
            }

            ListLentCharacter.Clear();
            DicCharacter.Clear();
            DicCharacterByModelName.Clear();
            DicPart.Clear();
            DicEffect.Clear();
            DicObjectByModelName.Clear();
        }
    }
}
