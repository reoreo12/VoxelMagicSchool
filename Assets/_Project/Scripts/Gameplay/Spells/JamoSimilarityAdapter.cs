// Core의 음성 유사도 다리(IPhraseSimilarity)를 VoiceSTT의 한글 자모 유사도(JamoSimilarityMatcher)로 구현한다.
using VoxelMagic.Core;
using VoxelMagic.Voice;

namespace VoxelMagic.Gameplay
{
    public sealed class JamoSimilarityAdapter : IPhraseSimilarity
    {
        // 기준값은 판정(SpellCastJudge)이 SpellConfig로 따로 보므로 여기서는 유사도만 쓴다.
        private readonly JamoSimilarityMatcher _matcher = new JamoSimilarityMatcher(0f);

        public float Similarity(string recognized, string target) => _matcher.Similarity(recognized, target);
    }
}
