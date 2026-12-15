using Mozdulj.Core;
using Xunit;

namespace Mozdulj.Tests.Persistence;

public sealed class WorkoutEditTransactionTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task FailedEditRestoresOriginalReferencesAndFields(bool failDuringSave)
    {
        var item = new WorkoutItem { TransitionAfterSeconds = 7 };
        var workout = new Workout { Items = [item], Title = "Original", ManuallyRemovedCount = 0 };
        var original = workout.Items;
        await Assert.ThrowsAsync<IOException>(() => WorkoutEditTransaction.RunAsync(workout, () =>
        {
            item.TransitionAfterSeconds = 0;
            workout.Items = [];
            workout.Title = "Changed";
            workout.ManuallyRemovedCount = 1;
            if (!failDuringSave) throw new IOException("Edit failed");
        }, () => Task.FromException(new IOException("Save failed"))));
        Assert.Same(original, workout.Items);
        Assert.Same(item, Assert.Single(workout.Items));
        Assert.Equal(7, item.TransitionAfterSeconds);
        Assert.Equal("Original", workout.Title);
        Assert.Equal(0, workout.ManuallyRemovedCount);
    }

    [Fact]
    public async Task SuccessfulEditReturnsResultAndPersistsOnce()
    {
        var workout = new Workout();
        var saves = 0;
        var result = await WorkoutEditTransaction.RunAsync(workout, () =>
        {
            workout.ManuallyRemovedCount = 1;
            return 42;
        }, () => { saves++; return Task.CompletedTask; });
        Assert.Equal(42, result);
        Assert.Equal(1, saves);
        Assert.Equal(1, workout.ManuallyRemovedCount);
    }
}
