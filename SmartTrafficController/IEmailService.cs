namespace SmartTrafficController
{
    public interface IEmailService
    {
        void SendMail(string toAddress, string subject, string message);
    }
}
