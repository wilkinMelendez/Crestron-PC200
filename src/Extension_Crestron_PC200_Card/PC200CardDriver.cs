using System;
using Crestron.RAD.Common.Attributes.Programming;
using Crestron.RAD.Common.Enums;
using Crestron.RAD.Common.Interfaces;
using Crestron.RAD.Common.Interfaces.ExtensionDevice;
using Crestron.RAD.DeviceTypes.ExtensionDevice;
using Extension_Crestron_PC200_Card.Controller;

namespace Extension_Crestron_PC200_Card
{
    /// <summary>
    /// Crestron Home Extension Driver providing an interactive Room/Home Card for a Crestron PC-200
    /// Power Conditioner &amp; Controller. Links to the natively paired PC-200 through Crestron Home
    /// Actions &amp; Events without requiring private web API credentials.
    /// </summary>
    public class PC200CardDriver : AExtensionDevice, ICloudConnected, IConnection
    {
        private const string PropTileIcon = "TileIcon";
        private const string PropTileStatus = "TileStatus";
        private const string PropActiveBanksSummary = "ActiveBanksSummary";
        private const string PropFaultStatus = "FaultStatus";
        private const string PropSwitchedBankInfo = "SwitchedBankInfo";

        private const string PropBank1Name = "Bank1Name";
        private const string PropBank1State = "Bank1State";
        private const string PropBank1Status = "Bank1Status";

        private const string PropBank2Name = "Bank2Name";
        private const string PropBank2State = "Bank2State";
        private const string PropBank2Status = "Bank2Status";

        private const string PropBank3Name = "Bank3Name";
        private const string PropBank3State = "Bank3State";
        private const string PropBank3Status = "Bank3Status";

        private const string CmdAllOn = "AllOn";
        private const string CmdAllOff = "AllOff";
        private const string CmdCycleAll = "CycleAll";
        private const string CmdCycleBank1 = "CycleBank1";
        private const string CmdCycleBank2 = "CycleBank2";
        private const string CmdCycleBank3 = "CycleBank3";

        private readonly PropertyValue<string> _tileIcon;
        private readonly PropertyValue<string> _tileStatus;
        private readonly PropertyValue<string> _activeBanksSummary;
        private readonly PropertyValue<string> _faultStatus;
        private readonly PropertyValue<string> _switchedBankInfo;

        private readonly PropertyValue<string> _bank1Name;
        private readonly PropertyValue<bool> _bank1State;
        private readonly PropertyValue<string> _bank1Status;

        private readonly PropertyValue<string> _bank2Name;
        private readonly PropertyValue<bool> _bank2State;
        private readonly PropertyValue<string> _bank2Status;

        private readonly PropertyValue<string> _bank3Name;
        private readonly PropertyValue<bool> _bank3State;
        private readonly PropertyValue<string> _bank3Status;

        private readonly PC200CardController _controller;

        #region Crestron Home Programmable Events (Card -> Native PC-200)

        [ProgrammableEvent("^EventBank1TurnOn")]
        [TriggeredBy("Turn On Bank 1", "Turn On All Banks")]
        public event EventHandler Bank1TurnOnRequested;

        [ProgrammableEvent("^EventBank1TurnOff")]
        [TriggeredBy("Turn Off Bank 1", "Turn Off All Banks")]
        public event EventHandler Bank1TurnOffRequested;

        [ProgrammableEvent("^EventBank1Cycle")]
        [TriggeredBy("Power Cycle Bank 1", "Power Cycle All Banks")]
        public event EventHandler Bank1CycleRequested;

        [ProgrammableEvent("^EventBank2TurnOn")]
        [TriggeredBy("Turn On Bank 2", "Turn On All Banks")]
        public event EventHandler Bank2TurnOnRequested;

        [ProgrammableEvent("^EventBank2TurnOff")]
        [TriggeredBy("Turn Off Bank 2", "Turn Off All Banks")]
        public event EventHandler Bank2TurnOffRequested;

        [ProgrammableEvent("^EventBank2Cycle")]
        [TriggeredBy("Power Cycle Bank 2", "Power Cycle All Banks")]
        public event EventHandler Bank2CycleRequested;

        [ProgrammableEvent("^EventBank3TurnOn")]
        [TriggeredBy("Turn On Bank 3", "Turn On All Banks")]
        public event EventHandler Bank3TurnOnRequested;

        [ProgrammableEvent("^EventBank3TurnOff")]
        [TriggeredBy("Turn Off Bank 3", "Turn Off All Banks")]
        public event EventHandler Bank3TurnOffRequested;

        [ProgrammableEvent("^EventBank3Cycle")]
        [TriggeredBy("Power Cycle Bank 3", "Power Cycle All Banks")]
        public event EventHandler Bank3CycleRequested;

        [ProgrammableEvent("^EventAllBanksTurnOn")]
        [TriggeredBy("Turn On All Banks")]
        public event EventHandler AllBanksTurnOnRequested;

        [ProgrammableEvent("^EventAllBanksTurnOff")]
        [TriggeredBy("Turn Off All Banks")]
        public event EventHandler AllBanksTurnOffRequested;

        [ProgrammableEvent("^EventAllBanksCycle")]
        [TriggeredBy("Power Cycle All Banks")]
        public event EventHandler AllBanksCycleRequested;

        #endregion

        public PC200CardDriver()
        {
            _tileIcon = CreateProperty<string>(new PropertyDefinition(PropTileIcon, string.Empty, DevicePropertyType.String));
            _tileStatus = CreateProperty<string>(new PropertyDefinition(PropTileStatus, string.Empty, DevicePropertyType.String));
            _activeBanksSummary = CreateProperty<string>(new PropertyDefinition(PropActiveBanksSummary, string.Empty, DevicePropertyType.String));
            _faultStatus = CreateProperty<string>(new PropertyDefinition(PropFaultStatus, string.Empty, DevicePropertyType.String));
            _switchedBankInfo = CreateProperty<string>(new PropertyDefinition(PropSwitchedBankInfo, string.Empty, DevicePropertyType.String));

            _bank1Name = CreateProperty<string>(new PropertyDefinition(PropBank1Name, string.Empty, DevicePropertyType.String));
            _bank1State = CreateProperty<bool>(new PropertyDefinition(PropBank1State, string.Empty, DevicePropertyType.Boolean));
            _bank1Status = CreateProperty<string>(new PropertyDefinition(PropBank1Status, string.Empty, DevicePropertyType.String));

            _bank2Name = CreateProperty<string>(new PropertyDefinition(PropBank2Name, string.Empty, DevicePropertyType.String));
            _bank2State = CreateProperty<bool>(new PropertyDefinition(PropBank2State, string.Empty, DevicePropertyType.Boolean));
            _bank2Status = CreateProperty<string>(new PropertyDefinition(PropBank2Status, string.Empty, DevicePropertyType.String));

            _bank3Name = CreateProperty<string>(new PropertyDefinition(PropBank3Name, string.Empty, DevicePropertyType.String));
            _bank3State = CreateProperty<bool>(new PropertyDefinition(PropBank3State, string.Empty, DevicePropertyType.Boolean));
            _bank3Status = CreateProperty<string>(new PropertyDefinition(PropBank3Status, string.Empty, DevicePropertyType.String));

            _controller = new PC200CardController();
            _controller.StateChanged += ApplyUiState;

            _controller.Bank1TurnOnRequested += (s, e) => Bank1TurnOnRequested?.Invoke(this, e);
            _controller.Bank1TurnOffRequested += (s, e) => Bank1TurnOffRequested?.Invoke(this, e);
            _controller.Bank1CycleRequested += (s, e) => Bank1CycleRequested?.Invoke(this, e);

            _controller.Bank2TurnOnRequested += (s, e) => Bank2TurnOnRequested?.Invoke(this, e);
            _controller.Bank2TurnOffRequested += (s, e) => Bank2TurnOffRequested?.Invoke(this, e);
            _controller.Bank2CycleRequested += (s, e) => Bank2CycleRequested?.Invoke(this, e);

            _controller.Bank3TurnOnRequested += (s, e) => Bank3TurnOnRequested?.Invoke(this, e);
            _controller.Bank3TurnOffRequested += (s, e) => Bank3TurnOffRequested?.Invoke(this, e);
            _controller.Bank3CycleRequested += (s, e) => Bank3CycleRequested?.Invoke(this, e);

            _controller.AllBanksTurnOnRequested += (s, e) => AllBanksTurnOnRequested?.Invoke(this, e);
            _controller.AllBanksTurnOffRequested += (s, e) => AllBanksTurnOffRequested?.Invoke(this, e);
            _controller.AllBanksCycleRequested += (s, e) => AllBanksCycleRequested?.Invoke(this, e);

            ApplyUiState(_controller.CurrentState);
        }

        #region ICloudConnected & IConnection

        public void Initialize()
        {
            if (DeviceProtocol == null)
            {
                var transport = new PC200NullTransport();
                ConnectionTransport = transport;
                DeviceProtocol = new PC200ProtocolAdapter(transport, Id, _controller.ApplyUserAttribute);
            }

            Connected = true;
            ApplyUiState(_controller.CurrentState);
        }

        public override void Connect()
        {
            Connected = true;
            ApplyUiState(_controller.CurrentState);
        }

        public override void Disconnect()
        {
            Connected = false;
        }

        #endregion

        #region AExtensionDevice Overrides

        protected override IOperationResult DoCommand(string command, string[] parameters)
        {
            switch (command)
            {
                case CmdAllOn:
                    _controller.RequestAllBanksPower(true);
                    return new OperationResult(OperationResultCode.Success);

                case CmdAllOff:
                    _controller.RequestAllBanksPower(false);
                    return new OperationResult(OperationResultCode.Success);

                case CmdCycleAll:
                    _controller.RequestAllBanksCycle();
                    return new OperationResult(OperationResultCode.Success);

                case CmdCycleBank1:
                    _controller.RequestBankCycle(1);
                    return new OperationResult(OperationResultCode.Success);

                case CmdCycleBank2:
                    _controller.RequestBankCycle(2);
                    return new OperationResult(OperationResultCode.Success);

                case CmdCycleBank3:
                    _controller.RequestBankCycle(3);
                    return new OperationResult(OperationResultCode.Success);

                default:
                    return new OperationResult(OperationResultCode.Error, $"Unknown command: {command}");
            }
        }

        protected override IOperationResult SetDriverPropertyValue<T>(string propertyKey, T value)
        {
            if (!(value is bool desiredState))
                return new OperationResult(OperationResultCode.Error, $"Expected boolean value for '{propertyKey}'.");

            switch (propertyKey)
            {
                case PropBank1State:
                    _controller.RequestBankPower(1, desiredState);
                    return new OperationResult(OperationResultCode.Success);

                case PropBank2State:
                    _controller.RequestBankPower(2, desiredState);
                    return new OperationResult(OperationResultCode.Success);

                case PropBank3State:
                    _controller.RequestBankPower(3, desiredState);
                    return new OperationResult(OperationResultCode.Success);

                default:
                    return new OperationResult(OperationResultCode.Error, $"Property '{propertyKey}' is read-only or unknown.");
            }
        }

        protected override IOperationResult SetDriverPropertyValue<T>(string objectId, string propertyKey, T value)
        {
            return new OperationResult(OperationResultCode.Error, "No object properties are defined on this driver.");
        }

        #endregion

        #region Crestron Home Programmable Operations (Feedback Sync & Quick Actions)

        [ProgrammableOperation("Sync Bank 1 State (Feedback Only)")]
        public void SyncBank1State([Display("Is On")] bool isOn) => _controller.SyncBankFeedback(1, isOn);

        [ProgrammableOperation("Sync Bank 2 State (Feedback Only)")]
        public void SyncBank2State([Display("Is On")] bool isOn) => _controller.SyncBankFeedback(2, isOn);

        [ProgrammableOperation("Sync Bank 3 State (Feedback Only)")]
        public void SyncBank3State([Display("Is On")] bool isOn) => _controller.SyncBankFeedback(3, isOn);

        [ProgrammableOperation("Set Fault Status")]
        public void SetFaultStatus([Display("Fault Message (blank clears)")] string faultMessage) =>
            _controller.SetFaultStatus(faultMessage);

        [ProgrammableOperation("Clear Fault Status")]
        public void ClearFaultStatus() => _controller.SetFaultStatus(string.Empty);

        [ProgrammableOperation("Turn On Bank 1")]
        public void TurnOnBank1() => _controller.RequestBankPower(1, true);

        [ProgrammableOperation("Turn Off Bank 1")]
        public void TurnOffBank1() => _controller.RequestBankPower(1, false);

        [ProgrammableOperation("Power Cycle Bank 1")]
        public void CycleBank1() => _controller.RequestBankCycle(1);

        [ProgrammableOperation("Turn On Bank 2")]
        public void TurnOnBank2() => _controller.RequestBankPower(2, true);

        [ProgrammableOperation("Turn Off Bank 2")]
        public void TurnOffBank2() => _controller.RequestBankPower(2, false);

        [ProgrammableOperation("Power Cycle Bank 2")]
        public void CycleBank2() => _controller.RequestBankCycle(2);

        [ProgrammableOperation("Turn On Bank 3")]
        public void TurnOnBank3() => _controller.RequestBankPower(3, true);

        [ProgrammableOperation("Turn Off Bank 3")]
        public void TurnOffBank3() => _controller.RequestBankPower(3, false);

        [ProgrammableOperation("Power Cycle Bank 3")]
        public void CycleBank3() => _controller.RequestBankCycle(3);

        [ProgrammableOperation("Turn On All Banks")]
        public void TurnOnAllBanks() => _controller.RequestAllBanksPower(true);

        [ProgrammableOperation("Turn Off All Banks")]
        public void TurnOffAllBanks() => _controller.RequestAllBanksPower(false);

        [ProgrammableOperation("Power Cycle All Banks")]
        public void CycleAllBanks() => _controller.RequestAllBanksCycle();

        #endregion

        private void ApplyUiState(PC200CardUiState state)
        {
            _tileIcon.Value = state.TileIcon;
            _tileStatus.Value = state.TileStatus;
            _activeBanksSummary.Value = state.ActiveBanksSummary;
            _faultStatus.Value = state.FaultStatus;
            _switchedBankInfo.Value = state.SwitchedBankInfo;

            _bank1Name.Value = state.Bank1Name;
            _bank1State.Value = state.Bank1State;
            _bank1Status.Value = state.Bank1Status;

            _bank2Name.Value = state.Bank2Name;
            _bank2State.Value = state.Bank2State;
            _bank2Status.Value = state.Bank2Status;

            _bank3Name.Value = state.Bank3Name;
            _bank3State.Value = state.Bank3State;
            _bank3Status.Value = state.Bank3Status;

            Commit();
        }
    }
}
