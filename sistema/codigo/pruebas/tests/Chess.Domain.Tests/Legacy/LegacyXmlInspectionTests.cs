using Chess.Domain.Common;
using Chess.Domain.Legacy;

namespace Chess.Domain.Tests.Legacy;

public sealed class LegacyXmlInspectionTests
{
    [Fact]
    public void QuarantinesWorkflowExpressionsWithoutExecutingThem()
    {
        var result = LegacyXmlInspection.Inspect("<Workflow Id=\"UnirAcademia\"><MainActivity><Activity Type=\"SXPInsert\"><ProcessValue Expression=\"Root!id\" /></Activity></MainActivity></Workflow>");

        Assert.True(result.IsQuarantined);
        Assert.Equal("Workflow", result.Kind);
        Assert.NotEmpty(result.QuarantineReasons);
    }

    [Fact]
    public void RejectsDtds()
    {
        Assert.Throws<DomainException>(() => LegacyXmlInspection.Inspect("<!DOCTYPE Table [<!ENTITY test SYSTEM 'file:///forbidden'>]><Table><Id>&test;</Id></Table>"));
    }

    [Fact]
    public void RedactsConnectionSecretsBeforeStaging()
    {
        var redacted = LegacyXmlInspection.RedactSecrets("<Environment><ConnectionString>secret</ConnectionString><Password value=\"secret\" /></Environment>");

        Assert.DoesNotContain("secret", redacted, StringComparison.Ordinal);
        Assert.Contains("[REDACTED]", redacted, StringComparison.Ordinal);
    }

    [Fact]
    public void RedactsTokensAndApiKeysWithTheSameSafeParserBoundary()
    {
        var redacted = LegacyXmlInspection.RedactSecrets("<Environment ApiKey=\"key-value\"><ClientSecret>client-secret</ClientSecret><Token>token-value</Token></Environment>");

        Assert.DoesNotContain("key-value", redacted, StringComparison.Ordinal);
        Assert.DoesNotContain("client-secret", redacted, StringComparison.Ordinal);
        Assert.DoesNotContain("token-value", redacted, StringComparison.Ordinal);
        Assert.Contains("[REDACTED]", redacted, StringComparison.Ordinal);
    }

    [Fact]
    public void QuarantinesCDataAndSensitiveConfigurationWithoutExposingItAsAContract()
    {
        var result = LegacyXmlInspection.Inspect("<Environment><Token><![CDATA[do-not-copy]]></Token></Environment>");

        Assert.True(result.IsQuarantined);
        Assert.Contains(result.QuarantineReasons, reason => reason.Contains("CDATA", StringComparison.Ordinal));
        Assert.Contains(result.QuarantineReasons, reason => reason.Contains("Sensitive", StringComparison.Ordinal));
    }

    [Fact]
    public void RejectsExcessivelyDeepXmlBeforeItCanReachStaging()
    {
        var xml = "<Table>" + string.Concat(Enumerable.Repeat("<Node>", 65)) + string.Concat(Enumerable.Repeat("</Node>", 65)) + "</Table>";

        var error = Assert.Throws<DomainException>(() => LegacyXmlInspection.Inspect(xml));
        Assert.Equal("legacy_xml.too_complex", error.Code);
    }

    [Fact]
    public void StagingRecord_FingerprintsTheRedactedContractAndRejectsTampering()
    {
        const string sanitized = "<Table><Id>Pais</Id></Table>";
        var record = LegacyXmlStagingRecord.Create(Guid.NewGuid(), "Tables/Pais.xml", LegacyXmlInspection.Inspect(sanitized), sanitized, DateTimeOffset.UtcNow);

        Assert.Equal(LegacyXmlInspection.SanitizedContentSha256(sanitized), record.SanitizedContentSha256);
        record.EnsureSanitizedContentIntegrity();

        typeof(LegacyXmlStagingRecord).GetProperty(nameof(LegacyXmlStagingRecord.SanitizedXml))!.SetValue(record, "<Table><Id>ACAAcademia</Id></Table>");
        var exception = Assert.Throws<DomainException>(record.EnsureSanitizedContentIntegrity);
        Assert.Equal("legacy_xml.staged_content_integrity_failed", exception.Code);
    }

    [Fact]
    public void ExtractsReviewOnlyContractForKnownAcademyTable()
    {
        const string xml = "<Table><Id>ACACursoOfertado</Id><SingularName>Curso ofertado</SingularName><Columns><Column><Id>ACACurso</Id><Name>Curso</Name><DataType>Reference</DataType><Required>True</Required><ReferencedTableId>ACACurso</ReferencedTableId><Implementation>Physical</Implementation></Column><Column><Id>Monto</Id><Name>Monto</Name><DataType>Decimal</DataType><Required>False</Required><Implementation>Physical</Implementation></Column></Columns></Table>";
        var contract = LegacyXmlTableContractParser.Parse(xml);
        Assert.Equal("academy.CourseOfferings", contract.ProposedTarget);
        Assert.False(contract.AutomaticImportAllowed);
        Assert.Equal("CourseId", contract.Columns.Single(column => column.SourceId == "ACACurso").ProposedTargetField);
        Assert.True(contract.Columns.Single(column => column.SourceId == "ACACurso").RequiresManualReview);
        Assert.Equal("Amount", contract.Columns.Single(column => column.SourceId == "Monto").ProposedTargetField);
    }

    [Fact]
    public void TranslatesLegacyAcademyFieldsWithoutFlatteningRelationsOrMedia()
    {
        const string xml = """
            <Table><Id>ACAAcademia</Id><Columns>
              <Column><Id>Codigo</Id><Name>Código</Name><DataType>Text</DataType><Implementation>Physical</Implementation></Column>
              <Column><Id>Pais</Id><Name>País</Name><DataType>Reference</DataType><ReferencedTableId>Pais</ReferencedTableId><Implementation>Physical</Implementation></Column>
              <Column><Id>Imagen</Id><Name>Logo</Name><DataType>Image</DataType><Implementation>Physical</Implementation></Column>
              <Column><Id>NombresContacto</Id><Name>Contacto</Name><DataType>Text</DataType><Implementation>Expression</Implementation></Column>
              <Column><Id>FechaInscripcion</Id><Name>Fecha</Name><DataType>Date</DataType><Implementation>Physical</Implementation></Column>
            </Columns></Table>
            """;

        var contract = LegacyXmlTableContractParser.Parse(xml);

        Assert.Equal("academy.Academies", contract.ProposedTarget);
        Assert.Equal("Code", contract.Columns.Single(column => column.SourceId == "Codigo").ProposedTargetField);
        Assert.False(contract.Columns.Single(column => column.SourceId == "Codigo").RequiresManualReview);
        Assert.Equal("CountryId", contract.Columns.Single(column => column.SourceId == "Pais").ProposedTargetField);
        Assert.True(contract.Columns.Single(column => column.SourceId == "Pais").RequiresManualReview);
        Assert.Equal("LogoPath", contract.Columns.Single(column => column.SourceId == "Imagen").ProposedTargetField);
        Assert.True(contract.Columns.Single(column => column.SourceId == "Imagen").RequiresManualReview);
        Assert.Equal("academy.AcademyContacts.Primary.FirstName", contract.Columns.Single(column => column.SourceId == "NombresContacto").ProposedTargetField);
        Assert.True(contract.Columns.Single(column => column.SourceId == "NombresContacto").RequiresManualReview);
        Assert.Equal("CreatedAtUtc", contract.Columns.Single(column => column.SourceId == "FechaInscripcion").ProposedTargetField);
    }

    [Fact]
    public void KeepsLegacyPaymentAndSubscriptionFieldsAsReviewOnlyWithoutInventingTargets()
    {
        const string xml = """
            <Table><Id>CTACobranza</Id><Columns>
              <Column><Id>Inscripcion</Id><Name>Inscripción</Name><DataType>Reference</DataType><ReferencedTableId>ACAInscripcion</ReferencedTableId><Implementation>Physical</Implementation></Column>
              <Column><Id>EstadoPago</Id><Name>Estado</Name><DataType>ListOfValues</DataType><Implementation>Physical</Implementation></Column>
              <Column><Id>IdPago</Id><Name>Id de pago</Name><DataType>Text</DataType><Implementation>Physical</Implementation></Column>
              <Column><Id>FechaVencimiento</Id><Name>Vencimiento</Name><DataType>Date</DataType><Implementation>Physical</Implementation></Column>
              <Column><Id>Sesiones</Id><Name>Sesiones</Name><DataType>Integer</DataType><Implementation>Physical</Implementation></Column>
            </Columns></Table>
            """;

        var contract = LegacyXmlTableContractParser.Parse(xml);

        Assert.Equal("payment.EnrollmentPayments", contract.ProposedTarget);
        Assert.Equal("EnrollmentId", contract.Columns.Single(column => column.SourceId == "Inscripcion").ProposedTargetField);
        Assert.True(contract.Columns.Single(column => column.SourceId == "Inscripcion").RequiresManualReview);
        Assert.Equal("Status", contract.Columns.Single(column => column.SourceId == "EstadoPago").ProposedTargetField);
        Assert.True(contract.Columns.Single(column => column.SourceId == "EstadoPago").RequiresManualReview);
        Assert.Equal("Reference", contract.Columns.Single(column => column.SourceId == "IdPago").ProposedTargetField);
        Assert.Null(contract.Columns.Single(column => column.SourceId == "FechaVencimiento").ProposedTargetField);
        Assert.Null(contract.Columns.Single(column => column.SourceId == "Sesiones").ProposedTargetField);
        Assert.All(contract.Columns.Where(column => column.SourceId is "FechaVencimiento" or "Sesiones"), column => Assert.True(column.RequiresManualReview));
    }

    [Fact]
    public void CompatibilityBoundaryOnlyNormalizesKnownTableAliasesAndPreservesReviewRequirement()
    {
        var shape = LegacyCompatibilityBoundary.InspectReadOnlyDataTable(" acacursoofertado ", ["Nombre", "Monto"]);

        Assert.Equal("ACACursoOfertado", shape.TableId);
        Assert.True(shape.RequiresManualReview);
        Assert.Throws<DomainException>(() => LegacyCompatibilityBoundary.InspectReadOnlyDataTable("ACACursoOfertadoView", ["Nombre"]));
        Assert.Throws<DomainException>(() => LegacyCompatibilityBoundary.InspectReadOnlyDataTable("Pais", ["Codigo", "codigo"]));
        Assert.Throws<DomainException>(() => LegacyCompatibilityBoundary.InspectReadOnlyDataTable("Pais", ["Codigo", "ArbitrarySql"]));
    }

    [Fact]
    public void CompatibilityBoundaryAcceptsOnlyStaticOutputEnvelopeNamesAndNeverEchoesLegacyErrors()
    {
        var envelope = LegacyCompatibilityBoundary.NormalizeOutputEnvelope("OutputValue");
        var error = LegacyCompatibilityBoundary.ToSafeError("SELECT * FROM Users WHERE password = 'legacy-token-123'");

        Assert.Equal("result", envelope.ModernPropertyName);
        Assert.True(envelope.RequiresManualReview);
        Assert.Equal("legacy_compatibility.rejected", error.Code);
        Assert.DoesNotContain("legacy-token-123", error.Detail, StringComparison.OrdinalIgnoreCase);
        Assert.Throws<DomainException>(() => LegacyCompatibilityBoundary.NormalizeOutputEnvelope("OutputValue!InternalId"));
    }

    [Fact]
    public void ExtractsWorkflowReviewContractWithoutReturningScriptOrExecutingStoredProcedure()
    {
        const string xml = """
            <Workflow Id="CrearDesafio" Name="Crear desafío" AllowedInvokers="WebApi,Server">
              <MainActivity><Activity Type="Sequence"><Activities>
                <Activity Id="EjecutarSP" Name="Ejecutar SP" Type="StoredProcedure" StoredProcedureName="CrearDesafio" Mode="DataTable">
                  <DeclaredParameters><ProcessValue Name="JugadorId" Expression="Root!JugadorId" /><ProcessValue Name="Ritmo" Expression="Root!Ritmo" /></DeclaredParameters>
                </Activity>
                <Activity Id="Compose" Name="Componer" Type="ExecuteJS"><StaticParameters><ProcessValue Name="ScriptText" DefaultValue="dangerous()" /></StaticParameters></Activity>
              </Activities><DeclaredOutput><ProcessValue Name="Default" Expression="EjecutarSP.OutputValue" /></DeclaredOutput></Activity></MainActivity>
            </Workflow>
            """;

        var contract = LegacyWorkflowContractParser.Parse(xml);

        Assert.Equal("CrearDesafio", contract.WorkflowId);
        Assert.NotNull(contract.ModernReplacement);
        Assert.Equal("POST /api/v1/game-challenges", contract.ModernReplacement!.ModernRoute);
        Assert.Equal("Implemented", contract.ModernReplacement.Status);
        Assert.Equal(["WebApi", "Server"], contract.AllowedInvokers);
        Assert.Equal(["Default"], contract.OutputNames);
        Assert.Equal(2, contract.Activities.Count);
        var storedProcedure = contract.Activities.Single(activity => activity.Id == "EjecutarSP");
        Assert.Equal("CrearDesafio", storedProcedure.StoredProcedureName);
        Assert.Equal(["JugadorId", "Ritmo"], storedProcedure.InputNames);
        Assert.True(storedProcedure.RequiresManualReplacement);
        Assert.DoesNotContain("dangerous", string.Join(' ', contract.Activities.Select(activity => string.Join(' ', activity.InputNames))), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void RejectsTableWhenAWorkflowReviewContractIsRequested()
    {
        Assert.Throws<DomainException>(() => LegacyWorkflowContractParser.Parse("<Table><Id>Pais</Id></Table>"));
    }

    [Fact]
    public void PreservesAnImmutableTableMappingReviewWithItsSourceFingerprint()
    {
        var review = LegacyXmlTableMappingReview.Create(Guid.NewGuid(), Guid.NewGuid(), new string('A', 64), "ACAAcademia", true, "Mapping reviewed", "[]", DateTimeOffset.UtcNow);

        Assert.True(review.IsApproved);
        Assert.Equal("ACAAcademia", review.TableId);
        Assert.Equal(new string('A', 64), review.ContentSha256);
        Assert.Equal(0, review.ReviewOrder);
    }

    [Fact]
    public void AnchorsATableReviewToTheInspectedTableIdentifierOnly()
    {
        var actor = Guid.NewGuid();
        var table = LegacyXmlStagingRecord.Create(actor, "fixture/table.xml", new LegacyXmlInspectionResult("Table", "Pais", 2, 0, new string('A', 64), false, []), "<Table><Id>Pais</Id></Table>", DateTimeOffset.UtcNow);
        var workflow = LegacyXmlStagingRecord.Create(actor, "fixture/workflow.xml", new LegacyXmlInspectionResult("Workflow", "CrearDesafio", 2, 0, new string('B', 64), false, []), "<Workflow Id=\"CrearDesafio\" />", DateTimeOffset.UtcNow);

        Assert.Equal("Pais", table.TableContractId);
        Assert.Equal(string.Empty, workflow.TableContractId);
        Assert.Equal(string.Empty, table.WorkflowContractId);
        Assert.Equal("CrearDesafio", workflow.WorkflowContractId);
    }

    [Fact]
    public void RecordsWorkflowDispositionAsSuggestionWithoutBusinessApproval()
    {
        var contract = new LegacyWorkflowContract(
            "CrearDesafio",
            "Crear desafío",
            ["WebApi"],
            ["Default"],
            [new LegacyWorkflowActivity("EjecutarSP", "Ejecutar SP", "StoredProcedure", "DataTable", "CrearDesafio", ["JugadorId"], true)],
            true,
            new LegacyWorkflowReplacement("Desafío directo", "POST /api/v1/game-challenges", "Implemented", "Caso de uso moderno tipado."));

        var review = LegacyWorkflowDispositionReview.Create(Guid.NewGuid(), Guid.NewGuid(), new string('B', 64), contract, "Producto y QA", "Pendiente de validar la equivalencia.", DateTimeOffset.UtcNow);

        Assert.Equal(LegacyWorkflowSuggestedDisposition.ReplaceWithTypedUseCase, review.SuggestedDisposition);
        Assert.Equal("Producto y QA", review.DecisionOwner);
        Assert.True(review.RequiresManualReplacement);
        Assert.Equal(1, review.DeclaredActivityCount);
        Assert.Equal("POST /api/v1/game-challenges", review.SuggestedModernRoute);
    }

    [Fact]
    public void RejectsWorkflowDispositionWithoutAnExplicitDecisionOwner()
    {
        var contract = new LegacyWorkflowContract("WF-001", "Workflow", [], [], [], true, null);

        Assert.Throws<DomainException>(() => LegacyWorkflowDispositionReview.Create(Guid.NewGuid(), Guid.NewGuid(), new string('C', 64), contract, " ", null, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void RecordsAnIndividualWorkflowActivityAsPendingWithoutInferringAReplacement()
    {
        var activity = new LegacyWorkflowActivity("EjecutarSP", "Ejecutar SP", "StoredProcedure", "DataTable", "CrearDesafio", ["JugadorId"], true);
        var contract = new LegacyWorkflowContract("CrearDesafio", "Crear desafío", ["WebApi"], [], [activity], true,
            new LegacyWorkflowReplacement("Desafío directo", "POST /api/v1/game-challenges", "Implemented", "Caso de uso moderno tipado."));

        var review = LegacyWorkflowActivityDispositionReview.Create(Guid.NewGuid(), Guid.NewGuid(), new string('D', 64), contract, activity, "Producto y QA", "Revisar esta actividad de forma independiente.", DateTimeOffset.UtcNow);

        Assert.Equal(LegacyWorkflowSuggestedDisposition.PendingDecision, review.SuggestedDisposition);
        Assert.Equal("EjecutarSP", review.ActivityId);
        Assert.Equal("CrearDesafio", review.WorkflowId);
        Assert.True(review.RequiresManualReplacement);
        Assert.Null(typeof(LegacyWorkflowActivityDispositionReview).GetProperty("SuggestedModernRoute"));
    }

    [Fact]
    public void PreservesReversalAndRestorationActorsForLocalImportEvidence()
    {
        var requestedBy = Guid.NewGuid();
        var revertedBy = Guid.NewGuid();
        var restoredBy = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var country = LegacyCountryImportBatch.Create(Guid.NewGuid(), new string('D', 64), requestedBy, "fixture/country.json", new string('A', 64), 1, now);
        var academy = LegacyAcademyImportBatch.Create(Guid.NewGuid(), new string('E', 64), requestedBy, "fixture/academy.json", new string('B', 64), 1, now);
        var course = LegacyCourseImportBatch.Create(Guid.NewGuid(), new string('F', 64), requestedBy, "fixture/course.json", new string('C', 64), 1, now);

        country.Complete(0, 1, 0, now);
        academy.Complete(0, 1, 0, now);
        course.Complete(0, 1, 0, now);

        Assert.All(new[] { country.Revert(revertedBy, now), academy.Revert(revertedBy, now), course.Revert(revertedBy, now) }, Assert.True);
        Assert.All(new[] { country.Restore(restoredBy, now.AddMinutes(1)), academy.Restore(restoredBy, now.AddMinutes(1)), course.Restore(restoredBy, now.AddMinutes(1)) }, Assert.True);

        Assert.False(country.IsReverted);
        Assert.Equal(revertedBy, country.RevertedByUserId);
        Assert.Equal(restoredBy, country.RestoredByUserId);
        Assert.NotNull(country.RevertedAtUtc);
        Assert.NotNull(country.RestoredAtUtc);
        Assert.False(academy.IsReverted);
        Assert.Equal(restoredBy, academy.RestoredByUserId);
        Assert.False(course.IsReverted);
        Assert.Equal(restoredBy, course.RestoredByUserId);
        Assert.Throws<DomainException>(() => country.Restore(Guid.Empty, now.AddMinutes(2)));
    }

    [Fact]
    public void UsesExplicitLifecycleStateWhenReversalAndRestorationShareATimestamp()
    {
        var actor = Guid.NewGuid();
        var restoredBy = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var country = LegacyCountryImportBatch.Create(Guid.NewGuid(), new string('D', 64), actor, "fixture/country.json", new string('A', 64), 1, now);
        var academy = LegacyAcademyImportBatch.Create(Guid.NewGuid(), new string('E', 64), actor, "fixture/academy.json", new string('B', 64), 1, now);
        var course = LegacyCourseImportBatch.Create(Guid.NewGuid(), new string('F', 64), actor, "fixture/course.json", new string('C', 64), 1, now);

        country.Complete(0, 1, 0, now);
        academy.Complete(0, 1, 0, now);
        course.Complete(0, 1, 0, now);

        Assert.True(country.Revert(actor, now)); Assert.True(country.Restore(restoredBy, now));
        Assert.True(academy.Revert(actor, now)); Assert.True(academy.Restore(restoredBy, now));
        Assert.True(course.Revert(actor, now)); Assert.True(course.Restore(restoredBy, now));

        Assert.False(country.IsReverted); Assert.Equal(LegacyImportBatchLifecycleState.Active, country.LifecycleState);
        Assert.False(academy.IsReverted); Assert.Equal(LegacyImportBatchLifecycleState.Active, academy.LifecycleState);
        Assert.False(course.IsReverted); Assert.Equal(LegacyImportBatchLifecycleState.Active, course.LifecycleState);
    }

    [Fact]
    public void RequiresCompletedChronologicalBatchesBeforeRollbackOrRestoration()
    {
        var actor = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var country = LegacyCountryImportBatch.Create(Guid.NewGuid(), new string('A', 64), actor, "fixture/country.json", new string('B', 64), 1, now);
        var academy = LegacyAcademyImportBatch.Create(Guid.NewGuid(), new string('C', 64), actor, "fixture/academy.json", new string('D', 64), 1, now);
        var course = LegacyCourseImportBatch.Create(Guid.NewGuid(), new string('E', 64), actor, "fixture/course.json", new string('F', 64), 1, now);

        Assert.All(new Action[]
        {
            () => { country.Revert(actor, now); },
            () => { academy.Revert(actor, now); },
            () => { course.Revert(actor, now); }
        }, operation => Assert.Throws<DomainException>(operation));

        country.Complete(0, 1, 0, now);
        academy.Complete(0, 1, 0, now);
        course.Complete(0, 1, 0, now);

        Assert.All(new Action[]
        {
            () => { country.Revert(actor, now.AddTicks(-1)); },
            () => { academy.Revert(actor, now.AddTicks(-1)); },
            () => { course.Revert(actor, now.AddTicks(-1)); }
        }, operation => Assert.Throws<DomainException>(operation));

        Assert.All(new[] { country.Revert(actor, now), academy.Revert(actor, now), course.Revert(actor, now) }, Assert.True);
        Assert.All(new Action[]
        {
            () => { country.Restore(Guid.NewGuid(), now.AddTicks(-1)); },
            () => { academy.Restore(Guid.NewGuid(), now.AddTicks(-1)); },
            () => { course.Restore(Guid.NewGuid(), now.AddTicks(-1)); }
        }, operation => Assert.Throws<DomainException>(operation));
    }

    [Fact]
    public void QuarantinedImportRowsCannotClaimALocalDestination()
    {
        var now = DateTimeOffset.UtcNow;
        var batchId = Guid.NewGuid();
        var targetId = Guid.NewGuid();

        Assert.All(new Action[]
        {
            () => LegacyCountryImportRow.Create(batchId, "country", new string('A', 64), LegacyImportRowDisposition.Quarantined, targetId, "requires review", now),
            () => LegacyAcademyImportRow.Create(batchId, "academy", new string('B', 64), LegacyImportRowDisposition.Quarantined, targetId, "requires review", now),
            () => LegacyCourseImportRow.Create(batchId, "course", new string('C', 64), LegacyImportRowDisposition.Quarantined, targetId, "requires review", now)
        }, operation => Assert.Throws<DomainException>(operation));
    }

    [Fact]
    public void ImportedImportRowsRequireALocalDestination()
    {
        var now = DateTimeOffset.UtcNow;
        var batchId = Guid.NewGuid();

        Assert.All(new Action[]
        {
            () => LegacyCountryImportRow.Create(batchId, "country", new string('A', 64), LegacyImportRowDisposition.Imported, null, string.Empty, now),
            () => LegacyAcademyImportRow.Create(batchId, "academy", new string('B', 64), LegacyImportRowDisposition.Imported, null, string.Empty, now),
            () => LegacyCourseImportRow.Create(batchId, "course", new string('C', 64), LegacyImportRowDisposition.Imported, null, string.Empty, now)
        }, operation => Assert.Throws<DomainException>(operation));
    }

    [Fact]
    public void BindsEveryImportAggregateToItsOwnReviewedTableContractType()
    {
        var actor = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var country = LegacyCountryImportBatch.Create(Guid.NewGuid(), new string('A', 64), actor, "fixture/country.json", new string('B', 64), 1, now);
        var academy = LegacyAcademyImportBatch.Create(Guid.NewGuid(), new string('C', 64), actor, "fixture/academy.json", new string('D', 64), 1, now);
        var course = LegacyCourseImportBatch.Create(Guid.NewGuid(), new string('E', 64), actor, "fixture/course.json", new string('F', 64), 1, now);

        Assert.Equal("Pais", country.MappingReviewTableId);
        Assert.Equal("ACAAcademia", academy.MappingReviewTableId);
        Assert.Equal("ACACurso", course.MappingReviewTableId);
    }
}
