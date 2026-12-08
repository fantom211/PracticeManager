using System.Net.Http.Json;

namespace PracticeManager.Api.Services.ExternalApis;

// Only fields/contracts absent from the inspected Staff API may use these fixtures.
public sealed class MissingStaffApiStubs(IServiceScopeFactory scopes, ILogger<ExternalApiStubHandler> fixtureLogger,
    ILogger<MissingStaffApiStubs> logger)
{
    public async Task<T> BaselineAsync<T>(string source, Guid studentId, CancellationToken ct)
    {
        using var transport = new HttpMessageInvoker(new ExternalApiStubHandler(scopes, source, fixtureLogger));
        var suffix = source == "Academic" ? "academic-snapshot" : "teaching-snapshot";
        using var request = new HttpRequestMessage(HttpMethod.Get, $"http://fixture/api/v1/students/{studentId}/{suffix}");
        using var response = await transport.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<T>(cancellationToken: ct))!;
    }

    public int[] StageHours(int[]? configured, int[] baseline, string field, Guid participantId, int stageCount)
    {
        logger.LogWarning("Missing Staff API field STUB: {Field}, participant {ParticipantId}.", field, participantId);
        var values = configured ?? baseline;
        if (values.Length != stageCount || values.Any(value => value < 0))
            throw new ExternalApiException($"Настройте {stageCount} неотрицательных значений заглушки {field} по фактическому плану учебной части.");
        return values;
    }

    public void Unmapped(Guid participantId) => logger.LogWarning(
        "Explicit unmapped fixture: participant {ParticipantId} has no configured Staff binding; this is not a missing HTTP API.", participantId);

    public void MissingTeachingFields(Guid participantId) => logger.LogWarning(
        "Missing Staff APIs STUB: assignment report, document dueDate/printStatus; participant {ParticipantId}.", participantId);
}
