namespace SmartTrafficController
{
    public interface IWebService
    {
        void FaultDetected(bool faultDetected);
        void LogEngineerRequired(string faultSource);
    }
}
