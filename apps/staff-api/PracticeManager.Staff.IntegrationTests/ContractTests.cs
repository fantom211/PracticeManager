using System.Net;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using FluentAssertions;
using Xunit;

namespace PracticeManager.Staff.IntegrationTests;

[Collection(StaffApiCollection.Name)]
public sealed class ContractTests(StaffApiFixture fixture) : StaffApiTestBase(fixture)
{
    [Fact]
    public async Task CreateGenerateDownloadAndRegenerateContract_KeepsEarlierVersion()
    {
        var number = $"IT-{Guid.NewGuid():N}/2027";
        using var create = await PostJsonAsync("/api/v1/contracts", new
        {
            organizationId = TestData.SidText(61),
            number,
            signDate = "2027-02-10",
            validFrom = "2027-01-01",
            validTo = "2027-12-31",
            city = "Янтарный",
            programLevel = "среднее профессиональное образование",
            programKind = "программа подготовки специалистов среднего звена",
            programCode = "09.02.07",
            programName = "Информационные системы и программирование",
            qualification = "разработчик веб и мультимедийных приложений",
            premises = new[]
            {
                new { name = "Учебная аудитория", address = "ул. Советская, д. 1" },
                new { name = "Компьютерный класс", address = "ул. Советская, д. 3" }
            }
        });
        create.StatusCode.Should().Be(HttpStatusCode.Created);

        Guid contractId;
        using (var document = await JsonAsync(create))
        {
            var contract = document.RootElement.GetProperty("contract");
            contract.GetProperty("number").GetString().Should().Be(number);
            contractId = Guid.Parse(contract.GetProperty("id").GetString()!);
            document.RootElement.GetProperty("premises").GetArrayLength().Should().Be(2);
        }

        using var link = await PostJsonAsync($"/api/v1/contracts/{contractId:D}/practices",
            new { practiceIds = new[] { TestData.SidText(83) } });
        link.StatusCode.Should().Be(HttpStatusCode.Created);

        using var firstGeneration = await SendAsync(HttpMethod.Post, $"/api/v1/contracts/{contractId:D}/generate", AdminToken);
        firstGeneration.StatusCode.Should().Be(HttpStatusCode.Created);
        Guid firstFileId;
        using (var document = await JsonAsync(firstGeneration))
        {
            document.RootElement.GetProperty("file").GetProperty("version").GetInt32().Should().Be(1);
            firstFileId = Guid.Parse(document.RootElement.GetProperty("file").GetProperty("id").GetString()!);
        }

        var firstBytes = await DownloadContractFileAsync(contractId, firstFileId);
        HasZipSignature(firstBytes).Should().BeTrue();
        firstBytes.Length.Should().BeGreaterThan(0);
        using (var stream = new MemoryStream(firstBytes))
        using (var word = WordprocessingDocument.Open(stream, false))
        {
            var sections = word.MainDocumentPart!.Document.Descendants<SectionProperties>().ToList();
            sections.Should().HaveCount(3);
            sections[1].Elements<PageSize>().Single().Orient?.Value.Should().Be(PageOrientationValues.Landscape);
            word.MainDocumentPart!.Document.Body!.InnerText.Should().NotContain("{{");
        }

        using var secondGeneration = await SendAsync(HttpMethod.Post, $"/api/v1/contracts/{contractId:D}/generate", AdminToken);
        secondGeneration.StatusCode.Should().Be(HttpStatusCode.Created);
        Guid secondFileId;
        using (var document = await JsonAsync(secondGeneration))
        {
            document.RootElement.GetProperty("file").GetProperty("version").GetInt32().Should().Be(2);
            secondFileId = Guid.Parse(document.RootElement.GetProperty("file").GetProperty("id").GetString()!);
        }

        var secondBytes = await DownloadContractFileAsync(contractId, secondFileId);
        HasZipSignature(secondBytes).Should().BeTrue();
        var firstBytesAgain = await DownloadContractFileAsync(contractId, firstFileId);
        firstBytesAgain.Should().Equal(firstBytes);

        using var files = await GetAsync($"/api/v1/contracts/{contractId:D}/files");
        files.StatusCode.Should().Be(HttpStatusCode.OK);
        using var filesDocument = await JsonAsync(files);
        filesDocument.RootElement.GetProperty("total").GetInt32().Should().BeGreaterThanOrEqualTo(2);
        filesDocument.RootElement.GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("version").GetInt32()).Should().Contain(1).And.Contain(2);
    }

    private async Task<byte[]> DownloadContractFileAsync(Guid contractId, Guid fileId)
    {
        using var response = await GetAsync($"/api/v1/contracts/{contractId:D}/files/{fileId:D}/download");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return await response.Content.ReadAsByteArrayAsync();
    }
}
