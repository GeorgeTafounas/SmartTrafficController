using System;



namespace SmartTrafficController
{


    public class TrafficController
    {
        // Core variables track the current state and intersection ID.
        private string intersectionIdentifier;
        private string currentVehicleState;
        private string currentPedestrianState;

        // Track state history to allow restoring after out of service.
        private string historyVehicleState;
        private string historyPedestrianState;

        // External dependencies for managing signals, time, logging, and alerts.
        private IVehicleSignalManager vehicleSignalManager;
        private IPedestrianSignalManager pedestrianSignalManager;
        private ITimeManager timeManager;
        private IWebService webServiceLogger;
        private IEmailService emailAlertService;

        // Create a controller with initial states.
     public TrafficController(string id)
        {
             intersectionIdentifier = id.ToLower();
             currentVehicleState = "amber";
              currentPedestrianState = "wait";
              historyVehicleState = "amber";
              historyPedestrianState = "wait";
              vehicleSignalManager = null!;
             pedestrianSignalManager = null!;
             timeManager = null!;
             webServiceLogger = null!;
             emailAlertService = null!;

        }

        // Constructor that allows starting the system in a specific state.
        public TrafficController(string id, string vehicleStartState, string pedestrianStartState)
        {
                intersectionIdentifier = id.ToLower();
                vehicleSignalManager = null!;
                pedestrianSignalManager = null!;
                timeManager = null!;
                webServiceLogger = null!;
                emailAlertService = null!;

                    string normalizedVehicleState = vehicleStartState.ToLower();
                    string normalizedPedestrianState = pedestrianStartState.ToLower();

            // Check that the vehicle and pedestrian states are valid.
               if (!(normalizedVehicleState == "green" || normalizedVehicleState == "amber" ||
                 normalizedVehicleState == "red" || normalizedVehicleState == "redamber") ||
                 !(normalizedPedestrianState == "wait" || normalizedPedestrianState == "walk"))
                 {// If not valid, throw an exception.
                     throw new ArgumentException(
                       "Argument Exception: TrafficController can only be initialised to the following states: 'green', 'amber', 'red', ‘redamber’ for the vehicle signals and ‘wait’ or ‘walk’ for the pedestrian signal");
              }

                currentVehicleState = normalizedVehicleState;
                currentPedestrianState = normalizedPedestrianState;
                historyVehicleState = normalizedVehicleState;
                historyPedestrianState = normalizedPedestrianState;
        }

        // L2R3.
        // Constructor allows external dependencies to be injected into the traffic controller.
        // Implementations of the interfaces can be passed during testing instead of real hardware.

        public TrafficController(

            string id,
            IVehicleSignalManager vehicleManagerInstance,
            IPedestrianSignalManager pedestrianManagerInstance,
            ITimeManager timeManagerInstance,
            IWebService webServiceInstance,
            IEmailService emailServiceInstance)

        {
            // Store the intersection ID in lowercase.
            intersectionIdentifier = id.ToLower();

            // Default signals are initialized.
            currentVehicleState = "amber";
            currentPedestrianState = "wait";

            // Store signals in history to restore after out of service if needed.
            historyVehicleState = "amber";
            historyPedestrianState = "wait";

            // Inject external services used by the controller.
            vehicleSignalManager = vehicleManagerInstance;
            pedestrianSignalManager = pedestrianManagerInstance;
            timeManager = timeManagerInstance;
            webServiceLogger = webServiceInstance;
            emailAlertService = emailServiceInstance;

        }
        // Constructor injects only the core managers for signal control.
        // Web logging and email services are not injected and are set to null.
        // This allows testing of core logic without mock implementations.
        // Used for simpler test scenarios that do not need logging or email alerts.
        public TrafficController(

                string id,
                IVehicleSignalManager vehicleManagerInstance,
                IPedestrianSignalManager pedestrianManagerInstance,
                ITimeManager timeManagerInstance)
            {
                // Store the ID in lowercase.
                intersectionIdentifier = id.ToLower();

                // Default values for signals and history.
                currentVehicleState = "amber";
                currentPedestrianState = "wait";
                historyVehicleState = "amber";
                historyPedestrianState = "wait";

                // Inject core managers.
                vehicleSignalManager = vehicleManagerInstance;
                pedestrianSignalManager = pedestrianManagerInstance;
                timeManager = timeManagerInstance;

                // No email or web logging is provided in this constructor.
                webServiceLogger = null!;
                emailAlertService = null!;
            }

        // Methods return stored values and contain no logic.
        public string GetIntersectionID() // L1R3.
        {
            return intersectionIdentifier;
        }

        public string GetCurrentVehicleSignalState() // L1R1.
        {
            return currentVehicleState;
        }

        public string GetCurrentPedestrianSignalState() // L1R2.
        
        {
            return currentPedestrianState;
        }
        

        // This method updates the intersection ID and ensures it is lowercase.
        // L1R3.
        public void SetIntersectionID(string id)
        {
            intersectionIdentifier = id.ToLower();
        }

        // Set states directly without transition logic for testing and out-of-service scenarios (L2R2).
        public bool SetStateDirect(string vehicle, string pedestrian)
        {
            // Normalize input to lowercase and treat null or empty inputs as invalid states.
            string v = string.IsNullOrEmpty(vehicle) ? "" : vehicle.ToLower();
            string p = string.IsNullOrEmpty(pedestrian) ? "" : pedestrian.ToLower();

            bool vehicleOk = (v == "amber" || v == "red" || v == "green" || v == "redamber" || v == "oosv");
            bool pedestrianOk = (p == "wait" || p == "walk" || p == "oosp");

                if (vehicleOk && pedestrianOk)
                {
                    currentVehicleState = v;
                    currentPedestrianState = p;
                    return true;
                }

            return false;
        }

        // Manage state transitions; if any step fails, the system enters out of service (L3R1/L3R2).
        // Check pedestrian and vehicle signals for valid transitions based on the current state.
    
        public bool SetCurrentState(string vehicleSignal, string pedestrianSignal)
        {
            // Normalize input to lowercase and handle null or empty inputs.
            string tv = string.IsNullOrEmpty(vehicleSignal) ? "" : vehicleSignal.ToLower();
            string tp = string.IsNullOrEmpty(pedestrianSignal) ? "" : pedestrianSignal.ToLower();

            // If the requested state matches the current state, return true without changes.
            if (tv == currentVehicleState && tp == currentPedestrianState)
                return true;

            // Transition vehicles to red and pedestrians to walk when currently amber and wait.
            if (currentVehicleState == "amber" && currentPedestrianState == "wait")
            {
                if (tv == "red" && tp == "walk")
                {
                    // Wait before changing state.
                    if (timeManager.Wait(3) && vehicleSignalManager.SetAllRed() &&
                        pedestrianSignalManager.SetWalk(true) && pedestrianSignalManager.SetAudible(true) &&
                        timeManager.Delay(60))
                    {
                        // Update the controller if successful.
                        currentVehicleState = tv;
                        currentPedestrianState = tp;
                        return true;
                    }
                    return TriggerOutOfService();
                }

                return false;
            }
            // Prepare cars to move again and pedestrians to wait.
            if (currentVehicleState == "red" && currentPedestrianState == "walk")
            {
                if (tv == "redamber" && tp == "wait")
                {
                    currentVehicleState = tv;
                    currentPedestrianState = tp;
                    return true;
                }

                return false;
            }

                // Vehicles can go and pedestrians wait.
            if (currentVehicleState == "redamber" && currentPedestrianState == "wait")
            {
                if (tv == "green" && tp == "wait")
                {
                    // Stop pedestrians and wait before changing state so vehicles can go.
                    if (pedestrianSignalManager.SetWalk(false) && pedestrianSignalManager.SetAudible(false) && pedestrianSignalManager.SetWait(true) && timeManager.Wait(3) &&
                        vehicleSignalManager.SetAllGreen(true) && timeManager.Delay(120))
                    {
                        currentVehicleState = tv;
                        currentPedestrianState = tp;
                        return true;
                    }
                    return TriggerOutOfService();
                }

                return false;
            }

            // Vehicles prepare to stop and the cycle continues.
            if (currentVehicleState == "green" && currentPedestrianState == "wait")
            {
                if (tv == "amber" && tp == "wait")
                {
                    currentVehicleState = tv;
                    currentPedestrianState = tp;
                    return true;
                }

                return false;
            }

            return false;
        }

        // If the system was out of service, restore the previous state.
        // L3R6.
        public void RestoreFromHistory()
        {
            if (currentVehicleState == "oosv" && currentPedestrianState == "oosp")
            {
                currentVehicleState = historyVehicleState;
                currentPedestrianState = historyPedestrianState;
            }
        }

        // Run when hardware fails: store previous state, log engineer required, send email on logging failure, and set oosv/oosp (L3R3/L3R5).
        private bool TriggerOutOfService()
        {
            historyVehicleState = currentVehicleState;
            historyPedestrianState = currentPedestrianState;

            webServiceLogger.FaultDetected(true);

                try
                {
                    webServiceLogger.LogEngineerRequired("out of service");
                }
                catch (Exception ex)
                {
                    emailAlertService.SendMail("transportoffice@gmail.com", "failed to log out of service", ex.Message);
                }

            currentVehicleState = "oosv";
            currentPedestrianState = "oosp";

            return false;
        }

        // Check vehicle signals; return false if a fault is present.
        // L2R3.
        public bool CheckStatus()
        {
            return !vehicleSignalManager.GetStatus().Contains("FAULT");
        }

        // Gather system health reports; if a fault exists, log it and notify an engineer (L2R4/L3R4).

        public string GetStatusReport()
            {
                // Get status reports from all managers and check for faults.
                string vehicleReport = vehicleSignalManager.GetStatus();
                string pedestrianReport = pedestrianSignalManager.GetStatus();
                string timerReport = timeManager.GetStatus();

                // Create a list of devices with faults to log and notify engineers.
                string faults = string.Empty;

                // Check reports for the word FAULT and add the device to the faults string.
                // Contains is used to check for the word FAULT in the report.

                if (vehicleReport.Contains("FAULT")) faults += "VehicleSignal,";
                if (pedestrianReport.Contains("FAULT")) faults += "PedestrianSignal,";
                if (timerReport.Contains("FAULT")) faults += "Timer,";


                // If faults are found, log engineer required.
                if (!string.IsNullOrEmpty(faults))
                    webServiceLogger.LogEngineerRequired(faults);

                // Return the status report from all subsystems.
                return vehicleReport + pedestrianReport + timerReport;
            }
    }
}
