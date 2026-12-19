using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the two Strikes were made with the pair activity.
    public sealed class StrikePairPathRequirement : LifeSimRequirement
    {
        private string _StrikePairPath = "";

        public StrikePairPathRequirement()
            : this(null)
        {
        }

        public StrikePairPathRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Pair Path", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _StrikePairPath = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_StrikePairPath);
        }

        public override bool CanActivatePassive()
        {
            return Params.StrikePairContext.StrikePairPath == _StrikePairPath;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikePairPathRequirement NewRequirement = new StrikePairPathRequirement(Params);

            NewRequirement._StrikePairPath = _StrikePairPath;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            StrikePairPathRequirement CopyRequirement = (StrikePairPathRequirement)Copy;

            _StrikePairPath = CopyRequirement._StrikePairPath;
        }

        #region Properties

        [Category("Strike Pair")]
        [Description("Path of the two-Strike capability the Strikes must come from.")]
        [DefaultValue("")]
        public string StrikePairPath
        {
            get
            {
                return _StrikePairPath;
            }
            set
            {
                _StrikePairPath = value;
            }
        }

        #endregion
    }
}
