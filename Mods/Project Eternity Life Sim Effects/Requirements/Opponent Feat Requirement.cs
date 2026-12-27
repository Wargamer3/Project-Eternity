using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // True when the other creature has a feat, as an ally used to hunt with others.
    public sealed class OpponentFeatRequirement : LifeSimRequirement
    {
        private string _FeatPath = "";

        public OpponentFeatRequirement()
            : this(null)
        {
        }

        public OpponentFeatRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Feat", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _FeatPath = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_FeatPath);
        }

        public override bool CanActivatePassive()
        {
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            return Params.BattleContext.Opponent.HasFeat(_FeatPath);
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentFeatRequirement NewRequirement = new OpponentFeatRequirement(Params);
            NewRequirement._FeatPath = _FeatPath;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentFeatRequirement CopyRequirement = (OpponentFeatRequirement)Copy;
            _FeatPath = CopyRequirement._FeatPath;
        }

        #region Properties

        [Category("Opponent")]
        [Description("Path of the feat, under Life Sim/Feats, without the extension.")]
        [DefaultValue("")]
        public string FeatPath
        {
            get
            {
                return _FeatPath;
            }

            set
            {
                _FeatPath = value;
            }
        }

        #endregion
    }
}
