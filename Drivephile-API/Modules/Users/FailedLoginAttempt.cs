namespace Drivephile_API.Modules.Users;

public class FailedLoginAttempt
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public DateTime AttemptedAt { get; set; } = DateTime.UtcNow;
}
