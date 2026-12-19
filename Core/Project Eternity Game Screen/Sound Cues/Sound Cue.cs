using System.IO;
using System.Text;
using System.Collections.Generic;

namespace ProjectEternity.Core.Sounds
{
    /// <summary>
    /// A sound as a graph of nodes, read from a cue file (.pesc), as Unreal Engine 3's SoundCue plays it.
    /// The file holds VolumeMultiplier, PitchMultiplier, MaxConcurrentPlayCount and SoundGroup, the group's Volume, Priority and DopplerScale,
    /// multiplied by its parent groups', and whether it plays music or interface sounds, then the count of nodes, each node's type byte,
    /// values and child indexes (-1 for a missing child), then the index of the first node, -1 when the cue has none.
    /// Sound files are named relative to the cue file's folder.
    /// </summary>
    public class SoundCue
    {
        public const string CueExtension = ".pesc";

        public readonly string FilePath;
        public readonly float VolumeMultiplier;
        public readonly float PitchMultiplier;
        public readonly int MaxConcurrentPlayCount;
        public readonly string SoundGroup;
        public readonly float GroupVolume;
        public readonly float GroupPriority;
        public readonly float GroupDopplerScale;
        public readonly bool IsMusic;
        public readonly bool IsUISound;
        public readonly List<SoundCueNode> ListNode;
        /// <summary>
        /// The cue's wave nodes, also in ListNode, kept as they are read so their files can be loaded before the cue plays.
        /// </summary>
        public readonly List<SoundCueWaveNode> ListWaveNode;
        public readonly int FirstNodeIndex;

        /// <summary>
        /// The count of sounds of this cue playing now, which MaxConcurrentPlayCount limits.
        /// </summary>
        public int PlayingCount;

        public SoundCue(string FilePath)
        {
            this.FilePath = FilePath;
            ListNode = new List<SoundCueNode>();
            ListWaveNode = new List<SoundCueWaveNode>();
            string CueFolder = Path.GetDirectoryName(FilePath);
            FileStream FS = new FileStream(FilePath, FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);
            VolumeMultiplier = BR.ReadSingle();
            PitchMultiplier = BR.ReadSingle();
            MaxConcurrentPlayCount = BR.ReadInt32();
            SoundGroup = BR.ReadString();
            GroupVolume = BR.ReadSingle();
            GroupPriority = BR.ReadSingle();
            GroupDopplerScale = BR.ReadSingle();
            IsMusic = BR.ReadBoolean();
            IsUISound = BR.ReadBoolean();
            int NodeCount = BR.ReadInt32();
            for (int N = 0; N < NodeCount; ++N)
            {
                ListNode.Add(ReadNode(BR, CueFolder));
            }

            FirstNodeIndex = BR.ReadInt32();
            BR.Close();
            FS.Close();
        }

        private SoundCueNode ReadNode(BinaryReader BR, string CueFolder)
        {
            SoundCueNode.NodeTypes NodeType = (SoundCueNode.NodeTypes)BR.ReadByte();
            SoundCueNode ReadNode;
            switch (NodeType)
            {
                case SoundCueNode.NodeTypes.Wave:
                    SoundCueWaveNode ReadWaveNode = new SoundCueWaveNode(BR, CueFolder);
                    ListWaveNode.Add(ReadWaveNode);
                    ReadNode = ReadWaveNode;
                    break;

                case SoundCueNode.NodeTypes.Attenuation:
                    ReadNode = new SoundCueAttenuationNode(BR);
                    break;

                case SoundCueNode.NodeTypes.Looping:
                    ReadNode = new SoundCueLoopingNode(BR);
                    break;

                case SoundCueNode.NodeTypes.Mixer:
                    ReadNode = new SoundCueMixerNode(BR);
                    break;

                case SoundCueNode.NodeTypes.Random:
                    ReadNode = new SoundCueRandomNode(BR);
                    break;

                case SoundCueNode.NodeTypes.Modulator:
                    ReadNode = new SoundCueModulatorNode(BR);
                    break;

                case SoundCueNode.NodeTypes.ContinuousModulator:
                    ReadNode = new SoundCueContinuousModulatorNode(BR);
                    break;

                case SoundCueNode.NodeTypes.Delay:
                    ReadNode = new SoundCueDelayNode(BR);
                    break;

                case SoundCueNode.NodeTypes.Oscillator:
                    ReadNode = new SoundCueOscillatorNode(BR);
                    break;

                default:
                    ReadNode = new SoundCueInputRangeNode(BR);
                    break;
            }

            int ChildCount = BR.ReadInt32();
            for (int C = 0; C < ChildCount; ++C)
            {
                ReadNode.ListChildIndex.Add(BR.ReadInt32());
            }

            return ReadNode;
        }

        public bool HasFirstNode
        {
            get
            {
                return FirstNodeIndex >= 0;
            }
        }

        public SoundCueNode FirstNode
        {
            get
            {
                return ListNode[FirstNodeIndex];
            }
        }
    }
}
