using System.Text.Json;

namespace CyberAus.Trex.Services;

/// <summary>Stores the configuration as a versioned JSON file, replaced atomically.</summary>
public sealed class FileConfigurationProvider : IConfigurationProvider
{
    private const int SchemaVersion = 1;

    private readonly string _path;

    public FileConfigurationProvider(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        _path = Path.GetFullPath(filePath);
    }

    public async Task<Configuration?> LoadAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            await using var stream = File.OpenRead(_path);
            var stored = await JsonSerializer.DeserializeAsync<Envelope>(stream, ConfigurationJson.Options, cancellationToken);
            return stored is { SchemaVersion: SchemaVersion, Configuration: { } configuration }
                ? configuration
                : throw new ConfigurationStoreException("The configuration file has an unsupported version or no configuration.");
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
        catch (JsonException ex)
        {
            // The parser message can quote file contents.
            throw new ConfigurationStoreException($"The configuration file is not readable (line {ex.LineNumber}).");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new ConfigurationStoreException("The configuration file could not be read.", ex);
        }
    }

    public async Task SaveAsync(Configuration configuration, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        cancellationToken.ThrowIfCancellationRequested();
        if (!configuration.IsValid)
        {
            throw new ConfigurationStoreException("Refusing to store an invalid configuration.");
        }

        var temporary = $"{_path}.{Guid.NewGuid():N}.tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write };
            if (!OperatingSystem.IsWindows())
            {
                options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
            }

            await using (var stream = new FileStream(temporary, options))
            {
                await JsonSerializer.SerializeAsync(
                    stream, new Envelope(SchemaVersion, configuration), ConfigurationJson.Options, cancellationToken);
                stream.Flush(flushToDisk: true);
            }

            File.Move(temporary, _path, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new ConfigurationStoreException("The configuration file could not be written.", ex);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    public Task<bool> DeleteAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            if (!File.Exists(_path))
            {
                return Task.FromResult(false);
            }

            File.Delete(_path);
            return Task.FromResult(true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new ConfigurationStoreException("The configuration file could not be deleted.", ex);
        }
    }

    private sealed record Envelope(int SchemaVersion, Configuration? Configuration);
}
