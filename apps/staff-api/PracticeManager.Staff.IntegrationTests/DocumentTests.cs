using System.Net;
using System.Text;
using FluentAssertions;
using Xunit;

namespace PracticeManager.Staff.IntegrationTests;

[Collection(StaffApiCollection.Name)]
public sealed class DocumentTests(StaffApiFixture fixture) : StaffApiTestBase(fixture)
{
    private const string DocxContentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

    [Fact]
    public async Task UploadVersion_AcceptsDocx_AndRejectsWrongMagicOrOversizedFiles()
    {
        var documentId = TestData.Sid(2002011);
        var docx = TestData.MinimalDocx();

        using (var form = TestData.FileForm(docx, "report.docx", DocxContentType))
        using (var upload = await PostFormAsync($"/api/v1/documents/{documentId:D}/versions", form))
        {
            upload.StatusCode.Should().Be(HttpStatusCode.Created);
            using var document = await JsonAsync(upload);
            document.RootElement.GetProperty("version").GetProperty("versionNumber").GetInt32().Should().BeGreaterThan(0);
            document.RootElement.GetProperty("status").GetString().Should().Be("draft");

            var versionId = Guid.Parse(document.RootElement.GetProperty("version").GetProperty("id").GetString()!);
            using var download = await GetAsync($"/api/v1/documents/{documentId:D}/versions/{versionId:D}/download");
            download.StatusCode.Should().Be(HttpStatusCode.OK);
            var downloaded = await download.Content.ReadAsByteArrayAsync();
            downloaded.Should().Equal(docx);
        }

        using (var form = TestData.FileForm(Encoding.UTF8.GetBytes("not a zip archive"), "bad.docx", DocxContentType))
        using (var bad = await PostFormAsync($"/api/v1/documents/{documentId:D}/versions", form))
            bad.StatusCode.Should().Be(HttpStatusCode.UnsupportedMediaType);

        var oversized = new byte[10 * 1024 * 1024 + 1];
        oversized[0] = 0x50;
        oversized[1] = 0x4B;
        oversized[2] = 0x03;
        oversized[3] = 0x04;
        using (var form = TestData.FileForm(oversized, "large.docx", DocxContentType))
        using (var tooLarge = await PostFormAsync($"/api/v1/documents/{documentId:D}/versions", form))
            ((int)tooLarge.StatusCode).Should().Be(413);
    }

    [Fact]
    public async Task Review_EnforcesDecisionCommentAndUploadRules()
    {
        var uploadedId = TestData.Sid(2002013);
        using (var form = TestData.FileForm(TestData.MinimalDocx(), "diary.docx", DocxContentType))
        using (var upload = await PostFormAsync($"/api/v1/documents/{uploadedId:D}/versions", form))
            upload.StatusCode.Should().Be(HttpStatusCode.Created);

        using (var accept = await PostJsonAsync($"/api/v1/documents/{uploadedId:D}/review",
                   new { decision = "accept", comment = "Документ соответствует требованиям" }))
        {
            accept.StatusCode.Should().Be(HttpStatusCode.OK);
            using var document = await JsonAsync(accept);
            document.RootElement.GetProperty("status").GetString().Should().Be("accepted");
        }

        using var noComment = await PostJsonAsync($"/api/v1/documents/{TestData.SidText(2002014)}/review",
            new { decision = "return", comment = "   " });
        noComment.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        using var notUploaded = await PostJsonAsync($"/api/v1/documents/{TestData.SidText(2002012)}/review",
            new { decision = "accept" });
        notUploaded.StatusCode.Should().Be(HttpStatusCode.Conflict);

        using var invalidDecision = await PostJsonAsync($"/api/v1/documents/{uploadedId:D}/review",
            new { decision = "maybe" });
        invalidDecision.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Completeness_ReportsSeededDocumentMatrix()
    {
        using var response = await GetAsync(
            $"/api/v1/documents/completeness?practiceId={TestData.SidText(81)}&participantId={TestData.SidText(81002)}");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        using var document = await JsonAsync(response);
        var row = document.RootElement.GetProperty("items").EnumerateArray()
            .First(item => item.GetProperty("participantId").GetString() == TestData.SidText(81002));
        row.GetProperty("required").GetInt32().Should().Be(4);
        row.GetProperty("accepted").GetInt32().Should().Be(4);
        row.GetProperty("submitted").GetInt32().Should().Be(0);
        row.GetProperty("returned").GetInt32().Should().Be(0);
        row.GetProperty("notUploaded").GetInt32().Should().Be(0);
        row.GetProperty("missing").GetArrayLength().Should().Be(0);
    }
}
