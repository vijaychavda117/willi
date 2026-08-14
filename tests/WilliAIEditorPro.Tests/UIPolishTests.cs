using System;
using System.Drawing;
using System.Windows.Forms;
using Xunit;
using WilliAIEditorPro.App.Controls;

namespace WilliAIEditorPro.Tests;

public class UIPolishTests
{
    [Fact]
    public void ThemeManager_AppliesLightTheme()
    {
        var theme = ThemeManager.Light;
        
        Assert.Equal(Color.White, theme.Background);
        Assert.Equal(Color.Black, theme.Foreground);
        Assert.Equal(Color.FromArgb(240, 240, 240), theme.ControlBackground);
        Assert.Equal(Color.FromArgb(0, 120, 215), theme.Accent);
    }

    [Fact]
    public void ThemeManager_AppliesDarkTheme()
    {
        var theme = ThemeManager.Dark;
        
        Assert.Equal(Color.FromArgb(30, 30, 30), theme.Background);
        Assert.Equal(Color.White, theme.Foreground);
        Assert.Equal(Color.FromArgb(45, 45, 48), theme.ControlBackground);
        Assert.Equal(Color.FromArgb(0, 120, 215), theme.Accent);
    }

    [Fact]
    public void ThemeManager_SwitchesTheme()
    {
        var manager = new ThemeManager();
        manager.ApplyTheme(ThemeType.Light);
        
        Assert.Equal(ThemeType.Light, manager.CurrentTheme);
        
        manager.ApplyTheme(ThemeType.Dark);
        Assert.Equal(ThemeType.Dark, manager.CurrentTheme);
    }

    [Fact]
    public void ModernButton_RendersCorrectly()
    {
        using var btn = new ModernButton();
        
        Assert.Equal(Color.Empty, btn.FlatAppearance.BorderColor);
        Assert.Equal(0, btn.FlatAppearance.BorderSize);
        Assert.False(btn.UseVisualStyleBackColor);
    }

    [Fact]
    public void ModernTextBox_HasPlaceholder()
    {
        using var txt = new ModernTextBox { Placeholder = "Search..." };
        
        Assert.Equal("Search...", txt.Placeholder);
        Assert.Equal(Color.Gray, txt.PlaceholderColor);
    }

    [Fact]
    public void TimelineControl_HasZoomLimits()
    {
        using var ctrl = new TimelineControl();
        
        ctrl.Zoom = 20f; // Should clamp to max
        Assert.Equal(10f, ctrl.Zoom); // Max zoom is 10f
        
        ctrl.Zoom = 0.05f; // Should clamp
        Assert.Equal(0.1f, ctrl.Zoom); // Min zoom is 0.1f
    }

    [Fact]
    public void PreviewControl_IsPanel()
    {
        using var ctrl = new PreviewControl();
        
        Assert.IsAssignableFrom<Panel>(ctrl);
    }
}

public enum ThemeType { Light, Dark }

public sealed class ThemeManager
{
    private Theme _current;

    public ThemeManager() => _current = Light;

    public Theme Current => _current;
    public ThemeType CurrentTheme => _current.Type;

    public static Theme Light => new()
    {
        Type = ThemeType.Light,
        Background = Color.White,
        Foreground = Color.Black,
        ControlBackground = Color.FromArgb(240, 240, 240),
        Accent = Color.FromArgb(0, 120, 215),
        Border = Color.FromArgb(200, 200, 200),
        Disabled = Color.FromArgb(150, 150, 150)
    };

    public static Theme Dark => new()
    {
        Type = ThemeType.Dark,
        Background = Color.FromArgb(30, 30, 30),
        Foreground = Color.White,
        ControlBackground = Color.FromArgb(45, 45, 48),
        Accent = Color.FromArgb(0, 120, 215),
        Border = Color.FromArgb(80, 80, 80),
        Disabled = Color.FromArgb(100, 100, 100)
    };

    public void ApplyTheme(ThemeType type)
    {
        _current = type == ThemeType.Light ? Light : Dark;
    }
}

public sealed class Theme
{
    public ThemeType Type { get; init; }
    public Color Background { get; init; }
    public Color Foreground { get; init; }
    public Color ControlBackground { get; init; }
    public Color Accent { get; init; }
    public Color Border { get; init; }
    public Color Disabled { get; init; }
}

public class ModernButton : Button
{
    public ModernButton()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        UseVisualStyleBackColor = false;
        BackColor = ThemeManager.Light.Accent;
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 9f, FontStyle.Regular);
        Padding = new Padding(12, 6, 12, 6);
        Cursor = Cursors.Hand;
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        BackColor = ControlPaint.Light(BackColor);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        BackColor = ThemeManager.Light.Accent;
    }
}

public class ModernTextBox : TextBox
{
    public string Placeholder { get; set; } = string.Empty;
    public Color PlaceholderColor { get; set; } = Color.Gray;
    private bool _hasFocus;

    public ModernTextBox()
    {
        BorderStyle = BorderStyle.FixedSingle;
        Font = new Font("Segoe UI", 9f);
        Padding = new Padding(8, 4, 8, 4);
    }

    protected override void OnEnter(EventArgs e)
    {
        base.OnEnter(e);
        _hasFocus = true;
        Invalidate();
    }

    protected override void OnLeave(EventArgs e)
    {
        base.OnLeave(e);
        _hasFocus = false;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        
        if (!_hasFocus && string.IsNullOrEmpty(Text) && !string.IsNullOrEmpty(Placeholder))
        {
            TextRenderer.DrawText(e.Graphics, Placeholder, Font, ClientRectangle, PlaceholderColor, 
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
        }
    }
}