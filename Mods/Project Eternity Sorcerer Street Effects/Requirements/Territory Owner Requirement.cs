using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class TerritoryOwnerRequirement : SorcererStreetRequirement
    {

        public enum Owners { Self, Enemy }

        private Owners _Owner = Owners.Self;

        public TerritoryOwnerRequirement()
            : this(null)
        {
        }

        public TerritoryOwnerRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street Territory Owner", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Owner = (Owners)BR.ReadByte();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_Owner);
        }

        public override bool CanActivatePassive()
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            Player TerritoryOwner = Params.GlobalContext.ActiveTerrain.PlayerOwner;
            if (_Owner == Owners.Self)
            {
                return TerritoryOwner == SpellContext.SpellUser;
            }
            return TerritoryOwner != null && TerritoryOwner.TeamIndex != SpellContext.SpellUser.TeamIndex;
        }

        public override BaseSkillRequirement Copy()
        {
            TerritoryOwnerRequirement NewRequirement = new TerritoryOwnerRequirement(Params);
            NewRequirement.CopyMembers(this);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            TerritoryOwnerRequirement CopyRequirement = (TerritoryOwnerRequirement)Copy;
            _Owner = CopyRequirement._Owner;
        }

        #region Properties

        [Category("Requirement"),
        Description("Compare the selected territory owner with the casting player."),
        DefaultValue(Owners.Self)]
        public Owners Owner
        {
            get
            {
                return _Owner;
            }
            set
            {
                _Owner = value;
            }
        }

        #endregion
    }
}
