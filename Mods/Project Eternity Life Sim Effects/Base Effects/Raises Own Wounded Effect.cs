using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The wounded condition of the character goes up, as the price of what it does for another.
    public sealed class RaisesOwnWoundedEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Raises Own Wounded";

        private int _Increase = 1;

        public RaisesOwnWoundedEffect()
            : base(Name, false)
        {
        }

        public RaisesOwnWoundedEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Increase = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Increase);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Self = Params.BattleContext.Self;
            Self.Combat.Wounded = Math.Min(FightRoll.GetMaximumWounded(Self), Self.Combat.Wounded + _Increase);
            Params.BattleContext.Fight.ReportOutcome(new CombatLogLine().AddCombatant(Self).AddText(" is now wounded ").AddNumber(Self.Combat.Wounded).AddText("."));
            return "Wounded " + Self.Combat.Wounded;
        }

        public override bool PreviewForAI()
        {
            return true;
        }

        protected override BaseEffect DoCopy()
        {
            RaisesOwnWoundedEffect NewEffect = new RaisesOwnWoundedEffect(Params);
            NewEffect._Increase = _Increase;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            RaisesOwnWoundedEffect CopyEffect = (RaisesOwnWoundedEffect)Copy;
            _Increase = CopyEffect._Increase;
        }

        #region Properties

        [Category("Reaction")]
        [Description("How much it goes up.")]
        [DefaultValue(1)]
        public int Increase
        {
            get
            {
                return _Increase;
            }

            set
            {
                _Increase = value;
            }
        }

        #endregion
    }
}
