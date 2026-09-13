namespace NitroControl.Hardware.Abstractions;

public enum FanMode
{
    Auto,
    Custom,
    Max
}

public enum FanIndex
{
    CPU = 1,
    GPU = 2
}

public interface IFanProvider
{
    void SetFanMode(FanIndex fan, FanMode mode);
    void SetFanSpeed(FanIndex fan, int percentage);
    int GetFanSpeed(FanIndex fan);
}
