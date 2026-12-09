using Deliverance.Model.Enums;
using Microsoft.EntityFrameworkCore;
namespace Deliverance.Services.Database
{
    public partial class DeliveranceDbContext : DbContext
    {

        private void CreateSeed(ModelBuilder modelBuilder)
        {
            SeedRoles(modelBuilder);
            SeedUsers(modelBuilder);
            SeedOccurrences(modelBuilder);
            SeedExecutionCommands(modelBuilder);
            SeedDeviceTypes(modelBuilder);
        }
        public static readonly Guid MobileUserId = Guid.Parse("01a0052b-e3cb-705b-8a0c-ddabfee50ed7");
        public static readonly Guid DesktopAdminId = Guid.Parse("01a0052b-e4b5-766a-b7c6-d601dbfaef87");

        private void SeedDeviceTypes(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<DeviceType>().HasData(
                new DeviceType { Id = 1, Name = "Computer" },
                new DeviceType { Id = 2, Name = "Laptop" },
                new DeviceType { Id = 3, Name = "Server" },
                new DeviceType { Id = 4, Name = "Switch" },
                new DeviceType { Id = 5, Name = "Router" },
                new DeviceType { Id = 6, Name = "Projector" }
            );
        }

        private void SeedRoles(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Role>().HasData(
                new
                {
                    Id = RoleEnum.User,
                    RoleName = "User",
                },
                new
                {
                    Id = RoleEnum.Admin,
                    RoleName = "Admin"
                },
                 new
                 {
                     Id = RoleEnum.Scout,
                     RoleName = "Scout"
                 }
                );
        }
        private void SeedUsers(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<User>().HasData(
                new
                {
                    UUID = MobileUserId,
                    RoleId = RoleEnum.User,
                    Username = "mobile",
                    FirstName = "Mobile",
                    LastName = "User",
                    Email = "mobile@deliverance.com",
                    PasswordHash = "pbkdf2-sha256$600000$jBl4IUJ9RgcaWQU6lyeljCkr6K2D/oXtwP38q0PLDeg=",
                    PasswordSalt = "Ies/D2F0M/FmsJ1dOaHmzg==",
                    CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                },
                new
                {

                    UUID = DesktopAdminId,
                    RoleId = RoleEnum.Admin,
                    Username = "desktop",
                    FirstName = "Desktop",
                    LastName = "Admin",
                    Email = "desktop@deliverance.com",
                    PasswordHash = "pbkdf2-sha256$600000$UPhzXj+DI+68beIrDPvxEMFkPWIn7q+bpXoGogYSPj0=",
                    PasswordSalt = "fU/wbIMst4WNAlKkvPNLuA==",
                    CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                }
                );
        }
        private void SeedOccurrences(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Occurrence>().HasData(
                new
                {
                    Id = 1,
                    Question = "Have you encountered this problem before?",
                    IsActive = true,
                },
                new
                {
                    Id = 2,
                    Question = "Have you restarted the device?",
                    IsActive = true,
                },
                new
                {
                    Id = 3,
                    Question = "Is the device properly connected to power?",
                    IsActive = true,
                },
                new
                {
                    Id = 4,
                    Question = "Is the device connected to the network?",
                    IsActive = true,
                },
                new
                {
                    Id = 5,
                    Question = "Has anything changed recently (updates, settings, cables)?",
                    IsActive = true,
                }
                );
        }
        private void SeedExecutionCommands(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ExecutionCommand>().HasData(
                new
                {
                    Id = ExecutionCommandEnum.CMD,
                    Name = "CMD",
                },
                new
                {
                    Id = ExecutionCommandEnum.PowerShell,
                    Name = "PowerShell",
                }
                );
        }
    }
}
