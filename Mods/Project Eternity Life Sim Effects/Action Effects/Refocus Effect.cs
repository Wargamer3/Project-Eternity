using System;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class RefocusEffect : ActionEffect
    {
        private int _Minutes = 10;

        public RefocusEffect()
            : base("Refocus")
        {
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            return Params.Owner.Combat.Focus.HasPointToRecover() && Params.Owner.TimedActivity.CanBegin();
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            Params.Owner.TimedActivity.Begin(new RefocusActivity(_Minutes));
        }

        public override void ActivateAutomatedAction()
        {
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_Minutes);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new RefocusEffect { _Minutes = BR.ReadInt32() };
        }

        #region Properties

        [Category("Settings")]
        [Description("Minutes of exploration time required to regain one Focus Point.")]
        [DefaultValue(10)]
        public int Minutes
        {
            get
            {
                return _Minutes;
            }
            set
            {
                _Minutes = value;
            }
        }

        #endregion
    }
}
