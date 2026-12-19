using System.IO;

namespace ProjectEternity.Core.Sounds
{
    /// <summary>
    /// Starts its children over each time a sound file under it ends, as Unreal Engine 3's SoundNodeLooping does:
    /// forever when IsLoopingIndefinitely, else the count LoopCount draws as the node starts.
    /// </summary>
    public class SoundCueLoopingNode : SoundCueNode
    {
        public readonly bool IsLoopingIndefinitely;
        public readonly SoundCueValue LoopCount;

        public SoundCueLoopingNode(BinaryReader BR)
        {
            IsLoopingIndefinitely = BR.ReadBoolean();
            LoopCount = new SoundCueValue(BR);
        }

        public override SoundCueNodePlayback CreatePlayback(SoundCuePlayback ActiveSound)
        {
            return new SoundCueLoopingPlayback(ActiveSound, this);
        }

    }
}
