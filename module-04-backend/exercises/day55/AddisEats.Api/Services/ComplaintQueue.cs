using System.Threading.Channels;
using AddisEats.Api.Models;

namespace AddisEats.Api.Services;

public class ComplaintQueue : IComplaintQueue
{
    private readonly Channel<ComplaintRaised> _complaints = Channel.CreateUnbounded<ComplaintRaised>();
    public ValueTask RaiseAsync(ComplaintRaised complaintRaised, CancellationToken cancellationToken)
        => _complaints.Writer.WriteAsync(complaintRaised, cancellationToken);
    public ValueTask<ComplaintRaised> ReadAsync(CancellationToken cancellationToken)
        => _complaints.Reader.ReadAsync(cancellationToken);
}
