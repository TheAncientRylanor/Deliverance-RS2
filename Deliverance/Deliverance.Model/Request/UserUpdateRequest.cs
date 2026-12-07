using Microsoft.AspNetCore.Http;

namespace Deliverance.Model.Request
{
    public class UserUpdateRequest
    {
        public string? FirstName { get; set; }
        public string LastName { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? Username { get; set; }
        public string? PhoneNumber { get; set; }
        public IFormFile? ProfileImage { get; set; }
    }
}
