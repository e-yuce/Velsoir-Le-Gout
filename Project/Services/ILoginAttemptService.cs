namespace Project.Services
{
    public interface ILoginAttemptService
    {
        bool IsLocked(string email, string ipAddress, out string reason, out TimeSpan remainingTime);

        int RecordFailedAttempt(string email, string ipAddress, out bool isNowLocked, out string reason, out TimeSpan remainingTime);

        void ResetAttempts(string email, string ipAddress);
    }
}