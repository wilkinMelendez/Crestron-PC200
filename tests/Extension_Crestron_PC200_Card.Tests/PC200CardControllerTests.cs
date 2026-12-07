using System;
using Extension_Crestron_PC200_Card.Controller;
using Xunit;

namespace Extension_Crestron_PC200_Card.Tests
{
    public class PC200CardControllerTests
    {
        [Fact]
        public void DefaultState_AllThreeBanksOnAndNormalProtection()
        {
            var ctrl = new PC200CardController();

            Assert.Equal("3/3 Banks On", ctrl.CurrentState.TileStatus);
            Assert.Equal(PC200CardController.IconPowerOn, ctrl.CurrentState.TileIcon);
            Assert.Equal("Active Banks: 3 of 3", ctrl.CurrentState.ActiveBanksSummary);
            Assert.Equal("Protection: Normal", ctrl.CurrentState.FaultStatus);
            Assert.True(ctrl.CurrentState.Bank1State);
            Assert.True(ctrl.CurrentState.Bank2State);
            Assert.True(ctrl.CurrentState.Bank3State);
        }

        [Fact]
        public void ApplyUserAttribute_UpdatesCustomBankNames()
        {
            var ctrl = new PC200CardController();

            ctrl.ApplyUserAttribute("Bank1Name", "Amplificador Sala");
            ctrl.ApplyUserAttribute("Bank2Name", "Red / Router");
            ctrl.ApplyUserAttribute("Bank3Name", "Apple TV + Switch");
            ctrl.ApplyUserAttribute("SwitchedBankLabel", "Crestron CP4-R (Siempre Encendido)");

            Assert.Equal("Amplificador Sala", ctrl.CurrentState.Bank1Name);
            Assert.Equal("Red / Router", ctrl.CurrentState.Bank2Name);
            Assert.Equal("Apple TV + Switch", ctrl.CurrentState.Bank3Name);
            Assert.Equal("Crestron CP4-R (Siempre Encendido)", ctrl.CurrentState.SwitchedBankInfo);
        }

        [Fact]
        public void RequestBankPower_UpdatesUiAndFiresOnlyMatchingEvent()
        {
            var ctrl = new PC200CardController();
            int b1Off = 0, b1On = 0, b2Off = 0;

            ctrl.Bank1TurnOffRequested += (_, __) => b1Off++;
            ctrl.Bank1TurnOnRequested += (_, __) => b1On++;
            ctrl.Bank2TurnOffRequested += (_, __) => b2Off++;

            ctrl.RequestBankPower(1, false);

            Assert.Equal(1, b1Off);
            Assert.Equal(0, b1On);
            Assert.Equal(0, b2Off);
            Assert.False(ctrl.CurrentState.Bank1State);
            Assert.Equal("Off", ctrl.CurrentState.Bank1Status);
            Assert.Equal("2/3 Banks On", ctrl.CurrentState.TileStatus);

            ctrl.RequestBankPower(1, true);
            Assert.Equal(1, b1On);
            Assert.True(ctrl.CurrentState.Bank1State);
            Assert.Equal("3/3 Banks On", ctrl.CurrentState.TileStatus);
        }

        [Fact]
        public void RequestAllBanksPower_Off_UpdatesTileToAllOffAndFiresEvents()
        {
            var ctrl = new PC200CardController();
            int allOff = 0, b1 = 0, b2 = 0, b3 = 0;

            ctrl.AllBanksTurnOffRequested += (_, __) => allOff++;
            ctrl.Bank1TurnOffRequested += (_, __) => b1++;
            ctrl.Bank2TurnOffRequested += (_, __) => b2++;
            ctrl.Bank3TurnOffRequested += (_, __) => b3++;

            ctrl.RequestAllBanksPower(false);

            Assert.Equal(1, allOff);
            Assert.Equal(1, b1);
            Assert.Equal(1, b2);
            Assert.Equal(1, b3);
            Assert.Equal("All Off", ctrl.CurrentState.TileStatus);
            Assert.Equal(PC200CardController.IconPowerOff, ctrl.CurrentState.TileIcon);
            Assert.Equal("Active Banks: 0 of 3", ctrl.CurrentState.ActiveBanksSummary);
        }

        [Fact]
        public void RequestBankCycle_SetsCyclingStatusAndFiresCycleEvent()
        {
            var ctrl = new PC200CardController();
            int cycle2 = 0;
            ctrl.Bank2CycleRequested += (_, __) => cycle2++;

            ctrl.RequestBankCycle(2);

            Assert.Equal(1, cycle2);
            Assert.Equal("Cycling...", ctrl.CurrentState.Bank2Status);

            // When native PC-200 reports Bank 2 back ON, cycling indicator clears without firing events.
            int onRequested = 0;
            ctrl.Bank2TurnOnRequested += (_, __) => onRequested++;

            ctrl.SyncBankFeedback(2, true);
            Assert.Equal(0, onRequested);
            Assert.Equal("On", ctrl.CurrentState.Bank2Status);
        }

        [Fact]
        public void SyncBankFeedback_DoesNotFireRequestEvents()
        {
            var ctrl = new PC200CardController();
            int anyRequest = 0;
            ctrl.Bank3TurnOffRequested += (_, __) => anyRequest++;
            ctrl.Bank3TurnOnRequested += (_, __) => anyRequest++;

            ctrl.SyncBankFeedback(3, false);

            Assert.Equal(0, anyRequest);
            Assert.False(ctrl.CurrentState.Bank3State);
            Assert.Equal("2/3 Banks On", ctrl.CurrentState.TileStatus);
        }

        [Fact]
        public void SetFaultStatus_SwitchesTileIconToAlertAndClearsProperly()
        {
            var ctrl = new PC200CardController();

            ctrl.SetFaultStatus("Overvoltage");
            Assert.Equal(PC200CardController.IconAlert, ctrl.CurrentState.TileIcon);
            Assert.Equal("Fault: Overvoltage", ctrl.CurrentState.TileStatus);
            Assert.Equal("Alert: Overvoltage", ctrl.CurrentState.FaultStatus);

            ctrl.SetFaultStatus(string.Empty);
            Assert.Equal(PC200CardController.IconPowerOn, ctrl.CurrentState.TileIcon);
            Assert.Equal("3/3 Banks On", ctrl.CurrentState.TileStatus);
            Assert.Equal("Protection: Normal", ctrl.CurrentState.FaultStatus);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(4)]
        public void InvalidBankNumber_ThrowsArgumentOutOfRangeException(int invalidBank)
        {
            var ctrl = new PC200CardController();
            Assert.Throws<ArgumentOutOfRangeException>(() => ctrl.RequestBankPower(invalidBank, true));
        }
    }
}
