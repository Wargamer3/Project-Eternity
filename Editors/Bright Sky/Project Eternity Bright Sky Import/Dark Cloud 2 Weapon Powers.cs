using System.IO;
using System.Text;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyImport
{
    /// <summary>
    /// The twelve special powers of the game's weapons and attachments (WEAPON_SPECIAL_FLAG): the name of each bit, and the files that say what they do.
    /// </summary>
    public class DarkCloud2WeaponPowers
    {
        private const string MoreMoney = "More Money";
        private const string LessMoney = "Less Money";
        private const string Poison = "Poison";
        private const string Stop = "Stop";
        private const string Steal = "Steal";
        private const string MoreWear = "More Wear";
        private const string LessWear = "Less Wear";
        private const string DrainHP = "Drain HP";
        private const string RecoverHP = "Recover HP";
        private const string StrongerForHP = "Stronger For HP";
        private const string Critical = "Critical";
        private const string MoreAbs = "More ABS";

        /// <summary>
        /// By the bit, which is also the place of the icon.
        /// </summary>
        private static readonly string[] ArrayName =
        {
            MoreMoney, LessMoney, Poison, Stop, Steal, MoreWear, LessWear, DrainHP, RecoverHP, StrongerForHP, Critical, MoreAbs,
        };

        /// <summary>
        /// What each power does, by its bit. CheckWeaponAttribute's pairs cancel out: money, wear, drain with recovery, strength with critical hits.
        /// </summary>
        private readonly List<BaseAutomaticSkill>[] ArrayListSkill;

        public DarkCloud2WeaponPowers()
        {
            ArrayListSkill = new List<BaseAutomaticSkill>[ArrayName.Length];
            for (int P = 0; P < ArrayListSkill.Length; ++P)
            {
                ArrayListSkill[P] = new List<BaseAutomaticSkill>();
            }

            AddDescription(0, LessMoney);
            AddSkill(0, new MonsterDefeatedRequirement(), 100, new ChangeMoneyEffect() { Percent = 30f });
            AddDescription(1, MoreMoney);
            AddSkill(1, new MonsterDefeatedRequirement(), 100, new ChangeMoneyEffect() { Percent = -30f });
            AddDescription(2, string.Empty);
            AddSkill(2, new AttackRequirement(), 10, new HitConditionEffect() { Condition = HitConditions.Poison });
            AddDescription(3, string.Empty);
            AddSkill(3, new AttackRequirement(), 5, new HitConditionEffect() { Condition = HitConditions.Stop });
            AddDescription(4, string.Empty);
            AddSkill(4, new DamageDealtRequirement(), 100, new StealItemEffect() { Chance = 12, SecondItemChance = 20 });
            AddDescription(5, LessWear);
            AddSkill(5, new WearRequirement(), 100, new ChangeWearEffect() { Percent = 130f });
            AddDescription(6, MoreWear);
            AddSkill(6, new WearRequirement(), 100, new ChangeWearEffect() { Percent = 80f });
            AddDescription(7, RecoverHP);
            AddSkill(7, new DamageDealtRequirement(), 100, new DrainLifeEffect() { Chance = 25, Percent = 2f });
            AddDescription(8, DrainHP);
            AddSkill(8, new HeldRequirement() { Ticks = 150 }, 100, new RecoverLifeEffect() { Points = 1f });
            AddDescription(9, Critical);
            BaseAutomaticSkill StrongerSkill = AddSkill(9, new HitRequirement(), 100, new ChangeDamageEffect() { Percent = 150f });
            StrongerSkill.CurrentSkillLevel.ListActivation[0].ListEffect.Add(new LoseLifeEffect() { Percent = 1f });
            AddDescription(10, StrongerForHP);
            AddSkill(10, new HitRequirement(), 10, new ChangeDamageEffect() { Percent = 180f });
            AddDescription(11, string.Empty);
            AddSkill(11, new MonsterDefeatedRequirement(), 100, new ChangeAbsEffect() { Percent = 120f });
        }

        public static List<string> GetNames(int SpecialBits)
        {
            List<string> ListName = new List<string>();
            for (int P = 0; P < ArrayName.Length; ++P)
            {
                if ((SpecialBits & (1 << P)) != 0)
                {
                    ListName.Add(ArrayName[P]);
                }
            }

            return ListName;
        }

        /// <summary>
        /// The game's table of attachments with the names of the powers in place of their bits.
        /// </summary>
        public static byte[] ConvertAttachmentTable(string TablePath)
        {
            DarkCloud2TableText Table = new DarkCloud2TableText(TablePath, new List<string>());
            int LineIndex = Table.FindLine(0, DarkCloud2ItemFiles.AttachmentSpecialTag);
            while (LineIndex >= 0)
            {
                List<string> ListArgument = new List<string>();
                foreach (string PowerName in GetNames(Table.GetStatement(LineIndex).GetInteger(0)))
                {
                    ListArgument.Add(DarkCloud2TableText.Quote(PowerName));
                }

                Table.SetLine(LineIndex, DarkCloud2ItemFiles.AttachmentSpecialTag, ListArgument);
                LineIndex = Table.FindLine(LineIndex + 1, DarkCloud2ItemFiles.AttachmentSpecialTag);
            }

            return Table.GetBytes();
        }

        /// <summary>
        /// Writes the file of each power in Content/Bright Sky 2/Weapon Effects.
        /// </summary>
        public void Save(EditedFiles Files)
        {
            Directory.CreateDirectory(BrightSky2Content.WeaponEffectsPath);
            for (int P = 0; P < ArrayName.Length; ++P)
            {
                string PowerPath = BrightSky2Content.WeaponEffectsPath + ArrayName[P] + WeaponEffect.FileExtension;
                if (!Files.CanWrite(PowerPath))
                {
                    continue;
                }

                FileStream FS = new FileStream(PowerPath, FileMode.Create, FileAccess.Write);
                BinaryWriter BW = new BinaryWriter(FS, Encoding.UTF8);
                BW.Write(ArrayListSkill[P].Count);
                foreach (BaseAutomaticSkill SavedSkill in ArrayListSkill[P])
                {
                    SavedSkill.Save(BW);
                }

                BW.Close();
                FS.Close();
            }
        }

        private void AddDescription(int PowerIndex, string OppositeName)
        {
            BaseAutomaticSkill DescriptionSkill = AddSkill(PowerIndex, new DescriptionRequirement(), 100, new WeaponIconEffect() { IconIndex = PowerIndex });
            if (OppositeName.Length > 0)
            {
                DescriptionSkill.CurrentSkillLevel.ListActivation[0].ListEffect.Add(new CancelOutEffect() { OppositeName = OppositeName });
            }
        }

        private BaseAutomaticSkill AddSkill(int PowerIndex, BaseSkillRequirement Requirement, byte Chance, BaseEffect Effect)
        {
            BaseAutomaticSkill NewSkill = BaseAutomaticSkill.CreateDummy(ArrayName[PowerIndex]);
            BaseSkillActivation Activation = NewSkill.CurrentSkillLevel.ListActivation[0];
            Activation.ActivationPercentage = Chance;
            Activation.Target = new EffectActivationExecuteOnly();
            Activation.ListRequirement.Add(Requirement);
            Activation.ListEffect.Add(Effect);
            ArrayListSkill[PowerIndex].Add(NewSkill);
            return NewSkill;
        }
    }
}
