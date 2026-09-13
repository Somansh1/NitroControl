using NitroControl.Hardware.Models;

namespace NitroControl.Hardware.Abstractions;

/// <summary>
/// Hardware identity provider. Implementations use WMI or mock data.
/// </summary>
public interface IIdentityProvider
{
    HardwareIdentity GetIdentity();
}
