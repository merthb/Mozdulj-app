using System.Text.Json.Serialization;

namespace Mozdulj.Core;

/// <summary>Represents the active-day count and reached badge tier for a month.</summary>
public sealed record MonthlyBadgeProgress(int Year, int Month, int ActiveDays, int ReachedTier);
