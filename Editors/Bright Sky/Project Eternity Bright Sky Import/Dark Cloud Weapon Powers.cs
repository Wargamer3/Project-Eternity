using System.IO;
using System.Text;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyImport
{
    /// <summary>
    /// The twelve weapon powers of the fan patch Dark Cloud Enhanced (CustomEffects.cs, by WordofWind, MikeZorD and Dayuppy): the weapon that has each, and
    /// the files that say what they do.
    /// </summary>
    public class DarkCloudWeaponPowers
    {
        private const int AlwaysChance = 100;

        private static readonly string[] ArrayWeaponPath =
        {
            "Toan/Bone Rapier", "Toan/7th Heaven", "Toan/Chronicle Sword", "Xiao/Angel Gear", "Goro/Tall Hammer", "Goro/Inferno", "Ruby/Mobius Ring",
            "Ruby/Secret Armlet", "Ungaga/Hercules' Wrath", "Ungaga/Babel's Spear", "Osmond/Supernova", "Osmond/Star Breaker",
        };

        private static readonly string[] ArrayName =
        {
            "Bone Key", "Double Finds", "Spread Damage", "Heal Party", "Shrink", "Strength In Need", "Growing Charge", "Blessed Circles", "Stamina When Hurt",
            "Stop All", "Random Ailment", "Shooting Star",
        };

        /// <summary>
        /// What the menus say about each.
        /// </summary>
        private static readonly string[] ArrayDescription =
        {
            "Opens the doors of bones without their key.", "Attachments found come twice, gems half of the time.", "Its blows hurt every monster around.",
            "Slowly heals the whole party.", "Shrinks the monsters it hits.", "The weaker and thirstier Goro is, the harder it hits.",
            "The longer the magic is held, the stronger it grows.", "Every magic circle does good.", "A hit taken may give stamina.",
            "A blow may stop every monster around.", "A shot may freeze, poison, slow or enrage a monster.", "A monster beaten may leave an empty Synth Sphere.",
        };

        private readonly List<BaseAutomaticSkill> ListSkill;

        public DarkCloudWeaponPowers()
        {
            ListSkill = new List<BaseAutomaticSkill>();
            AddSkill(new PowerDoorRequirement(), AlwaysChance, new OpenDoorEffect());
            AddSkill(new PowerAttachmentFoundRequirement(), AlwaysChance, new CopyAttachmentEffect());
            AddSkill(new PowerDamageDealtRequirement(), AlwaysChance, new SpreadDamageEffect());
            AddSkill(new PowerHeldRequirement(), AlwaysChance, new HealAlliesEffect());
            AddSkill(new PowerDamageDealtRequirement(), AlwaysChance, new ShrinkMonsterEffect());
            AddSkill(new PowerAttackRequirement(), AlwaysChance, new StrengthInNeedEffect());
            AddSkill(new PowerChargeHeldRequirement(), AlwaysChance, new GrowChargeEffect());
            AddSkill(new PowerCircleSteppedRequirement(), AlwaysChance, new BlessCircleEffect());
            AddSkill(new PowerHurtRequirement(), 30, new GainStaminaEffect());
            AddSkill(new PowerDamageDealtRequirement(), 6, new StopMonstersEffect());
            AddSkill(new PowerDamageDealtRequirement(), 10, new RandomAilmentEffect());
            AddSkill(new PowerMonsterDefeatedRequirement(), 2, new GiveAttachmentEffect());
        }

        /// <summary>
        /// Gives the weapon of this path its power, if it has one. False for the others.
        /// </summary>
        public static bool AddPower(Weapon NewWeapon, string WeaponPath)
        {
            for (int P = 0; P < ArrayWeaponPath.Length; ++P)
            {
                if (ArrayWeaponPath[P] == WeaponPath && !NewWeapon.ListEffectName.Contains(ArrayName[P]))
                {
                    NewWeapon.ListEffectName.Add(ArrayName[P]);
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Writes the file of each power in Content/Bright Sky/Weapon Effects.
        /// </summary>
        public void Save(EditedFiles Files)
        {
            Directory.CreateDirectory(BrightSkyContent.WeaponEffectsPath);
            for (int P = 0; P < ArrayName.Length; ++P)
            {
                string PowerPath = BrightSkyContent.WeaponEffectsPath + ArrayName[P] + WeaponEffect.FileExtension;
                if (!Files.CanWrite(PowerPath))
                {
                    continue;
                }

                FileStream FS = new FileStream(PowerPath, FileMode.Create, FileAccess.Write);
                BinaryWriter BW = new BinaryWriter(FS, Encoding.UTF8);
                BW.Write(2);
                CreateSkill(ArrayName[P], new PowerDescriptionRequirement(), AlwaysChance, new DescribePowerEffect() { Text = ArrayDescription[P] }).Save(BW);
                ListSkill[P].Save(BW);
                BW.Close();
                FS.Close();
            }
        }

        private void AddSkill(BaseSkillRequirement Requirement, byte Chance, BaseEffect Effect)
        {
            ListSkill.Add(CreateSkill(ArrayName[ListSkill.Count], Requirement, Chance, Effect));
        }

        private static BaseAutomaticSkill CreateSkill(string SkillName, BaseSkillRequirement Requirement, byte Chance, BaseEffect Effect)
        {
            BaseAutomaticSkill NewSkill = BaseAutomaticSkill.CreateDummy(SkillName);
            BaseSkillActivation Activation = NewSkill.CurrentSkillLevel.ListActivation[0];
            Activation.ActivationPercentage = Chance;
            Activation.Target = new EffectActivationExecuteOnly();
            Activation.ListRequirement.Add(Requirement);
            Activation.ListEffect.Add(Effect);
            return NewSkill;
        }
    }
}
