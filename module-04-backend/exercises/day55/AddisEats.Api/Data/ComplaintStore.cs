using AddisEats.Api.Models;
using AddisEats.Api.Services;

namespace AddisEats.Api.Data;

public class ComplaintStore : IComplaintStore
{
    private readonly List<Complaint> _complaints = new();
    private int _nextId = 1;
    private readonly object _lock = new();

    public Complaint Add(int orderId, int customerId, string text, string correlationId)
    {
        lock (_lock)
        {
            var complaint = new Complaint
            {
                Id = _nextId++, OrderId = orderId, CustomerId = customerId,
                Text = text, CorrelationId = correlationId
            };
            _complaints.Add(complaint);
            return complaint;
        }
    }

    public Complaint? Get(int id)
    {
        lock (_lock) return _complaints.FirstOrDefault(item => item.Id == id);
    }

    public void UpdateClassification(int id, Classification classification)
    {
        lock (_lock)
        {
            var complaint = _complaints.FirstOrDefault(item => item.Id == id);
            if (complaint == null) return;
            complaint.Category = classification.Category;
            complaint.Confidence = classification.Confidence;
        }
    }
}
