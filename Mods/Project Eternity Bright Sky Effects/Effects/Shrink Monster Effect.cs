using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The monster hit gets smaller. Goes with the Damage Dealt requirement.
    /// </summary>
    public sealed class ShrinkMonsterEffect : WeaponPowerEffect
    {
        public const string Name = "Dark Cloud Shrink Monster";
        private const float DefaultStep = 0.1f;
        private const float DefaultSmallest = 0.3f;

        private float _Step;
        private float _Smallest;

        public ShrinkMonsterEffect()
            : this(null)
        {
        }

        public ShrinkMonsterEffect(WeaponPowerParams Params)
            : base(Name, Params)
        {
            _Step = DefaultStep;
            _Smallest = DefaultSmallest;
        }

        protected override void Load(BinaryReader BR)
        {
            _Step = BR.ReadSingle();
            _Smallest = BR.ReadSingle();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Step);
            BW.Write(_Smallest);
        }

        protected override string DoExecuteEffect()
        {
            DungeonMonster Target = Params.GlobalContext.Target;
            Target.Size = Math.Min(Target.Size, Math.Max(_Smallest, Target.Size - _Step));
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            ShrinkMonsterEffect NewEffect = new ShrinkMonsterEffect(Params);
            NewEffect._Step = _Step;
            NewEffect._Smallest = _Smallest;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ShrinkMonsterEffect CopiedEffect = (ShrinkMonsterEffect)Copy;
            _Step = CopiedEffect._Step;
            _Smallest = CopiedEffect._Smallest;
        }

        #region Properties

        [Category("Size"),
        Description("How much smaller it gets each time, 1 being its whole size."),
        DefaultValue(DefaultStep)]
        public float Step
        {
            get
            {
                return _Step;
            }
            set
            {
                _Step = value;
            }
        }

        [Category("Size"),
        Description("The size it stops at."),
        DefaultValue(DefaultSmallest)]
        public float Smallest
        {
            get
            {
                return _Smallest;
            }
            set
            {
                _Smallest = value;
            }
        }

        #endregion
    }
}
