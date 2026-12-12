using AddisEats.Api.Common;
using AddisEats.Api.Models;

namespace AddisEats.Api.Services;

public interface IAiClient
{
    Task<Result<Classification>> ClassifyComplaintAsync(string text, CancellationToken cancellationToken);
}

public interface IComplaintQueue
{
    ValueTask RaiseAsync(ComplaintRaised complaintRaised, CancellationToken cancellationToken);
    ValueTask<ComplaintRaised> ReadAsync(CancellationToken cancellationToken);
}

public interface IComplaintStore
{
    Complaint Add(int orderId, int customerId, string text, string correlationId);
    Complaint? Get(int id);
    void UpdateClassification(int id, Classification classification);
}
