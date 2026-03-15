# SmartTrafficController

**Overview**
SmartTrafficController is a .NET 8 class library that models a traffic intersection controller. It manages vehicle and pedestrian signal states, enforces valid transitions, supports out-of-service handling, and provides health reporting. The core logic is implemented in `SmartTrafficController/TrafficController.cs` and is designed for testability via dependency injection.

**Features**
- Vehicle and pedestrian state management with validated transitions.
- Explicit out-of-service handling with history restore.
- Dependency injection via interfaces for signals, time, logging, and email.
- Health and status reporting with fault detection.
- NUnit test suite with NSubstitute-based mocks.

**Requirements**
- .NET 8 SDK.

**Project Structure**
- `SmartTrafficController/`: Core library and interfaces.
- `SmartTrafficController/TrafficController.cs`: Main controller logic.
- `SmartTrafficController/*.cs`: Interfaces for external dependencies.
- `TrafficControllerTests/`: NUnit tests for controller behavior.
- `SmartTrafficController.sln`: Solution file.

**Build**
```bash
dotnet build
```

**Test**
```bash
dotnet test
```

Optional coverage collection (coverlet collector is included):
```bash
dotnet test --collect:"XPlat Code Coverage"
```

**Core Concepts**
Vehicle signal states:
- `green`, `amber`, `red`, `redamber`, `oosv`

Pedestrian signal states:
- `walk`, `wait`, `oosp`

Out-of-service states:
- `oosv` for vehicles, `oosp` for pedestrians.

**State Transitions**
The controller only permits specific transitions in `SetCurrentState`:
- `amber/wait` -> `red/walk` with timing and hardware calls.
- `red/walk` -> `redamber/wait`.
- `redamber/wait` -> `green/wait` with timing and hardware calls.
- `green/wait` -> `amber/wait`.

Any invalid transition returns `false` without changing state.

**Timing and Hardware Calls**
When transitioning:
- `amber/wait` -> `red/walk`: wait 3 seconds, set all red, enable walk and audible, delay 60 seconds.
- `redamber/wait` -> `green/wait`: disable walk and audible, enable wait, wait 3 seconds, set all green, delay 120 seconds.

If any required call fails, the controller triggers out-of-service handling.

**Fault Handling**
When a hardware failure occurs during a transition:
- The previous state is stored in history.
- `IWebService.FaultDetected(true)` is called.
- `IWebService.LogEngineerRequired("out of service")` is attempted.
- If logging fails, `IEmailService.SendMail(...)` is called.
- States are set to `oosv` and `oosp`.

**Status Reporting**
`GetStatusReport`:
- Concatenates `GetStatus()` from vehicle, pedestrian, and time managers.
- If any status contains `FAULT`, it logs a comma-separated list of affected devices.

`CheckStatus`:
- Returns `false` if the vehicle status contains `FAULT`.

**Usage**
Typical construction with dependency injection:
```csharp
using SmartTrafficController;

IVehicleSignalManager vehicleManager = new YourVehicleManager();
IPedestrianSignalManager pedestrianManager = new YourPedestrianManager();
ITimeManager timeManager = new YourTimeManager();
IWebService webService = new YourWebService();
IEmailService emailService = new YourEmailService();

var controller = new TrafficController(
    "intersection-1",
    vehicleManager,
    pedestrianManager,
    timeManager,
    webService,
    emailService);

var ok = controller.SetCurrentState("red", "walk");
var report = controller.GetStatusReport();
```

For simpler tests that do not require logging or email, use the constructor that accepts only the core managers.

**Notes**
- This repository provides the controller logic and interfaces. It does not include hardware implementations.
- `SetStateDirect` is intended for tests or out-of-service scenarios and does not apply transition rules.
