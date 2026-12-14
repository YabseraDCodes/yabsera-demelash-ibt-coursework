using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using AddisEats.Api.Models;

namespace AddisEats.Api.Services;

public class ComplaintProcessor
{
    private static readonly ConcurrentDictionary<string, (Classification Value, DateTime Expires)> Cache = new();
    private static readonly Regex PhonePattern = new(@"(?<!\w)(?:\+?\d[\d ()-]{7,}\d|0[79]\d{8})(?!\w)", RegexOptions.Compiled);
    private static readonly Regex AddressPattern = new(@"\b(?:delivery address|address|house number|house no\.?|my location)\s*[:#-]?\s*[^.!?\r\n]+|\b(?:I am|I'm)\s+(?:at|near)\s+[^.!?\r\n]+", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private readonly IComplaintStore _store;
    private readonly IAiClient _aiClient;
    private readonly ILogger<ComplaintProcessor> _logger;

    public ComplaintProcessor(IComplaintStore store, IAiClient aiClient, ILogger<ComplaintProcessor> logger)
    {
        _store = store;
        _aiClient = aiClient;
        _logger = logger;
    }

    public async Task ProcessAsync(int complaintId, CancellationToken cancellationToken)
    {
        var complaint = _store.Get(complaintId);
        if (complaint == null) return;

        using var logScope = _logger.BeginScope(new Dictionary<string, object>
        {
            ["CorrelationId"] = complaint.CorrelationId
        });

        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(complaint.Text)));
        if (Cache.TryGetValue(hash, out var cached) && cached.Expires > DateTime.UtcNow)
        {
            _store.UpdateClassification(complaintId, cached.Value);
            _logger.LogInformation("Complaint classification cache hit for {ComplaintId}", complaintId);
            return;
        }

        var safeText = AddressPattern.Replace(complaint.Text, "[address removed]");
        safeText = PhonePattern.Replace(safeText, "[phone removed]");
        var result = await _aiClient.ClassifyComplaintAsync(safeText, cancellationToken);
        if (!result.IsSuccess)
        {
            _logger.LogWarning("Complaint {ComplaintId} classification failed with {ErrorCode}; default queue used",
                complaintId, result.Error!.Code);
            return;
        }

        var classification = result.Value!;
        _store.UpdateClassification(complaintId, classification);
        Cache[hash] = (classification, DateTime.UtcNow.AddHours(24));
        _logger.LogInformation("Complaint {ComplaintId} classified as {Category}", complaintId, classification.Category);
    }
}
