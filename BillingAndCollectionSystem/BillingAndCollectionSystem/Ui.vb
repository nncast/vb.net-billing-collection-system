' How the Sash.UI controls look in this app.

Imports System.Drawing
Imports Sash.UI.Theming

Module Ui

    ' ------------------------------------------------------------------
    '  Colours
    ' ------------------------------------------------------------------
    ' The controls read these as they are created, so this runs before the first
    ' form does (ApplicationEvents.vb). The accent is the darker orange of the
    ' headings, which is dark enough to read as text and outlines. The bright
    ' orange of Save and New is set on those buttons.
    Public Sub UseTheme()
        SashTheme.Current = New SashTheme() With {
            .Surface = Color.White,
            .OnAccent = Color.White,
            .Page = Color.FromArgb(242, 241, 239),
            .SurfaceBorder = Color.FromArgb(232, 228, 227),
            .Ink = Color.FromArgb(48, 48, 48),
            .InkMuted = Color.FromArgb(90, 86, 82),
            .Accent = Color.FromArgb(163, 79, 0),
            .AccentHover = Color.FromArgb(138, 67, 0),
            .AccentPressed = Color.FromArgb(112, 54, 0),
            .AccentSubtle = Color.FromArgb(250, 240, 226),
            .Danger = Color.FromArgb(164, 35, 26),
            .DangerHover = Color.FromArgb(139, 29, 21),
            .DangerPressed = Color.FromArgb(113, 23, 17),
            .Outline = Color.FromArgb(120, 115, 110),
            .OutlineFocus = Color.FromArgb(163, 79, 0),
            .Disabled = Color.FromArgb(232, 228, 227),
            .DisabledInk = Color.FromArgb(90, 86, 82)}
    End Sub

End Module
