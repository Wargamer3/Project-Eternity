using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// One of the creatures was raised by its owner.
    /// </summary>
    public sealed class RaisedCreatureRequirement : SorcererStreetRequirement
    {
        public enum Targets { Self, Opponent }

        private Targets _Target;

        public RaisedCreatureRequirement()
            : this(null)
        {
        }

        public RaisedCreatureRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street Raised Creature", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Target = (Targets)BR.ReadByte();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_Target);
        }

        public override bool CanActivatePassive()
        {
            BattleCreatureInfo TargetCreature = Params.GlobalContext.SelfCreature;
            if (_Target == Targets.Opponent)
            {
                TargetCreature = Params.GlobalContext.OpponentCreature;
            }

            return TargetCreature.Creature.RaisedCreature != null;
        }

        public override BaseSkillRequirement Copy()
        {
            RaisedCreatureRequirement NewRequirement = new RaisedCreatureRequirement(Params);
            NewRequirement.CopyMembers(this);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            RaisedCreatureRequirement Source = (RaisedCreatureRequirement)Copy;
            _Target = Source._Target;
        }

        #region Properties

        [Category("Requirement")]
        [Description("The creature that must have been raised by its owner.")]
        [DefaultValue(Targets.Self)]
        public Targets Target
        {
            get
            {
                return _Target;
            }
            set
            {
                _Target = value;
            }
        }

        #endregion
    }
}
