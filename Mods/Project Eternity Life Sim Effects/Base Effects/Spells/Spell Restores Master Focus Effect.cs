using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The master of the companion that uses the action regains Focus Points, up to its maximum. It can wait for a result of the creatures the action reached. Added at the
    // Spell Cast moment.
    public sealed class SpellRestoresMasterFocusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Restores Master Focus";

        private int _Points = 1;
        private string _When = "Always";

        public SpellRestoresMasterFocusEffect()
            : base(Name, false)
        {
        }

        public SpellRestoresMasterFocusEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Points = BR.ReadInt32();
            _When = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Points);
            BW.Write(_When);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.ListFollowUp.Add(new SpellMasterFocusRecoveryFollowUp(_Points, _When));
            return "Restores " + _Points + " Focus Points";
        }

        protected override BaseEffect DoCopy()
        {
            SpellRestoresMasterFocusEffect NewEffect = new SpellRestoresMasterFocusEffect(Params);
            NewEffect._Points = _Points;
            NewEffect._When = _When;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellRestoresMasterFocusEffect CopyEffect = (SpellRestoresMasterFocusEffect)Copy;
            _Points = CopyEffect._Points;
            _When = CopyEffect._When;
        }

        #region Properties

        [Category("Focus")]
        [Description("The Focus Points regained.")]
        [DefaultValue(1)]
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

        [Category("Focus")]
        [Description("The result it needs, as Failure for a failed save, or Always.")]
        [DefaultValue("Always")]
        public string When
        {
            get
            {
                return _When;
            }

            set
            {
                _When = value;
            }
        }

        #endregion
    }
}
