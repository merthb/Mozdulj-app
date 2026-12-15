namespace Mozdulj.Core;

/// <summary>Reads portable backup content while enforcing the supported size limit.</summary>
public static class BackupStreamReader
{
    /// <summary>Reads UTF-8 backup JSON without taking ownership of the input stream.</summary>
    /// <param name="stream">Readable backup stream.</param>
    /// <returns>The decoded backup JSON.</returns>
    /// <exception cref="InvalidDataException">The backup exceeds the supported size limit.</exception>
    public static async Task<string> ReadAsync(Stream stream)
    {
        using var mem=new MemoryStream();
        var bytes=new byte[81920];int n;
        while((n=await stream.ReadAsync(bytes.AsMemory()))>0)
        {
            if(mem.Length+n>LocalBackupCodec.MaxBackupBytes)
                throw new InvalidDataException(AppLocalization.Text("SettingsUi071"));
            await mem.WriteAsync(bytes.AsMemory(0,n));
        }
        return System.Text.Encoding.UTF8.GetString(mem.ToArray());
    }
}
