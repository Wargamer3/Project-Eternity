using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character works on a lock faster: it tries its pins several times in the time others need for one.
    public sealed class PassiveLockTriesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Lock Tries";

        private int _TriesPerPick = 2;

        public PassiveLockTriesEffect()
            : base(Name, false)
        {
        }

        public PassiveLockTriesEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _TriesPerPick = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_TriesPerPick);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            CharacterCombat Combat = Params.BattleContext.Self.Combat;
            Combat.LockTries = Math.Max(Combat.LockTries, _TriesPerPick);
            return "Tries a lock " + _TriesPerPick + " times";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveLockTriesEffect NewEffect = new PassiveLockTriesEffect(Params);
            NewEffect._TriesPerPick = _TriesPerPick;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveLockTriesEffect CopyEffect = (PassiveLockTriesEffect)Copy;
            _TriesPerPick = CopyEffect._TriesPerPick;
        }

        #region Properties

        [Category("Lock")]
        [Description("How many checks it makes each time it picks a lock, until the lock opens or a pick breaks in it. The best one counts.")]
        [DefaultValue(2)]
        public int TriesPerPick
        {
            get
            {
                return _TriesPerPick;
            }

            set
            {
                _TriesPerPick = value;
            }
        }

        #endregion
    }
}
