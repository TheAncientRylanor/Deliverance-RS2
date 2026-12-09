using Microsoft.EntityFrameworkCore;

namespace Deliverance.Services.Database
{
    public partial class DeliveranceDbContext
    {
        private static (Guid UserId, string FileName)[] SeededProfileImages =>
        [
            (MobileUserId, "mobile.jpg"),
            (DesktopAdminId, "desktop.jpg"),
        ];

        public async Task<int> SeedProfileImagesAsync(string seedImagesFolder, string uploadsRoot)
        {
            var added = 0;
            foreach (var (userId, fileName) in SeededProfileImages)
            {
                var user = await Users.FirstOrDefaultAsync(u => u.UUID == userId && u.DeletedAt == null);
                if (user == null)
                {
                    continue;
                }
                var hasImage = !string.IsNullOrEmpty(user.ImagePath) && ImageService.FindUserImage(userId, uploadsRoot) != null;
                var sourcePath = Path.Combine(seedImagesFolder, fileName);
                if (hasImage || !File.Exists(sourcePath))
                {
                    continue;
                }

                user.ImagePath = ImageService.CopyUserImage(sourcePath, userId, uploadsRoot);
                added++;
            }
            await SaveChangesAsync();
            return added;
        }
    }
}
