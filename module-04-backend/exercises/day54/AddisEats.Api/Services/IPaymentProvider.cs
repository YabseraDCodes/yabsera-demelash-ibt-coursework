namespace AddisEats.Api.Services;

public interface IPaymentProvider
{
    string Name { get; }
    bool Charge(string phone, decimal amountEtb);
}
