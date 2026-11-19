using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelRollDicePhase : ActionPanelSorcererStreet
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
            GetDiceRange(Map, Abilities, out MinimumDiceValue, out MaximumDiceValue);
            ForcedDiceValue = Abilities.DiceValue;
            // Confirmation can arrive before the first animation tick.
            VisibleDiceValue = NextDiceValue();
        }

        internal static void GetDiceRange(SorcererStreetMap Map, Player.PlayerAbilities Abilities, out int MinimumRoll, out int MaximumRoll)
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
            return ForcedDiceValue >= 0 ? ForcedDiceValue : Random.Next(MinimumDiceValue, MaximumDiceValue + 1);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            AITimer += gameTime.ElapsedGameTime.TotalSeconds;

            if (ForcedDiceValue >= 0)
            {
                VisibleDiceValue = ForcedDiceValue;
            }
            else
            {
                AnimationTimer += gameTime.ElapsedGameTime.TotalSeconds;

                if (AnimationTimer >= 0.05)
                {
                    VisibleDiceValue = NextDiceValue();
                    AnimationTimer = 0;
                }
            }

            if (!ActivePlayer.IsPlayerControlled)
            {
                if (AITimer > 2)
                {
                    RollDice();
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
            RemoveFromPanelList(this);
            Player.PlayerAbilities Abilities = ActivePlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
            if (Abilities.ChooseMovementDirection)
            {
                Abilities.ChooseMovementDirection = false;
                AddToPanelListAndSelect(new MovementDirectionChoice(Map, ActivePlayer, ActivePlayerIndex, VisibleDiceValue));
            }
            else
            {
                AddToPanelListAndSelect(new ActionPanelMovementPhase(Map, ActivePlayerIndex, VisibleDiceValue, Abilities.Backward));
            }
        }

        private sealed class MovementDirectionChoice : ActionPanelSpellChoice
        {
            private readonly int PlayerIndex;
            private readonly int DiceValue;

            public MovementDirectionChoice(SorcererStreetMap Map, Player Player, int PlayerIndex, int DiceValue)
                : base(Map, Player, "Choose movement direction", 2)
            {
                this.PlayerIndex = PlayerIndex;
                this.DiceValue = DiceValue;
            }

            protected override string GetChoiceLabel(int ChoiceIndex)
            {
                if (ChoiceIndex == 0)
                {
                    return "Forward";
                }

                return "Backward";
            }

            protected override void Choose(int ChoiceIndex)
            {
                AddToPanelListAndSelect(new ActionPanelMovementPhase(Map, PlayerIndex, DiceValue, ChoiceIndex == 1));
            }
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
