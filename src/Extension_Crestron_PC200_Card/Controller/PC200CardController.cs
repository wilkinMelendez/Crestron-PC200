using System;
using System.Collections.Generic;

namespace Extension_Crestron_PC200_Card.Controller
{
    /// <summary>
    /// Immutable UI snapshot rendered by the Crestron Home PC-200 Card.
    /// </summary>
    public sealed class PC200CardUiState
    {
        public string TileIcon { get; set; } = PC200CardController.IconPowerOn;
        public string TileStatus { get; set; } = "3/3 Banks On";
        public string ActiveBanksSummary { get; set; } = "Active Banks: 3 of 3";
        public string FaultStatus { get; set; } = "Protection: Normal";
        public string SwitchedBankInfo { get; set; } = "Switched On 1 (Always On)";

        public string Bank1Name { get; set; } = "Bank 1 (Delayed On 1)";
        public bool Bank1State { get; set; } = true;
        public string Bank1Status { get; set; } = "On";

        public string Bank2Name { get; set; } = "Bank 2 (Delayed On 2)";
        public bool Bank2State { get; set; } = true;
        public string Bank2Status { get; set; } = "On";

        public string Bank3Name { get; set; } = "Bank 3 (Delayed On 3)";
        public bool Bank3State { get; set; } = true;
        public string Bank3Status { get; set; } = "On";
    }

    /// <summary>
    /// Hardware-independent state controller for the Crestron PC-200 UI Card.
    /// Separates user-initiated requests (which fire events to drive the native PC-200)
    /// from feedback synchronization calls (which update UI state without re-triggering events).
    /// </summary>
    public sealed class PC200CardController
    {
        public const string IconPowerOn = "icLightsOnRegular";
        public const string IconPowerOff = "icLightsOffRegular";
        public const string IconAlert = "icAlertRegular";

        public static readonly IReadOnlyCollection<string> DefinedPropertyKeys = new[]
        {
            "TileIcon",
            "TileStatus",
            "ActiveBanksSummary",
            "FaultStatus",
            "SwitchedBankInfo",
            "Bank1Name",
            "Bank1State",
            "Bank1Status",
            "Bank2Name",
            "Bank2State",
            "Bank2Status",
            "Bank3Name",
            "Bank3State",
            "Bank3Status"
        };

        private readonly object _sync = new object();
        private readonly bool[] _bankStates = { true, true, true };
        private readonly bool[] _bankCycling = { false, false, false };
        private readonly string[] _bankNames =
        {
            "Bank 1 (Delayed On 1)",
            "Bank 2 (Delayed On 2)",
            "Bank 3 (Delayed On 3)"
        };

        private string _switchedBankLabel = "Switched On 1 (Always On)";
        private string _faultMessage = string.Empty;

        public PC200CardUiState CurrentState { get; private set; }

        public event Action<PC200CardUiState> StateChanged;

        public event EventHandler Bank1TurnOnRequested;
        public event EventHandler Bank1TurnOffRequested;
        public event EventHandler Bank1CycleRequested;

        public event EventHandler Bank2TurnOnRequested;
        public event EventHandler Bank2TurnOffRequested;
        public event EventHandler Bank2CycleRequested;

        public event EventHandler Bank3TurnOnRequested;
        public event EventHandler Bank3TurnOffRequested;
        public event EventHandler Bank3CycleRequested;

        public event EventHandler AllBanksTurnOnRequested;
        public event EventHandler AllBanksTurnOffRequested;
        public event EventHandler AllBanksCycleRequested;

        public PC200CardController()
        {
            CurrentState = BuildSnapshot();
        }

        public void ApplyUserAttribute(string attributeId, string attributeValue)
        {
            if (string.IsNullOrEmpty(attributeId))
                return;

            var value = (attributeValue ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(value))
                return;

            lock (_sync)
            {
                switch (attributeId)
                {
                    case "Bank1Name":
                        _bankNames[0] = value;
                        break;
                    case "Bank2Name":
                        _bankNames[1] = value;
                        break;
                    case "Bank3Name":
                        _bankNames[2] = value;
                        break;
                    case "SwitchedBankLabel":
                        _switchedBankLabel = value;
                        break;
                    default:
                        return;
                }
            }

            PublishState();
        }

        /// <summary>
        /// User-initiated bank power toggle from UI or Quick Action.
        /// Updates optimistic UI state and fires the corresponding *Requested event.
        /// </summary>
        public void RequestBankPower(int bankNumber, bool turnOn)
        {
            ValidateBankNumber(bankNumber);
            var idx = bankNumber - 1;

            lock (_sync)
            {
                _bankStates[idx] = turnOn;
                _bankCycling[idx] = false;
            }

            PublishState();

            switch (bankNumber)
            {
                case 1:
                    if (turnOn) Bank1TurnOnRequested?.Invoke(this, EventArgs.Empty);
                    else Bank1TurnOffRequested?.Invoke(this, EventArgs.Empty);
                    break;
                case 2:
                    if (turnOn) Bank2TurnOnRequested?.Invoke(this, EventArgs.Empty);
                    else Bank2TurnOffRequested?.Invoke(this, EventArgs.Empty);
                    break;
                case 3:
                    if (turnOn) Bank3TurnOnRequested?.Invoke(this, EventArgs.Empty);
                    else Bank3TurnOffRequested?.Invoke(this, EventArgs.Empty);
                    break;
            }
        }

        /// <summary>
        /// User-initiated power cycle for a single bank.
        /// </summary>
        public void RequestBankCycle(int bankNumber)
        {
            ValidateBankNumber(bankNumber);
            var idx = bankNumber - 1;

            lock (_sync)
            {
                _bankCycling[idx] = true;
            }

            PublishState();

            switch (bankNumber)
            {
                case 1:
                    Bank1CycleRequested?.Invoke(this, EventArgs.Empty);
                    break;
                case 2:
                    Bank2CycleRequested?.Invoke(this, EventArgs.Empty);
                    break;
                case 3:
                    Bank3CycleRequested?.Invoke(this, EventArgs.Empty);
                    break;
            }
        }

        /// <summary>
        /// User-initiated master power control for all 3 banks.
        /// Fires AllBanks*Requested plus individual bank requests so installers can wire either.
        /// </summary>
        public void RequestAllBanksPower(bool turnOn)
        {
            lock (_sync)
            {
                for (int i = 0; i < 3; i++)
                {
                    _bankStates[i] = turnOn;
                    _bankCycling[i] = false;
                }
            }

            PublishState();

            if (turnOn)
            {
                AllBanksTurnOnRequested?.Invoke(this, EventArgs.Empty);
                Bank1TurnOnRequested?.Invoke(this, EventArgs.Empty);
                Bank2TurnOnRequested?.Invoke(this, EventArgs.Empty);
                Bank3TurnOnRequested?.Invoke(this, EventArgs.Empty);
            }
            else
            {
                AllBanksTurnOffRequested?.Invoke(this, EventArgs.Empty);
                Bank1TurnOffRequested?.Invoke(this, EventArgs.Empty);
                Bank2TurnOffRequested?.Invoke(this, EventArgs.Empty);
                Bank3TurnOffRequested?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <summary>
        /// User-initiated master power cycle for all 3 banks.
        /// </summary>
        public void RequestAllBanksCycle()
        {
            lock (_sync)
            {
                for (int i = 0; i < 3; i++)
                {
                    _bankCycling[i] = true;
                }
            }

            PublishState();

            AllBanksCycleRequested?.Invoke(this, EventArgs.Empty);
            Bank1CycleRequested?.Invoke(this, EventArgs.Empty);
            Bank2CycleRequested?.Invoke(this, EventArgs.Empty);
            Bank3CycleRequested?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// Feedback sync from native PC-200 events. Updates UI ONLY without firing *Requested events.
        /// </summary>
        public void SyncBankFeedback(int bankNumber, bool isOn)
        {
            ValidateBankNumber(bankNumber);
            var idx = bankNumber - 1;

            lock (_sync)
            {
                _bankStates[idx] = isOn;
                _bankCycling[idx] = false;
            }

            PublishState();
        }

        /// <summary>
        /// Updates or clears the PC-200 fault / protection banner (e.g., Overvoltage, Overtemperature, Wiring Fault).
        /// </summary>
        public void SetFaultStatus(string faultMessage)
        {
            lock (_sync)
            {
                _faultMessage = (faultMessage ?? string.Empty).Trim();
            }

            PublishState();
        }

        private void PublishState()
        {
            var snapshot = BuildSnapshot();
            CurrentState = snapshot;
            StateChanged?.Invoke(snapshot);
        }

        private PC200CardUiState BuildSnapshot()
        {
            lock (_sync)
            {
                var activeCount = (_bankStates[0] ? 1 : 0) + (_bankStates[1] ? 1 : 0) + (_bankStates[2] ? 1 : 0);
                var hasFault = !string.IsNullOrEmpty(_faultMessage);

                string tileIcon;
                string tileStatus;

                if (hasFault)
                {
                    tileIcon = IconAlert;
                    tileStatus = $"Fault: {_faultMessage}";
                }
                else if (activeCount == 0)
                {
                    tileIcon = IconPowerOff;
                    tileStatus = "All Off";
                }
                else
                {
                    tileIcon = IconPowerOn;
                    tileStatus = $"{activeCount}/3 Banks On";
                }

                return new PC200CardUiState
                {
                    TileIcon = tileIcon,
                    TileStatus = tileStatus,
                    ActiveBanksSummary = $"Active Banks: {activeCount} of 3",
                    FaultStatus = hasFault ? $"Alert: {_faultMessage}" : "Protection: Normal",
                    SwitchedBankInfo = _switchedBankLabel,
                    Bank1Name = _bankNames[0],
                    Bank1State = _bankStates[0],
                    Bank1Status = FormatBankStatus(_bankStates[0], _bankCycling[0]),
                    Bank2Name = _bankNames[1],
                    Bank2State = _bankStates[1],
                    Bank2Status = FormatBankStatus(_bankStates[1], _bankCycling[1]),
                    Bank3Name = _bankNames[2],
                    Bank3State = _bankStates[2],
                    Bank3Status = FormatBankStatus(_bankStates[2], _bankCycling[2])
                };
            }
        }

        private static string FormatBankStatus(bool isOn, bool isCycling)
        {
            if (isCycling)
                return "Cycling...";
            return isOn ? "On" : "Off";
        }

        private static void ValidateBankNumber(int bankNumber)
        {
            if (bankNumber < 1 || bankNumber > 3)
                throw new ArgumentOutOfRangeException(nameof(bankNumber), "PC-200 controllable bank number must be 1, 2, or 3.");
        }
    }
}
