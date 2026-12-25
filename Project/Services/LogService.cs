using Project.Models;

namespace Project.Services
{
    public class LogService : ILogService
    {
        private readonly VelsoirLeGoutContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ILogger<LogService> _logger;

        public LogService(
            VelsoirLeGoutContext context,
            IHttpContextAccessor httpContextAccessor,
            ILogger<LogService> logger)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
            _logger = logger;
        }

        public async Task LogAsync(string eventType, string message, int? userId = null, string? userEmail = null)
        {
            string? ipAddress = _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString();

            var log = new SystemLog
            {
                EventType = eventType,
                Message = message,
                UserId = userId,
                UserEmail = userEmail,
                IpAddress = ipAddress,
                CreatedAt = DateTime.UtcNow
            };

            _context.SystemLogs.Add(log);
            await _context.SaveChangesAsync();

            // The message and email address stay in the database, where only admins can read them.
            _logger.LogInformation("{EventType} by user {UserId}", eventType, userId);
        }
    }
}