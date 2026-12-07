using Octopus.TariffAnalyser.Models;

namespace Octopus.TariffAnalyser.Matching;

/// <summary>
/// Classifies expected half-hour slots from reading and unit rate coverage counts.
/// </summary>
public static class HalfHourSlotClassifier
{
    /// <summary>
    /// Applies FR-019 matching rules from reading and covering-rate counts.
    /// </summary>
    /// <param name="readingCount">How many consumption readings match the slot start.</param>
    /// <param name="coveringRateCount">How many unit rates cover the slot start.</param>
    public static SlotClassification Classify(int readingCount, int coveringRateCount)
    {
        if (readingCount > 1 || coveringRateCount > 1)
        {
            return SlotClassification.UnmatchedAmbiguous;
        }

        if (readingCount == 1 && coveringRateCount == 1)
        {
            return SlotClassification.Priced;
        }

        if (readingCount == 0 && coveringRateCount == 0)
        {
            return SlotClassification.Unmatched;
        }

        if (readingCount == 1 && coveringRateCount == 0)
        {
            return SlotClassification.UnmatchedWithConsumption;
        }

        return SlotClassification.UnmatchedWithRate;
    }

    /// <summary>
    /// Returns whether the classification contributes priced energy cost.
    /// </summary>
    public static bool IsPriced(SlotClassification classification) =>
        classification == SlotClassification.Priced;
}
