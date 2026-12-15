using Xunit;

// The legacy runner shares process-wide localization state. Keep its modes serial.
public sealed class RegressionSuiteTests
{
    [Fact]
    public void FullRegression() => LegacyRegressionRunner.Main([]);

    [Fact]
    public void BackupRecoveryRegression() => LegacyRegressionRunner.Main(["--backup-recovery-only"]);
}
