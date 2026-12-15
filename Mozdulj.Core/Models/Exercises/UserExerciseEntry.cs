using System.Text.Json;

namespace Mozdulj.Core;

public sealed class UserExerciseEntry
{
    public Exercise Exercise { get; set; } = new();
    public string Status { get; set; } = LibraryStatuses.Draft;
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset ModifiedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
