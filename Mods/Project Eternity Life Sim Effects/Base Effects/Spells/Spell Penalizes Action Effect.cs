using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Uses An Action moment, the action that starts takes a status penalty to every check and DC of that one use, as an ability whose secret is out.
    public sealed class SpellPenalizesActionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Penalizes Action";

        private int _Penalty = 2;

        public SpellPenalizesActionEffect()
            : base(Name, false)
        {
        }

        public SpellPenalizesActionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Penalty = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Penalty);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.TriggeringAction.Penalize(_Penalty);
            return "-" + _Penalty + " to the checks of the action";
        }

        protected override BaseEffect DoCopy()
        {
            SpellPenalizesActionEffect NewEffect = new SpellPenalizesActionEffect(Params);
            NewEffect._Penalty = _Penalty;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellPenalizesActionEffect CopyEffect = (SpellPenalizesActionEffect)Copy;
            _Penalty = CopyEffect._Penalty;
        }

        #region Properties

        [Category("Penalty")]
        [Description("The status penalty.")]
        [DefaultValue(2)]
        public int Penalty
        {
            get
            {
                return _Penalty;
            }
            set
            {
                _Penalty = value;
            }
        }

        #endregion
    }
}
