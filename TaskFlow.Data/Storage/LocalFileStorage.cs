namespace TaskFlow.Data.Storage;

/// <summary>Stores the attachments as files in a folder of the server (the bytes only; names live in the database).</summary>
public class LocalFileStorage : IFileStorage
{
    private readonly string _root;

    public LocalFileStorage(string rootPath)
    {
        _root = Path.GetFullPath(rootPath);
        Directory.CreateDirectory(_root);
    }

    public async Task<string> SaveAsync(Stream content, string suggestedExtension)
    {
        var name = Guid.NewGuid().ToString("N") + suggestedExtension;
        await using var file = new FileStream(PathOf(name), FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, useAsync: true);
        await content.CopyToAsync(file);
        return name;
    }

    public Task<Stream> OpenReadAsync(string storedName)
    {
        Stream stream = new FileStream(PathOf(storedName), FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true);
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(string storedName)
    {
        var path = PathOf(storedName);
        if (File.Exists(path)) File.Delete(path);
        return Task.CompletedTask;
    }

    // Path.GetFileName: a stored name can never escape the folder
    private string PathOf(string storedName) => Path.Combine(_root, Path.GetFileName(storedName));
}
