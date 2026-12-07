using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Chess.Contracts.V1;
using Chess.Domain.Academy;
using Chess.Domain.Identity;
using Chess.Domain.Legacy;
using Chess.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Chess.Api.IntegrationTests;

public sealed class LegacyXmlStagingSummaryTests(PublicApiFactory factory) : IClassFixture<PublicApiFactory>
{
    [Fact]
    public async Task Administrator_SeesMetadataOnlyQueueSummary_ForStagedContracts()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var administrator = UserAccount.Create($"xml-admin-{suffix}@local.test", "Administradora XML", now);
        administrator.AddRole(SystemRole.Administrator, now);
        const string tableXml = "<Table><Id>Country</Id><Columns><Column><Id>Code</Id><Name>Code</Name><DataType>String</DataType></Column></Columns></Table>";
        const string workflowXml = "<Workflow><Id>Onboarding</Id><Name>Onboarding</Name><Activities /></Workflow>";
        using (var setup = factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(administrator);
            db.LegacyXmlStagingRecords.AddRange(
                LegacyXmlStagingRecord.Create(administrator.Id, "approved-local-table.xml", LegacyXmlInspection.Inspect(tableXml), LegacyXmlInspection.RedactSecrets(tableXml), now),
                LegacyXmlStagingRecord.Create(administrator.Id, "approved-local-workflow.xml", LegacyXmlInspection.Inspect(workflowXml), LegacyXmlInspection.RedactSecrets(workflowXml), now));
            await db.SaveChangesAsync();
        }

        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/migration/xml/staging/summary");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token(administrator.Id));
        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var summary = await response.Content.ReadFromJsonAsync<LegacyXmlStagingSummaryDto>();
        Assert.NotNull(summary);
        Assert.True(summary!.Total >= 2);
        Assert.True(summary.TableCount >= 1);
        Assert.True(summary.WorkflowCount >= 1);
        Assert.True(summary.TablesWithoutApprovedReview >= 1);
        Assert.True(summary.WorkflowsWithoutDispositionReview >= 1);
    }

    [Fact]
    public async Task WorkflowQueue_TracksContractAndEveryDeclaredActivity_WithoutApprovingLegacy()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var administrator = UserAccount.Create($"xml-queue-{suffix}@local.test", "Responsable XML", now);
        administrator.AddRole(SystemRole.Administrator, now);
        const string xml = "<Workflow Id=\"QueueWorkflow\" Name=\"Cola segura\"><MainActivity><Activity Id=\"First\" Name=\"Primera\" Type=\"Sequence\" /><Activity Id=\"Second\" Name=\"Segunda\" Type=\"StoredProcedure\" /></MainActivity></Workflow>";
        LegacyXmlStagingRecord staged;
        using (var setup = factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            staged = LegacyXmlStagingRecord.Create(administrator.Id, $"Workflows/Queue-{suffix}.xml", LegacyXmlInspection.Inspect(xml), LegacyXmlInspection.RedactSecrets(xml), now);
            db.Users.Add(administrator);
            db.LegacyXmlStagingRecords.Add(staged);
            await db.SaveChangesAsync();
        }

        using var client = factory.CreateClient();
        var token = Token(administrator.Id);
        async Task<LegacyWorkflowReviewQueueDto> QueueItem()
        {
            using var queueRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/migration/xml/staging/workflows/review-queue");
            queueRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var queueResponse = await client.SendAsync(queueRequest);
            Assert.True(queueResponse.IsSuccessStatusCode, await queueResponse.Content.ReadAsStringAsync());
            return Assert.Single((await queueResponse.Content.ReadFromJsonAsync<LegacyWorkflowReviewQueueDto[]>())!, item => item.StagingId == staged.Id);
        }

        var awaitingContract = await QueueItem();
        Assert.Equal("AwaitingWorkflowReview", awaitingContract.State);
        Assert.Equal(0, awaitingContract.ReviewedActivityCount);

        foreach (var route in new[]
                 {
                     $"/api/v1/admin/migration/xml/staging/{staged.Id}/workflow-contract/reviews",
                     $"/api/v1/admin/migration/xml/staging/{staged.Id}/workflow-contract/activities/First/reviews",
                     $"/api/v1/admin/migration/xml/staging/{staged.Id}/workflow-contract/activities/Second/reviews"
                 })
        {
            using var reviewRequest = new HttpRequestMessage(HttpMethod.Post, route)
            {
                Content = JsonContent.Create(new SubmitLegacyWorkflowDispositionReviewRequest("Arquitectura y QA", "Decisión técnica local pendiente de aprobación externa."))
            };
            // The activity routes intentionally accept the same two-field wire shape.
            reviewRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var reviewResponse = await client.SendAsync(reviewRequest);
            Assert.Equal(HttpStatusCode.OK, reviewResponse.StatusCode);
        }

        var ready = await QueueItem();
        Assert.True(ready.HasWorkflowReview);
        Assert.Equal(2, ready.DeclaredActivityCount);
        Assert.Equal(2, ready.ReviewedActivityCount);
        Assert.Equal("ReadyForExternalDecision", ready.State);
        Assert.NotNull(ready.LatestDispositionReview);
    }

    [Fact]
    public async Task CountryPreview_UsesTheApprovedLocalMapping_WithoutPersistingABatchOrDestination()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var administrator = UserAccount.Create($"xml-preview-{suffix}@local.test", "Responsable de importación", now);
        administrator.AddRole(SystemRole.Administrator, now);
        var previewCountryCode = "ZX" + suffix[..6];
        const string tableXml = "<Table><Id>Pais</Id></Table>";
        var inspection = LegacyXmlInspection.Inspect(tableXml);
        var staging = LegacyXmlStagingRecord.Create(administrator.Id, $"Tables/Pais-{suffix}.xml", inspection, LegacyXmlInspection.RedactSecrets(tableXml), now);
        const string mappingJson = "[{\"SourceId\":\"Codigo\",\"Disposition\":\"Mapped\",\"TargetField\":\"Code\"},{\"SourceId\":\"Nombre\",\"Disposition\":\"Mapped\",\"TargetField\":\"Name\"}]";
        var review = LegacyXmlTableMappingReview.Create(staging.Id, administrator.Id, inspection.Sha256, "Pais", true, "Contrato local aprobado para simulación.", mappingJson, now);
        using (var setup = factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(administrator);
            db.LegacyXmlStagingRecords.Add(staging);
            db.LegacyXmlTableMappingReviews.Add(review);
            await db.SaveChangesAsync();
        }

        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/admin/migration/imports/countries/preview")
        {
            Content = JsonContent.Create(new ImportLegacyCountriesRequest(review.Id, $"authorized-fixture/Pais-{suffix}.json", [
                new LegacyCountryImportRowRequest(previewCountryCode, "País de simulación", null),
                new LegacyCountryImportRowRequest("MEDIA" + suffix[..6], "Se queda en cuarentena", "legacy/flag.png")
            ]))
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token(administrator.Id));
        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var preview = await response.Content.ReadFromJsonAsync<LegacyImportPreviewDto>();
        Assert.NotNull(preview);
        Assert.Equal("countries", preview!.Resource);
        Assert.Equal(1, preview.ImportedRows);
        Assert.Equal(1, preview.QuarantinedRows);
        Assert.Contains(preview.Rows, row => row.Reason == "country.flag_requires_managed_media_migration");
        using var verification = factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.False(await verificationDb.LegacyCountryImportBatches.AnyAsync(batch => batch.MappingReviewId == review.Id));
        Assert.False(await verificationDb.ReferenceCountries.AnyAsync(country => country.Code == previewCountryCode));
    }

    [Fact]
    public async Task CountryActivationPreview_ReportsLocalDependencies_WithoutChangingTheBatch()
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var administrator = UserAccount.Create($"activation-preview-{suffix}@local.test", "Responsable de reversa", now);
        administrator.AddRole(SystemRole.Administrator, now);
        var country = ReferenceCountry.Create("RP" + suffix[..6], "País con dependencia");
        var batch = LegacyCountryImportBatch.Create(Guid.NewGuid(), new string('A', 64), administrator.Id, $"fixture/reversal-{suffix}.json", new string('B', 64), 1, now);
        batch.Complete(1, 0, 0, now);
        var row = LegacyCountryImportRow.Create(batch.Id, country.Code, new string('C', 64), LegacyImportRowDisposition.Imported, country.Id, string.Empty, now);
        var academy = Academy.Create("REV-" + suffix[..12], "Academia dependiente", null, administrator.Id, country.Id, null, null, null, null, now);
        using (var setup = factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(administrator);
            db.ReferenceCountries.Add(country);
            db.LegacyCountryImportBatches.Add(batch);
            db.LegacyCountryImportRows.Add(row);
            db.Academies.Add(academy);
            await db.SaveChangesAsync();
        }

        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/admin/migration/imports/countries/{batch.Id}/activation-preview?action=revert");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token(administrator.Id));
        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var preview = await response.Content.ReadFromJsonAsync<LegacyImportActivationPreviewDto>();
        Assert.NotNull(preview);
        Assert.False(preview!.CanApply);
        Assert.Contains(preview.BlockingReasons, reason => reason == "country.academy_dependencies:1");
        using var verification = factory.Services.CreateScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.False((await verificationDb.LegacyCountryImportBatches.SingleAsync(item => item.Id == batch.Id)).IsReverted);
        Assert.True((await verificationDb.ReferenceCountries.SingleAsync(item => item.Id == country.Id)).IsActive);
    }

    private static string Token(Guid subject)
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, subject.ToString()),
            new Claim("session_version", "0"),
            new Claim(ClaimTypes.Role, SystemRole.Administrator.ToString())
        };
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("integration-test-signing-key-with-at-least-32-bytes"));
        return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(
            "ChessModern", "ChessModern.Web", claims, expires: DateTime.UtcNow.AddMinutes(5),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)));
    }
}
