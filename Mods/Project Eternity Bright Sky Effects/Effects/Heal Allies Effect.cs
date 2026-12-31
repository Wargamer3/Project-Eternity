using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Everyone in the party gets HP back, but those who fell. Goes with the Held requirement.
    /// </summary>
    public sealed class HealAlliesEffect : WeaponPowerEffect
    {
        public const string Name = "Dark Cloud Heal Allies";
        private const int DefaultPoints = 1;

        private int _Points;

        public HealAlliesEffect()
            : this(null)
        {
        }

        public HealAlliesEffect(WeaponPowerParams Params)
            : base(Name, Params)
        {
            _Points = DefaultPoints;
        }

        protected override void Load(BinaryReader BR)
        {
            _Points = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Points);
        }

        protected override string DoExecuteEffect()
        {
            foreach (DungeonPlayer Ally in Params.GlobalContext.ListAlly)
            {
                if (Ally.HP > 0)
                {
                    Ally.Heal(_Points);
                }
            }

            return null;
        }

        protected override BaseEffect DoCopy()
        {
            HealAlliesEffect NewEffect = new HealAlliesEffect(Params);
            NewEffect._Points = _Points;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            HealAlliesEffect CopiedEffect = (HealAlliesEffect)Copy;
            _Points = CopiedEffect._Points;
        }

        #region Properties

        [Category("Life"),
        Description("The HP each one gets back."),
        DefaultValue(DefaultPoints)]
        public int Points
        {
            get
            {
                return _Points;
            }
            set
            {
                _Points = value;
            }
        }

        #endregion
    }
}
