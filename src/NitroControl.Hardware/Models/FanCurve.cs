using System.Collections.Generic;
using System.Linq;

namespace NitroControl.Hardware.Models;

public class FanCurveNode
{
    public int Temperature { get; set; }
    public int SpeedPercent { get; set; }
    
    public FanCurveNode() { }

    public FanCurveNode(int temperature, int speedPercent)
    {
        Temperature = temperature;
        SpeedPercent = speedPercent;
    }
}

public class FanCurve
{
    public List<FanCurveNode> Nodes { get; set; } = new();

    public int GetInterpolatedSpeed(int temperature)
    {
        if (Nodes.Count == 0) return 50;

        var ordered = Nodes.OrderBy(n => n.Temperature).ToList();

        if (temperature <= ordered.First().Temperature)
            return ordered.First().SpeedPercent;

        if (temperature >= ordered.Last().Temperature)
            return ordered.Last().SpeedPercent;

        for (int i = 0; i < ordered.Count - 1; i++)
        {
            var p1 = ordered[i];
            var p2 = ordered[i + 1];

            if (temperature >= p1.Temperature && temperature <= p2.Temperature)
            {
                float tRatio = (float)(temperature - p1.Temperature) / (p2.Temperature - p1.Temperature);
                int speedDiff = p2.SpeedPercent - p1.SpeedPercent;
                return p1.SpeedPercent + (int)(speedDiff * tRatio);
            }
        }

        return ordered.Last().SpeedPercent;
    }
}
