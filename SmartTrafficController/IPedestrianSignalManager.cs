namespace SmartTrafficController
{
    public interface IPedestrianSignalManager
    {
        bool SetWalk(bool enabled);
        bool SetAudible(bool enabled);
        bool SetWait(bool enabled);
        string GetStatus();
    }
}
