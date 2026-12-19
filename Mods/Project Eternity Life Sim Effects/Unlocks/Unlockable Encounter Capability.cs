using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A capability the character has for as long as it has the trait. "Character Capability" is for the capabilities the character keeps as its own.
    public class UnlockableEncounterCapability : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Encounter Capability";

        private string _CapabilityPath = "";
        private CharacterCapability Capability;

        public UnlockableEncounterCapability()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            if (Capability == null)
            {
                Capability = new CharacterCapability(_CapabilityPath, null);
            }

            Params.Owner.GrantTraitCapability(Capability);
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_CapabilityPath);
        }

        public override UnlcokableItemType Copy()
        {
            return new UnlockableEncounterCapability { _CapabilityPath = _CapabilityPath };
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            return new UnlockableEncounterCapability { _CapabilityPath = BR.ReadString() };
        }

        #region Properties

        [Category("Capability")]
        [Description("Path relative to Life Sim/Capabilities, without the file extension. The character loses the capability with the trait and it is not saved with the character.")]
        [DefaultValue("")]
        public string CapabilityPath
        {
            get
            {
                return _CapabilityPath;
            }

            set
            {
                _CapabilityPath = value;
                Capability = null;
            }
        }

        #endregion
    }
}
