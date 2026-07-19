using KMLabs.ZakaInsights.Application.Models.Budgets;
using KMLabs.ZakaInsights.Application.Services;

namespace KMLabs.ZakaInsights.Application.Tests;

public sealed class BudgetFinalizationWorkQueueTests
{
    [Test]
    public async Task DequeueAsync_ReturnsFinalizedBudgetsInQueuedOrder()
    {
        var queue = new BudgetFinalizationWorkQueue();
        var first = new BudgetFinalizationWorkItem("user-1", 17);
        var second = new BudgetFinalizationWorkItem("user-2", 29);

        queue.Enqueue(first);
        queue.Enqueue(second);

        var dequeuedFirst = await queue.DequeueAsync();
        var dequeuedSecond = await queue.DequeueAsync();

        Assert.Multiple(() =>
        {
            Assert.That(dequeuedFirst, Is.EqualTo(first));
            Assert.That(dequeuedSecond, Is.EqualTo(second));
        });
    }
}
