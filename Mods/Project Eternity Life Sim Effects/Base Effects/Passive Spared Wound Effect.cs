using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Once a day, the character isn't more wounded as it stops dying.
    public sealed class PassiveSparedWoundEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Spared Wound";

        private string _DailyUseName = "";

        public PassiveSparedWoundEffect()
            : base(Name, false)
        {
        }

        public PassiveSparedWoundEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DailyUseName = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DailyUseName);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.ListSparedWoundName.Add(_DailyUseName);
            return "Spared a wound";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveSparedWoundEffect NewEffect = new PassiveSparedWoundEffect(Params);
            NewEffect._DailyUseName = _DailyUseName;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveSparedWoundEffect CopyEffect = (PassiveSparedWoundEffect)Copy;
            _DailyUseName = CopyEffect._DailyUseName;
        }

        #region Properties

        [Category("Defenses")]
        [Description("The name of the ability that is spent, once a day.")]
        [DefaultValue("")]
        public string DailyUseName
        {
            get
            {
                return _DailyUseName;
            }

            set
            {
                _DailyUseName = value;
            }
        }

        #endregion
    }
}
