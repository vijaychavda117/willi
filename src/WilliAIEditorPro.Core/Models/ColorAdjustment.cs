using System;

namespace WilliAIEditorPro.Core.Models;

public sealed class ColorAdjustment
{
    public float Brightness { get; set; } = 0.0f;       // -1.0 to 1.0
    public float Contrast { get; set; } = 1.0f;         // 0.0 to 3.0
    public float Saturation { get; set; } = 1.0f;       // 0.0 to 3.0
    public float Hue { get; set; } = 0.0f;              // -1.0 to 1.0
    public float Gamma { get; set; } = 1.0f;            // 0.1 to 3.0
    public float Temperature { get; set; } = 0.0f;      // -1.0 to 1.0 (blue to orange)
    public float Tint { get; set; } = 0.0f;             // -1.0 to 1.0 (green to magenta)
    public bool IsEnabled { get; set; } = true;

    public static ColorAdjustment Default => new();
    
    public ColorAdjustment Clone()
    {
        return new ColorAdjustment
        {
            Brightness = Brightness,
            Contrast = Contrast,
            Saturation = Saturation,
            Hue = Hue,
            Gamma = Gamma,
            Temperature = Temperature,
            Tint = Tint,
            IsEnabled = IsEnabled
        };
    }
}