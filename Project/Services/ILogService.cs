namespace Project.Services
{
    public interface ILogService
    {
        Task LogAsync(string eventType, string message, int? userId = null, string? userEmail = null);
    }
}