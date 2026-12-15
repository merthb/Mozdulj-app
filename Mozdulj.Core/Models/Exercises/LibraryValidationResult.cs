using System.Text.Json;

namespace Mozdulj.Core;

public sealed record LibraryValidationResult(IReadOnlyList<string> Errors)
{
    public bool IsValid => Errors.Count == 0;
}
