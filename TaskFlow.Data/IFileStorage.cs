namespace TaskFlow.Data;

/// <summary>
/// Where the bytes of the files live (a folder on the server, or Azure Blob Storage in week 4).
/// Member 1 implements it. The attachment service never knows where the files really are.
/// </summary>
public interface IFileStorage
{
    /// <summary>Stores the stream and returns the random name it was stored under.</summary>
    Task<string> SaveAsync(Stream content, string suggestedExtension);
    Task<Stream> OpenReadAsync(string storedName);
    Task DeleteAsync(string storedName);
}
