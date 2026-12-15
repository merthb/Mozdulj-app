namespace Mozdulj.Maui.Services;

/// <summary>Writes local files through a temporary file while retaining the previous version when requested.</summary>
internal static class AtomicFileStore
{
    /// <summary>Replaces the destination after writing its complete contents to a temporary file.</summary>
    /// <param name="path">Destination file path.</param>
    /// <param name="content">Complete replacement text.</param>
    /// <param name="backupExisting">Whether to retain the previous destination as a backup.</param>
    /// <returns>A task representing the file write and replacement.</returns>
    internal static async Task WriteAsync(string path, string content, bool backupExisting=true)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + ".tmp";
        await File.WriteAllTextAsync(temp, content);
        if (backupExisting && File.Exists(path)) File.Copy(path, path + ".bak", overwrite:true);
        File.Move(temp, path, overwrite:true);
    }
}
