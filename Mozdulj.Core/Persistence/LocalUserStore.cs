using System.Text.Json;

namespace Mozdulj.Core;

/// <summary>Loads local user data, recovers valid backups and preserves pre-migration history.</summary>
public static class LocalUserStore
{
    /// <summary>Loads the primary or backup user file without replacing unrecoverable history.</summary>
    public static async Task<(LocalData Data, bool ReadFromBackup)> LoadAsync(string userPath, LocalData data)
    {
        bool readFromBackup = false;
        if (File.Exists(userPath) || File.Exists(userPath+".bak"))
        {
            try
            {
                if (!File.Exists(userPath)) throw new FileNotFoundException(AppLocalization.Text("Validation001"));
                data = JsonSerializer.Deserialize<LocalData>(await File.ReadAllTextAsync(userPath), CatalogCodec.JsonOptions)
                    ?? throw new InvalidDataException(AppLocalization.Text("Validation002"));
            }
            catch (Exception)
            {
                // Recovery is safe only if the previous valid backup survives unchanged.
                try
                {
                    data = JsonSerializer.Deserialize<LocalData>(await File.ReadAllTextAsync(userPath+".bak"),CatalogCodec.JsonOptions)
                        ?? throw new InvalidDataException(AppLocalization.Text("Validation003"));
                    readFromBackup = true;
                }
                catch(Exception recoveryException)
                {
                    // NEVER overwrite a damaged history with an empty new profile.
                    throw new InvalidDataException(AppLocalization.Text("Validation004") +
                        AppLocalization.Text("DataRecoveryInstruction"),recoveryException);
                }
            }
        }
        // v0.11: preserve a one-time pre-migration copy of ALL user progress in app-private storage.
        if (data.SchemaVersion < LocalDataMigrations.CurrentVersion && File.Exists(userPath))
        {
            var migrationBackup=userPath+".before-v11";
            if(!File.Exists(migrationBackup)) File.Copy(userPath,migrationBackup);
        }
        return (data, readFromBackup);
    }
}
