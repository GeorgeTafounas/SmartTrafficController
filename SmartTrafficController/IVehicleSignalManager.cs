namespace SmartTrafficController
{
    public interface IVehicleSignalManager
    {
        bool SetAllRed();
        bool SetAllGreen(bool enabled);
        string GetStatus();
    }
}
