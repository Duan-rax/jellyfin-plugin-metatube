#if __EMBY__
using System.ComponentModel.DataAnnotations;

namespace Jellyfin.Plugin.MetaTube.Configuration;

internal static class JavDbCookieStore
{
    internal static void Update(string path, string submitted, bool clear)
    {
        var cookie = submitted?.Trim() ?? string.Empty;
        if (!clear && cookie.Length == 0)
            return;
        if (clear && cookie.Length != 0)
            throw new ValidationException("Enter a JavDB Cookie or select Clear, then save.");
        if (!clear)
            Validate(cookie);

        var directory = Path.GetDirectoryName(path);
        if (OperatingSystem.IsWindows())
            Directory.CreateDirectory(directory);
        else
            Directory.CreateDirectory(directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);

        // Replace the file atomically so the backend never reads a partial value.
        var pending = Path.Combine(directory, $".javdb-cookie-{Guid.NewGuid():N}");
        var options = new FileStreamOptions
        {
            Access = FileAccess.Write,
            Mode = FileMode.CreateNew,
            Share = FileShare.None
        };
        if (!OperatingSystem.IsWindows())
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;

        try
        {
            using (var writer = new StreamWriter(new FileStream(pending, options)))
                writer.Write(cookie);
            File.Move(pending, path, true);
        }
        finally
        {
            File.Delete(pending);
        }
    }

    private static void Validate(string cookie)
    {
        const string message = "Enter the JavDB Cookie value as a single line of name=value pairs.";
        if (cookie.Length > 16384 || cookie.Any(ch => ch < ' ' || ch > '~'))
            throw new ValidationException(message);

        foreach (var pair in cookie.Split(';'))
        {
            var part = pair.Trim();
            var separator = part.IndexOf('=');
            if (separator < 1 ||
                part[..separator].Any(ch => ch == ' ' || "()<>@,:\\\"/[]?={}".Contains(ch)))
                throw new ValidationException(message);

            var value = part[(separator + 1)..];
            if (value.Length >= 2 && value[0] == '"' && value[^1] == '"')
                value = value[1..^1];
            if (value.Contains('"') || value.Contains('\\'))
                throw new ValidationException(message);
        }
    }
}
#endif
