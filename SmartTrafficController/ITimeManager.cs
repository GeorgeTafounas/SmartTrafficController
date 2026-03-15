namespace SmartTrafficController
{
    public interface ITimeManager
    {
        bool Wait(int seconds);
        bool Delay(int seconds);
        string GetStatus();
    }
}
