using HomeSensors.Model.Cameras.Helpers;
using HomeSensors.Model.Cameras.Models;
using HomeSensors.Model.Cameras.Services;
using HomeSensors.Model.Data;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using VoidCore.Model.Functional;
using VoidCore.Model.Responses.Messages;
using VoidCore.Model.Text;

namespace HomeSensors.Model.Cameras.Repositories;

public class CameraSnapshotRepository(HomeSensorsContext data, ThumbnailService thumbnailService) : RepositoryBase
{

    /// <summary>
    /// Get timeline items for a camera, filtered by optional date range.
    /// Thumbnails are generated on-demand by the thumbnail endpoint or in the background by the worker.
    /// </summary>
    public async Task<IResult<List<CameraSnapshot>>> GetTimelineAsync(CameraSnapshotTimelineRequest request, string baseUrl, CancellationToken cancellationToken)
    {
        var camera = await data.Cameras
            .TagWith(GetTag())
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.CameraId, cancellationToken);

        if (camera is null)
        {
            return Result.Fail<List<CameraSnapshot>>(new Failure("Camera not found."));
        }

        if (request.Start is not { } start || request.End is not { } end)
        {
            return Result.Fail<List<CameraSnapshot>>(new Failure("Start and end dates are required."));
        }

        if (end <= start)
        {
            return Result.Fail<List<CameraSnapshot>>(new Failure("End date must be after start date."));
        }

        if (end - start > TimeSpan.FromDays(182))
        {
            return Result.Fail<List<CameraSnapshot>>(new Failure("Date range cannot exceed 6 months."));
        }

        if (!Directory.Exists(camera.SnapshotsPath))
        {
            return Result.Fail<List<CameraSnapshot>>(new Failure($"Snapshots folder not found: {camera.SnapshotsPath}"));
        }

        var files = CameraHelpers.GetSnapshotFileNames(camera.SnapshotsPath).ToList();

        var items = BuildTimelineItems(camera.Id, files, start, end, baseUrl);

        // Sort oldest first (left = past, right = present)
        items.Sort((a, b) => a.Timestamp.CompareTo(b.Timestamp));

        return Result.Ok(items);
    }

    private static List<CameraSnapshot> BuildTimelineItems(long cameraId, List<string> files, DateTimeOffset start, DateTimeOffset end, string baseUrl)
    {
        var items = new List<CameraSnapshot>();

        foreach (var fileName in files)
        {
            var timestamp = CameraHelpers.ParseTimestamp(fileName);

            if (timestamp is null)
            {
                continue;
            }

            if (timestamp < start || timestamp > end)
            {
                continue;
            }

            var smallUrl = $"{baseUrl}/api/camera-snapshots/{cameraId}/thumbnail/{Uri.EscapeDataString(fileName)}?size=small";
            var mediumUrl = $"{baseUrl}/api/camera-snapshots/{cameraId}/thumbnail/{Uri.EscapeDataString(fileName)}?size=medium";
            var originalUrl = $"{baseUrl}/api/camera-snapshots/{cameraId}/original/{Uri.EscapeDataString(fileName)}";

            items.Add(new CameraSnapshot(fileName, timestamp.Value, smallUrl, mediumUrl, originalUrl));
        }

        return items;
    }

    /// <summary>
    /// Upload a new original snapshot file for a camera. Thumbnails are not generated during upload.
    /// Returns a failure if the camera is not found, the file extension is unsupported, the timestamp
    /// is invalid, the image is identical to the previous snapshot, or a file for the same camera and timestamp already exists.
    /// </summary>
    public async Task<IResult<EntityMessage<string>>> UploadAsync(CameraSnapshotUploadRequest request, CancellationToken cancellationToken)
    {
        var failures = new List<IFailure>();

        var camera = await data.Cameras
            .TagWith(GetTag())
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.CameraId, cancellationToken);

        if (camera is null)
        {
            return Result.Fail<EntityMessage<string>>(new Failure("Camera not found.", "cameraId"));
        }

        var extension = Path.GetExtension(request.FileName).ToLowerInvariant();

        if (!CameraHelpers.SupportedExtensions.Contains(extension))
        {
            failures.Add(new Failure($"Unsupported file extension '{extension}'. Supported: {string.Join(", ", CameraHelpers.SupportedExtensions)}", "file"));
        }

        if (!DateTimeOffset.TryParse(request.Timestamp, CultureInfo.InvariantCulture, out var parsedTimestamp))
        {
            failures.Add(new Failure($"Invalid timestamp '{request.Timestamp}'. Expected a parseable date/time string.", "timestamp"));
        }

        if (failures.Count > 0)
        {
            return Result.Fail<EntityMessage<string>>(failures);
        }

        // Format using the verbatim date/time components from the parsed value — no timezone conversion.
        var timestampSegment = parsedTimestamp.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);

        if (!Directory.Exists(camera.SnapshotsPath))
        {
            Directory.CreateDirectory(camera.SnapshotsPath);
        }

        var slug = camera.SelectSlug();
        var fileName = $"{slug}_{timestampSegment}{extension}";

        // camera.SnapshotsPath is admin-configured in the database, not user input.
        // The fileName is built from a validated extension, a parsed timestamp, and a DB-derived slug — none are user-controlled.
        var destPath = Path.Combine(camera.SnapshotsPath, fileName).GetSafeFilePath("_");

        return await SaveSnapshotAsync(camera.SnapshotsPath, destPath, fileName, timestampSegment, request.FileContent, cancellationToken);
    }

    private static async Task<IResult<EntityMessage<string>>> SaveSnapshotAsync(string snapshotsPath, string destPath, string fileName, string timestampSegment, Stream fileContent, CancellationToken cancellationToken)
    {
        using var content = new MemoryStream();
        await fileContent.CopyToAsync(content, cancellationToken);

        // An uploader that couldn't take a new picture can send its last one again. Storing it would hide that the camera is down.
        var repeatedFileName = await FindRepeatedSnapshotAsync(snapshotsPath, fileName, content.ToArray(), cancellationToken);

        if (repeatedFileName is not null)
        {
            return Result.Fail<EntityMessage<string>>(new Failure($"This image is identical to the previous snapshot '{repeatedFileName}'.", "file"));
        }

        content.Position = 0;

        if (!await TryCreateFileAsync(destPath, content, cancellationToken))
        {
            return Result.Fail<EntityMessage<string>>(new Failure($"A snapshot for this camera at timestamp '{timestampSegment}' already exists.", "timestamp"));
        }

        return Result.Ok(EntityMessage.Create("Snapshot uploaded.", fileName));
    }

    /// <summary>
    /// The name of the snapshot taken just before the new one if it holds the same image, otherwise null.
    /// </summary>
    private static async Task<string?> FindRepeatedSnapshotAsync(string snapshotsPath, string newFileName, byte[] content, CancellationToken cancellationToken)
    {
        var newTime = CameraHelpers.ParseTimestamp(newFileName);

        var previous = CameraHelpers.GetSnapshotFileNames(snapshotsPath)
            .Where(x => CameraHelpers.ParseTimestamp(x) < newTime)
            .MaxBy(CameraHelpers.ParseTimestamp);

        if (previous is null)
        {
            return null;
        }

        var previousPath = Path.Combine(snapshotsPath, previous);

        if (new FileInfo(previousPath).Length != content.Length)
        {
            return null;
        }

        var previousContent = await File.ReadAllBytesAsync(previousPath, cancellationToken);

        return content.AsSpan().SequenceEqual(previousContent) ? previous : null;
    }

    private static async Task<bool> TryCreateFileAsync(string path, Stream content, CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            await content.CopyToAsync(stream, cancellationToken);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
    }

    /// <summary>
    /// Ensure thumbnails are generated and return the filesystem path for the requested size.
    /// </summary>
    public async Task<IResult<string>> GetThumbnailPathAsync(long cameraId, string fileName, ThumbnailSize size, CancellationToken cancellationToken)
    {
        var camera = await data.Cameras
            .TagWith(GetTag())
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == cameraId, cancellationToken);

        if (camera is null)
        {
            return Result.Fail<string>(new Failure("Camera not found.", "cameraId"));
        }

        await thumbnailService.EnsureThumbnailsAsync(camera, fileName, cancellationToken);

        return Result.Ok(thumbnailService.GetThumbnailPath(camera, fileName, size));
    }

    /// <summary>
    /// Return the filesystem path for a camera's original snapshot file.
    /// </summary>
    public async Task<IResult<string>> GetOriginalPathAsync(long cameraId, string fileName, CancellationToken cancellationToken)
    {
        var camera = await data.Cameras
            .TagWith(GetTag())
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == cameraId, cancellationToken);

        if (camera is null)
        {
            return Result.Fail<string>(new Failure("Camera not found.", "cameraId"));
        }

        return Result.Ok(Path.Combine(camera.SnapshotsPath, fileName.GetSafeFileName("_")));
    }
}
