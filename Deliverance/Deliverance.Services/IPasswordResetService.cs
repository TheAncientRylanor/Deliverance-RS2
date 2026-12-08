using Deliverance.Model.Request;

namespace Deliverance.Services
{
    public interface IPasswordResetService
    {
        Task RequestCodeAsync(ForgotPasswordRequest request);
        Task ResetPasswordAsync(ResetPasswordRequest request);
    }
}
