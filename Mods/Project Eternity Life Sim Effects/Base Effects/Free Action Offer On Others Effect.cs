using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Right after the moment, the character can use an action for free on one creature it perceives other than its opponent, as a hunter that recognizes what comes with its
    // prey. The action is one that reads what it costs on a creature, as Recall Knowledge.
    public sealed class FreeActionOfferOnOthersEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Free Action Offer On Others";

        private string _CapabilityPath = "";

        public FreeActionOfferOnOthersEffect()
            : base(Name, false)
        {
        }

        public FreeActionOfferOnOthersEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _CapabilityPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_CapabilityPath);
        }

        public override bool CanActivate()
        {
            return GetOtherCreatures().Count > 0;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimBattleContext BattleContext = Params.BattleContext;
            PlayerCharacter ActionUser = BattleContext.Self;
            foreach (PlayerCharacter OtherCreature in GetOtherCreatures())
            {
                ActionUser.Combat.OfferFreeAction(new FreeActionOffer(_CapabilityPath, OtherCreature, 0, 0, null));
            }

            if (!ActionUser.AI.AIControlled)
            {
                BattleContext.Fight.ReportLearned(ActionUser, new CombatLogLine().AddCombatant(ActionUser).AddText(" can use ").AddAction(Path.GetFileName(_CapabilityPath))
                    .AddText(" on another creature for free."));
            }

            return "Offers " + _CapabilityPath;
        }

        private List<PlayerCharacter> GetOtherCreatures()
        {
            LifeSimBattleContext BattleContext = Params.BattleContext;
            Skirmish Fight = BattleContext.Fight;
            PlayerCharacter ActionUser = BattleContext.Self;
            List<PlayerCharacter> ListOtherCreature = new List<PlayerCharacter>();
            foreach (PlayerCharacter OtherCreature in Fight.Bodies)
            {
                if (OtherCreature != ActionUser && OtherCreature != BattleContext.Opponent && OtherCreature.CurrentHP > 0 && !Fight.Relations.IsAllied(ActionUser, OtherCreature)
                    && EncounterAwareness.CanTarget(Fight, ActionUser, OtherCreature))
                {
                    ListOtherCreature.Add(OtherCreature);
                }
            }

            return ListOtherCreature;
        }

        protected override BaseEffect DoCopy()
        {
            FreeActionOfferOnOthersEffect NewEffect = new FreeActionOfferOnOthersEffect(Params);
            NewEffect._CapabilityPath = _CapabilityPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            FreeActionOfferOnOthersEffect CopyEffect = (FreeActionOfferOnOthersEffect)Copy;
            _CapabilityPath = CopyEffect._CapabilityPath;
        }

        #region Properties

        [Category("Action")]
        [Description("Path of the action, relative to the Capabilities folder and without its extension.")]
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
            }
        }

        #endregion
    }
}
