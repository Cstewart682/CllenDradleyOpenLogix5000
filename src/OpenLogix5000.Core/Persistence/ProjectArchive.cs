using System.IO.Compression;
using System.Text;
using System.Text.Json;
using OpenLogix5000.Core.Model;

namespace OpenLogix5000.Core.Persistence;

/// <summary>Manifest stored inside every .ola project archive.</summary>
public sealed class ArchiveManifest
{
    public string ProjectName { get; set; } = "";
    public string ControllerName { get; set; } = "";
    public string CatalogNumber { get; set; } = "";
    public string CreatedUtc { get; set; } = "";
    public string ToolVersion { get; set; } = "";
    public string? SourceFile { get; set; }
    public bool WasDirty { get; set; }
    public int BackupCount { get; set; }
}

/// <summary>
/// Project archive bundler (Studio 5000 "save a copy / archive" equivalent): a .ola file is a
/// zip containing the project in native format (project.olx5), a manifest.json (identity +
/// timestamp + tool version) and optionally the most recent timestamped backups from the
/// project's backup directory — so an archive carries both the current logic and its history.
/// </summary>
public static class ProjectArchive
{
    public const string ArchiveExtension = ".ola";
    public const string ProjectEntryName = "project.olx5";
    public const string ManifestEntryName = "manifest.json";

    /// <summary>
    /// Bundle <paramref name="project"/> (current in-memory state, dirty or not) into
    /// <paramref name="archivePath"/>. When <paramref name="backupDirectory"/> is given, the
    /// newest <paramref name="includeBackups"/> timestamped backups for the project are copied
    /// into a backups/ folder inside the archive.
    /// </summary>
    public static void Create(Project project, string archivePath, string? backupDirectory = null, int includeBackups = 0)
    {
        var dir = Path.GetDirectoryName(Path.GetFullPath(archivePath));
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

        using var fs = new FileStream(archivePath, FileMode.Create, FileAccess.Write);
        using var zip = new ZipArchive(fs, ZipArchiveMode.Create);

        // 1. the project itself, serialized from the live model
        var temp = Path.GetTempFileName();
        try
        {
            NativeFormat.Save(project, temp);
            zip.CreateEntryFromFile(temp, ProjectEntryName);
        }
        finally
        {
            try { File.Delete(temp); } catch (IOException) { }
        }

        // 2. recent backups (history travels with the archive)
        var backups = new List<string>();
        if (!string.IsNullOrEmpty(backupDirectory) && Directory.Exists(backupDirectory) && includeBackups > 0)
        {
            var name = Path.GetFileNameWithoutExtension(project.SourceFile ?? project.Controller.Info.Name);
            var ext = Path.GetExtension(project.SourceFile ?? "") ;
            if (!string.IsNullOrEmpty(ext))
            {
                backups = Directory.GetFiles(backupDirectory, name + "_*" + ext)
                    .OrderByDescending(f => f, StringComparer.Ordinal)
                    .Take(includeBackups)
                    .ToList();
            }
        }
        foreach (var b in backups)
            zip.CreateEntryFromFile(b, "backups/" + Path.GetFileName(b));

        // 3. manifest
        var manifest = new ArchiveManifest
        {
            ProjectName = project.Controller.Info.Name,
            ControllerName = project.Controller.Name,
            CatalogNumber = project.Controller.CatalogNumber,
            CreatedUtc = DateTime.UtcNow.ToString("o"),
            ToolVersion = "OpenLogix5000 0.1.0",
            SourceFile = project.SourceFile,
            WasDirty = project.Dirty,
            BackupCount = backups.Count,
        };
        var entry = zip.CreateEntry(ManifestEntryName);
        using (var w = new StreamWriter(entry.Open(), new UTF8Encoding(false)))
            w.Write(JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }));
    }

    /// <summary>Read the manifest out of an archive (null when the archive has none).</summary>
    public static ArchiveManifest? ReadManifest(string archivePath)
    {
        using var fs = new FileStream(archivePath, FileMode.Open, FileAccess.Read);
        using var zip = new ZipArchive(fs, ZipArchiveMode.Read);
        var entry = zip.GetEntry(ManifestEntryName);
        if (entry == null) return null;
        using var r = new StreamReader(entry.Open(), Encoding.UTF8);
        return JsonSerializer.Deserialize<ArchiveManifest>(r.ReadToEnd());
    }

    /// <summary>
    /// Extract an archive into <paramref name="destinationDir"/> and return the path of the
    /// extracted project file (load it with <see cref="ProjectStore.Load"/>).
    /// </summary>
    public static string Extract(string archivePath, string destinationDir)
    {
        Directory.CreateDirectory(destinationDir);
        using var fs = new FileStream(archivePath, FileMode.Open, FileAccess.Read);
        using var zip = new ZipArchive(fs, ZipArchiveMode.Read);
        zip.ExtractToDirectory(destinationDir, overwriteFiles: true);
        var projectPath = Path.Combine(destinationDir, ProjectEntryName);
        if (!File.Exists(projectPath))
            throw new InvalidDataException($"'{Path.GetFileName(archivePath)}' is not an OpenLogix5000 archive (no {ProjectEntryName} entry).");
        return projectPath;
    }
}