using NitroControl.Hardware.Models;

namespace NitroControl.Hardware.Abstractions;

public interface IPowerProvider
{
    WindowsPowerPlan GetActivePlan();
    bool SetActivePlan(WindowsPowerPlan plan);
}
