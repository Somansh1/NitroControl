using System;
using System.Management;
using NitroControl.Hardware.Abstractions;

namespace NitroControl.Hardware.Fans;

public class AcerGamingFanProvider : IFanProvider
{
    private const string WmiNamespace = @"root\wmi";
    private const string WmiClassName = "AcerGamingFunction";

    // Bitmasks based on acer-wmi.c driver
    private const ulong CPU_BITMAP = 1;
    private const ulong GPU_BITMAP = 8;
    
    // Fan IDs for SetGamingFanSpeed
    private const ulong CPU_FAN_ID = 0x01;
    private const ulong GPU_FAN_ID = 0x04;

    // Sensor IDs for GetGamingSysInfo
    private const ulong SENSOR_CPU_TEMP = 0x01;
    private const ulong SENSOR_CPU_FAN  = 0x02;
    private const ulong SENSOR_GPU_FAN  = 0x06;
    private const ulong SENSOR_GPU_TEMP = 0x0A;

    private const ulong CMD_SENSOR_READING = 0x01;

    public void SetFanMode(FanIndex fan, FanMode mode)
    {
        ulong fanBitmap = fan == FanIndex.CPU ? CPU_BITMAP : GPU_BITMAP;
        
        // Mode mapping: Auto = 1, Turbo = 2, Custom = 3
        ulong modeValue = mode switch
        {
            FanMode.Auto => 1,
            FanMode.Max => 2,
            FanMode.Custom => 3,
            _ => 1
        };

        ulong input = fanBitmap;
        
        if (fan == FanIndex.CPU)
        {
            input |= (modeValue << 16); // CPU Mode Mask: 17:16
        }
        else if (fan == FanIndex.GPU)
        {
            input |= (modeValue << 22); // GPU Mode Mask: 23:22
        }

        InvokeWmiMethod("SetGamingFanBehavior", input);
    }

    public void SetFanSpeed(FanIndex fan, int percentage)
    {
        if (percentage < 0) percentage = 0;
        if (percentage > 100) percentage = 100;

        ulong fanId = fan == FanIndex.CPU ? CPU_FAN_ID : GPU_FAN_ID;
        ulong speed = (ulong)percentage;

        // Bits 7:0 = Fan ID
        // Bits 15:8 = Fan Speed (%)
        ulong input = (fanId) | (speed << 8);

        InvokeWmiMethod("SetGamingFanSpeed", input);
    }

    public int GetFanSpeed(FanIndex fan)
    {
        ulong sensorId = fan == FanIndex.CPU ? SENSOR_CPU_FAN : SENSOR_GPU_FAN;
        
        // command = ACER_WMID_CMD_GET_PREDATOR_V4_SENSOR_READING (0x01)
        // command |= (sensorId << 8)
        ulong input = CMD_SENSOR_READING | (sensorId << 8);

        ulong result = InvokeWmiMethodWithResult("GetGamingSysInfo", input);
        
        // Return status check
        if ((result & 0xFF) != 0) return 0; // Error or unavailable
        
        // Value is in bits 23:8
        return (int)((result >> 8) & 0xFFFF);
    }

    public int GetSystemTemperature()
    {
        ulong input = CMD_SENSOR_READING | (SENSOR_CPU_TEMP << 8);
        ulong result = InvokeWmiMethodWithResult("GetGamingSysInfo", input);
        if ((result & 0xFF) != 0) return 0;
        return (int)((result >> 8) & 0xFFFF);
    }

    public int GetGpuTemperature()
    {
        ulong input = CMD_SENSOR_READING | (SENSOR_GPU_TEMP << 8);
        ulong result = InvokeWmiMethodWithResult("GetGamingSysInfo", input);
        if ((result & 0xFF) != 0) return 0;
        return (int)((result >> 8) & 0xFFFF);
    }

    private static readonly object _wmiLock = new object();

    private void InvokeWmiMethod(string methodName, ulong gmInput)
    {
        InvokeWmiMethodWithResult(methodName, gmInput);
    }
    
    private ulong InvokeWmiMethodWithResult(string methodName, ulong gmInput)
    {
        lock (_wmiLock)
        {
            try
            {
                using var searcher = new ManagementObjectSearcher($@"\\.\{WmiNamespace}", $"SELECT * FROM {WmiClassName}");
                using var collection = searcher.Get();

                foreach (ManagementObject obj in collection)
                {
                    using var inParams = obj.GetMethodParameters(methodName);
                    
                    var prop = inParams.Properties["gmInput"];
                    if (prop != null)
                    {
                        if (prop.Type == CimType.UInt32)
                        {
                            inParams["gmInput"] = (uint)gmInput;
                        }
                        else if (prop.Type == CimType.UInt8)
                        {
                            inParams["gmInput"] = (byte)gmInput;
                        }
                        else
                        {
                            inParams["gmInput"] = gmInput;
                        }
                    }
                    else
                    {
                        inParams["gmInput"] = gmInput;
                    }
                    
                    // Execute
                    using var outParams = obj.InvokeMethod(methodName, inParams, null);
                    if (outParams != null && outParams["gmOutput"] != null)
                    {
                        return Convert.ToUInt64(outParams["gmOutput"]);
                    }
                }
                
                System.Diagnostics.Debug.WriteLine($"[WMI] Successfully invoked {methodName} with {gmInput}");
            }
            catch (ManagementException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[WMI Error] executing {methodName}: {ex.Message}");
            }
            catch (UnauthorizedAccessException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[WMI Access Denied] (Needs Admin) executing {methodName}: {ex.Message}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[WMI Unknown Error] executing {methodName}: {ex.Message}");
            }
        }
        return 0;
    }
}
