using OpenLogix5000.Core.L5x;
using OpenLogix5000.Core.Model;

namespace OpenLogix5000.Core.Persistence;

/// <summary>
/// Project file dispatcher + backup manager.
///   .olx5  native JSON (NativeFormat)
///   .l5x   Rockwell L5X interchange (L5xWriter/L5xReader)
/// Backups: before overwriting an existing file, a timestamped copy is kept (Studio-style
/// "save creates a backup"); the backup directory is pruned to the most recent <paramref name="keep"/>.
/// </summary>
public static class ProjectStore
{
    public const string NativeExtension = ".olx5";
    public const string L5xExtension = ".l5x";

    public static void Save(Project project, string path)
    {
        BackupIfPresent(path, Path.Combine(Path.GetDirectoryName(path) ?? ".", "backups"));
        var ext = Path.GetExtension(path).ToLowerInvariant();
        switch (ext)
        {
            case L5xExtension:
                L5xWriter.WriteFile(project, path);
                break;
            case NativeExtension:
            case "":
                NativeFormat.Save(project, path);
                break;
            default:
                throw new NotSupportedException($"Unsupported project file extension '{ext}'");
        }
        project.SourceFile = path;
        project.Dirty = false;
    }

    public static Project Load(string path)
    {
        var ext = Path.GetExtension(path).ToLowerInvariant();
        Project project = ext switch
        {
            L5xExtension => L5xReader.ReadFile(path),
            _ => NativeFormat.Load(path),
        };
        project.SourceFile = path;
        project.Dirty = false;
        return project;
    }

    /// <summary>
    /// Copy <paramref name="filePath"/> (if it exists) into <paramref name="backupDir"/> as
    /// {name}_{yyyyMMdd-HHmmssfff}{ext}, then prune older backups beyond <paramref name="keep"/>.
    /// </summary>
    public static string? BackupIfPresent(string filePath, string backupDir, int keep = 20)
    {
        if (!File.Exists(filePath)) return null;

        Directory.CreateDirectory(backupDir);
        var name = Path.GetFileNameWithoutExtension(filePath);
        var ext = Path.GetExtension(filePath);
        var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmssfff");
        var backupPath = Path.Combine(backupDir, $"{name}_{stamp}{ext}");
        File.Copy(filePath, backupPath);

        // Prune: keep the newest `keep` backups for this project name.
        var prefix = name + "_";
        var existing = Directory.GetFiles(backupDir, prefix + "*" + ext)
            .OrderByDescending(f => f, StringComparer.Ordinal)
            .Skip(keep)
            .ToList();
        foreach (var stale in existing)
        {
            try { File.Delete(stale); } catch (IOException) { /* best effort */ }
        }
        return backupPath;
    }
}