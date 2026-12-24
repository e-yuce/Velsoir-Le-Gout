using Project.Models;

namespace Project.Services
{
    public class LogService : ILogService
    {
        private readonly VelsoirLeGoutContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public LogService(VelsoirLeGoutContext context, IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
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
        }
    }
}