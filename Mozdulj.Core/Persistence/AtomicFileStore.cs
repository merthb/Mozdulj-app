namespace Mozdulj.Core;

/// <summary>Writes local files through a temporary file while retaining the previous version when requested.</summary>
/// <remarks>Callers must serialize writes to the same destination.</remarks>
public static class AtomicFileStore
{
    /// <summary>Replaces the destination after writing its complete contents to a temporary file.</summary>
    /// <param name="path">Destination file path.</param>
    /// <param name="content">Complete replacement text.</param>
    /// <param name="backupExisting">Whether to retain the previous destination as a backup.</param>
    /// <returns>A task representing the file write and replacement.</returns>
    public static async Task WriteAsync(string path, string content, bool backupExisting=true)
    {
        path=Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp=path+".tmp";
        var backup=path+".bak";
        var backupTemp=backup+".tmp";
        try
        {
            await File.WriteAllTextAsync(temp,content);
            if(backupExisting && File.Exists(path))
            {
                // Never truncate the previous recovery copy while creating its replacement.
                File.Copy(path,backupTemp,overwrite:true);
                File.Move(backupTemp,backup,overwrite:true);
            }
            File.Move(temp,path,overwrite:true);
        }
        finally
        {
            // Cleanup is best-effort: it must neither hide a write failure nor
            // turn an already committed primary replacement into a reported failure.
            TryDelete(temp);
            if(backupExisting)TryDelete(backupTemp);
        }
    }

    private static void TryDelete(string path)
    {
        try { File.Delete(path); }
        catch(IOException) { }
        catch(UnauthorizedAccessException) { }
    }
}
