using AddisEats.Api.Common;
using AddisEats.Api.Models;

namespace AddisEats.Api.Services;

public class FakeAiClient : IAiClient
{
    public Task<Result<Classification>> ClassifyComplaintAsync(string text, CancellationToken cancellationToken)
        => Task.FromResult(Result<Classification>.Ok(new Classification(ComplaintCategory.Other, 0)));
}
