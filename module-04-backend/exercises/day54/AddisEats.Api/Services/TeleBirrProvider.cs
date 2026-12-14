namespace AddisEats.Api.Services;

public class TeleBirrProvider : IPaymentProvider
{
    public string Name => "TeleBirr";

    public bool Charge(string phone, decimal amountEtb)
    {
        return true;
    }
}
