using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The creature becomes another one before it goes to the board or to battle.
    /// </summary>
    public sealed class EvolvePaidCreatureEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Evolve Paid Creature";

        private string _CreaturePath = string.Empty;
        private CreatureCard EvolvedCreature;

        public EvolvePaidCreatureEffect()
            : this(null)
        {
        }

        public EvolvePaidCreatureEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _CreaturePath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_CreaturePath);
        }

        public override void PreloadContent()
        {
            if (EvolvedCreature == null)
            {
                EvolvedCreature = new CreatureCard(_CreaturePath, Params.Map.Content, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
            }
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            PreloadContent();
            LocalContext.SelfCreature.Creature = EvolvedCreature.CopyForHand(Params);
            return "Evolved into " + EvolvedCreature.Name;
        }

        protected override BaseEffect DoCopy()
        {
            EvolvePaidCreatureEffect NewEffect = new EvolvePaidCreatureEffect(Params);
            NewEffect.DoCopyMembers(this);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            EvolvePaidCreatureEffect Source = (EvolvePaidCreatureEffect)Copy;
            _CreaturePath = Source._CreaturePath;
            EvolvedCreature = Source.EvolvedCreature;
        }

        #region Properties

        [Category("Effects")]
        [Description("The path of the creature card it becomes.")]
        [DefaultValue("")]
        public string CreaturePath
        {
            get
            {
                return _CreaturePath;
            }
            set
            {
                _CreaturePath = value;
            }
        }

        #endregion
    }
}
