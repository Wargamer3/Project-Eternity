using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The allies near the character that fail their save against the same effect after it roll it again too, and keep the better roll. Runs at the Defensive Roll moment,
    // for a save.
    public sealed class SaveRerollSharedEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Save Reroll Shared";

        private int _DistanceFeet = 10;

        public SaveRerollSharedEffect()
            : base(Name, false)
        {
        }

        public SaveRerollSharedEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DistanceFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DistanceFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SaveContext.Save.Effect.Reactions.ListSharedReroll.Add(new SharedReroll(Params.BattleContext.Self, _DistanceFeet));
            return "Shares its reroll";
        }

        protected override BaseEffect DoCopy()
        {
            SaveRerollSharedEffect NewEffect = new SaveRerollSharedEffect(Params);
            NewEffect._DistanceFeet = _DistanceFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SaveRerollSharedEffect CopyEffect = (SaveRerollSharedEffect)Copy;
            _DistanceFeet = CopyEffect._DistanceFeet;
        }

        #region Properties

        [Category("Reaction")]
        [Description("How near the allies must be, in feet.")]
        [DefaultValue(10)]
        public int DistanceFeet
        {
            get
            {
                return _DistanceFeet;
            }

            set
            {
                _DistanceFeet = value;
            }
        }

        #endregion
    }
}
