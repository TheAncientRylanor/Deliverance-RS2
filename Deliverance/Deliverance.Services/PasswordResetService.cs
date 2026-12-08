using Deliverance.Model.RabbitMessages;
using Deliverance.Model.Request;
using Deliverance.Services.Database;
using Deliverance.Services.Messaging;
using Deliverance.Services.Validators;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Security.Cryptography;
using System.Text;

namespace Deliverance.Services
{
    public class PasswordResetService : IPasswordResetService
    {
        public const int CodeLifetimeMinutes = 15;
        public const int MaxFailedAttempts = 5;
        private static readonly TimeSpan ResendDelay = TimeSpan.FromMinutes(1);
        private const string WrongCodeMessage = "The code is wrong or has expired. Request a new code.";

        private readonly DeliveranceDbContext _dbContext;
        private readonly ICryptoService _cryptoService;
        private readonly IRefreshTokenService _refreshTokenService;
        private readonly IEmailPublisher _emailPublisher;
        private readonly IValidator<ForgotPasswordRequest> _forgotValidator;
        private readonly IValidator<ResetPasswordRequest> _resetValidator;
        private readonly ILogger<PasswordResetService> _logger;

        public PasswordResetService(DeliveranceDbContext dbContext, ICryptoService cryptoService,
            IRefreshTokenService refreshTokenService, IEmailPublisher emailPublisher,
            IValidator<ForgotPasswordRequest> forgotValidator, IValidator<ResetPasswordRequest> resetValidator,
            ILogger<PasswordResetService> logger)
        {
            _dbContext = dbContext;
            _cryptoService = cryptoService;
            _refreshTokenService = refreshTokenService;
            _emailPublisher = emailPublisher;
            _forgotValidator = forgotValidator;
            _resetValidator = resetValidator;
            _logger = logger;
        }

        public async Task RequestCodeAsync(ForgotPasswordRequest request)
        {
            await _forgotValidator.ValidateAndThrowAsync(request);
            var user = await FindActiveUserAsync(request.Email);
            if (user is null)
            {
                _logger.LogInformation("Password reset requested for an email with no active account");
                return;
            }

            var now = DateTime.UtcNow;
            var recentlySent = await _dbContext.PasswordResetCodes
                .AnyAsync(x => x.UserUUID == user.UUID && x.UsedAt == null && x.CreatedAt > now - ResendDelay);
            if (recentlySent)
            {
                return;
            }

            await _dbContext.PasswordResetCodes
                .Where(x => x.UserUUID == user.UUID)
                .ExecuteDeleteAsync();

            var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
            _dbContext.PasswordResetCodes.Add(new PasswordResetCode
            {
                UserUUID = user.UUID,
                CodeHash = HashCode(user.UUID, code),
                CreatedAt = now,
                ExpiresAt = now.AddMinutes(CodeLifetimeMinutes),
            });
            await _dbContext.SaveChangesAsync();

            await _emailPublisher.PublishPasswordResetAsync(new PasswordResetEmailMessage
            {
                Email = user.Email,
                Username = user.Username,
                Code = code,
                ExpiresInMinutes = CodeLifetimeMinutes,
            });
        }

        public async Task ResetPasswordAsync(ResetPasswordRequest request)
        {
            await _resetValidator.ValidateAndThrowAsync(request);
            var user = await FindActiveUserAsync(request.Email)
                ?? throw FieldRules.FieldError(nameof(request.Code), WrongCodeMessage);

            var now = DateTime.UtcNow;
            var resetCode = await _dbContext.PasswordResetCodes
                .Where(x => x.UserUUID == user.UUID && x.UsedAt == null && x.ExpiresAt > now)
                .OrderByDescending(x => x.CreatedAt)
                .FirstOrDefaultAsync()
                ?? throw FieldRules.FieldError(nameof(request.Code), WrongCodeMessage);

            if (resetCode.FailedAttempts >= MaxFailedAttempts)
            {
                throw FieldRules.FieldError(nameof(request.Code), "Too many wrong tries. Request a new code.");
            }

            var expected = Encoding.ASCII.GetBytes(resetCode.CodeHash);
            var actual = Encoding.ASCII.GetBytes(HashCode(user.UUID, request.Code));
            if (!CryptographicOperations.FixedTimeEquals(expected, actual))
            {
                resetCode.FailedAttempts++;
                await _dbContext.SaveChangesAsync();
                var left = MaxFailedAttempts - resetCode.FailedAttempts;
                throw FieldRules.FieldError(nameof(request.Code), left > 0
                    ? $"The code is wrong. You have {left} more {(left == 1 ? "try" : "tries")}."
                    : "Too many wrong tries. Request a new code.");
            }

            resetCode.UsedAt = now;
            (user.PasswordHash, user.PasswordSalt) = _cryptoService.HashPassword(request.NewPassword);
            await _refreshTokenService.RemoveAllForUserAsync(user.UUID);
            await _dbContext.SaveChangesAsync();
        }

        private Task<User?> FindActiveUserAsync(string email)
        {
            var trimmed = email.Trim();
            return _dbContext.Users.FirstOrDefaultAsync(x => x.Email == trimmed && x.DeletedAt == null);
        }

        private static string HashCode(Guid userId, string code)
            => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{userId}:{code}")));
    }
}
