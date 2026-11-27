using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SetCheckpointValueEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Set Checkpoint Value";

        private float _CheckpointValueMultiplier = 1;

        public SetCheckpointValueEffect()
            : base(Name, false)
        {
        }

        public SetCheckpointValueEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        public SetCheckpointValueEffect(SorcererStreetBattleParams Params, float CheckpointValueMultiplier)
            : base(Name, false, Params)
        {
            this.CheckpointValueMultiplier = CheckpointValueMultiplier;
        }

        protected override void Load(BinaryReader BR)
        {
            CheckpointValueMultiplier = BR.ReadSingle();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(CheckpointValueMultiplier);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            Params.GlobalPlayerContext.ActivePlayer.GetCurrentAbilities(LocalContext.EffectActivationPhase).CheckpointValueMultiplier = CheckpointValueMultiplier;
            return "Set Checkpoint Value";
        }

        protected override BaseEffect DoCopy()
        {
            return new SetCheckpointValueEffect(Params, CheckpointValueMultiplier);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SetCheckpointValueEffect SourceEffect = (SetCheckpointValueEffect)Copy;
            CheckpointValueMultiplier = SourceEffect.CheckpointValueMultiplier;
        }

        #region Properties

        [Category("Effects")]
        [Description("The multiplier applied to the gold the player gains at checkpoints.")]
        [DefaultValue(1f)]
        public float CheckpointValueMultiplier
        {
            get
            {
                return _CheckpointValueMultiplier;
            }
            set
            {
                _CheckpointValueMultiplier = value;
            }
        }

        #endregion
    }
}
