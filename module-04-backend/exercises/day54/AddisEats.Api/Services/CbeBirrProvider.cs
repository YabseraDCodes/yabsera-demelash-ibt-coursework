namespace AddisEats.Api.Services;

public class CbeBirrProvider : IPaymentProvider
{
    public string Name => "CBE Birr";

    public bool Charge(string phone, decimal amountEtb)
    {
        return true;
    }
}
