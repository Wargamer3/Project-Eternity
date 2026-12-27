using System.Collections.Generic;
using System.IO;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetAudio
    {
        private static SorcererStreetAudio Audio;

        private readonly SorcererStreetMap Map;
        private readonly Narrator Voice;
        private bool CreatureBattleMusicActive;

        private FMOD.FMODSound SpecialTerrainBookDrawTheme;
        private readonly FMOD.FMODSound CreatureDepartureSound;
        private readonly FMOD.FMODSound CreaturePlacementSound;
        private readonly FMOD.FMODSound CreatureLandingSound;
        private readonly FMOD.FMODSound CreatureRelocationLandChangeSound;
        private readonly FMOD.FMODSound MenuCursorSound;
        private readonly FMOD.FMODSound MenuConfirmSound;
        private readonly FMOD.FMODSound MenuCancelSound;
        private readonly FMOD.FMODSound CardDiscardSound;
        private readonly FMOD.FMODSound ShrineOpeningSound;
        private readonly FMOD.FMODSound ShrineOminousOpeningSound;
        private readonly Dictionary<string, FMOD.FMODSound> DicBoardSoundByPath;

        private SorcererStreetAudio(SorcererStreetMap Map)
        {
            Voice = new Narrator();
            this.Map = Map;
            DicBoardSoundByPath = new Dictionary<string, FMOD.FMODSound>();
            CreatureDepartureSound = LoadSound("Content/SFX/Sorcerer Street/Spells/Card Movement.wav");
            CreaturePlacementSound = LoadSound("Content/SFX/Sorcerer Street/Battle/Creature Relocation.wav");
            CreatureLandingSound = LoadSound("Content/SFX/Sorcerer Street/Battle/Creature Relocation Landing.wav");
            CreatureRelocationLandChangeSound = LoadSound("Content/SFX/Sorcerer Street/Battle/Creature Relocation Land Change.wav");
            MenuCursorSound = LoadSound("Content/SFX/Sorcerer Street/Menu/Menu Cursor.wav");
            MenuConfirmSound = LoadSound("Content/SFX/Sorcerer Street/Menu/Menu Confirm.wav");
            MenuCancelSound = LoadSound("Content/SFX/Sorcerer Street/Menu/Menu Cancel.wav");
            CardDiscardSound = LoadSound("Content/SFX/Sorcerer Street/Terrain/Fountain Discard.wav");
            ShrineOpeningSound = LoadSound("Content/SFX/Sorcerer Street/Shrines/Shrine Opening.wav");
            ShrineOminousOpeningSound = LoadSound("Content/SFX/Sorcerer Street/Shrines/Shrine Ominous Opening.wav");
        }

        public static void Load(SorcererStreetMap Map)
        {
            if (Audio != null)
            {
                Audio.ReleaseSpecialTerrainBookDrawTheme();
                Audio.ReleaseBoardMusic();
                Audio.ReleaseSounds();
                Audio.ReleaseBoardSounds();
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
            Audio.ReleaseBoardMusic();
            Audio.ReleaseSounds();
            Audio.ReleaseBoardSounds();
            Audio.Voice.Stop();
            Audio = null;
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

        public static void PlayCardName(SorcererStreetMap Map, Card Card)
        {
            SorcererStreetAudio Current = For(Map);
            if (Current == null)
            {
                return;
            }
            Current.PlayCardName(Card);
        }

        public static void PlayVersus(SorcererStreetMap Map)
        {
            SorcererStreetAudio Current = For(Map);
            if (Current == null)
            {
                return;
            }
            Current.PlayVersus();
        }

        public static void PlayPrepareForBattle(SorcererStreetMap Map)
        {
            SorcererStreetAudio Current = For(Map);
            if (Current == null)
            {
                return;
            }
            Current.PlayPrepareForBattle();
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

        public static void PlayMatchEnd(SorcererStreetMap Map, Player Winner)
        {
            SorcererStreetAudio Current = For(Map);
            if (Current == null)
            {
                return;
            }
            bool LocalWon = false;
            bool LocalLost = false;
            for (int P = 0; P < Map.ListPlayer.Count; P++)
            {
                Player ControlledPlayer = Map.ListPlayer[P];
                if (!ControlledPlayer.IsPlayerControlled || ControlledPlayer.TeamIndex < 0)
                {
                    continue;
                }
                if (ControlledPlayer.TeamIndex == Winner.TeamIndex)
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

        public static void PlayBoardSound(SorcererStreetMap Map, string BoardSoundPath)
        {
            SorcererStreetAudio Current = For(Map);
            if (Current == null)
            {
                return;
            }
            Current.PlayBoardSound(BoardSoundPath);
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

        public static void PlayGoalReached(SorcererStreetMap Map)
        {
            SorcererStreetAudio Current = For(Map);
            if (Current == null)
            {
                return;
            }

            Current.PlayGoalReached();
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
                Play(Current.ShrineOminousOpeningSound);
            }
            else
            {
                Play(Current.ShrineOpeningSound);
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

        public static void PlayCardDiscarded(SorcererStreetMap Map)
        {
            SorcererStreetAudio Current = For(Map);
            if (Current == null)
            {
                return;
            }
            Current.PlayCardDiscarded();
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

            Current.SpecialTerrainBookDrawTheme = Current.LoadBoardMusic(MusicPath, FMOD.FMODSound.LoadingModes.Stream);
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
            ReleaseTheme(SpecialTerrainBookDrawTheme);
            SpecialTerrainBookDrawTheme = null;
        }

        private void ReleaseBoardMusic()
        {
            ReleaseTheme(Map.sndBattleTheme);
            ReleaseTheme(Map.sndSecondBoardTheme);
            ReleaseTheme(Map.sndCreatureBattleTheme);
            Map.sndBattleTheme = null;
            Map.sndSecondBoardTheme = null;
            Map.sndCreatureBattleTheme = null;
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
            if (Audio == null || Audio.Map != Map)
            {
                return null;
            }
            return Audio;
        }

        private void Update()
        {
            Voice.Update();
        }

        public void PlayDraw(bool BookWasEmpty, bool DrewCard)
        {
            Voice.Play(Narrator.Draw(BookWasEmpty, DrewCard));
        }

        public void PlayDiscard()
        {
            Voice.Play(Narrator.Single(Narrator.DiscardPath));
        }

        public void PlayCardName(Card Card)
        {
            Voice.Play(Narrator.CardName(Card));
        }

        public void PlayVersus()
        {
            Voice.Play(Narrator.Single(Narrator.VersusPath));
        }

        public void PlayPrepareForBattle()
        {
            Voice.Play(Narrator.Single(Narrator.PrepareForBattlePath));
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

        public void PlayGoalReached()
        {
            Voice.Play(Narrator.Single(Narrator.GoalPath));
        }

        public void PlayTurnStart()
        {
            List<string> ListCue = new List<string>();
            AddRoundLine(ListCue);
            if (Map.ListPlayer[Map.ActivePlayerIndex].IsPlayerControlled)
            {
                ListCue.Add(Narrator.YourTurnPath);
            }

            if (ListCue.Count > 0)
            {
                Voice.Play(ListCue);
            }
        }

        private void AddRoundLine(List<string> ListCue)
        {
            if (!Map.SpeakNewRound)
            {
                return;
            }
            Map.SpeakNewRound = false;
            if (Map.HasPathSwitch && Map.PathSwitches.ChangedThisRound)
            {
                ListCue.Add(Narrator.RouteChangedPath);
            }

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
            Play(MenuCursorSound);
        }

        public void PlayMenuConfirm()
        {
            Play(MenuConfirmSound);
        }

        public void PlayMenuDeny()
        {
            Play(Map.sndDeny);
        }

        public void PlayMenuCancel()
        {
            Play(MenuCancelSound);
        }

        public void PlayCardDiscarded()
        {
            Play(CardDiscardSound);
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
                Map.sndBattleTheme = LoadBoardMusic(Map.sndBattleThemePath, FMOD.FMODSound.LoadingModes.BackgroundStream);
            }

            Map.sndSecondBoardTheme = LoadBoardMusic(Map.sndSecondBoardThemePath, FMOD.FMODSound.LoadingModes.BackgroundStream);
            Map.sndCreatureBattleTheme = LoadBoardMusic(Map.sndCreatureBattleThemePath, FMOD.FMODSound.LoadingModes.BackgroundStream);
        }

        public void PlayCreatureDeparture()
        {
            Play(CreatureDepartureSound);
        }

        public void PlayCreaturePlacement()
        {
            Play(CreaturePlacementSound);
        }

        public void PlayCreatureLanding()
        {
            Play(CreatureLandingSound);
        }

        public void PlayRelocationLandChange()
        {
            Play(CreatureRelocationLandChangeSound, 0.75f);
        }

        public void PlayBoardSound(string BoardSoundPath)
        {
            if (Map.IsServer || Map.Content == null || GameScreen.FMODSystem == null || !FMOD.SoundSystem.AudioFound)
            {
                return;
            }

            FMOD.FMODSound BoardSound;
            if (!DicBoardSoundByPath.TryGetValue(BoardSoundPath, out BoardSound))
            {
                BoardSound = new FMOD.FMODSound(GameScreen.FMODSystem, Path.Combine(Map.Content.RootDirectory, BoardSoundPath));
                DicBoardSoundByPath.Add(BoardSoundPath, BoardSound);
            }
            BoardSound.Play(0.75f);
        }

        public void ReleaseBoardSounds()
        {
            foreach (FMOD.FMODSound BoardSound in DicBoardSoundByPath.Values)
            {
                Release(BoardSound);
            }
            DicBoardSoundByPath.Clear();
        }

        private FMOD.FMODSound LoadSound(string SoundPath)
        {
            if (Map.IsServer || GameScreen.FMODSystem == null)
            {
                return null;
            }

            return new FMOD.FMODSound(GameScreen.FMODSystem, SoundPath, FMOD.FMODSound.LoadingModes.Background);
        }

        public void ReleaseSounds()
        {
            Release(CreatureDepartureSound);
            Release(CreaturePlacementSound);
            Release(CreatureLandingSound);
            Release(CreatureRelocationLandChangeSound);
            Release(MenuCursorSound);
            Release(MenuConfirmSound);
            Release(MenuCancelSound);
            Release(CardDiscardSound);
            Release(ShrineOpeningSound);
            Release(ShrineOminousOpeningSound);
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

        private static void Play(FMOD.FMODSound Sound, float Volume = 1f)
        {
            if (Sound != null)
            {
                Sound.Play(Volume);
            }
        }

        private FMOD.FMODSound LoadBoardMusic(string MusicPath, FMOD.FMODSound.LoadingModes LoadingMode)
        {
            if (string.IsNullOrEmpty(MusicPath) || GameScreen.FMODSystem == null)
            {
                return null;
            }

            //A board without a second music keeps the first one, and one without a battle music keeps the music of the board.
            string FullPath = "Content/Assets/BGM/" + MusicPath;
            if (!File.Exists(ContentPaths.GetReadPath(FullPath)))
            {
                return null;
            }

            return new FMOD.FMODSound(GameScreen.FMODSystem, FullPath, LoadingMode);
        }

        private static void PlayLoadedTheme(FMOD.FMODSound Theme, string ThemePath)
        {
            if (GameScreen.FMODSystem == null || Theme == null || string.IsNullOrEmpty(ThemePath))
            {
                return;
            }
            if (GameScreen.FMODSystem.sndActiveBGM == Theme && Theme.IsPlaying())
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

        private static void ReleaseTheme(FMOD.FMODSound Theme)
        {
            if (Theme == null)
            {
                return;
            }

            if (GameScreen.FMODSystem.sndActiveBGM == Theme)
            {
                GameScreen.FMODSystem.sndActiveBGM = null;
                GameScreen.FMODSystem.sndActiveBGMName = "";
            }

            Release(Theme);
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
