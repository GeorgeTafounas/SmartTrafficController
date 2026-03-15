using NUnit.Framework;
using System;
using SmartTrafficController;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
// #nullable disable is used to avoid warnings about null values in the tests because we use
// mock objects and not all dependencies are always provided in the tests.
#nullable disable 


// These tests verify that the controller functions correctly according to the L1-L3 requirements.
// NUnit is used as the testing framework, and NSubstitute is used to create mock objects for hardware and services.


namespace SmartTrafficControllerTests
{


    [TestFixture]
    public class TrafficControllerTests
    {
        // L1R1, L1R2, L1R4.
        // These tests verify the default constructor sets the correct initial state.
        // The vehicle signal is set to amber regardless of ID.
        [TestCase("testId")]
        [TestCase("NORTH")]
        [TestCase("south")]
        [TestCase("intersection1")]
        public void DefaultCtor_Vehicle_IsAmber(string id)
        {
            // Act.
            // Create the controller and get the current vehicle signal state.
            var controller = new TrafficController(id);
            var state = controller.GetCurrentVehicleSignalState();

            // Assert.
            // Vehicle signal should be amber.
            Assert.That(state, Is.EqualTo("amber"));
        }


        // The pedestrian signal is set to wait.
        [TestCase("testId")]
        [TestCase("NORTH")]
        [TestCase("south")]
        [TestCase("intersection1")]
        public void DefaultCtor_Pedestrian_IsWait(string id)
        {
            // Act.
            var controller = new TrafficController(id);
            var state = controller.GetCurrentPedestrianSignalState();

            // Assert.
            Assert.That(state, Is.EqualTo("wait"));
        }


        // Verify that the ID is stored in lowercase regardless of input.
        [TestCase("NORTH", "north")]
        [TestCase("SOUTH", "south")]
        [TestCase("EaStSiDe", "eastside")]
        [TestCase("WeStSiDe", "westside")]
        public void DefaultCtor_Id_StoredLowercase(string input, string expected)
        {
            // Act.
            var controller = new TrafficController(input);
            var actual = controller.GetIntersectionID();

            // Assert.
            Assert.That(actual, Is.EqualTo(expected));
        }


        // Verify that SetIntersectionID converts uppercase characters to lowercase and stores the ID.
        [TestCase("NORTH", "north")]
        [TestCase("SOUTH", "south")]
        [TestCase("EAST", "east")]
        [TestCase("WEST", "west")]
        public void SetIntersectionID_UpperCase_StoredLowercase(string input, string expected)
        {
            var controller = new TrafficController("testId");

            // Act.
            controller.SetIntersectionID(input);
            var actual = controller.GetIntersectionID();

            // Assert.
            Assert.That(actual, Is.EqualTo(expected));
        }


        // L1R5. SetStateDirect accepts valid vehicle and pedestrian signals.
        // It returns true when the states are valid.
        [TestCase("red", "walk", true)]
        [TestCase("green", "wait", true)]
        [TestCase("amber", "walk", true)]
        [TestCase("redamber", "wait", true)]
        public void SetStateDirect_ValidStates_ReturnsTrue(string vehicle, string pedestrian, bool expected)
        {
            var controller = new TrafficController("testId");

            // Act.
            var result = controller.SetStateDirect(vehicle, pedestrian);

            // Assert.
            Assert.That(result, Is.EqualTo(expected));
        }


        // Verify that invalid vehicle signals are rejected.
        [TestCase("magenta", "wait", false)]
        [TestCase("blue", "walk", false)]
        [TestCase("purple", "wait", false)]
        [TestCase("yellow", "walk", false)]
        public void SetStateDirect_InvalidVehicle_ReturnsFalse(string vehicle, string pedestrian, bool expected)
        {
            var controller = new TrafficController("testId");

            // Act.
            var result = controller.SetStateDirect(vehicle, pedestrian);

            // Assert.
            Assert.That(result, Is.EqualTo(expected));
        }


        // Verify that invalid pedestrian signals are rejected.
        [TestCase("red", "skip", false)]
        [TestCase("amber", "run", false)]
        [TestCase("green", "stop", false)]
        [TestCase("redamber", "go", false)]
        public void SetStateDirect_InvalidPedestrian_ReturnsFalse(string vehicle, string pedestrian, bool expected)
        {
            var controller = new TrafficController("testId");

            // Act.
            var result = controller.SetStateDirect(vehicle, pedestrian);

            // Assert.
            Assert.That(result, Is.EqualTo(expected));
        }


        // Ensure that valid and invalid states are correctly identified.
        [TestCase("amber", "walk", true)]
        [TestCase("green", "wait", true)]
        [TestCase("black", "sprinting", false)]
        [TestCase("cyan", "wait", false)]
        public void SetStateDirect_MixedStates_ReturnsExpected(string vehicle, string pedestrian, bool expected)
        {
            var controller = new TrafficController("testId");

            // Act.
            var result = controller.SetStateDirect(vehicle, pedestrian);

            // Assert.
            Assert.That(result, Is.EqualTo(expected));
        }


        // Ensure that the method does not reject valid mixed-case states and returns true.
        [TestCase("RED", "WALK", true)]
        [TestCase("AMBER", "WAIT", true)]
        [TestCase("Green", "Walk", true)]
        [TestCase("Redamber", "Wait", true)]
        public void SetStateDirect_MixedCase_ReturnsTrue(string vehicle, string pedestrian, bool expected)
        {
            var controller = new TrafficController("testId");

            // Act.
            var result = controller.SetStateDirect(vehicle, pedestrian);

            // Assert.
            Assert.That(result, Is.EqualTo(expected));
        }


        // Verify that oosv and oosp are returned when the controller is set to out of service.
        [TestCase("oosv", "oosp", true)]
        [TestCase("oosv", "walk", true)]
        public void SetStateDirect_OosvOosp_ReturnsTrue(string vehicle, string pedestrian, bool expected)
        {
            var controller = new TrafficController("testId");

            // Act.
            var result = controller.SetStateDirect(vehicle, pedestrian);

            // Assert.
            Assert.That(result, Is.EqualTo(expected));
        }

        // L2R1. Invalid state transitions are rejected and return false.
        // The controller remains in the current state.
        [TestCase("green", "walk")]
        [TestCase("redamber", "wait")]
        [TestCase("green", "wait")]
        [TestCase("redamber", "walk")]
        public void SetCurrentState_InvalidTransition_ReturnsFalse(string vehicle, string pedestrian)
        {
            var controller = new TrafficController("testId");

            // Act.
            var result = controller.SetCurrentState(vehicle, pedestrian);

            // Assert.
            Assert.That(result, Is.False);
        }

        // L2R2. Ensure that the constructor accepts valid states without throwing an exception.
        [TestCase("Green", "Walk")]
        [TestCase("RED", "WAIT")]
        [TestCase("Amber", "Walk")]
        [TestCase("REDAMBER", "wait")]
        public void StateCtor_ValidMixedCase_DoesNotThrow(string vehicle, string pedestrian)
        {
            // Act.
            // Avoided using a lambda; see https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/delegates/using-delegates.
            Assert.DoesNotThrow(delegate
            {
                new TrafficController("id", vehicle, pedestrian);
            });
        }

        // Verify that the constructor accepts the redamber state.
        [TestCase("redamber", "wait")]
        [TestCase("redamber", "walk")]
        [TestCase("REDAMBER", "WAIT")]
        [TestCase("Redamber", "Walk")]
        public void StateCtor_RedAmber_DoesNotThrow(string vehicle, string pedestrian)
        {
            // Act.
            TestDelegate act = () => new TrafficController("id", vehicle, pedestrian);

            // Assert.
            Assert.DoesNotThrow(act);
        }

        // Ensure that the constructor throws an exception when the vehicle state is invalid.
        [TestCase("blue", "wait")]
        [TestCase("yellow", "walk")]
        [TestCase("purple", "wait")]
        [TestCase("orange", "walk")]
        public void StateCtor_InvalidVehicle_Throws(string vehicle, string pedestrian)
        {
            // Act.
            TestDelegate act = () => new TrafficController("id", vehicle, pedestrian);

            // Assert.
            Assert.Throws<ArgumentException>(act);
        }


        // Ensure that the constructor throws an exception when the pedestrian state is invalid.
        [TestCase("green", "run")]
        [TestCase("amber", "stop")]
        [TestCase("red", "sprint")]
        [TestCase("redamber", "go")]
        public void StateCtor_InvalidPedestrian_Throws(string vehicle, string pedestrian)
        {
            // Act.
            TestDelegate act = () => new TrafficController("id", vehicle, pedestrian);

            // Assert.
            Assert.Throws<ArgumentException>(act);
        }


        // Verify the exception message when invalid states are provided to the constructor.
        [TestCase("blue", "run")]
        [TestCase("purple", "walk")]
        [TestCase("green", "sprint")]
        [TestCase("yellow", "stop")]
        public void StateCtor_InvalidStates_ThrowsCorrectMessage(string vehicle, string pedestrian)
        {
            // Act.
            ArgumentException exception = Assert.Throws<ArgumentException>(delegate
            {
                new TrafficController("testId", vehicle, pedestrian);
            });

            // Assert.
            Assert.That(exception.Message, Is.EqualTo(
                "Argument Exception: TrafficController can only be initialised to the following states: 'green', 'amber', 'red', ‘redamber’ for the vehicle signals and ‘wait’ or ‘walk’ for the pedestrian signal"));
        }

        // L2R4. Verify that GetStatusReport concatenates the status reports.
        [Test]
        public void GetStatusReport_AllStatuses_Concatenated()
        {
            var vehicleManager = Substitute.For<IVehicleSignalManager>();
            var pedestrianManager = Substitute.For<IPedestrianSignalManager>();
            var timeManager = Substitute.For<ITimeManager>();

            vehicleManager.GetStatus().Returns("VehiclesSignal,OK,OK,FAULT,OK,OK,OK,OK,FAULT,OK,");
            pedestrianManager.GetStatus().Returns("PedestrianSignal,OK,OK,OK,OK,OK,OK,OK,OK,OK,");
            timeManager.GetStatus().Returns("Timer,OK,FAULT,OK,OK,OK,OK,FAULT,OK,OK,");

            var controller = new TrafficController("testId", vehicleManager, pedestrianManager, timeManager,
             Substitute.For<IWebService>(), Substitute.For<IEmailService>());

            // Act.
            var report = controller.GetStatusReport();

            // Assert.
            Assert.That(report, Is.EqualTo(
                "VehiclesSignal,OK,OK,FAULT,OK,OK,OK,OK,FAULT,OK," +
                "PedestrianSignal,OK,OK,OK,OK,OK,OK,OK,OK,OK," +
                "Timer,OK,FAULT,OK,OK,OK,OK,FAULT,OK,OK,"));
        }

        // L3R1. Amber -> red transition with timing and hardware calls.
        [Test]
        public void SetCurrentState_AmberToRed_ReturnsTrue()
        {
            var vehicleManager = Substitute.For<IVehicleSignalManager>();
            var pedestrianManager = Substitute.For<IPedestrianSignalManager>();
            var timeManager = Substitute.For<ITimeManager>();

            timeManager.Wait(3).Returns(true);
            vehicleManager.SetAllRed().Returns(true);
            pedestrianManager.SetWalk(true).Returns(true);
            pedestrianManager.SetAudible(true).Returns(true);
            timeManager.Delay(60).Returns(true);

            var controller = new TrafficController("testId", vehicleManager, pedestrianManager, timeManager,
            Substitute.For<IWebService>(), Substitute.For<IEmailService>());

            // Act.
            var result = controller.SetCurrentState("red", "walk");

            // Assert.
            Assert.That(result, Is.True);
        }


        // L3R1. Amber -> red transition with timing and hardware calls.
        [Test]
        public void SetCurrentState_AmberToRed_CallsHardware()
        {
            var vehicleManager = Substitute.For<IVehicleSignalManager>();
            var pedestrianManager = Substitute.For<IPedestrianSignalManager>();
            var timeManager = Substitute.For<ITimeManager>();

            timeManager.Wait(3).Returns(true);
            vehicleManager.SetAllRed().Returns(true);
            pedestrianManager.SetWalk(true).Returns(true);
            pedestrianManager.SetAudible(true).Returns(true);
            timeManager.Delay(60).Returns(true);

            var controller = new TrafficController("testId", vehicleManager, pedestrianManager, timeManager,
                Substitute.For<IWebService>(), Substitute.For<IEmailService>());

            // Act.
            controller.SetCurrentState("red", "walk");

            // Assert.
            timeManager.Received().Wait(3);
            vehicleManager.Received().SetAllRed();
            pedestrianManager.Received().SetWalk(true);
            pedestrianManager.Received().SetAudible(true);
            timeManager.Received().Delay(60);
        }

        // L3R2. Redamber -> green transition with timing and hardware calls.
        [Test]
        public void SetCurrentState_RedAmberToGreen_CallsHardware()
        {
            var vehicleManager = Substitute.For<IVehicleSignalManager>();
            var pedestrianManager = Substitute.For<IPedestrianSignalManager>();
            var timeManager = Substitute.For<ITimeManager>();

            pedestrianManager.SetWalk(false).Returns(true);
            pedestrianManager.SetAudible(false).Returns(true);
            pedestrianManager.SetWait(true).Returns(true);
            vehicleManager.SetAllGreen(true).Returns(true);
            timeManager.Wait(3).Returns(true);
            timeManager.Delay(120).Returns(true);

            var controller = new TrafficController("testId", vehicleManager, pedestrianManager, timeManager,
                Substitute.For<IWebService>(), Substitute.For<IEmailService>());

            controller.SetStateDirect("redamber", "wait");

            // Act.
            var result = controller.SetCurrentState("green", "wait");

            // Assert.
            Assert.That(result, Is.True);
            vehicleManager.Received().SetAllGreen(true);
            pedestrianManager.Received().SetWalk(false);
            pedestrianManager.Received().SetWait(true);
            pedestrianManager.Received().SetAudible(false);
            timeManager.Received().Wait(3);
            timeManager.Received().Delay(120);
        }

        // L3R3. Faults put the controller out of service and are logged.
        [TestCase(false, true, true, true, true)]
        [TestCase(true, false, true, true, true)]
        [TestCase(true, true, false, true, true)]
        [TestCase(true, true, true, true, false)]
        public void SetCurrentState_HardwareFault_SetsOosv(bool waitResult, bool allRedResult, bool walkResult, bool audibleResult, bool moveResult)
        {
            var vehicleManager = Substitute.For<IVehicleSignalManager>();
            var pedestrianManager = Substitute.For<IPedestrianSignalManager>();
            var timeManager = Substitute.For<ITimeManager>();
            var webService = Substitute.For<IWebService>();

            timeManager.Wait(3).Returns(waitResult);
            vehicleManager.SetAllRed().Returns(allRedResult);
            pedestrianManager.SetWalk(true).Returns(walkResult);
            pedestrianManager.SetAudible(true).Returns(audibleResult);
            timeManager.Delay(60).Returns(moveResult);

            var controller = new TrafficController("testId", vehicleManager, pedestrianManager, timeManager, webService, Substitute.For<IEmailService>());

            // Act.
            var result = controller.SetCurrentState("red", "walk");
            var vehicleState = controller.GetCurrentVehicleSignalState();
            var pedestrianState = controller.GetCurrentPedestrianSignalState();

            // Assert.
            Assert.That(result, Is.False);
            Assert.That(vehicleState, Is.EqualTo("oosv"));
            Assert.That(pedestrianState, Is.EqualTo("oosp"));
            webService.Received().FaultDetected(true);
            webService.Received().LogEngineerRequired("out of service");
        }

        // L3R4. GetStatusReport logs which devices have faults.
        [TestCase("VehiclesSignal,FAULT,", "PedestrianSignal,OK,", "Timer,FAULT,", "VehicleSignal,Timer,")]
        [TestCase("VehiclesSignal,FAULT,", "PedestrianSignal,FAULT,", "Timer,OK,", "VehicleSignal,PedestrianSignal,")]
        [TestCase("VehiclesSignal,OK,", "PedestrianSignal,FAULT,", "Timer,FAULT,", "PedestrianSignal,Timer,")]
        [TestCase("VehiclesSignal,FAULT,", "PedestrianSignal,FAULT,", "Timer,FAULT,", "VehicleSignal,PedestrianSignal,Timer,")]
        public void GetStatusReport_WithFaults_LogsCorrectString(string vehicleStatus, string pedestrianStatus, string timerStatus, string expectedFaultString)
        {
            var vehicleManager = Substitute.For<IVehicleSignalManager>();
            var pedestrianManager = Substitute.For<IPedestrianSignalManager>();
            var timeManager = Substitute.For<ITimeManager>();
            var webService = Substitute.For<IWebService>();

            vehicleManager.GetStatus().Returns(vehicleStatus);
            pedestrianManager.GetStatus().Returns(pedestrianStatus);
            timeManager.GetStatus().Returns(timerStatus);

            var controller = new TrafficController("testId", vehicleManager, pedestrianManager, timeManager, webService, Substitute.For<IEmailService>());

            // Act.
            controller.GetStatusReport();

            // Assert.
            webService.Received().LogEngineerRequired(expectedFaultString);
        }

        // L3R5. Email is sent when logging out of service fails.
        [Test]
        public void SetCurrentState_WebServiceThrows_SendsEmail()
        {
            var vehicleManager = Substitute.For<IVehicleSignalManager>();
            var pedestrianManager = Substitute.For<IPedestrianSignalManager>();
            var timeManager = Substitute.For<ITimeManager>();
            var webService = Substitute.For<IWebService>();
            var emailService = Substitute.For<IEmailService>();

            timeManager.Wait(3).Returns(false);
            webService .When(call => call.LogEngineerRequired("out of service"))

            .Do(_ => throw new Exception("API Timeout"));

            var controller = new TrafficController("testId", vehicleManager, pedestrianManager, timeManager, webService, emailService);

            // Act.
            controller.SetCurrentState("red", "walk");

            // Assert.
            emailService.Received().SendMail(
                "transportoffice@gmail.com",
                "failed to log out of service",
                "API Timeout"
            );
        }

        // Restore from history after out of service.
        [TestCase(false, true, true, true, true)]
        [TestCase(true, false, true, true, true)]
        [TestCase(true, true, false, true, true)]
        [TestCase(true, true, true, true, false)]
        public void RestoreFromHistory_AfterFault_RestoresPreviousState(bool waitResult, bool allRedResult, bool walkResult, bool audibleResult, bool moveResult)
        {
            var vehicleManager = Substitute.For<IVehicleSignalManager>();
            var pedestrianManager = Substitute.For<IPedestrianSignalManager>();
            var timeManager = Substitute.For<ITimeManager>();

            timeManager.Wait(3).Returns(waitResult);
            vehicleManager.SetAllRed().Returns(allRedResult);
            pedestrianManager.SetWalk(true).Returns(walkResult);
            pedestrianManager.SetAudible(true).Returns(audibleResult);
            timeManager.Delay(60).Returns(moveResult);

            var controller = new TrafficController("testId", vehicleManager, pedestrianManager, timeManager,
                Substitute.For<IWebService>(), Substitute.For<IEmailService>());

            // Act.
            controller.SetCurrentState("red", "walk");
            var beforeRestore = controller.GetCurrentVehicleSignalState();

            controller.RestoreFromHistory();
            var vehicleState = controller.GetCurrentVehicleSignalState();
            var pedestrianState = controller.GetCurrentPedestrianSignalState();

            // Assert.
            Assert.That(beforeRestore, Is.EqualTo("oosv"));
            Assert.That(vehicleState, Is.EqualTo("amber"));
            Assert.That(pedestrianState, Is.EqualTo("wait"));
        }

        // Vehicle status helper.
        [TestCase("VehicleSignal,OK,OK,OK,OK,OK,OK,OK,OK,OK,")]
        [TestCase("VehicleSignal,OK,OK,OK,OK,")]
        [TestCase("VehicleSignal,OK,OK,OK,")]
        [TestCase("VehicleSignal,OK,")]
        public void CheckStatus_NoFaults_ReturnsTrue(string statusString)
        {
            var vehicleManager = Substitute.For<IVehicleSignalManager>();
            vehicleManager.GetStatus().Returns(statusString);
            var controller = new TrafficController("testId", vehicleManager, null, null);

            // Act.
            var result = controller.CheckStatus();

            // Assert.
            Assert.That(result, Is.True);
        }


        // Vehicle status helper with faults in the status string should return false.
        [TestCase("VehicleSignal,OK,OK,FAULT,OK,OK,OK,OK,FAULT,OK,")]
        [TestCase("VehicleSignal,FAULT,OK,OK,OK,OK,OK,OK,OK,OK,")]
        [TestCase("VehicleSignal,OK,FAULT,")]
        [TestCase("VehicleSignal,FAULT,")]
        public void CheckStatus_FaultPresent_ReturnsFalse(string statusString)
        {
            var vehicleManager = Substitute.For<IVehicleSignalManager>();
            vehicleManager.GetStatus().Returns(statusString);
            var controller = new TrafficController("testId", vehicleManager, null, null);

            // Act.
            var result = controller.CheckStatus();

            // Assert.
            Assert.That(result, Is.False);
        }
    }
}
