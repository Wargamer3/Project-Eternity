using System;
using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Actions a minion takes on its master's turn without being commanded, such as the Strike or Stride of a mature animal companion or the action of an independent familiar.
    // Its master lets it act at any point of its turn, outside another action, and can no longer command it on that turn.
    public class UnlockableUncommandedActions : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Uncommanded Actions";

        private byte _Actions = 1;
        private bool _RestrictsActions = true;
        private bool _AllowsStrike = true;
        private bool _AllowsMovement = true;
        private string _CapabilityTraitPaths = "";

        public UnlockableUncommandedActions()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            string[] ArrayTraitPath = _CapabilityTraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            Params.Owner.Uncommanded.Grant(_Actions, _RestrictsActions, _AllowsStrike, _AllowsMovement, ArrayTraitPath);
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_Actions);
            BW.Write(_RestrictsActions);
            BW.Write(_AllowsStrike);
            BW.Write(_AllowsMovement);
            BW.Write(_CapabilityTraitPaths);
        }

        public override UnlcokableItemType Copy()
        {
            return new UnlockableUncommandedActions { _Actions = _Actions, _RestrictsActions = _RestrictsActions, _AllowsStrike = _AllowsStrike, _AllowsMovement = _AllowsMovement,
                _CapabilityTraitPaths = _CapabilityTraitPaths };
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            return new UnlockableUncommandedActions { _Actions = BR.ReadByte(), _RestrictsActions = BR.ReadBoolean(), _AllowsStrike = BR.ReadBoolean(), _AllowsMovement = BR.ReadBoolean(),
                _CapabilityTraitPaths = BR.ReadString() };
        }

        #region Properties

        [Category("Uncommanded Actions")]
        [Description("Actions the minion gains when it acts without being commanded.")]
        [DefaultValue((byte)1)]
        public byte Actions
        {
            get
            {
                return _Actions;
            }

            set
            {
                _Actions = value;
            }
        }

        [Category("Uncommanded Actions")]
        [Description("Limits the uncommanded actions to Strikes, moves and the capabilities with the listed traits. Without it, the minion takes any action.")]
        [DefaultValue(true)]
        public bool RestrictsActions
        {
            get
            {
                return _RestrictsActions;
            }

            set
            {
                _RestrictsActions = value;
            }
        }

        [Category("Uncommanded Actions")]
        [Description("Lets restricted uncommanded actions Strike.")]
        [DefaultValue(true)]
        public bool AllowsStrike
        {
            get
            {
                return _AllowsStrike;
            }

            set
            {
                _AllowsStrike = value;
            }
        }

        [Category("Uncommanded Actions")]
        [Description("Lets restricted uncommanded actions Stride or Fly.")]
        [DefaultValue(true)]
        public bool AllowsMovement
        {
            get
            {
                return _AllowsMovement;
            }

            set
            {
                _AllowsMovement = value;
            }
        }

        [Category("Uncommanded Actions")]
        [Description("Paths of traits relative to Life Sim/Traits, without the file extension, separated by |. Restricted uncommanded actions can use the capabilities that have one of them, such as Move or Attack.")]
        [DefaultValue("")]
        public string CapabilityTraitPaths
        {
            get
            {
                return _CapabilityTraitPaths;
            }

            set
            {
                _CapabilityTraitPaths = value;
            }
        }

        #endregion
    }
}
