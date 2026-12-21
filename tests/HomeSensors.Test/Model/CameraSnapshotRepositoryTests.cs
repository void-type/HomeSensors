using HomeSensors.Model.Cameras.Entities;
using HomeSensors.Model.Cameras.Models;
using HomeSensors.Model.Cameras.Repositories;
using HomeSensors.Model.Cameras.Services;
using HomeSensors.Model.Cameras.Settings;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace HomeSensors.Test.Model;

public sealed class CameraSnapshotRepositoryTests : IDisposable
{
    private readonly TestDatabase _database = new();
    private readonly string _snapshotsPath = Directory.CreateTempSubdirectory("snapshots-").FullName;
    private readonly long _cameraId;

    public CameraSnapshotRepositoryTests()
    {
        using var context = _database.CreateContext();
        var camera = new Camera { Name = "Porch", SnapshotsPath = _snapshotsPath };
        context.Cameras.Add(camera);
        context.SaveChanges();
        _cameraId = camera.Id;
    }

    public void Dispose()
    {
        _database.Dispose();
        Directory.Delete(_snapshotsPath, recursive: true);
    }

    [Fact]
    public async Task Upload_rejects_an_image_identical_to_the_previous_snapshot()
    {
        await UploadAsync("2026-01-01T12:00:00", [1, 2, 3]);

        var isSaved = await UploadAsync("2026-01-01T12:30:00", [1, 2, 3]);

        Assert.False(isSaved);
        Assert.Equal(["porch_20260101_120000.jpg"], FileNames());
    }

    [Fact]
    public async Task Upload_saves_a_changed_image_of_the_same_size()
    {
        await UploadAsync("2026-01-01T12:00:00", [1, 2, 3]);

        var isSaved = await UploadAsync("2026-01-01T12:30:00", [1, 2, 4]);

        Assert.True(isSaved);
        Assert.Equal([1, 2, 4], await File.ReadAllBytesAsync(Path.Combine(_snapshotsPath, "porch_20260101_123000.jpg"), CancellationToken.None));
    }

    [Fact]
    public async Task Upload_compares_only_with_the_previous_snapshot()
    {
        await UploadAsync("2026-01-01T12:00:00", [1, 2, 3]);
        await UploadAsync("2026-01-01T12:30:00", [4, 5, 6]);

        var isSaved = await UploadAsync("2026-01-01T13:00:00", [1, 2, 3]);

        Assert.True(isSaved);
    }

    private async Task<bool> UploadAsync(string timestamp, byte[] bytes)
    {
        using var context = _database.CreateContext();
        var thumbnailService = new ThumbnailService(new CameraSettings(), NullLogger<ThumbnailService>.Instance);
        var repository = new CameraSnapshotRepository(context, thumbnailService);

        using var content = new MemoryStream(bytes);

        var result = await repository.UploadAsync(
            new CameraSnapshotUploadRequest { CameraId = _cameraId, Timestamp = timestamp, FileName = "upload.jpg", FileContent = content },
            CancellationToken.None);

        return result.IsSuccess;
    }

    private string[] FileNames() => [.. Directory.EnumerateFiles(_snapshotsPath).Select(x => Path.GetFileName(x)).Order(StringComparer.Ordinal)];
}
