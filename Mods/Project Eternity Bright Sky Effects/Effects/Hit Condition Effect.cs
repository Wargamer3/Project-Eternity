using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The hit can leave a condition on the monster, which its own resistance decides. Goes with the Attack requirement.
    /// </summary>
    public sealed class HitConditionEffect : DarkCloud2Effect
    {
        public const string Name = "Bright Sky Hit Condition";

        private HitConditions _Condition;

        public HitConditionEffect()
            : this(null)
        {
        }

        public HitConditionEffect(DarkCloud2EffectParams Params)
            : base(Name, Params)
        {
            _Condition = HitConditions.Poison;
        }

        protected override void Load(BinaryReader BR)
        {
            _Condition = (HitConditions)BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((int)_Condition);
        }

        protected override string DoExecuteEffect()
        {
            Params.GlobalContext.Hit.Status |= (int)_Condition;
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            HitConditionEffect NewEffect = new HitConditionEffect(Params);
            NewEffect._Condition = _Condition;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            HitConditionEffect CopiedEffect = (HitConditionEffect)Copy;
            _Condition = CopiedEffect._Condition;
        }

        #region Properties

        [Category("Hit"),
        Description("What the hit can leave on the monster."),
        DefaultValue(HitConditions.Poison)]
        public HitConditions Condition
        {
            get
            {
                return _Condition;
            }
            set
            {
                _Condition = value;
            }
        }

        #endregion
    }
}
