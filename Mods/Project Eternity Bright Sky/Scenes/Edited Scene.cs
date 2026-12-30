using System;
using System.Collections.Generic;
using System.Globalization;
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
    /// A scene of the scene editor played in place of what a program of the game's scripts shows. Its file stands in Content/Scenes/Bright Sky, in the
    /// folder of its script, and starts with the number of its program: "d04/198 Gol and Sil.pes" for program 198 of dun/script/d04. The world
    /// draws the map and the characters the scene asks for by their World Name (EditedSceneCharacter); the scene brings its own models, camera,
    /// sounds, fades and dialogues. The game plays the music of its own files. Without a file the script shows its own scene. An opacity key for
    /// "Osmond.r_hand1" hides that part of the character's model at 0 and shows it again above (_CHARA_OBJ_DRAW), such as the shapes of a hand;
    /// one for "e120p24a.Face 2" plays a texture animation of the character (_SET_NPC_ANIME), such as eyes that blink, at 100, stops it at 0, and at
    /// 50 plays it only while the text of a page is being written, for the mouth of the one who speaks;
    /// one for "Depth Blur" turns a town's depth of field off at 0 and on again above (_SET_DOF_LEVEL);
    /// one for "Map" hides the map at 0; a part of it that moves is a model of the scene of its own (EditedScenePart);
    /// one for "Villagers.0" hides the villager of that slot of the map, whose place a character of the scene takes (_LOAD_NPC).
    /// In its texts {{Name:Toan}}, and the same with Xiao, Goro, Ruby, Ungaga and Osmond, stands for the name the player gave the character.
    /// </summary>
    public class EditedScene
    {
        public const string ScenesFolder = "Scenes/Bright Sky/";
        public const string SceneExtension = ".pes";
        public const string ContentFolder = "Content/";
        private const string MusicFolderStart = "bgm";
        private const char NumberEnd = ' ';
        private const string VillagersName = "Villagers";
        private const string MapName = "Map";
        private const string WaterNameStart = "Water ";
        private const string DepthBlurName = "Depth Blur";
        private const int NoFrame = -1;

        private readonly IEditedSceneWorld World;
        private CinematicPlayback Playback;
        private SceneButtonReader ButtonReader;
        private Dictionary<string, string> DicGivenName;
        // The last scene the names were written in: a scene can go on with another one.
        private CinematicScene NamedScene;
        // The scene the shadow and part cues were read from: an answer goes on with another one.
        private CinematicScene ReadRoute;

        /// <summary>
        /// The characters the game lends to the scene by their World Names, and by the names the scene gives them.
        /// </summary>
        private readonly Dictionary<string, EditedSceneCharacter> DicCharacter;
        private readonly Dictionary<string, EditedSceneCharacter> DicCharacterByModelName;

        /// <summary>
        /// The parts of the map the game lends to the scene, by their World Names.
        /// </summary>
        private readonly Dictionary<string, EditedScenePart> DicPart;

        /// <summary>
        /// The scene's music cues the game plays itself, and the frame they were played up to.
        /// </summary>
        private readonly List<SceneAudio> ListMusicCue;
        private int MusicFrame;
        private readonly List<SceneShadow> ListShadowCue;
        private readonly List<SceneOpacity> ListPartCue;

        /// <summary>
        /// The cues of the map ("Map"), of its water surfaces ("Water 0") and of its depth of field ("Depth Blur"): at 0 they are not drawn.
        /// </summary>
        private readonly List<SceneOpacity> ListMapCue;
        private readonly List<string> ListHiddenVillager;
        private readonly EditedSceneFaces Faces;
        private readonly EditedScenePageClock PageClock;
        private readonly EditedSceneLights Lights;

        /// <summary>
        /// The ticks since the last picture, for the characters' cloths.
        /// </summary>
        private int ClothTicks;

        /// <summary>
        /// The point the scene's camera looks at.
        /// </summary>
        public Vector3 CameraLookAt;

        public EditedScene(IEditedSceneWorld World)
        {
            this.World = World;
            Playback = null;
            DicCharacter = new Dictionary<string, EditedSceneCharacter>();
            DicCharacterByModelName = new Dictionary<string, EditedSceneCharacter>();
            DicPart = new Dictionary<string, EditedScenePart>();
            ListMusicCue = new List<SceneAudio>();
            MusicFrame = NoFrame;
            ListShadowCue = new List<SceneShadow>();
            ListPartCue = new List<SceneOpacity>();
            ListMapCue = new List<SceneOpacity>();
            ListHiddenVillager = new List<string>();
            Faces = new EditedSceneFaces();
            PageClock = new EditedScenePageClock();
            Lights = new EditedSceneLights();
            ClothTicks = 0;
            CameraLookAt = Vector3.Zero;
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

        /// <summary>
        /// A dialogue page shows and waits for OK.
        /// </summary>
        public bool IsWaiting
        {
            get
            {
                return Playback != null && Playback.WaitingForConfirm;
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
        /// The scene file that replaces a program of a script (its path in the game's data, such as dun/script/d04/event), or an empty text.
        /// </summary>
        public static string FindScene(string ScriptPath, int Program)
        {
            string Folder = ContentFolder + ScenesFolder + Path.GetFileName(Path.GetDirectoryName(ScriptPath));
            if (!Directory.Exists(Folder))
            {
                return string.Empty;
            }

            foreach (string ScenePath in Directory.GetFiles(Folder, "*" + SceneExtension))
            {
                if (IsSceneOf(Path.GetFileNameWithoutExtension(ScenePath), Program))
                {
                    return ScenePath;
                }
            }

            return string.Empty;
        }

        /// <summary>
        /// Whether a scene's name is that program's number, alone or before a space and a title.
        /// </summary>
        public static bool IsSceneOf(string SceneName, int Program)
        {
            int NumberLength = SceneName.IndexOf(NumberEnd);
            if (NumberLength < 0)
            {
                NumberLength = SceneName.Length;
            }

            return SceneName.Substring(0, NumberLength) == Program.ToString();
        }

        /// <summary>
        /// Loads a scene and shows its first frame. Returns what keeps it from playing, or an empty text: a character the game does not have.
        /// </summary>
        public string Start(string ScenePath, GraphicsDevice Device, ContentManager Content, Dictionary<string, string> DicGivenName)
        {
            CinematicScene Scene = new CinematicScene(ScenePath);
            DicCharacter.Clear();
            DicCharacterByModelName.Clear();
            DicPart.Clear();
            foreach (SceneWorldModel WorldModel in Scene.ListWorldModel)
            {
                if (WorldModel.WorldName.Length == 0)
                {
                    continue;
                }

                if (WorldModel.WorldName.StartsWith(EditedScenePart.NameStart))
                {
                    if (!DicPart.ContainsKey(WorldModel.WorldName))
                    {
                        EditedScenePart NewPart = World.CreateScenePart(WorldModel.WorldName);
                        if (NewPart == null)
                        {
                            return ScenePath + " asks the game for the map part " + WorldModel.WorldName;
                        }

                        DicPart.Add(WorldModel.WorldName, NewPart);
                    }

                    continue;
                }

                if (!DicCharacter.ContainsKey(WorldModel.WorldName))
                {
                    EditedSceneCharacter NewCharacter = World.CreateSceneCharacter(WorldModel.WorldName);
                    if (NewCharacter == null)
                    {
                        return ScenePath + " asks the game for the character " + WorldModel.WorldName;
                    }

                    NewCharacter.IsSilent = WorldModel.WorldName.EndsWith(EditedSceneCharacter.CopySeparator + EditedSceneCharacter.SilentCopyName);

                    DicCharacter.Add(WorldModel.WorldName, NewCharacter);
                }

                DicCharacterByModelName[WorldModel.Name] = DicCharacter[WorldModel.WorldName];
            }

            TakeMusic(Scene);
            ClothTicks = 0;
            this.DicGivenName = DicGivenName;
            NamedScene = Scene;
            WriteNames(Scene, DicGivenName);
            Playback = new CinematicPlayback(Scene, Device, Content, string.Empty, string.Empty, string.Empty, World);
            ButtonReader = new SceneButtonReader();
            Playback.PlayFrom(0);
            PageClock.Restart();
            ReadCues(Playback.PlayingRoute);
            PlayMusic();
            TakeCamera();
            return string.Empty;
        }

        /// <summary>
        /// The shadow and part cues of a scene as it is played: the boxes the scene editor saves hold the cues of a scene, by their own frames, and the
        /// answers of the player add theirs.
        /// </summary>
        private void ReadCues(CinematicScene PlayedRoute)
        {
            ReadRoute = PlayedRoute;
            Lights.ReadCues(PlayedRoute.ListLight);
            ListShadowCue.Clear();
            ListShadowCue.AddRange(PlayedRoute.ListShadow);
            ListPartCue.Clear();
            ListMapCue.Clear();
            foreach (SceneOpacity ActiveCue in PlayedRoute.ListOpacity)
            {
                if (ActiveCue.ObjectName == MapName || ActiveCue.ObjectName == DepthBlurName || ActiveCue.ObjectName.StartsWith(WaterNameStart))
                {
                    ListMapCue.Add(ActiveCue);
                }

                if (ActiveCue.ObjectName.IndexOf(EditedSceneFaces.PartSeparator) > 0)
                {
                    ListPartCue.Add(ActiveCue);
                }
            }

            ListPartCue.Sort(CompareFrame);
            ListMapCue.Sort(CompareFrame);
        }

        /// <summary>
        /// The light of the map and of the characters on the frame reached: the map's own unless the scene sets another.
        /// </summary>
        public DungeonLighting GetLighting(DungeonLighting MapLighting)
        {
            return Lights.GetLighting(MapLighting, Playback.Frame);
        }

        /// <summary>
        /// Whether the scene leaves the map out on the frame reached, as _DRAW_BACK does.
        /// </summary>
        public bool IsMapHidden
        {
            get
            {
                return IsPlaying && IsMapCueHidden(MapName);
            }
        }

        /// <summary>
        /// Whether the scene turns the depth of field off on the frame reached, as _SET_DOF_LEVEL does below 0.
        /// </summary>
        public bool IsDepthBlurHidden
        {
            get
            {
                return IsPlaying && IsMapCueHidden(DepthBlurName);
            }
        }

        /// <summary>
        /// Whether the scene leaves out the water surface of that number on the frame reached ("Water 0"), as _DRAW_WATER_SURFACE does.
        /// </summary>
        public bool IsWaterHidden(int Surface)
        {
            return IsPlaying && IsMapCueHidden(WaterNameStart + Surface.ToString(CultureInfo.InvariantCulture));
        }

        private bool IsMapCueHidden(string CueName)
        {
            bool IsHidden = false;
            foreach (SceneOpacity ActiveCue in ListMapCue)
            {
                if (ActiveCue.ObjectName == CueName && ActiveCue.IsPlaying(Playback.Frame))
                {
                    IsHidden = ActiveCue.Percent <= 0;
                }
            }

            return IsHidden;
        }

        /// <summary>
        /// The game keeps the music of its own files, which goes on after the scene: their cues leave the scene and its boxes for PlayMusic.
        /// </summary>
        private void TakeMusic(CinematicScene Scene)
        {
            ListMusicCue.Clear();
            MusicFrame = NoFrame;
            ListMusicCue.AddRange(TakeMusicCues(Scene));
        }

        /// <summary>
        /// Takes the cues of the game's music out of a scene and its boxes. They come back in order, by the frames of the whole scene.
        /// </summary>
        public static List<SceneAudio> TakeMusicCues(CinematicScene Scene)
        {
            List<SceneAudio> ListTakenCue = new List<SceneAudio>();
            foreach (SceneAudio ActiveCue in SceneRoute.CreateJoinedScene(Scene).ListAudio)
            {
                if (IsMusicCue(ActiveCue))
                {
                    ListTakenCue.Add(ActiveCue);
                }
            }

            RemoveMusicCues(Scene.ListAudio);
            foreach (SceneBox ActiveBox in Scene.ListBox)
            {
                RemoveMusicCues(ActiveBox.Timeline.ListAudio);
            }

            return ListTakenCue;
        }

        private static void RemoveMusicCues(List<SceneAudio> ListAudio)
        {
            for (int A = ListAudio.Count - 1; A >= 0; --A)
            {
                if (IsMusicCue(ListAudio[A]))
                {
                    ListAudio.RemoveAt(A);
                }
            }
        }

        private static bool IsMusicCue(SceneAudio AudioCue)
        {
            bool IsGameMusic = AudioCue.Operation == SceneAudio.Operations.StartMusic && GetMusicSet(AudioCue.SoundPath) != DungeonMusic.NoMusic;
            bool IsMusicChange = AudioCue.Operation == SceneAudio.Operations.FadeMusic || AudioCue.Operation == SceneAudio.Operations.StopMusic;
            return AudioCue.InstanceName.Length == 0 && (IsGameMusic || IsMusicChange);
        }

        /// <summary>
        /// The game's number of a music file, such as 6 for "Bright Sky/Music/bgm6/sq0.wav", or DungeonMusic.NoMusic for another file.
        /// </summary>
        public static int GetMusicSet(string SoundPath)
        {
            string MusicFolder = Path.GetFileName(Path.GetDirectoryName(SoundPath));
            int MusicSet;
            if (MusicFolder == null || !MusicFolder.StartsWith(MusicFolderStart) || !int.TryParse(MusicFolder.Substring(MusicFolderStart.Length), out MusicSet))
            {
                return DungeonMusic.NoMusic;
            }

            if (ContentFolder + SoundPath != BrightSkyContent.GetMusicPath(MusicSet, 0))
            {
                return DungeonMusic.NoMusic;
            }

            return MusicSet;
        }

        private void PlayMusic()
        {
            int ReachedFrame = Playback.Frame;
            foreach (SceneAudio ActiveCue in ListMusicCue)
            {
                if (ActiveCue.Frame <= MusicFrame || ActiveCue.Frame > ReachedFrame)
                {
                    continue;
                }

                if (ActiveCue.Operation == SceneAudio.Operations.StartMusic)
                {
                    World.PlayMusic(GetMusicSet(ActiveCue.SoundPath));
                }
                else if (ActiveCue.Operation == SceneAudio.Operations.FadeMusic && ActiveCue.Volume > 0f)
                {
                    World.FadeInMusic(ActiveCue.Duration);
                }
                else if (ActiveCue.Duration > 0)
                {
                    World.FadeOutMusic(ActiveCue.Duration);
                }
                else
                {
                    World.PlayMusic(DungeonMusic.NoMusic);
                }
            }

            MusicFrame = Math.Max(MusicFrame, ReachedFrame);
        }

        /// <summary>
        /// The character the game lends under that name, for the scene to pose and place.
        /// </summary>
        public CinematicWorldCharacter LendCharacter(string WorldName)
        {
            EditedScenePart LentPart;
            if (DicPart.TryGetValue(WorldName, out LentPart))
            {
                Matrix Place = LentPart.GetStartPlace();
                return new CinematicWorldCharacter(WorldName, LentPart.Model, Place.Translation, Quaternion.CreateFromRotationMatrix(Place), LentPart.GetStartScale());
            }

            return new CinematicWorldCharacter(WorldName, DicCharacter[WorldName], Vector3.Zero, Quaternion.Identity, Vector3.One);
        }

        /// <summary>
        /// The lent characters take the places the scene gives them on the picture drawn, their cloths with them.
        /// </summary>
        public void PlaceCharacters(List<CinematicWorldCharacter> ListLentCharacter)
        {
            foreach (CinematicWorldCharacter LentCharacter in ListLentCharacter)
            {
                EditedScenePart LentPart;
                if (DicPart.TryGetValue(LentCharacter.Name, out LentPart))
                {
                    LentPart.Place(LentCharacter.Position, LentCharacter.Rotation, LentCharacter.Scale, LentCharacter.Opacity);
                    continue;
                }

                EditedSceneCharacter ActiveCharacter = DicCharacter[LentCharacter.Name];
                ActiveCharacter.Place(LentCharacter.Position, LentCharacter.Rotation, LentCharacter.Scale, LentCharacter.Opacity);
                ActiveCharacter.StepCloths(World.GetClothWind(), ClothTicks);
                if (ClothTicks > 0 && ActiveCharacter.Character.IsDrawn)
                {
                    ActiveCharacter.Character.ReadSceneFrames();
                    World.PlayCharacterSounds(ActiveCharacter.Character, ActiveCharacter.IsSilent, ClothTicks);
                }
            }

            ClothTicks = 0;

            // A shadow cue only turns the shadow of a lent character off or on: the game casts it.
            foreach (KeyValuePair<string, EditedSceneCharacter> ActiveCharacter in DicCharacterByModelName)
            {
                SceneShadow ActiveCue = null;
                foreach (SceneShadow ShadowCue in ListShadowCue)
                {
                    if (ShadowCue.ModelName == ActiveCharacter.Key && ShadowCue.IsPlaying(Playback.Frame) && ShadowCue.TakesOver(ActiveCue))
                    {
                        ActiveCue = ShadowCue;
                    }
                }

                ActiveCharacter.Value.Character.IsShadowDrawn = ActiveCue == null || ActiveCue.Enabled;
                HideParts(ActiveCharacter.Key, ActiveCharacter.Value.Character.ListHiddenNode);
                PlayFaces(ActiveCharacter.Key, ActiveCharacter.Value.Character);
                ActiveCharacter.Value.Character.AmbientOffset = Lights.GetAddedLight(ActiveCharacter.Key, ActiveCharacter.Value.OwnLight, Playback.Frame);
            }
        }

        /// <summary>
        /// Whether the scene hides the villager of a slot of the map on the frame reached.
        /// </summary>
        public bool IsVillagerHidden(int Slot)
        {
            if (!IsPlaying)
            {
                return false;
            }

            HideParts(VillagersName, ListHiddenVillager);
            return ListHiddenVillager.Contains(Slot.ToString());
        }

        /// <summary>
        /// The parts of a character's model the scene hides on the frame reached.
        /// </summary>
        private void HideParts(string ModelName, List<string> ListHiddenNode)
        {
            ListHiddenNode.Clear();
            foreach (SceneOpacity ActiveCue in ListPartCue)
            {
                if (ActiveCue.Frame > Playback.Frame || !ActiveCue.ObjectName.StartsWith(ModelName + EditedSceneFaces.PartSeparator))
                {
                    continue;
                }

                string NodeName = ActiveCue.ObjectName.Substring(ModelName.Length + 1);
                if (NodeName.StartsWith(EditedSceneFaces.FaceName))
                {
                    continue;
                }

                ListHiddenNode.Remove(NodeName);
                if (ActiveCue.Percent <= 0)
                {
                    ListHiddenNode.Add(NodeName);
                }
            }
        }

        /// <summary>
        /// The texture animations of a character the scene plays or stops on the frame reached. One without a key is as the character's cfg has it.
        /// </summary>
        private void PlayFaces(string ModelName, DungeonEventCharacter Character)
        {
            Faces.ReadCues(ListPartCue, ModelName, Playback.Frame, PageClock);
            bool IsTextWriting = EditedSceneFaces.IsTextWriting(Playback);
            for (int F = 0; F < MonsterTextureGroup.GroupCount; ++F)
            {
                bool IsPlaying = Character.IsTextureAnimationPlaying(F);
                bool IsPlayed = Faces.IsPlayed(F, IsPlaying, IsTextWriting);
                if (IsPlaying != IsPlayed)
                {
                    Character.SetTextureAnimation(F, IsPlayed);
                }
            }
        }

        private static int CompareFrame(SceneOpacity FirstCue, SceneOpacity SecondCue)
        {
            return FirstCue.Frame.CompareTo(SecondCue.Frame);
        }

        /// <summary>
        /// The game's characters the scene shows.
        /// </summary>
        public Dictionary<string, EditedSceneCharacter>.ValueCollection LentCharacters
        {
            get
            {
                return DicCharacter.Values;
            }
        }

        /// <summary>
        /// Puts the names given to the characters in place of their tags, in the texts of the scene, of its boxes and of its answers.
        /// </summary>
        public static void WriteNames(CinematicScene Scene, Dictionary<string, string> DicGivenName)
        {
            foreach (CinematicScene SceneTimeline in Scene.GetAllTimelines())
            {
                foreach (SceneDialogue ActiveDialogue in SceneTimeline.ListDialogue)
                {
                    foreach (SceneDialoguePage ActivePage in ActiveDialogue.ListPage)
                    {
                        ActivePage.Text = CharacterNameProcessor.WriteNames(ActivePage.Text, DicGivenName);
                    }

                    foreach (SceneAnswer ActiveAnswer in ActiveDialogue.ListAnswer)
                    {
                        ActiveAnswer.Text = CharacterNameProcessor.WriteNames(ActiveAnswer.Text, DicGivenName);
                    }
                }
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

            bool IsPageWaiting = Playback.WaitingPage != null;
            Playback.Update(ElapsedSeconds, IsConfirmPressed);
            if (IsPageWaiting && Playback.WaitingPage == null && EditedScenePages.IsContinuedOn(Playback.PlayingRoute, Playback.Frame + 1))
            {
                // The scene shows no box on the frame that closes a page: one that goes on must not blink.
                Playback.Update(ElapsedSeconds, false);
            }

            PageClock.Step(Playback);
            if (Playback.PlayingScene != NamedScene)
            {
                NamedScene = Playback.PlayingScene;
                WriteNames(NamedScene, DicGivenName);
            }

            if (Playback.PlayingRoute != ReadRoute)
            {
                ReadCues(Playback.PlayingRoute);
            }

            if (Playback.PendingSignal.Length > 0)
            {
                // The script does what the game has to do once the scene is over.
                Playback.CompleteSignal(Playback.PendingSignal);
            }

            ++ClothTicks;
            PlayMusic();
            TakeCamera();
        }

        private void TakeCamera()
        {
            SceneCameraPose Pose;
            Matrix View;
            if (Playback.GetSceneCamera(GetCanvas(), out Pose, out View))
            {
                CameraLookAt = Pose.Target;
            }
        }

        private static Rectangle GetCanvas()
        {
            return new Rectangle(0, 0, Constants.Width, Constants.Height);
        }

        /// <summary>
        /// The batch is begun before and after.
        /// </summary>
        public void Draw(CustomSpriteBatch g)
        {
            Playback.Draw(g, GetCanvas());
        }

        public void End()
        {
            if (Playback != null)
            {
                Playback.Dispose();
                Playback = null;
                foreach (EditedSceneCharacter ActiveCharacter in DicCharacter.Values)
                {
                    ActiveCharacter.Character.ReleaseTextures();
                }

                foreach (EditedScenePart ActivePart in DicPart.Values)
                {
                    ActivePart.Restore();
                }

                DicCharacter.Clear();
                DicCharacterByModelName.Clear();
                DicPart.Clear();
            }
        }
    }
}
