namespace Quizmam.Api.Common;

/// <summary>
/// Provides scoring logic for problematic words.
/// </summary>
public static class ProblematicWordScore
{
    /// <summary>
    /// Calculates a weighted score based on wrong and typo counts.
    /// A wrong answer has twice the weight of a typo.
    /// </summary>
    /// <param name="wrongCount">The number of incorrect answers.</param>
    /// <param name="typoCount">The number of answers containing typos.</param>
    /// <returns>
    /// The weighted score, calculated as <c>(wrongCount * 2) + typoCount</c>.
    /// </returns>
    public static int Calculate(int wrongCount, int typoCount) => (wrongCount * 2) + typoCount;
}           