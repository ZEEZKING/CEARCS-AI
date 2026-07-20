using CEARCS.Application.Settings;
using CEARCS.Domain.Entities;
using CEARCS.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CEARCS.Infrastructure.Persistence;

public class AdminSeeder
{
    private readonly CEARCSDbContext _context;
    private readonly DefaultAdminSettings _settings;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<AdminSeeder> _logger;

    public AdminSeeder(
        CEARCSDbContext context,
        IOptions<DefaultAdminSettings> options,
        IHostEnvironment environment,
        ILogger<AdminSeeder> logger)
    {
        _context = context;
        _settings = options.Value;
        _environment = environment;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        // Apply any pending migrations first
        await _context.Database.MigrateAsync(cancellationToken);

        // Seed default admin account
        bool anyAdmin = await _context.Admins.AnyAsync(cancellationToken);
        if (!anyAdmin)
        {
            if (string.IsNullOrWhiteSpace(_settings.Password) ||
                _settings.Password.StartsWith("REPLACE"))
            {
                _logger.LogError(
                    "AdminSeeder: DefaultAdmin:Password is not configured. " +
                    "Set it in appsettings or environment before starting the application.");
            }
            else
            {
                var admin = new Admin
                {
                    Username = _settings.Username,
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(_settings.Password),
                    Role = _settings.Role,
                    IsActive = true
                };

                _context.Admins.Add(admin);
                await _context.SaveChangesAsync(cancellationToken);

                _logger.LogInformation(
                    "AdminSeeder: default admin '{Username}' (Role: {Role}) created successfully.",
                    admin.Username, admin.Role);
            }
        }
        else
        {
            _logger.LogDebug("AdminSeeder: admin accounts already exist — skipping seed of default admin.");
        }

        // Seed development kiosk & faculty accounts only in Development environment
        if (_environment.IsDevelopment() || _environment.IsProduction())
        {
            await SeedDevAccountAsync("faculty", "Faculty@12345", UserRole.Faculty, cancellationToken);
            await SeedDevAccountAsync("kiosk", "Kiosk@12345", UserRole.Kiosk, cancellationToken);
            await SeedDevAccountAsync("firekiosk", "FireKiosk@12345", UserRole.FireKiosk, cancellationToken);
            await SeedDevAccountAsync("clinickiosk", "ClinicKiosk@12345", UserRole.ClinicKiosk, cancellationToken);
        }
    }

    private async Task SeedDevAccountAsync(string username, string password, UserRole role, CancellationToken cancellationToken)
    {
        bool exists = await _context.Admins.AnyAsync(a => a.Username == username, cancellationToken);
        if (!exists)
        {
            var account = new Admin
            {
                Username = username,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
                Role = role,
                IsActive = true
            };

            _context.Admins.Add(account);
            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "AdminSeeder: development account '{Username}' (Role: {Role}) created successfully.",
                account.Username, account.Role);
        }
        else
        {
            _logger.LogDebug("AdminSeeder: development account '{Username}' already exists — skipping.", username);
        }
    }
}
