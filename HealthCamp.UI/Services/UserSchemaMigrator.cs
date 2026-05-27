using HealthCamp.UI.Data;
using Microsoft.EntityFrameworkCore;

namespace HealthCamp.UI.Services;

public static class UserSchemaMigrator
{
    public static async Task EnsureUserNameColumnAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<HealthCampDbContext>();

        await context.Database.ExecuteSqlRawAsync("""
            IF OBJECT_ID(N'dbo.Users', N'U') IS NOT NULL
            BEGIN
                IF COL_LENGTH(N'dbo.Users', N'UserName') IS NULL AND COL_LENGTH(N'dbo.Users', N'Email') IS NOT NULL
                BEGIN
                    EXEC sp_rename N'dbo.Users.Email', N'UserName', N'COLUMN';
                END;

                IF COL_LENGTH(N'dbo.Users', N'UserName') IS NULL
                BEGIN
                    ALTER TABLE dbo.Users ADD UserName nvarchar(180) NOT NULL CONSTRAINT DF_Users_UserName DEFAULT(N'');
                END;

                IF NOT EXISTS (
                    SELECT 1
                    FROM sys.indexes
                    WHERE object_id = OBJECT_ID(N'dbo.Users')
                      AND name = N'IX_Users_UserName'
                )
                BEGIN
                    CREATE UNIQUE INDEX IX_Users_UserName ON dbo.Users(UserName);
                END;
            END;
            """);
    }
}
