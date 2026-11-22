using System.Collections.Generic;
using ProjectEternity.Core;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Spoken card names and board lines. Card names sit beside the card file. Board lines live under Content/SFX/Sorcerer Street/Narrator.
    /// </summary>
    public sealed class Narrator
    {
        public const string YourTurnPath = "Content/SFX/Sorcerer Street/Narrator/It's your turn.wav";
        public const string GuidancePath = "Content/SFX/Sorcerer Street/Narrator/Follow the guidance of the cards.wav";
        public const string DrawnCardPath = "Content/SFX/Sorcerer Street/Narrator/You've drawn a card.wav";
        public const string BookRefilledPath = "Content/SFX/Sorcerer Street/Narrator/Your book has been refilled.wav";
        public const string DiscardPath = "Content/SFX/Sorcerer Street/Narrator/Discard a card.wav";
        public const string VersusPath = "Content/SFX/Sorcerer Street/Narrator/Battle/Versus.wav";
        public const string SummonPath = "Content/SFX/Sorcerer Street/Spells/Creature Summoning.wav";
        public const string AimForFortPath = "Content/SFX/Sorcerer Street/Narrator/Aim for the next Fort.wav";
        public const string AimForCastlePath = "Content/SFX/Sorcerer Street/Narrator/Aim for the Castle.wav";
        public const string CrossOverPath = "Content/SFX/Sorcerer Street/Narrator/Cross over to a new land.wav";
        public const string OwnTerritoryPath = "Content/SFX/Sorcerer Street/Narrator/You've stopped in your own territory.wav";
        public const string AllyTerritoryPath = "Content/SFX/Sorcerer Street/Narrator/You've stopped in ally territory.wav";
        public const string EnemyTerritoryPath = "Content/SFX/Sorcerer Street/Narrator/You've stopped in enemy territory.wav";
        public const string UnableToMovePath = "Content/SFX/Sorcerer Street/Narrator/You're unable to move.wav";
        public const string OfferingPath = "Content/SFX/Sorcerer Street/Narrator/Make an offering to your god.wav";
        public const string PurifyingWatersPath = "Content/SFX/Sorcerer Street/Narrator/Place your hands in its purifying waters.wav";
        public const string OraclePath = "Content/SFX/Sorcerer Street/Narrator/Receive the oracle of the gods.wav";
        public const string GoalPath = "Content/SFX/Sorcerer Street/Narrator/You have achieve the goal.wav";
        public const string OffenceVanquishedPath = "Content/SFX/Sorcerer Street/Narrator/Battle/The offence vanquish the enemy.wav";
        public const string DefenceWithstoodPath = "Content/SFX/Sorcerer Street/Narrator/Battle/The defence witstood the attack.wav";
        public const string NoOneSurvivedPath = "Content/SFX/Sorcerer Street/Narrator/Battle/No one survived the battle.wav";
        public const string PrepareForBattlePath = "Content/SFX/Sorcerer Street/Narrator/Battle/Prepare for battle.wav";
        public const string CastAgainPath = "Content/SFX/Sorcerer Street/Narrator/You may cast a spell again.wav";
        public const string RewardPath = "Content/SFX/Sorcerer Street/Narrator/You received a reward.wav";
        public const string MagicExhaustedPath = "Content/SFX/Sorcerer Street/Narrator/Magic power exhausted.wav";
        public const string InsufficientMagicPath = "Content/SFX/Sorcerer Street/Narrator/Insufficient magic power.wav";
        public const string SpellMissedPath = "Content/SFX/Sorcerer Street/Narrator/The spell could not find its target.wav";
        public const string CurtainPath = "Content/SFX/Sorcerer Street/Narrator/The curtain has fallen.wav";
        public const string TrueVictorPath = "Content/SFX/Sorcerer Street/Narrator/May the true victor be revealed.wav";
        public const string JudgementPath = "Content/SFX/Sorcerer Street/Narrator/The time of judgement is finally at hand.wav";
        public const string VictorPath = "Content/SFX/Sorcerer Street/Narrator/You are the victor of this battle.wav";
        public const string DefeatedPath = "Content/SFX/Sorcerer Street/Narrator/You have been defeated.wav";
        public const string GoodLuckPath = "Content/SFX/Sorcerer Street/Narrator/Good luck on your next journey.wav";
        public const string DrawPath = "Content/SFX/Sorcerer Street/Narrator/Battle/The Battle was a draw.wav";
        public const string WarpPath = "Content/SFX/Sorcerer Street/Narrator/Warp to an unknown land.wav";
        public const string RouteChangedPath = "Content/SFX/Sorcerer Street/Narrator/The route has changed.wav";
        public const string FiveRoundsPath = "Content/SFX/Sorcerer Street/Narrator/5 rounds remaining.wav";
        public const string FourRoundsPath = "Content/SFX/Sorcerer Street/Narrator/4 rounds remaining.wav";
        public const string ThreeRoundsPath = "Content/SFX/Sorcerer Street/Narrator/3 rounds remaining.wav";
        public const string TwoRoundsPath = "Content/SFX/Sorcerer Street/Narrator/2 rounds remaining.wav";
        public const string FinalRoundPath = "Content/SFX/Sorcerer Street/Narrator/Final round.wav";
        public const string SuddenDeathPath = "Content/SFX/Sorcerer Street/Narrator/Sudden death rules now apply.wav";

        private readonly List<string> ListPath;
        private int NextIndex;
        private FMOD.FMODSound CurrentSound;

        public Narrator()
        {
            ListPath = new List<string>();
        }


        public void Update()
        {
            if (NextIndex >= ListPath.Count)
            {
                return;
            }
            if (CurrentSound != null && CurrentSound.IsPlaying())
            {
                return;
            }
            PlayNext();
        }

        public void Stop()
        {
            if (CurrentSound != null)
            {
                CurrentSound.Stop();
                CurrentSound = null;
            }
            ListPath.Clear();
            NextIndex = 0;
        }

        public void Play(List<string> ListCue)
        {
            if (CurrentSound != null)
            {
                CurrentSound.Stop();
                CurrentSound = null;
            }
            ListPath.Clear();
            List<string> ListExisting = KeepExisting(ListCue);
            for (int C = 0; C < ListExisting.Count; C++)
            {
                ListPath.Add(ListExisting[C]);
            }
            NextIndex = 0;
            if (ListPath.Count == 0)
            {
                return;
            }
            PlayNext();
        }

        public static List<string> Single(string Path)
        {
            List<string> ListCue = new List<string>();
            ListCue.Add(Path);
            return ListCue;
        }

        public static List<string> Draw(bool BookWasEmpty, bool DrewCard)
        {
            List<string> ListCue = new List<string>();
            if (BookWasEmpty)
            {
                ListCue.Add(BookRefilledPath);
            }
            if (DrewCard)
            {
                ListCue.Add(DrawnCardPath);
            }
            return ListCue;
        }

        public static List<string> Summon(Card Card)
        {
            List<string> ListCue = new List<string>();
            ListCue.Add(CardVoicePath(Card));
            ListCue.Add(SummonPath);
            return ListCue;
        }

        public static List<string> BattleIntroduction(Card LeftCard, Card RightCard)
        {
            List<string> ListCue = new List<string>();
            ListCue.Add(PrepareForBattlePath);
            List<string> ListNames = BattleIntroductionPaths(CardVoicePath(LeftCard), VersusPath, CardVoicePath(RightCard));
            for (int C = 0; C < ListNames.Count; C++)
            {
                ListCue.Add(ListNames[C]);
            }
            return ListCue;
        }

        public static List<string> MatchEnd(bool LocalWon, bool LocalLost)
        {
            List<string> ListCue = new List<string>();
            ListCue.Add(JudgementPath);
            ListCue.Add(TrueVictorPath);
            if (LocalWon)
            {
                ListCue.Add(VictorPath);
            }
            if (LocalLost)
            {
                ListCue.Add(DefeatedPath);
            }
            ListCue.Add(CurtainPath);
            ListCue.Add(GoodLuckPath);
            return ListCue;
        }

        public static string RoundLine(int RoundLimit, int GameTurn)
        {
            if (RoundLimit <= 0)
            {
                return "";
            }
            int Remaining = RoundLimit - GameTurn + 1;
            if (Remaining == 5)
            {
                return FiveRoundsPath;
            }
            if (Remaining == 4)
            {
                return FourRoundsPath;
            }
            if (Remaining == 3)
            {
                return ThreeRoundsPath;
            }
            if (Remaining == 2)
            {
                return TwoRoundsPath;
            }
            if (Remaining == 1)
            {
                return FinalRoundPath;
            }
            if (Remaining <= 0)
            {
                return CurtainPath;
            }
            return "";
        }

        public static List<string> Checkpoint(bool CastleIsNext)
        {
            List<string> ListCue = new List<string>();
            ListCue.Add(CheckpointPath(CastleIsNext));
            ListCue.Add(RewardPath);
            return ListCue;
        }

        public static List<string> BattleIntroductionPaths(string LeftVoice, string VersusVoice, string RightVoice)
        {
            List<string> ListCue = new List<string>();
            ListCue.Add(LeftVoice);
            ListCue.Add(VersusVoice);
            ListCue.Add(RightVoice);
            return ListCue;
        }

        public static List<string> KeepExisting(List<string> ListCue)
        {
            List<string> ListExisting = new List<string>();
            for (int C = 0; C < ListCue.Count; C++)
            {
                if (!string.IsNullOrEmpty(ListCue[C]) && File.Exists(ContentPaths.GetReadPath(ListCue[C])))
                {
                    ListExisting.Add(ListCue[C]);
                }
            }
            return ListExisting;
        }

        public static string CheckpointPath(bool CastleIsNext)
        {
            if (CastleIsNext)
            {
                return AimForCastlePath;
            }
            return AimForFortPath;
        }

        public static string CastlePassPath(bool StartsNewLap)
        {
            if (StartsNewLap)
            {
                return CrossOverPath;
            }
            return AimForFortPath;
        }

        public static string LandArrivalPath(string Type)
        {
            if (Type == TerrainSorcererStreet.Temple)
            {
                return OfferingPath;
            }
            if (Type == TerrainSorcererStreet.Shrine)
            {
                return OraclePath;
            }
            if (Type == TerrainSorcererStreet.FortuneTeller)
            {
                return GuidancePath;
            }
            if (Type == TerrainSorcererStreet.Fountain)
            {
                return PurifyingWatersPath;
            }
            if (Type == TerrainSorcererStreet.Warp)
            {
                return WarpPath;
            }
            return "";
        }

        public static string TerritoryPath(bool OwnLand, bool AllyLand)
        {
            if (OwnLand)
            {
                return OwnTerritoryPath;
            }
            if (AllyLand)
            {
                return AllyTerritoryPath;
            }
            return EnemyTerritoryPath;
        }

        public static string BattleResultPath(bool InvaderStanding, bool DefenderStanding)
        {
            if (InvaderStanding && DefenderStanding)
            {
                return DrawPath;
            }
            if (DefenderStanding)
            {
                return DefenceWithstoodPath;
            }
            if (InvaderStanding)
            {
                return OffenceVanquishedPath;
            }
            return NoOneSurvivedPath;
        }

        public bool IsSpeaking()
        {
            if (NextIndex < ListPath.Count)
            {
                return true;
            }
            return CurrentSound != null && CurrentSound.IsPlaying();
        }

        public static List<string> LandStop(bool UnableToMove, string LandPath)
        {
            List<string> ListCue = new List<string>();
            if (UnableToMove)
            {
                ListCue.Add(UnableToMovePath);
            }
            if (!string.IsNullOrEmpty(LandPath))
            {
                ListCue.Add(LandPath);
            }
            return ListCue;
        }

        public static string CardFolder(string CardType)
        {
            if (CardType == CreatureCard.CreatureCardType)
            {
                return "Creature Cards";
            }
            if (CardType == SpellCard.SpellCardType)
            {
                return "Spell Cards";
            }
            if (CardType == ItemCard.ItemCardType)
            {
                return "Item Cards";
            }
            return "";
        }

        public static string CardVoiceRelativePath(Card Card)
        {
            if (Card == null || string.IsNullOrEmpty(Card.Path))
            {
                return "";
            }
            string Folder = CardFolder(Card.CardType);
            if (Folder.Length == 0)
            {
                return "";
            }
            string CardPath = Card.Path.Replace('/', Path.DirectorySeparatorChar);
            return Path.Combine("Content", "Sorcerer Street", Folder, CardPath + ".mp3");
        }

        public static string CardVoicePath(Card Card)
        {
            string RelativePath = CardVoiceRelativePath(Card);
            if (RelativePath.Length == 0 || !File.Exists(ContentPaths.GetReadPath(RelativePath)))
            {
                return "";
            }
            return RelativePath;
        }

        private void PlayNext()
        {
            if (GameScreen.FMODSystem == null)
            {
                NextIndex = ListPath.Count;
                return;
            }
            if (NextIndex >= ListPath.Count)
            {
                CurrentSound = null;
                return;
            }
            string Path = ListPath[NextIndex];
            NextIndex++;
            CurrentSound = new FMOD.FMODSound(GameScreen.FMODSystem, Path);
            CurrentSound.SetLoop(false);
            CurrentSound.Play();
        }
    }
}
