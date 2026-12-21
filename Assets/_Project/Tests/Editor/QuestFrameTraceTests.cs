using System.Collections.Generic;
using NUnit.Framework;

public class QuestFrameTraceTests
{
    [Test]
    public void PercentilesReportTailsAndDoNotInventMissingGpuData()
    {
        var samples = new List<float> { 11, 40, 14, 12, 13 };
        Assert.That(QuestFrameTrace.Percentile(samples, .50f), Is.EqualTo(13f));
        Assert.That(QuestFrameTrace.Percentile(samples, .95f), Is.EqualTo(40f));
        Assert.That(QuestFrameTrace.Percentile(new List<float>(), .95f), Is.EqualTo(-1f));
    }
}
