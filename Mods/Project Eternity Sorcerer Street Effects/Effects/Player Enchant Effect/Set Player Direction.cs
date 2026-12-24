using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Units;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SetPlayerDirectionEffect : SorcererStreetEffect
    {
        public enum PlayerDirections { None, Left, Right, Up, Down, Reversed }

        public static string Name = "Sorcerer Street Set Player Direction";

        private PlayerDirections _PlayerDirection;

        public SetPlayerDirectionEffect()
            : base(Name, false)
        {
        }

        public SetPlayerDirectionEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        public SetPlayerDirectionEffect(SorcererStreetBattleParams Params, PlayerDirections PlayerDirection)
            : base(Name, false, Params)
        {
            _PlayerDirection = PlayerDirection;
        }

        protected override void Load(BinaryReader BR)
        {
            _PlayerDirection = (PlayerDirections)BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_PlayerDirection);
        }

        public override bool CanActivate()
        {
            return true;
        }

        public override bool PreviewForAI()
        {
            AIEffectPreview Preview = Params.AIEffectPreview;
            if (Preview.SpellContext == null)
            {
                return false;
            }

            Player TargetPlayer = Preview.SpellContext.Target;
            AIMovementForecast TargetForecast = Preview.GetMovementForecastForAI(Params.Map, TargetPlayer);
            Player.PlayerAbilities TargetAbilities = TargetPlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
            decimal NewRollValue = TargetForecast.GetExpectedRollValue(TargetAbilities, TargetPlayer.GamePiece.Position, GetNewDirection(TargetPlayer));
            long RollValueChange = decimal.ToInt64(decimal.Truncate(NewRollValue - TargetForecast.GetExpectedRollValue(TargetAbilities)));
            Preview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetTargetGoldEstimateForSpellUser(Preview.SpellContext, RollValueChange));
            return true;
        }

        private float GetNewDirection(Player TargetPlayer)
        {
            switch (_PlayerDirection)
            {
                case PlayerDirections.None:
                    return UnitMapComponent.DirectionNone;

                case PlayerDirections.Reversed:
                    if (TargetPlayer.GamePiece.Direction == UnitMapComponent.DirectionNone)
                    {
                        return UnitMapComponent.DirectionNone;
                    }

                    return (TargetPlayer.GamePiece.Direction + 180) % 360;

                default:
                    return TargetPlayer.GamePiece.Direction;
            }
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            Player TargetPlayer = Params.GlobalPlayerContext.ActivePlayer;
            TargetPlayer.GamePiece.Direction = GetNewDirection(TargetPlayer);
            return "Set Player Direction";
        }

        protected override BaseEffect DoCopy()
        {
            SetPlayerDirectionEffect NewEffect = new SetPlayerDirectionEffect(Params, _PlayerDirection);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SetPlayerDirectionEffect CopyEffect = (SetPlayerDirectionEffect)Copy;

            _PlayerDirection = CopyEffect._PlayerDirection;
        }

        #region Properties

        [Category("Effects")]
        [Description("Direction the player faces afterwards. None lets the player choose any direction on their next move.")]
        [DefaultValue(PlayerDirections.None)]
        public PlayerDirections PlayerDirection
        {
            get
            {
                return _PlayerDirection;
            }
            set
            {
                _PlayerDirection = value;
            }
        }

        #endregion
    }
}
