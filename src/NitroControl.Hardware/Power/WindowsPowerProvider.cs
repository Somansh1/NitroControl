using System;
using System.Runtime.InteropServices;
using NitroControl.Hardware.Abstractions;
using NitroControl.Hardware.Models;

namespace NitroControl.Hardware.Power;

public class WindowsPowerProvider : IPowerProvider
{
    private static readonly Guid GuidPowerSaver = new("a1841308-3541-4fab-bc81-f71556f20b4a");
    private static readonly Guid GuidBalanced = new("381b4222-f694-41f0-9685-ff5bb260df2e");
    private static readonly Guid GuidHighPerformance = new("8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c");
    private static readonly Guid GuidAcer = new("011fede0-3f7e-4155-8e11-d6298acf4120");

    [DllImport("PowrProf.dll")]
    private static extern uint PowerGetActiveScheme(IntPtr UserRootPowerKey, out IntPtr ActivePolicyGuid);

    [DllImport("PowrProf.dll")]
    private static extern uint PowerSetActiveScheme(IntPtr UserRootPowerKey, ref Guid SchemeGuid);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr LocalFree(IntPtr hMem);

    public WindowsPowerPlan GetActivePlan()
    {
        IntPtr pGuid = IntPtr.Zero;
        try
        {
            uint res = PowerGetActiveScheme(IntPtr.Zero, out pGuid);
            if (res == 0 && pGuid != IntPtr.Zero)
            {
                Guid activeGuid = Marshal.PtrToStructure<Guid>(pGuid);
                return GuidToPlan(activeGuid);
            }
        }
        catch
        {
            // Fallback or ignore
        }
        finally
        {
            if (pGuid != IntPtr.Zero)
            {
                LocalFree(pGuid);
            }
        }
        
        return WindowsPowerPlan.Unknown;
    }

    public bool SetActivePlan(WindowsPowerPlan plan)
    {
        if (plan == WindowsPowerPlan.Unknown)
            return false;

        Guid targetGuid = PlanToGuid(plan);
        if (targetGuid == Guid.Empty)
            return false;

        try
        {
            uint res = PowerSetActiveScheme(IntPtr.Zero, ref targetGuid);
            return res == 0;
        }
        catch
        {
            return false;
        }
    }

    private static WindowsPowerPlan GuidToPlan(Guid guid)
    {
        if (guid == GuidPowerSaver) return WindowsPowerPlan.PowerSaver;
        if (guid == GuidBalanced) return WindowsPowerPlan.Balanced;
        if (guid == GuidHighPerformance) return WindowsPowerPlan.HighPerformance;
        if (guid == GuidAcer) return WindowsPowerPlan.Acer;

        return WindowsPowerPlan.Unknown;
    }

    private static Guid PlanToGuid(WindowsPowerPlan plan)
    {
        return plan switch
        {
            WindowsPowerPlan.PowerSaver => GuidPowerSaver,
            WindowsPowerPlan.Balanced => GuidBalanced,
            WindowsPowerPlan.HighPerformance => GuidHighPerformance,
            WindowsPowerPlan.Acer => GuidAcer,
            _ => Guid.Empty
        };
    }
}
