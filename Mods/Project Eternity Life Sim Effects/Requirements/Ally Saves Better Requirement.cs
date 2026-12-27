using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An ally near the creature about to save has a better modifier for that save. At the Before Save moment.
    public sealed class AllySavesBetterRequirement : LifeSimRequirement
    {
        private int _DistanceFeet = 5;

        public AllySavesBetterRequirement()
            : this(null)
        {
        }

        public AllySavesBetterRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Ally Saves Better", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DistanceFeet = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_DistanceFeet);
        }

        public override bool CanActivatePassive()
        {
            DefensiveSave PreparedSave = Params.SaveContext.Save;
            return SaveLender.GetBestAlly(Params.BattleContext.Fight, PreparedSave.Defender, PreparedSave.Save, _DistanceFeet) != null;
        }

        public override BaseSkillRequirement Copy()
        {
            AllySavesBetterRequirement NewRequirement = new AllySavesBetterRequirement(Params);
            NewRequirement._DistanceFeet = _DistanceFeet;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            AllySavesBetterRequirement CopyRequirement = (AllySavesBetterRequirement)Copy;
            _DistanceFeet = CopyRequirement._DistanceFeet;
        }

        #region Properties

        [Category("Reaction")]
        [Description("How near the ally must be, in feet.")]
        [DefaultValue(5)]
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
