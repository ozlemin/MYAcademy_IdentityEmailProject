using Microsoft.EntityFrameworkCore;
using MYAcademy_IdentityEmailProject.Context;
using MYAcademy_IdentityEmailProject.Entities;

namespace MYAcademy_IdentityEmailProject.Data
{
    public static class DbSeeder
    {
        public static readonly string[] RequiredLabels =
        {
            "İş",
            "Kişisel",
            "Önemli",
            "Eğitim",
            "Finans",
            "Diğer"
        };

        public static async Task SeedCategoriesAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<EmailContext>();
            await context.Database.MigrateAsync();

            var existingNames = await context.Categories
                .Select(c => c.CategoryName)
                .ToListAsync();

            foreach (var label in RequiredLabels)
            {
                if (!existingNames.Any(n => string.Equals(n, label, StringComparison.OrdinalIgnoreCase)))
                {
                    context.Categories.Add(new Category { CategoryName = label });
                }
            }

            await context.SaveChangesAsync();
        }
    }
}
