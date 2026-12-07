using System;
using Crestron.RAD.Common.BasicDriver;
using Crestron.RAD.Common.Transports;

namespace Extension_Crestron_PC200_Card.Controller
{
    /// <summary>
    /// Minimal RAD protocol adapter so Crestron Home forwards UserAttributes (custom bank names)
    /// into <see cref="PC200CardController"/>.
    /// </summary>
    internal sealed class PC200ProtocolAdapter : ABaseDriverProtocol
    {
        private readonly Action<string, string> _onUserAttributeChanged;

        public PC200ProtocolAdapter(ISerialTransport transport, byte id, Action<string, string> onUserAttributeChanged)
            : base(transport, id)
        {
            _onUserAttributeChanged = onUserAttributeChanged ?? throw new ArgumentNullException(nameof(onUserAttributeChanged));
        }

        public override void SetUserAttribute(string attributeId, string attributeValue)
        {
            _onUserAttributeChanged(attributeId, attributeValue);
        }

        public override void SetUserAttribute(string attributeId, ushort attributeValue)
        {
            _onUserAttributeChanged(attributeId, attributeValue.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        public override void SetUserAttribute(string attributeId, bool attributeValue)
        {
            _onUserAttributeChanged(attributeId, attributeValue.ToString());
        }

        protected override void ConnectionChangedEvent(bool connection)
        {
        }

        protected override void ChooseDeconstructMethod(ValidatedRxData validatedData)
        {
        }
    }

    internal sealed class PC200NullTransport : ATransportDriver
    {
        public override void SendMethod(string message, object[] paramaters)
        {
        }

        public override void Start()
        {
        }

        public override void Stop()
        {
        }
    }
}
