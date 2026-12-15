using System.Security.Cryptography;
using Microsoft.Maui.Storage;
using Mozdulj.Core;

namespace Mozdulj.Maui.Services;

/// <summary>Retrieves or creates the device-local key used to authenticate user backups.</summary>
internal static class BackupKeyStore
{
    // The 256-bit key is generated on-device and stored by Android KeyStore-backed
    // SecureStorage. It is never included in the JSON export.
    private const string BackupKeyId = "mozdulj-backup-hmac-v19";
    internal static async Task<byte[]> GetAsync()
    {
        var saved=await SecureStorage.Default.GetAsync(BackupKeyId);
        if (!string.IsNullOrEmpty(saved))
        {
            var key=Convert.FromBase64String(saved);
            if(key.Length!=32) throw new InvalidDataException(AppLocalization.Text("Validation017"));
            return key;
        }
        var fresh=RandomNumberGenerator.GetBytes(32);
        await SecureStorage.Default.SetAsync(BackupKeyId,Convert.ToBase64String(fresh));
        return fresh;
    }
}
