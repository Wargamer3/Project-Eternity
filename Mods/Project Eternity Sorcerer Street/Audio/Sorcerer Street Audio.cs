using System.Collections.Generic;
using ProjectEternity.Core;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The one player for board music, menu clicks, relocation stings, and the narrator.
    /// Load points it at the map that just opened and swaps that map's board track in.
    /// Spoken lines and their order stay on <see cref="Narrator"/>.
    /// </summary>
    public sealed class SorcererStreetAudio
    {
        private static SorcererStreetAudio Audio;

        private readonly SorcererStreetMap Map;
        private readonly Narrator Voice;
        private bool CreatureBattleMusicActive;
        private bool KeepNarrator;
        private bool Detached;

        private FMOD.FMODSound SpecialTerrainBookDrawTheme;
        private FMOD.FMODSound CreatureDepartureSound;
        private FMOD.FMODSound CreaturePlacementSound;
        private FMOD.FMODSound CreatureLandingSound;
        private FMOD.FMODSound CreatureRelocationLandChangeSound;
        private FMOD.FMODSound MenuCursorSound;
        private FMOD.FMODSound MenuConfirmSound;
        private FMOD.FMODSound MenuCancelSound;
        private FMOD.FMODSound ShrineOpeningSound;
        private FMOD.FMODSound ShrineOminousOpeningSound;
        private readonly Dictionary<string, FMOD.FMODSound> DicBoardRotationSoundByPath;

        private SorcererStreetAudio(SorcererStreetMap Map)
        {
            Voice = new Narrator();
            this.Map = Map;
            DicBoardRotationSoundByPath = new Dictionary<string, FMOD.FMODSound>();
        }

        public static void Load(SorcererStreetMap Map)
        {
            if (Audio != null)
            {
                Audio.ReleaseSpecialTerrainBookDrawTheme();
                Audio.ReleaseArrivalSounds();
                Audio.ReleaseMenuSounds();
                Audio.ReleaseBoardRotationSounds();
                Audio.Voice.Stop();
            }
            Audio = new SorcererStreetAudio(Map);
            Audio.LoadCompanionBoardMusic();
        }

        public static void Unload(SorcererStreetMap Map)
        {
            if (Audio == null || Audio.Map != Map)
            {
                return;
            }
            Audio.ReleaseSpecialTerrainBookDrawTheme();
            Audio.ReleaseArrivalSounds();
            Audio.ReleaseMenuSounds();
            Audio.ReleaseBoardRotationSounds();
            if (Audio.KeepNarrator)
            {
                Audio.Detached = true;
                if (GameScreen.FMODSystem != null && GameScreen.FMODSystem.sndActiveBGM != null)
                {
                    GameScreen.FMODSystem.sndActiveBGM.Stop();
                }
                return;
            }
            Audio.Voice.Stop();
            Audio = null;
        }

        public static void UpdateDetached()
        {
            if (Audio == null || !Audio.Detached)
            {
                return;
            }
            Audio.Update();
            if (!Audio.Voice.IsSpeaking())
            {
                Audio = null;
            }
        }

        public static bool CeremonyPlaying()
        {
            return Audio != null && Audio.KeepNarrator && Audio.Voice.IsSpeaking();
        }

        public static void Update(SorcererStreetMap Map)
        {
            SorcererStreetAudio Current = For(Map);
            if (Current == null)
            {
                return;
            }
            Current.Update();
        }

        public static void PlayYourTurn(SorcererStreetMap Map)
        {
            SorcererStreetAudio Current = For(Map);
            if (Current == null)
            {
                return;
            }
            Current.PlayYourTurn();
        }

        public static void PlayDraw(SorcererStreetMap Map, bool BookWasEmpty, bool DrewCard)
        {
            SorcererStreetAudio Current = For(Map);
            if (Current == null)
            {
                return;
            }
            Current.PlayDraw(BookWasEmpty, DrewCard);
        }

        public static void PlayDiscard(SorcererStreetMap Map)
        {
            SorcererStreetAudio Current = For(Map);
            if (Current == null)
            {
                return;
            }
            Current.PlayDiscard();
        }

        public static void PlaySummon(SorcererStreetMap Map, Card Card)
        {
            SorcererStreetAudio Current = For(Map);
            if (Current == null)
            {
                return;
            }
            Current.PlaySummon(Card);
        }

        public static void PlayBattleIntroduction(SorcererStreetMap Map, Card LeftCard, Card RightCard)
        {
            SorcererStreetAudio Current = For(Map);
            if (Current == null)
            {
                return;
            }
            Current.PlayBattleIntroduction(LeftCard, RightCard);
        }

        public static void PlayBattleResult(SorcererStreetMap Map, bool InvaderStanding, bool DefenderStanding)
        {
            SorcererStreetAudio Current = For(Map);
            if (Current == null)
            {
                return;
            }
            Current.PlayBattleResult(InvaderStanding, DefenderStanding);
        }

        public static void PlayCheckpoint(SorcererStreetMap Map, Player Visitor)
        {
            SorcererStreetAudio Current = For(Map);
            if (Current == null)
            {
                return;
            }
            Current.PlayCheckpoint(Visitor);
        }

        public static void PlayCastAgain(SorcererStreetMap Map)
        {
            SorcererStreetAudio Current = For(Map);
            if (Current == null)
            {
                return;
            }
            Current.Voice.Play(Narrator.Single(Narrator.CastAgainPath));
        }

        public static void PlayMagicExhausted(SorcererStreetMap Map)
        {
            SorcererStreetAudio Current = For(Map);
            if (Current == null)
            {
                return;
            }
            Current.Voice.Play(Narrator.Single(Narrator.MagicExhaustedPath));
        }

        public static void PlaySpellMissed(SorcererStreetMap Map)
        {
            SorcererStreetAudio Current = For(Map);
            if (Current == null)
            {
                return;
            }
            Current.Voice.Play(Narrator.Single(Narrator.SpellMissedPath));
        }

        public static void PlayInsufficientMagic(SorcererStreetMap Map)
        {
            SorcererStreetAudio Current = For(Map);
            if (Current == null)
            {
                return;
            }
            Current.Voice.Play(Narrator.Single(Narrator.InsufficientMagicPath));
        }

        public static void PlayMatchEnd(SorcererStreetMap Map)
        {
            SorcererStreetAudio Current = For(Map);
            if (Current == null)
            {
                return;
            }
            Current.KeepNarrator = true;
            int WinningTeam = -1;
            if (Map.ActivePlayerIndex >= 0 && Map.ActivePlayerIndex < Map.ListPlayer.Count)
            {
                WinningTeam = Map.ListPlayer[Map.ActivePlayerIndex].TeamIndex;
            }
            bool LocalWon = false;
            bool LocalLost = false;
            for (int P = 0; P < Map.ListPlayer.Count; P++)
            {
                Player ActivePlayer = Map.ListPlayer[P];
                if (!ActivePlayer.IsPlayerControlled || ActivePlayer.TeamIndex < 0)
                {
                    continue;
                }
                if (ActivePlayer.TeamIndex == WinningTeam)
                {
                    LocalWon = true;
                }
                else
                {
                    LocalLost = true;
                }
            }
            Current.Voice.Play(Narrator.MatchEnd(LocalWon, LocalLost));
        }

        public static void PlayWarp(SorcererStreetMap Map)
        {
            SorcererStreetAudio Current = For(Map);
            if (Current == null)
            {
                return;
            }
            Current.Voice.Play(Narrator.Single(Narrator.WarpPath));
        }

        public static void PlayRouteChanged(SorcererStreetMap Map)
        {
            SorcererStreetAudio Current = For(Map);
            if (Current == null)
            {
                return;
            }
            Current.Voice.Play(Narrator.Single(Narrator.RouteChangedPath));
        }

        public static void PlayBoardRotation(SorcererStreetMap Map, string RotationSoundPath)
        {
            SorcererStreetAudio Current = For(Map);
            if (Current == null)
            {
                return;
            }
            Current.PlayBoardRotation(RotationSoundPath);
        }

        public static void PlayCastlePass(SorcererStreetMap Map, bool StartsNewLap, bool GoalReached)
        {
            SorcererStreetAudio Current = For(Map);
            if (Current == null)
            {
                return;
            }
            Current.PlayCastlePass(StartsNewLap, GoalReached);
        }

        public static void PlayTurnStart(SorcererStreetMap Map)
        {
            SorcererStreetAudio Current = For(Map);
            if (Current == null)
            {
                return;
            }
            Current.PlayTurnStart();
        }

        public static void PlayLandStop(SorcererStreetMap Map, Player Visitor, TerrainSorcererStreet Land, int MovementRemaining, bool SpeakWhilePassing)
        {
            SorcererStreetAudio Current = For(Map);
            if (Current == null)
            {
                return;
            }
            Current.PlayLandStop(Visitor, Land, MovementRemaining, SpeakWhilePassing);
        }

        public static void PlayShrineOpening(SorcererStreetMap Map, bool Ominous)
        {
            SorcererStreetAudio Current = For(Map);
            if (Current == null)
            {
                return;
            }
            if (Ominous)
            {
                Current.PlayMenuSound(ref Current.ShrineOminousOpeningSound, "Content/SFX/Sorcerer Street/Shrines/Shrine Ominous Opening.wav");
            }
            else
            {
                Current.PlayMenuSound(ref Current.ShrineOpeningSound, "Content/SFX/Sorcerer Street/Shrines/Shrine Opening.wav");
            }
        }

        public static void PlayMenuCursor(SorcererStreetMap Map)
        {
            SorcererStreetAudio Current = For(Map);
            if (Current == null)
            {
                return;
            }
            Current.PlayMenuCursor();
        }

        public static void PlayMenuConfirm(SorcererStreetMap Map)
        {
            SorcererStreetAudio Current = For(Map);
            if (Current == null)
            {
                return;
            }
            Current.PlayMenuConfirm();
        }

        public static void PlayMenuDeny(SorcererStreetMap Map)
        {
            SorcererStreetAudio Current = For(Map);
            if (Current == null)
            {
                return;
            }
            Current.PlayMenuDeny();
        }

        public static void PlayMenuCancel(SorcererStreetMap Map)
        {
            SorcererStreetAudio Current = For(Map);
            if (Current == null)
            {
                return;
            }
            Current.PlayMenuCancel();
        }

        public static void PlayBoardMusic(SorcererStreetMap Map)
        {
            SorcererStreetAudio Current = For(Map);
            if (Current == null)
            {
                return;
            }
            Current.PlayBoardMusic();
        }

        public static void PlayChangedBoardMusic(SorcererStreetMap Map, int PreviousBoardMusicSlot)
        {
            SorcererStreetAudio Current = For(Map);
            if (Current == null || Current.CreatureBattleMusicActive || Current.SpecialTerrainBookDrawTheme != null || Map.BoardMusicSlot == PreviousBoardMusicSlot)
            {
                return;
            }
            Current.PlayBoardMusic();
        }

        public static void PlaySpecialTerrainBookDrawMusic(SorcererStreetMap Map, string MusicPath)
        {
            SorcererStreetAudio Current = For(Map);
            if (Current == null || Current.SpecialTerrainBookDrawTheme != null)
            {
                return;
            }

            Current.SpecialTerrainBookDrawTheme = Current.LoadBoardMusic(MusicPath);
            PlayLoadedTheme(Current.SpecialTerrainBookDrawTheme, MusicPath);
        }

        public static void EndSpecialTerrainBookDrawMusic(SorcererStreetMap Map)
        {
            SorcererStreetAudio Current = For(Map);
            if (Current == null || Current.SpecialTerrainBookDrawTheme == null)
            {
                return;
            }

            Current.ReleaseSpecialTerrainBookDrawTheme();
            Current.PlayBoardMusic();
        }

        private void ReleaseSpecialTerrainBookDrawTheme()
        {
            if (SpecialTerrainBookDrawTheme == null)
            {
                return;
            }

            if (GameScreen.FMODSystem != null && GameScreen.FMODSystem.sndActiveBGM == SpecialTerrainBookDrawTheme)
            {
                GameScreen.FMODSystem.sndActiveBGM = null;
                GameScreen.FMODSystem.sndActiveBGMName = "";
            }

            Release(SpecialTerrainBookDrawTheme);
            SpecialTerrainBookDrawTheme = null;
        }

        public static void PlayCreatureBattleMusic(SorcererStreetMap Map)
        {
            SorcererStreetAudio Current = For(Map);
            if (Current == null)
            {
                return;
            }
            Current.PlayCreatureBattleMusic();
        }

        public static void PlayCreatureDeparture(SorcererStreetMap Map)
        {
            SorcererStreetAudio Current = For(Map);
            if (Current == null)
            {
                return;
            }
            Current.PlayCreatureDeparture();
        }

        public static void PlayCreaturePlacement(SorcererStreetMap Map)
        {
            SorcererStreetAudio Current = For(Map);
            if (Current == null)
            {
                return;
            }
            Current.PlayCreaturePlacement();
        }

        public static void PlayCreatureLanding(SorcererStreetMap Map)
        {
            SorcererStreetAudio Current = For(Map);
            if (Current == null)
            {
                return;
            }
            Current.PlayCreatureLanding();
        }

        public static void PlayRelocationLandChange(SorcererStreetMap Map)
        {
            SorcererStreetAudio Current = For(Map);
            if (Current == null)
            {
                return;
            }
            Current.PlayRelocationLandChange();
        }

        private static SorcererStreetAudio For(SorcererStreetMap Map)
        {
            if (Audio == null || Audio.Detached || Audio.Map != Map)
            {
                return null;
            }
            return Audio;
        }

        private void Update()
        {
            Voice.Update();
        }

        public void PlayYourTurn()
        {
            List<string> ListCue = new List<string>();
            AddRoundLine(ListCue);
            ListCue.Add(Narrator.YourTurnPath);
            Voice.Play(ListCue);
        }

        public void PlayGoal()
        {
            Voice.Play(Narrator.Single(Narrator.GoalPath));
        }

        public void PlayDraw(bool BookWasEmpty, bool DrewCard)
        {
            Voice.Play(Narrator.Draw(BookWasEmpty, DrewCard));
        }

        public void PlayDiscard()
        {
            Voice.Play(Narrator.Single(Narrator.DiscardPath));
        }

        public void PlaySummon(Card Card)
        {
            Voice.Play(Narrator.Summon(Card));
        }

        public void PlayBattleIntroduction(Card LeftCard, Card RightCard)
        {
            Voice.Play(Narrator.BattleIntroduction(LeftCard, RightCard));
        }

        public void PlayBattleResult(bool InvaderStanding, bool DefenderStanding)
        {
            Voice.Play(Narrator.Single(Narrator.BattleResultPath(InvaderStanding, DefenderStanding)));
        }

        public void PlayCheckpoint(Player Visitor)
        {
            Voice.Play(Narrator.Checkpoint(EveryCheckpointPassed(Visitor)));
        }

        public void PlayCastlePass(bool StartsNewLap, bool GoalReached)
        {
            List<string> ListCue = new List<string>();
            ListCue.Add(Narrator.CastlePassPath(StartsNewLap));
            if (GoalReached)
            {
                ListCue.Add(Narrator.GoalPath);
            }
            else if (StartsNewLap)
            {
                ListCue.Add(Narrator.GoodLuckPath);
            }

            Voice.Play(ListCue);
        }

        public void PlayTurnStart()
        {
            foreach (Team ActiveTeam in Map.DicTeam.Values)
            {
                if (Map.MagicGoal > 0 && ActiveTeam.TotalMagic > Map.MagicGoal)
                {
                    List<string> ListGoal = new List<string>();
                    AddRoundLine(ListGoal);
                    ListGoal.Add(Narrator.GoalPath);
                    Voice.Play(ListGoal);
                    return;
                }
            }
            PlayYourTurn();
        }

        private void AddRoundLine(List<string> ListCue)
        {
            if (!Map.SpeakNewRound)
            {
                return;
            }
            Map.SpeakNewRound = false;
            string Line = Narrator.RoundLine(Map.RoundLimit, Map.GameTurn);
            if (Line.Length == 0)
            {
                return;
            }
            if (Line == Narrator.CurtainPath)
            {
                if (Map.SpokeCurtain)
                {
                    return;
                }
                Map.SpokeCurtain = true;
            }
            ListCue.Add(Line);
        }

        public void PlayLandStop(Player Visitor, TerrainSorcererStreet Land, int MovementRemaining, bool SpeakWhilePassing)
        {
            if (MovementRemaining > 0 && !SpeakWhilePassing)
            {
                return;
            }
            List<string> ListCue = Narrator.LandStop(MovementRemaining < 0, LandPath(Visitor, Land));
            if (ListCue.Count == 0)
            {
                return;
            }
            Voice.Play(ListCue);
        }

        public void PlayMenuCursor()
        {
            PlayMenuSound(ref MenuCursorSound, "Content/SFX/Sorcerer Street/Menu/Menu Cursor.wav");
        }

        public void PlayMenuConfirm()
        {
            PlayMenuSound(ref MenuConfirmSound, "Content/SFX/Sorcerer Street/Menu/Menu Confirm.wav");
        }

        public void PlayMenuDeny()
        {
            Play(Map.sndDeny);
        }

        public void PlayMenuCancel()
        {
            PlayMenuSound(ref MenuCancelSound, "Content/SFX/Sorcerer Street/Menu/Menu Cancel.wav");
        }

        public void PlayBoardMusic()
        {
            CreatureBattleMusicActive = false;
            Map.UpdateSelectedBoardMusic();
            if (Map.BoardMusicSlot == 1 && Map.sndSecondBoardTheme != null)
            {
                PlayLoadedTheme(Map.sndSecondBoardTheme, Map.sndSecondBoardThemePath);
            }
            else
            {
                PlayLoadedTheme(Map.sndBattleTheme, Map.sndBattleThemePath);
            }
        }

        public void PlayCreatureBattleMusic()
        {
            if (Map.sndCreatureBattleTheme == null)
            {
                return;
            }
            CreatureBattleMusicActive = true;
            PlayLoadedTheme(Map.sndCreatureBattleTheme, Map.sndCreatureBattleThemePath);
        }

        public static string GetSecondBoardMusicPath(string BoardMusicPath)
        {
            return GetNamedBoardMusicPath(BoardMusicPath, " 2");
        }

        public static string GetCreatureBattleMusicPath(string BoardMusicPath)
        {
            return GetNamedBoardMusicPath(BoardMusicPath, " Battle");
        }

        private static string GetNamedBoardMusicPath(string BoardMusicPath, string Suffix)
        {
            if (string.IsNullOrEmpty(BoardMusicPath))
            {
                return "";
            }

            string DirectoryName = Path.GetDirectoryName(BoardMusicPath);
            string FileName = Path.GetFileNameWithoutExtension(BoardMusicPath) + Suffix + Path.GetExtension(BoardMusicPath);
            if (string.IsNullOrEmpty(DirectoryName))
            {
                return FileName;
            }
            return Path.Combine(DirectoryName, FileName);
        }

        public void LoadCompanionBoardMusic()
        {
            Map.sndSecondBoardThemePath = GetSecondBoardMusicPath(Map.sndBattleThemePath);
            Map.sndCreatureBattleThemePath = GetCreatureBattleMusicPath(Map.sndBattleThemePath);

            if (Map.sndBattleTheme == null)
            {
                Map.sndBattleTheme = LoadBoardMusic(Map.sndBattleThemePath);
            }

            Map.sndSecondBoardTheme = LoadBoardMusic(Map.sndSecondBoardThemePath);
            Map.sndCreatureBattleTheme = LoadBoardMusic(Map.sndCreatureBattleThemePath);
        }

        public void PlayCreatureDeparture()
        {
            if (Map.IsServer || Map.Content == null || GameScreen.FMODSystem == null || !FMOD.SoundSystem.AudioFound)
            {
                return;
            }

            if (CreatureDepartureSound == null)
            {
                CreatureDepartureSound = new FMOD.FMODSound(GameScreen.FMODSystem, "Content/SFX/Sorcerer Street/Spells/Card Movement.wav");
            }
            CreatureDepartureSound.Play();
        }

        public void PlayCreaturePlacement()
        {
            if (Map.IsServer || Map.Content == null || GameScreen.FMODSystem == null || !FMOD.SoundSystem.AudioFound)
            {
                return;
            }

            if (CreaturePlacementSound == null)
            {
                CreaturePlacementSound = new FMOD.FMODSound(GameScreen.FMODSystem, "Content/SFX/Sorcerer Street/Battle/Creature Relocation.wav");
            }
            CreaturePlacementSound.Play();
        }

        public void PlayCreatureLanding()
        {
            if (Map.IsServer || Map.Content == null || GameScreen.FMODSystem == null || !FMOD.SoundSystem.AudioFound)
            {
                return;
            }

            if (CreatureLandingSound == null)
            {
                CreatureLandingSound = new FMOD.FMODSound(GameScreen.FMODSystem, "Content/SFX/Sorcerer Street/Battle/Creature Relocation Landing.wav");
            }
            CreatureLandingSound.Play();
        }

        public void PlayRelocationLandChange()
        {
            if (Map.IsServer || Map.Content == null || GameScreen.FMODSystem == null || !FMOD.SoundSystem.AudioFound)
            {
                return;
            }

            if (CreatureRelocationLandChangeSound == null)
            {
                CreatureRelocationLandChangeSound = new FMOD.FMODSound(GameScreen.FMODSystem, Path.Combine(Map.Content.RootDirectory, "SFX/Sorcerer Street/Battle/Creature Relocation Land Change.wav"));
            }
            CreatureRelocationLandChangeSound.Play(0.75f);
        }

        // The story boards that turn play their own sound with the turn.
        public void PlayBoardRotation(string RotationSoundPath)
        {
            if (Map.IsServer || Map.Content == null || GameScreen.FMODSystem == null || !FMOD.SoundSystem.AudioFound)
            {
                return;
            }

            FMOD.FMODSound RotationSound;
            if (!DicBoardRotationSoundByPath.TryGetValue(RotationSoundPath, out RotationSound))
            {
                RotationSound = new FMOD.FMODSound(GameScreen.FMODSystem, Path.Combine(Map.Content.RootDirectory, RotationSoundPath));
                DicBoardRotationSoundByPath.Add(RotationSoundPath, RotationSound);
            }
            RotationSound.Play(0.75f);
        }

        public void ReleaseBoardRotationSounds()
        {
            foreach (FMOD.FMODSound RotationSound in DicBoardRotationSoundByPath.Values)
            {
                Release(RotationSound);
            }
            DicBoardRotationSoundByPath.Clear();
        }

        public void ReleaseArrivalSounds()
        {
            Release(CreatureDepartureSound);
            Release(CreaturePlacementSound);
            Release(CreatureLandingSound);
            Release(CreatureRelocationLandChangeSound);
            CreatureDepartureSound = null;
            CreaturePlacementSound = null;
            CreatureLandingSound = null;
            CreatureRelocationLandChangeSound = null;
        }

        public void ReleaseMenuSounds()
        {
            Release(MenuCursorSound);
            Release(MenuConfirmSound);
            Release(MenuCancelSound);
            MenuCursorSound = null;
            MenuConfirmSound = null;
            MenuCancelSound = null;
            Release(ShrineOpeningSound);
            Release(ShrineOminousOpeningSound);
            ShrineOpeningSound = null;
            ShrineOminousOpeningSound = null;
        }

        private void PlayMenuSound(ref FMOD.FMODSound Sound, string SoundPath)
        {
            if (Map.IsServer || GameScreen.FMODSystem == null || !FMOD.SoundSystem.AudioFound)
            {
                return;
            }
            if (!File.Exists(ContentPaths.GetReadPath(SoundPath)))
            {
                return;
            }
            if (Sound == null)
            {
                Sound = new FMOD.FMODSound(GameScreen.FMODSystem, SoundPath);
            }
            Sound.Play();
        }

        private string LandPath(Player Visitor, TerrainSorcererStreet Land)
        {
            string Type = Map.TerrainHolder.ListTerrainType[Land.TerrainTypeIndex];
            string ArrivalPath = Narrator.LandArrivalPath(Type);
            if (ArrivalPath.Length > 0)
            {
                return ArrivalPath;
            }
            if (!TerrainSorcererStreet.IsCreatureLand(Type) || Land.PlayerOwner == null)
            {
                return "";
            }
            bool OwnLand = Land.PlayerOwner == Visitor;
            bool AllyLand = !OwnLand && Land.PlayerOwner.TeamIndex == Visitor.TeamIndex;
            return Narrator.TerritoryPath(OwnLand, AllyLand);
        }

        private bool EveryCheckpointPassed(Player Visitor)
        {
            for (int C = 0; C < Map.ListCheckpoint.Count; C++)
            {
                if (!Visitor.ListPassedCheckpoint.Contains(Map.ListCheckpoint[C]))
                {
                    return false;
                }
            }
            return true;
        }

        private static void Play(FMOD.FMODSound Sound)
        {
            if (Sound != null)
            {
                Sound.Play();
            }
        }

        private FMOD.FMODSound LoadBoardMusic(string MusicPath)
        {
            if (string.IsNullOrEmpty(MusicPath) || GameScreen.FMODSystem == null)
            {
                return null;
            }

            string FullPath = "Content/Assets/BGM/" + MusicPath;
            FMOD.FMODSound Theme = new FMOD.FMODSound(GameScreen.FMODSystem, FullPath);
            Theme.SetLoop(true);
            return Theme;
        }

        private static void PlayLoadedTheme(FMOD.FMODSound Theme, string ThemePath)
        {
            if (GameScreen.FMODSystem == null || Theme == null || string.IsNullOrEmpty(ThemePath))
            {
                return;
            }
            if (GameScreen.FMODSystem.sndActiveBGMName == ThemePath)
            {
                return;
            }

            if (GameScreen.FMODSystem.sndActiveBGM != null)
            {
                GameScreen.FMODSystem.sndActiveBGM.Stop();
            }

            Theme.SetLoop(true);
            Theme.PlayAsBGM();
            GameScreen.FMODSystem.sndActiveBGMName = ThemePath;
        }

        private static void Release(FMOD.FMODSound Sound)
        {
            if (Sound == null)
            {
                return;
            }
            Sound.Stop();
            FMOD.SoundSystem.ReleaseSound(Sound);
        }
    }
}
