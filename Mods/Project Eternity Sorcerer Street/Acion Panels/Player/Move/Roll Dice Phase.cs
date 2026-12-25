using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public partial class ActionPanelRollDicePhase : ActionPanelSorcererStreet
    {
        private const string PanelName = "Roll Dice";

        private int ActivePlayerIndex;
        private Player ActivePlayer;
        private PlayerCharacterAIParameters PlayerAIParameter;

        private readonly Random Random;
        private readonly Vector2 DicePosition;
        private int VisibleDiceValue;
        private int MinimumDiceValue;
        private int MaximumDiceValue;
        private int ForcedDiceValue;
        private int DiceCount;

        private double AnimationTimer;
        private double AITimer;

        public ActionPanelRollDicePhase(SorcererStreetMap Map)
            : base(PanelName, Map, false)
        {
            Random = new Random();
            DicePosition = new Vector2(Constants.Width / 2 - 20, Constants.Height / 2 - 25);
        }

        public ActionPanelRollDicePhase(SorcererStreetMap Map, int ActivePlayerIndex)
            : base(PanelName, Map, false)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            PlayerAIParameter = ActivePlayer.Inventory.Character.Character.PlayerCharacterAIParameter;

            Random = new Random();
            DicePosition = new Vector2(Constants.Width / 2, Constants.Height / 2);
        }

        public override void OnSelect()
        {
            Player.PlayerAbilities Abilities = ActivePlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
            GetDieRange(Map, Abilities, out MinimumDiceValue, out MaximumDiceValue);
            DiceCount = GetDiceCount(Map, Abilities);
            ForcedDiceValue = Abilities.DiceValue;
            VisibleDiceValue = NextDiceValue();
        }

        public static void GetDiceRange(SorcererStreetMap Map, Player.PlayerAbilities Abilities, out int MinimumRoll, out int MaximumRoll)
        {
            GetDieRange(Map, Abilities, out MinimumRoll, out MaximumRoll);
            int RolledDiceCount = GetDiceCount(Map, Abilities);
            MinimumRoll *= RolledDiceCount;
            MaximumRoll *= RolledDiceCount;
        }

        private static int GetDiceCount(SorcererStreetMap Map, Player.PlayerAbilities Abilities)
        {
            if (Abilities.DiceValue >= 0)
            {
                return 1;
            }

            if (Abilities.DiceCount > 0)
            {
                return Abilities.DiceCount;
            }

            //These effects give the range of the whole roll.
            if (Abilities.DiceValueMin >= 0 || Abilities.DiceValueMax >= 0 || Map.GetGlobalCreatureAbilities().RestrictNormalDieToFourThroughSix)
            {
                return 1;
            }

            return Map.NormalDiceCount;
        }

        /// <summary>
        /// Number of ways the player's dice can give the roll.
        /// </summary>
        public static int GetRollCombinationCount(SorcererStreetMap Map, Player.PlayerAbilities Abilities, int Roll)
        {
            GetDieRange(Map, Abilities, out int MinimumDieValue, out int MaximumDieValue);
            return GetRollCombinationCount(Roll, GetDiceCount(Map, Abilities), MinimumDieValue, MaximumDieValue);
        }

        private static int GetRollCombinationCount(int Roll, int DiceCount, int MinimumDieValue, int MaximumDieValue)
        {
            if (DiceCount == 0)
            {
                if (Roll == 0)
                {
                    return 1;
                }

                return 0;
            }

            int CombinationCount = 0;
            for (int V = MinimumDieValue; V <= MaximumDieValue; V++)
            {
                CombinationCount += GetRollCombinationCount(Roll - V, DiceCount - 1, MinimumDieValue, MaximumDieValue);
            }

            return CombinationCount;
        }

        private static void GetDieRange(SorcererStreetMap Map, Player.PlayerAbilities Abilities, out int MinimumRoll, out int MaximumRoll)
        {
            if (Abilities.DiceValue >= 0)
            {
                MinimumRoll = Abilities.DiceValue;
                MaximumRoll = Abilities.DiceValue;
                return;
            }

            MinimumRoll = Map.LowestDieRoll;
            MaximumRoll = Map.HighestDieRoll;
            if (Map.GetGlobalCreatureAbilities().RestrictNormalDieToFourThroughSix)
            {
                MinimumRoll = 4;
                MaximumRoll = 6;
            }
            if (Abilities.DiceValueMin >= 0)
            {
                MinimumRoll = Abilities.DiceValueMin;
            }
            if (Abilities.DiceValueMax >= 0)
            {
                MaximumRoll = Abilities.DiceValueMax;
            }
        }

        private int NextDiceValue()
        {
            if (ForcedDiceValue >= 0)
            {
                return ForcedDiceValue;
            }
            int DiceTotal = 0;
            for (int D = 0; D < DiceCount; D++)
            {
                DiceTotal += Random.Next(MinimumDiceValue, MaximumDiceValue + 1);
            }

            return DiceTotal;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            AITimer += gameTime.ElapsedGameTime.TotalSeconds;

            if (ActivePlayer.IsAIControlled())
            {
                if (AITimer > 2)
                {
                    RollDice();
                }
                else
                {
                    AnimateVisibleDiceValue(gameTime);
                }
                return;
            }

            if (KeyboardHelper.KeyReleased(Microsoft.Xna.Framework.Input.Keys.D1) || KeyboardHelper.KeyReleased(Microsoft.Xna.Framework.Input.Keys.NumPad1))
            {
                AddToPanelListAndSelect(new ActionPanelMovementPhase(Map, ActivePlayerIndex, 1, ActivePlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).Backward));
            }
            else if (KeyboardHelper.KeyReleased(Microsoft.Xna.Framework.Input.Keys.D2) || KeyboardHelper.KeyReleased(Microsoft.Xna.Framework.Input.Keys.NumPad2))
            {
                AddToPanelListAndSelect(new ActionPanelMovementPhase(Map, ActivePlayerIndex, 2, ActivePlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).Backward));
            }
            else if (KeyboardHelper.KeyReleased(Microsoft.Xna.Framework.Input.Keys.D3) || KeyboardHelper.KeyReleased(Microsoft.Xna.Framework.Input.Keys.NumPad3))
            {
                AddToPanelListAndSelect(new ActionPanelMovementPhase(Map, ActivePlayerIndex, 3, ActivePlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).Backward));
            }
            else if (KeyboardHelper.KeyReleased(Microsoft.Xna.Framework.Input.Keys.D4) || KeyboardHelper.KeyReleased(Microsoft.Xna.Framework.Input.Keys.NumPad4))
            {
                AddToPanelListAndSelect(new ActionPanelMovementPhase(Map, ActivePlayerIndex, 4, ActivePlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).Backward));
            }
            else if (KeyboardHelper.KeyReleased(Microsoft.Xna.Framework.Input.Keys.D5) || KeyboardHelper.KeyReleased(Microsoft.Xna.Framework.Input.Keys.NumPad5))
            {
                AddToPanelListAndSelect(new ActionPanelMovementPhase(Map, ActivePlayerIndex, 5, ActivePlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).Backward));
            }
            else if (KeyboardHelper.KeyReleased(Microsoft.Xna.Framework.Input.Keys.D6) || KeyboardHelper.KeyReleased(Microsoft.Xna.Framework.Input.Keys.NumPad6))
            {
                AddToPanelListAndSelect(new ActionPanelMovementPhase(Map, ActivePlayerIndex, 6, ActivePlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).Backward));
            }
            else if (KeyboardHelper.KeyReleased(Microsoft.Xna.Framework.Input.Keys.D7) || KeyboardHelper.KeyReleased(Microsoft.Xna.Framework.Input.Keys.NumPad7))
            {
                AddToPanelListAndSelect(new ActionPanelMovementPhase(Map, ActivePlayerIndex, 7, ActivePlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).Backward));
            }
            else if (KeyboardHelper.KeyReleased(Microsoft.Xna.Framework.Input.Keys.D8) || KeyboardHelper.KeyReleased(Microsoft.Xna.Framework.Input.Keys.NumPad8))
            {
                AddToPanelListAndSelect(new ActionPanelMovementPhase(Map, ActivePlayerIndex, 8, ActivePlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).Backward));
            }
            else if (KeyboardHelper.KeyReleased(Microsoft.Xna.Framework.Input.Keys.D9) || KeyboardHelper.KeyReleased(Microsoft.Xna.Framework.Input.Keys.NumPad9))
            {
                AddToPanelListAndSelect(new ActionPanelMovementPhase(Map, ActivePlayerIndex, 9, ActivePlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).Backward));
            }
            else if (KeyboardHelper.KeyReleased(Microsoft.Xna.Framework.Input.Keys.D0) || KeyboardHelper.KeyReleased(Microsoft.Xna.Framework.Input.Keys.NumPad0))
            {
                AddToPanelListAndSelect(new ActionPanelMovementPhase(Map, ActivePlayerIndex, 0, ActivePlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).Backward));
            }
            else if (InputHelper.InputConfirmPressed())
            {
                SorcererStreetAudio.PlayMenuConfirm(Map);
                RollDice();
            }
            else if (InputHelper.InputDownPressed())
            {
                SorcererStreetAudio.PlayMenuCursor(Map);
                RemoveFromPanelList(this);
                AddToPanelListAndSelect(new ActionPanelSpellCardSelectionPhase(Map, ActivePlayerIndex));
            }
            else
            {
                AnimateVisibleDiceValue(gameTime);
            }
        }

        private void AnimateVisibleDiceValue(GameTime gameTime)
        {
            if (ForcedDiceValue >= 0)
            {
                VisibleDiceValue = ForcedDiceValue;
                return;
            }

            AnimationTimer += gameTime.ElapsedGameTime.TotalSeconds;
            if (AnimationTimer >= 0.05)
            {
                VisibleDiceValue = NextDiceValue();
                AnimationTimer = 0;
            }
        }

        public override void UpdatePassive(GameTime gameTime)
        {
            if (ForcedDiceValue >= 0)
            {
                VisibleDiceValue = ForcedDiceValue;
            }
            else
            {
                VisibleDiceValue = NextDiceValue();
            }
        }

        public void RollDice()
        {
            ActivePlayer.TurnRoll = VisibleDiceValue;
            EnchantHelper.StartNextMoveLifetimes(ActivePlayer, ActivePlayerIndex);
            Player ReleasedPlayer = ShrinePlayerEnchantment.ReleaseImprisonedPlayers(Map, VisibleDiceValue);
            Map.ActivateDiceRolled(ActivePlayerIndex, VisibleDiceValue);
            List<string> ListRewardMessage = GiveRollRewards();
            RemoveFromPanelList(this);
            ActionPanelSorcererStreet NextPanel = GetMovementPanel();
            if (Map.Content != null && !Map.IsServer)
            {
                foreach (string RewardMessage in ListRewardMessage)
                {
                    NextPanel = new ActionPanelSystemMessage(Map, ActivePlayerIndex, RewardMessage, NextPanel);
                }

                if (ReleasedPlayer != null)
                {
                    NextPanel = new ActionPanelSystemMessage(Map, ActivePlayerIndex, "The effect of Imprisonment on\n" + ReleasedPlayer.Name + " ended", NextPanel);
                }
            }

            AddToPanelListAndSelect(NextPanel);
        }

        private List<string> GiveRollRewards()
        {
            List<string> ListRewardMessage = new List<string>();
            foreach (Player RewardedPlayer in Map.ListPlayer)
            {
                Player.PlayerAbilities Abilities = RewardedPlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
                if (RewardedPlayer.TeamIndex < 0 || Abilities.RollReward == 0 || VisibleDiceValue < Abilities.RewardedRollMinimum || VisibleDiceValue > Abilities.RewardedRollMaximum)
                {
                    continue;
                }

                if (Abilities.RewardsOwnRollsOnly && RewardedPlayer != ActivePlayer)
                {
                    continue;
                }

                RewardedPlayer.Gold += Abilities.RollReward;
                ListRewardMessage.Add(RewardedPlayer.Name + " gained " + Abilities.RollReward + "G");
            }

            Map.UpdateTotalMagic();
            return ListRewardMessage;
        }

        private ActionPanelSorcererStreet GetMovementPanel()
        {
            Player.PlayerAbilities Abilities = ActivePlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
            if (Abilities.ChooseMovementDirection)
            {
                Abilities.ChooseMovementDirection = false;
                return new MovementDirectionChoice(Map, ActivePlayer, ActivePlayerIndex, VisibleDiceValue);
            }

            return new ActionPanelMovementPhase(Map, ActivePlayerIndex, VisibleDiceValue, Abilities.Backward);
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
            ActivePlayerIndex = BR.ReadInt32();
            VisibleDiceValue = BR.ReadInt32();
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendInt32(ActivePlayerIndex);
            BW.AppendInt32(VisibleDiceValue);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelRollDicePhase(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            MenuHelper.DrawDiceHolder(g, DicePosition, VisibleDiceValue);

            MenuHelper.DrawDownArrow(g);
        }
    }
}
