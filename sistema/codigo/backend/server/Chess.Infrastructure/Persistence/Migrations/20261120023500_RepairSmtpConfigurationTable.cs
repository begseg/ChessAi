using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ChessDbContext))]
[Migration("20261120023500_RepairSmtpConfigurationTable")]
public sealed class RepairSmtpConfigurationTable : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF OBJECT_ID(N'[administration].[SmtpConfigurations]', N'U') IS NULL
            BEGIN
                CREATE TABLE [administration].[SmtpConfigurations]
                (
                    [Id] int IDENTITY(1,1) NOT NULL,
                    [Enabled] bit NOT NULL,
                    [Host] nvarchar(253) NOT NULL,
                    [Port] int NOT NULL,
                    [EnableSsl] bit NOT NULL,
                    [UserName] nvarchar(320) NOT NULL,
                    [ProtectedPassword] nvarchar(4000) NOT NULL,
                    [FromAddress] nvarchar(320) NOT NULL,
                    [FromDisplayName] nvarchar(160) NOT NULL,
                    [UpdatedAtUtc] datetimeoffset NOT NULL,
                    [UpdatedByUserId] uniqueidentifier NOT NULL,
                    CONSTRAINT [PK_SmtpConfigurations] PRIMARY KEY ([Id]),
                    CONSTRAINT [FK_SmtpConfigurations_Users_UpdatedByUserId]
                        FOREIGN KEY ([UpdatedByUserId]) REFERENCES [identity].[Users] ([Id])
                );
                CREATE INDEX [IX_SmtpConfigurations_UpdatedByUserId]
                    ON [administration].[SmtpConfigurations] ([UpdatedByUserId]);
            END
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF OBJECT_ID(N'[administration].[SmtpConfigurations]', N'U') IS NOT NULL
                DROP TABLE [administration].[SmtpConfigurations];
            """);
    }
}
