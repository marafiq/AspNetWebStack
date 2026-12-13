using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Microsoft.AspNetCore.SystemWebAdapters;

/// <summary>
/// Windows file names ignore case; Linux file names do not. MVC 5 apps were written against Windows, so "~/Views/Home/index.cshtml"
/// and "~/scripts/JQuery.js" must still find Index.cshtml and jquery.js. When the exact path is missing, each segment is matched
/// ignoring case under its parent. Directory listings come back sorted the way NTFS lists them.
/// </summary>
public static class CaseInsensitivePath
{
    static readonly bool CaseSensitiveFs = !OperatingSystem.IsWindows() && !OperatingSystem.IsMacOS();

    public static string Resolve(string path)
    {
        if (!CaseSensitiveFs || string.IsNullOrEmpty(path) || File.Exists(path) || Directory.Exists(path)) return path;
        var trailing = path.EndsWith(Path.DirectorySeparatorChar);
        var full = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar);
        var root = Path.GetPathRoot(full) ?? "/";
        var current = root;
        foreach (var segment in full[root.Length..].Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
        {
            var exact = Path.Combine(current, segment);
            if (File.Exists(exact) || Directory.Exists(exact)) { current = exact; continue; }
            string? match = null;
            try { match = Directory.Exists(current) ? Directory.EnumerateFileSystemEntries(current).FirstOrDefault(e => string.Equals(Path.GetFileName(e), segment, StringComparison.OrdinalIgnoreCase)) : null; }
            catch (IOException) { } catch (UnauthorizedAccessException) { }
            if (match == null) return path;
            current = match;
        }
        return trailing ? current + Path.DirectorySeparatorChar : current;
    }

    public static IEnumerable<string> SortedFiles(string dir) => Directory.EnumerateFiles(dir).OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase);
    public static IEnumerable<string> SortedDirectories(string dir) => Directory.EnumerateDirectories(dir).OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase);
}
